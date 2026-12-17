using System;
using System.Collections.Generic;
using System.IO;
using AirplaneMode.Cabin;
using AirplaneMode.PassportV4;
using AirplaneMode.CheckIn;
using AirplaneMode.Tickets;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Archive
{
    public sealed class FlightArchiveController : MonoBehaviour
    {
        public FlightSessionManager session;
        public TicketPrintController ticket;
        public CabinExperienceController cabin;
        public AirplaneMode.Flights.VerifiedJourneyCoordinator verifiedJourney;
        public Canvas arrivalCanvas, historyCanvas;
        public Text arrivalTitle, arrivalDetails, arrivalStatus, historyText;
        public Button stampButton, skipStampButton, collectButton, historyButton, closeHistoryButton;
        public GameObject stampVisual;
        public Transform passport;
        [Tooltip("History card offset from the passport, in metres.")]
        public Vector3 historyOffset = new Vector3(.42f, .34f, -.23f);
        [Tooltip("Seconds between offline snapshots while focus time is advancing.")]
        [Range(2f, 60f)] public float saveEverySeconds = 10f;
        [Tooltip("Number of recent records shown in the compact history panel.")]
        [Range(1, 12)] public int historyRows = 5;
        public bool useTestPath;
        public string testPath;
        [NonSerialized] public FlightArchiveStore store;
        public string SavePath => useTestPath && !string.IsNullOrEmpty(testPath) ? testPath :
            Path.Combine(Application.persistentDataPath, "airplane-mode", "flight-archive-v1.json");
        public int RecordCount => store == null ? 0 : store.Data.records.Count;
        Image cityImage;
        Text welcomeTitle;
        Text welcomeTitleDisplay;
        RectTransform welcomeTitleViewport;
        float welcomeTitleElapsed;
        Material cityArtworkMaterial;
        ArrivalCityArtworkCatalog cityArtwork;
        float nextSaveAt;
        string observedId;
        string displayedArrivalId;
        string arrivalHiddenForPassport;
        PassportShellController passportShell;
        bool arrived;
        bool hudWasVisible;
        readonly List<GameObject> hiddenForHistory = new List<GameObject>();

        void Start()
        {
            cityArtwork = ArrivalCityArtworkCatalog.Load();
            SetArrivalArtwork(null, null);
            store = new FlightArchiveStore(SavePath);
            store.Load();
            if (stampButton != null) stampButton.gameObject.SetActive(false);
            if (skipStampButton != null) skipStampButton.gameObject.SetActive(false);
            if (stampVisual != null) stampVisual.SetActive(false);
            collectButton.onClick.AddListener(CollectCurrent);
            historyButton.onClick.AddListener(OpenHistory);
            if (closeHistoryButton != null) closeHistoryButton.onClick.AddListener(CloseHistory);
            arrivalCanvas.gameObject.SetActive(false);
            if (historyCanvas != null) historyCanvas.gameObject.SetActive(false);
            RefreshHistory();
        }

        void Update()
        {
            RestoreArrivalAfterPassport();
            if (arrivalCanvas != null && arrivalCanvas.gameObject.activeInHierarchy)
                UpdateWelcomeTitle(Time.unscaledDeltaTime);
            if (store == null || session == null || ticket == null || cabin == null) return;
            if(verifiedJourney!=null&&verifiedJourney.HandlesCurrent)return;
            if (!arrived && arrivalCanvas != null && arrivalCanvas.gameObject.activeSelf &&
                session.state != JourneyState.Arrival && session.state != JourneyState.Archived)
                arrivalCanvas.gameObject.SetActive(false);
            if (ticket.scanned && ticket.IsCurrent() && ticket.recordId != observedId)
            {
                observedId = ticket.recordId;
                arrived = store.Find(observedId) != null;
                if (arrived) ShowArrival(store.Find(observedId));
            }
            if (!ticket.scanned || !ticket.IsCurrent() || string.IsNullOrEmpty(ticket.recordId)) return;
            if (cabin.started && cabin.RemainingSeconds <= 0 && !arrived)
            {
                FinishFlight();
                return;
            }
            if (arrived || store.Find(ticket.recordId) != null) return;
            if (cabin.started && Time.unscaledTime >= nextSaveAt)
            {
                SaveSnapshot(cabin.mode == CabinMode.None || cabin.paused ? "Paused" : "InFlight");
                nextSaveAt = Time.unscaledTime + saveEverySeconds;
            }
        }

        public bool SaveSnapshot(string stateName)
        {
            if(verifiedJourney!=null&&verifiedJourney.HandlesCurrent)return verifiedJourney.Flush();
            if (store == null || session == null || ticket == null || !ticket.scanned || !ticket.IsCurrent() ||
                store.Find(ticket.recordId) != null) return false;
            store.Data.active = new FlightSessionSnapshot {
                recordId = ticket.recordId, routeId = session.RouteId, focusMinutes = session.FocusMinutes,
                nickname = session.nickname, seatRegion = (int)session.seatRegion, seatSide = (int)session.seatSide,
                meal = (int)session.meal, drink = (int)session.drink, rest = (int)session.rest,
                mood = (int)session.mood, elapsedSeconds = Mathf.Clamp(cabin.elapsedSeconds, 0, cabin.TotalSeconds),
                completed = false, state = stateName, updatedUtc = DateTime.UtcNow.ToString("o")
            };
            store.Data.hasActive = true;
            return store.Save();
        }

        public bool FinishFlight()
        {
            if (store == null || cabin == null || !cabin.started || cabin.RemainingSeconds > 0 ||
                ticket == null || !ticket.scanned || !ticket.IsCurrent()) return false;
            if (!store.CommitCompleted(ticket.recordId, session, out var record))
            {
                arrivalStatus.text = "保存未成功，请检查本机存储后重试；本次记录尚未归档";
                return false;
            }
            arrived = true;
            session.state = JourneyState.Arrival;
            cabin.paused = true;
            ShowArrival(record);
            RefreshHistory();
            return true;
        }
        public void PresentVerifiedArrival(string id)
        {
            var record=store?.Find(id);if(record==null)return;arrived=true;observedId=id;session.state=JourneyState.Arrival;cabin.paused=true;ShowArrival(record);RefreshHistory();
        }

        void SetArrivalArtwork(string city, string airportCode)
        {
            if (cityImage == null && arrivalCanvas != null)
            {
                foreach (var image in arrivalCanvas.GetComponentsInChildren<Image>(true))
                {
                    if (image.name != "CityImage") continue;
                    cityImage = image;
                    break;
                }
            }
            if (cityImage == null) return;

            var entry = cityArtwork?.Find(city, airportCode);
            if (entry == null || !entry.Complete)
            {
                cityImage.enabled = false;
                return;
            }

            if (cityArtworkMaterial == null)
            {
                cityArtworkMaterial = new Material(cityImage.material) { name = "Arrival City Artwork (Runtime)" };
                cityImage.material = cityArtworkMaterial;
            }
            cityArtworkMaterial.SetTexture("_NormalMap", entry.normal);
            cityArtworkMaterial.SetTexture("_AlphaMap", entry.alpha);
            cityImage.enabled = true;
        }

        void OnDestroy()
        {
            if (cityArtworkMaterial != null) Destroy(cityArtworkMaterial);
        }

        void SetWelcomeTitle(FlightRecord record)
        {
            if (welcomeTitle == null && arrivalCanvas != null)
            {
                foreach (var label in arrivalCanvas.GetComponentsInChildren<Text>(true))
                {
                    if (label.name != "Welcome title") continue;
                    welcomeTitle = label;
                    break;
                }
            }
            if (welcomeTitle == null) return;

            welcomeTitle.enabled = false;
            if (record == null)
            {
                if (welcomeTitleViewport != null) welcomeTitleViewport.gameObject.SetActive(false);
                return;
            }
            string city = record.destinationCity;
            if (string.IsNullOrWhiteSpace(city) ||
                string.Equals(city.Trim(), record.destinationCode, StringComparison.OrdinalIgnoreCase))
                city = session?.search?.Airport(record.destinationCode)?.city;
            welcomeTitle.text = string.IsNullOrWhiteSpace(city) ? "Welcome" : "Welcome to " + city.Trim();
            if (welcomeTitleDisplay == null) CreateWelcomeTitleViewport();
            welcomeTitleDisplay.text = welcomeTitle.text;
            welcomeTitleViewport.gameObject.SetActive(true);
            welcomeTitleElapsed = 0f;
            UpdateWelcomeTitle(0f);
        }

        void CreateWelcomeTitleViewport()
        {
            var viewport = new GameObject("WelcomeTitleViewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.layer = welcomeTitle.gameObject.layer;
            welcomeTitleViewport = (RectTransform)viewport.transform;
            welcomeTitleViewport.SetParent(welcomeTitle.rectTransform, false);
            welcomeTitleViewport.anchorMin = Vector2.zero;
            welcomeTitleViewport.anchorMax = Vector2.one;
            welcomeTitleViewport.offsetMin = new Vector2(4f, 0f);
            welcomeTitleViewport.offsetMax = new Vector2(-4f, 0f);

            var label = new GameObject("ScrollingWelcomeTitle", typeof(RectTransform), typeof(Text));
            label.layer = viewport.layer;
            label.transform.SetParent(welcomeTitleViewport, false);
            welcomeTitleDisplay = label.GetComponent<Text>();
            welcomeTitleDisplay.font = welcomeTitle.font;
            welcomeTitleDisplay.fontSize = welcomeTitle.fontSize;
            welcomeTitleDisplay.fontStyle = welcomeTitle.fontStyle;
            welcomeTitleDisplay.color = welcomeTitle.color;
            welcomeTitleDisplay.material = welcomeTitle.material;
            welcomeTitleDisplay.supportRichText = welcomeTitle.supportRichText;
            welcomeTitleDisplay.horizontalOverflow = HorizontalWrapMode.Overflow;
            welcomeTitleDisplay.verticalOverflow = VerticalWrapMode.Truncate;
            welcomeTitleDisplay.raycastTarget = false;
            var rect = welcomeTitleDisplay.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, .5f);
        }

        void UpdateWelcomeTitle(float seconds)
        {
            if (welcomeTitleDisplay == null || !welcomeTitleViewport.gameObject.activeSelf) return;
            float viewportWidth = welcomeTitleViewport.rect.width;
            if (viewportWidth <= 0f) return;
            float preferredWidth = welcomeTitleDisplay.preferredWidth;
            float travel = Mathf.Max(0f, preferredWidth - viewportWidth);
            bool reducedMotion = FindPassport()?.reduceMotion == true || cabin?.reducedMotion == true;
            bool scroll = travel > .5f && !reducedMotion;
            welcomeTitleDisplay.alignment = scroll ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            welcomeTitleDisplay.resizeTextForBestFit = !scroll && travel > .5f;
            if (welcomeTitleDisplay.resizeTextForBestFit)
            {
                welcomeTitleDisplay.resizeTextMinSize = Mathf.Max(1, Mathf.FloorToInt(welcomeTitle.fontSize * viewportWidth / preferredWidth) - 1);
                welcomeTitleDisplay.resizeTextMaxSize = welcomeTitle.fontSize;
            }
            welcomeTitleDisplay.horizontalOverflow = scroll ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
            var rect = welcomeTitleDisplay.rectTransform;
            rect.sizeDelta = new Vector2(scroll ? preferredWidth + 2f : viewportWidth, 0f);

            const float pixelsPerSecond = 32f;
            const float pauseSeconds = 1.2f;
            float offset = 0f;
            if (scroll)
            {
                float moving = travel / pixelsPerSecond;
                welcomeTitleElapsed = Mathf.Repeat(welcomeTitleElapsed + seconds, (moving + pauseSeconds) * 2f);
                float phase = welcomeTitleElapsed;
                offset = phase <= moving + pauseSeconds
                    ? Mathf.Clamp((phase - pauseSeconds) * pixelsPerSecond, 0f, travel)
                    : Mathf.Clamp((2f * (moving + pauseSeconds) - phase) * pixelsPerSecond, 0f, travel);
            }
            rect.anchoredPosition = new Vector2(-offset, 0f);
        }

        void ShowArrival(FlightRecord record)
        {
            if (record == null) return;
            displayedArrivalId = record.recordId;
            arrivalHiddenForPassport = null;
            SetArrivalArtwork(record.destinationCity, record.destinationCode);
            SetWelcomeTitle(record);
            arrivalCanvas.gameObject.SetActive(true);
            if (cabin.hudRoot != null) cabin.hudRoot.gameObject.SetActive(false);
            if (stampButton != null) stampButton.gameObject.SetActive(false);
            if (skipStampButton != null) skipStampButton.gameObject.SetActive(false);
            collectButton.gameObject.SetActive(!record.collected);
            if (stampVisual != null) stampVisual.SetActive(false);
            arrivalTitle.text = "已抵达";
            if (arrivalDetails != null) arrivalDetails.text = record.routeId + "  ·  " + record.destinationCity + " (" +
                record.destinationCode + ")\n" + record.focusMinutes + " min · " +
                record.distanceKm + " km";
            arrivalStatus.text = "";
        }

        public void CollectCurrent()
        {
            var record = store?.Find(displayedArrivalId);
            if (record == null) return;
            var shell = FindPassport();
            if (shell?.tickets == null || !shell.tickets.TrySelectJourneyTicket(record.recordId))
            {
                arrivalStatus.text = "无法打开本次机票，请重试";
                return;
            }

            if (!record.collected)
            {
                record.collected = true;
                if (!store.Save())
                {
                    record.collected = false;
                    arrivalStatus.text = "收藏保存失败，请重试";
                    return;
                }

                if (ticket != null && ticket.recordId == record.recordId)
                {
                    var anchor = ticket.CollectionAnchor;
                    if (anchor != null) ticket.ReleaseAt(anchor.position);
                }
                collectButton.gameObject.SetActive(false);
                session.state = JourneyState.Archived;
            }
            arrivalStatus.text = "票根已收藏";
            RefreshHistory();

            shell.tickets.OpenSelectedTicket();
            HideArrivalForPassport();
        }

        public void OpenHistory()
        {
            var shell = FindPassport();
            if (shell?.history == null || !shell.history.OpenJourneyArchive(displayedArrivalId))
            {
                arrivalStatus.text = "无法打开航程记录，请重试";
                return;
            }
            HideArrivalForPassport();
        }

        internal PassportShellController FindPassport()
        {
            if (passportShell == null)
                passportShell = FindAnyObjectByType<PassportShellController>(FindObjectsInactive.Include);
            return passportShell;
        }

        void HideArrivalForPassport()
        {
            if (arrivalCanvas == null || !arrivalCanvas.gameObject.activeSelf) return;
            arrivalHiddenForPassport = displayedArrivalId;
            arrivalCanvas.gameObject.SetActive(false);
        }

        void RestoreArrivalAfterPassport()
        {
            if (arrivalHiddenForPassport == null) return;
            if (session == null || (session.state != JourneyState.Arrival && session.state != JourneyState.Archived))
            {
                arrivalHiddenForPassport = null;
                return;
            }
            if (passportShell != null && (passportShell.IsOpen || passportShell.shell.gameObject.activeSelf)) return;

            var record = store?.Find(arrivalHiddenForPassport);
            arrivalHiddenForPassport = null;
            if (record == null || record.recordId != displayedArrivalId) return;
            arrivalCanvas.gameObject.SetActive(true);
        }

        public void CloseHistory()
        {
            if (historyCanvas != null) historyCanvas.gameObject.SetActive(false);
            foreach (var panel in hiddenForHistory) if (panel != null) panel.SetActive(true);
            hiddenForHistory.Clear();
            if (hudWasVisible && cabin.hudRoot != null) cabin.hudRoot.gameObject.SetActive(true);
            if (arrived && store?.Find(ticket?.recordId) != null)
                arrivalCanvas.gameObject.SetActive(true);
        }

        public void RefreshHistory()
        {
            if (historyText == null || store == null) return;
            string value = "飞行记录  " + RecordCount + " 次   ·   " + store.TotalDistanceKm +
                " km   ·   " + store.UniqueCityCount + " 城市\n";
            int shown = 0;
            for (int i = store.Data.records.Count - 1; i >= 0 && shown < historyRows; i--)
            {
                var record = store.Data.records[i];
                if (record == null) continue;
                value += "\n" + record.routeId + "  →  " + record.destinationCity +
                    "  ·  " + record.focusMinutes + " 分钟\n" +
                    (record.collected ? "已收藏" : "未收藏") + "\n";
                shown++;
            }
            if (shown == 0) value += "\n尚无已完成航程";
            historyText.text = value;
        }

        void OnApplicationPause(bool paused) { if (paused) SaveSnapshot("Interrupted"); }
        void OnApplicationQuit() { SaveSnapshot("Interrupted"); }
    }
}
