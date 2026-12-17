using System;
using AirplaneMode.CheckIn;
using AirplaneMode.Home;
using AirplaneMode.UI;
using AirplaneMode.Cabin;
using AirplaneMode.PassportV4;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Tickets
{
    public enum TicketDisplayMode { Sticker, HangingPass }

    public sealed class TicketPrintController : MonoBehaviour
    {
        public FlightSessionManager session;
        public SpatialMenuItem kiosk;
        public Transform ticket;
        public Transform printerSlot, printerTray, scannerTarget, collectionSticker, collectionHanging;
        public Text ticketText, scannerStatus, collectionStatus;
        public Button collectionModeButton;
        public GameObject gatePanel;
        public GameObject scannerRoot;
        public Renderer scannerLamp;
        [Range(.3f, 3f)] public float printSeconds = 1.2f;
        [Range(.04f, .25f)] public float scanRadiusMetres = .10f;
        [Range(.04f, .25f)] public float collectionRadiusMetres = .12f;
        public bool reducedMotion;
        public TicketDisplayMode displayMode = TicketDisplayMode.Sticker;
        public string recordId;
        public bool issued, printing, scanned, collected;
        [NonSerialized] public string lastTicketStatus;
        Transform originalTicketParent;
        bool attachedToCabin;
        string issuedRoute;
        int issuedFocus;
        string issuedNickname;
        SeatRegion issuedSeatRegion;
        SeatSide issuedSeatSide;
        MealChoice issuedMeal;
        DrinkChoice issuedDrink;
        RestChoice issuedRest;
        CabinMood issuedMood;
        float printElapsed;
        bool waitingForKioskReveal;
        bool waitingForRestoredVisibility;
        Vector3 printStart, printEnd;
        Quaternion printRotation;
        bool ticketWasGrabbed;
        [Header("Ticket Pickup Hint")]
        [SerializeField] Canvas pickupHintPrefab;
        [SerializeField, Min(0)] float pickupHintHeight = .075f;

        TicketPickupHint ticketHint;
        PassportTicketTextureFactory hintTextureFactory;

        public void NotifyTicketGrabbed()
        {
            if (issued && !printing && !scanned && ticket != null && ticket.gameObject.activeInHierarchy)
                ticketWasGrabbed = true;
        }

        void LateUpdate() => RefreshTicketHint(Camera.main);

        void RefreshTicketHint(Camera camera)
        {
            if (!issued || printing || scanned || ticket == null || !ticket.gameObject.activeInHierarchy || camera == null)
            {
                ticketHint?.Hide();
                return;
            }

            if (ticketHint == null)
            {
                hintTextureFactory = ticket.GetComponent<PrintedPassportTicketAppearance>()?.factory;
                ticketHint = new TicketPickupHint(transform, hintTextureFactory?.font, pickupHintPrefab, pickupHintHeight);
            }
            ticketHint.Show(ticket.position, camera, ticketWasGrabbed, hintTextureFactory?.Chinese == true);
        }

        void OnDisable() => ticketHint?.Hide();

        void Start()
        {
            if (ticket != null) originalTicketParent = ticket.parent;
            if (collectionModeButton != null) collectionModeButton.onClick.AddListener(ToggleCollectionMode);
            if (ticket != null) ticket.gameObject.SetActive(false);
            SetStatus("", false);
            RefreshCollection();
        }

        void Update()
        {
            if (issued && !IsCurrent()) Invalidate();
            if (scanned && !attachedToCabin && ticket != null && ticket.gameObject.activeSelf &&
                session != null && session.flowMode == BoardingFlowMode.FullCheckIn)
                AttachMainTicketToCabin();
            if (waitingForRestoredVisibility && kiosk != null && kiosk.gameObject.activeInHierarchy)
            {
                var restoredReveal = kiosk.modelRoot == null ? null : kiosk.modelRoot.GetComponent<ModelScanReveal>();
                if (restoredReveal == null || !restoredReveal.IsRevealing)
                {
                    waitingForRestoredVisibility = false;
                    if (ticket != null) ticket.gameObject.SetActive(true);
                }
            }
            if (waitingForKioskReveal)
            {
                var reveal = kiosk?.modelRoot == null ? null : kiosk.modelRoot.GetComponent<ModelScanReveal>();
                if (reveal != null && reveal.IsRevealing) return;
                waitingForKioskReveal = false;
                BeginTicketMotion();
            }
            AdvancePrint(Time.deltaTime);
        }

        void AdvancePrint(float deltaTime)
        {
            if (!printing || ticket == null) return;
            printElapsed += deltaTime;
            float t = reducedMotion ? 1f : Mathf.Clamp01(printElapsed / printSeconds);
            ticket.position = Vector3.Lerp(printStart, printEnd, Mathf.SmoothStep(0, 1, t));
            ticket.rotation = printRotation;
            if (t >= 1f)
            {
                printing = false;
                SetStatus("登机牌已打印，请抓取登机牌", true);
            }
        }

        public bool Print()
        {
            if (session == null || !session.HasRoute || !session.ConfirmationCurrent)
            {
                SetStatus("请先确认模拟航线、座位和服务偏好", false);
                return false;
            }
            if (kiosk == null || !kiosk.gameObject.activeInHierarchy)
            {
                SetStatus("请等待自助机扫描出场", false);
                return false;
            }
            if (issued && IsCurrent())
            {
                SetStatus("本次模拟登机牌已出票，请撕开小票联", true);
                return false;
            }
            issuedRoute = session.RouteId;
            issuedFocus = session.FocusMinutes;
            CapturePreferences();
            recordId = Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
            issued = true; scanned = false; collected = false;
            attachedToCabin = false;
            session.state = JourneyState.TicketPrinting;
            if (ticketText != null)
                ticketText.text = "AIRPLANE MODE   ·   BOARDING PASS\n" +
                    issuedRoute.Replace('-', ' ') + "       " + session.nickname + "\n" +
                    FlightSessionManager.SeatRegionName(session.seatRegion) + " / " +
                    FlightSessionManager.SideName(session.seatSide) + "    ·    " + issuedFocus + " min\n" +
                    "SIMULATION ONLY       ID " + recordId;
            ticket.gameObject.SetActive(false);
            if (originalTicketParent != null) ticket.SetParent(originalTicketParent, true);
            ticket.localScale = Vector3.one;
            ticket.GetComponent<TicketTearInteract>()?.ResetTear();
            waitingForKioskReveal = true;
            waitingForRestoredVisibility = false;
            printing = false;
            SetStatus("自助机正在完成扫描", true);
            RefreshCollection();
            return true;
        }

        public bool IssueQuickVirtualTicket()
        {
            if (session == null || !session.ConfirmationCurrent) return false;
            issuedRoute = session.RouteId;
            issuedFocus = session.FocusMinutes;
            CapturePreferences();
            recordId = Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
            issued = true; scanned = true; printing = false; collected = false;
            waitingForKioskReveal = false;
            waitingForRestoredVisibility = false;
            if (ticket != null) ticket.gameObject.SetActive(false);
            session.state = JourneyState.Boarding;
            return true;
        }

        Quaternion OutputRotation => printerTray.rotation * Quaternion.AngleAxis(90f, Vector3.up);

        void BeginTicketMotion()
        {
            if (ticket == null || printerSlot == null || printerTray == null) return;
            ticketWasGrabbed = false;
            ticketHint?.Hide();
            printEnd = printerTray.position;
            printRotation = OutputRotation;
            var size = ticket.GetComponent<PrintedPassportTicketAppearance>()?.faceSize ?? new Vector2(.18f, .07848f);
            Vector3 outward = (printEnd - printerSlot.position).normalized;
            // Offset the centre by the paper's extent along the feed direction after rotation.
            float halfFeedLength = .5f * (size.x * Mathf.Abs(Vector3.Dot(outward, printRotation * Vector3.right))
                + size.y * Mathf.Abs(Vector3.Dot(outward, printRotation * Vector3.forward)));
            printStart = printerSlot.position - outward * halfFeedLength;
            ticket.position = printStart;
            ticket.rotation = printRotation;
            printElapsed = 0;
            ticket.gameObject.SetActive(true);
            printing = true;
            SetStatus("正在打印模拟登机牌 · 请从出票口取票并拖开小票联", true);
        }

        public bool IsCurrent() => issued && session != null && session.ConfirmationCurrent &&
            issuedRoute == session.RouteId && issuedFocus == session.FocusMinutes &&
            PreferencesCurrent();

        public void RestoreScannedTicket(string id)
        {
            if (session == null || !session.ConfirmationCurrent || string.IsNullOrEmpty(id)) return;
            recordId = id;
            issuedRoute = session.RouteId;
            issuedFocus = session.FocusMinutes;
            CapturePreferences();
            issued = true; printing = false; scanned = true; collected = false;
            attachedToCabin = false;
            waitingForKioskReveal = false;
            waitingForRestoredVisibility = false;
            if (ticket != null)
            {
                if (session.flowMode == BoardingFlowMode.FullCheckIn)
                    ticket.gameObject.SetActive(true);
                else ticket.gameObject.SetActive(false);
                ticket.position = printerTray.position;
                ticket.rotation = OutputRotation;
                ticket.localScale = Vector3.one;
                ticket.GetComponent<TicketTearInteract>()?.MarkComplete();
            }
            if (ticketText != null) ticketText.text = "AIRPLANE MODE · BOARDING PASS\n" +
                issuedRoute + " · " + issuedFocus + " min\nSIMULATION ONLY · ID " + recordId;
            RefreshCollection();
        }

        public bool CompleteTear()
        {
            var tear = ticket == null ? null : ticket.GetComponent<TicketTearInteract>();
            if (!IsCurrent() || printing || ticket == null || !ticket.gameObject.activeSelf ||
                tear == null || tear.Progress < .999f)
            {
                SetStatus("请抓住小票联并拖动，直到沿虚线完全撕开", false);
                return false;
            }
            if (scanned)
            {
                SetStatus("本次登机牌已撕开", true);
                return false;
            }
            scanned = true;
            ticketHint?.Hide();
            session.state = JourneyState.Boarding;
            tear.PlayStubDissolve();
            SetStatus("小票联已撕下 · 正在进入飞行专注", true);
            var cabin = FindAnyObjectByType<CabinExperienceController>(FindObjectsInactive.Include);
            if (cabin != null && cabin.TryEnter(CabinMode.MRWindow)) AttachMainTicketToCabin();
            return true;
        }

        internal Transform CollectionAnchor =>
            displayMode == TicketDisplayMode.HangingPass && collectionHanging != null ? collectionHanging : collectionSticker;

        public void ReleaseAt(Vector3 position)
        {
            if (!issued || ticket == null || !ticket.gameObject.activeSelf) return;
            if (scanned && (IsNearCollectionAnchor(position, collectionSticker) ||
                IsNearCollectionAnchor(position, collectionHanging)))
            {
                collected = true;
                ApplyCollectionPose();
                RefreshCollection();
            }
            else
            {
                // The physical ticket remains where the user released it on the desk.
                ticket.position = position;
            }
        }

        bool IsNearCollectionAnchor(Vector3 position, Transform anchor) =>
            anchor != null && Vector3.Distance(position, anchor.position) <= collectionRadiusMetres;

        public void ToggleCollectionMode()
        {
            displayMode = displayMode == TicketDisplayMode.Sticker ? TicketDisplayMode.HangingPass : TicketDisplayMode.Sticker;
            if (collected) ApplyCollectionPose();
            RefreshCollection();
        }

        void ApplyCollectionPose()
        {
            var anchor = CollectionAnchor;
            if (anchor == null) return;
            ticket.position = anchor.position;
            ticket.rotation = anchor.rotation;
            ticket.localScale = anchor == collectionSticker ? Vector3.one * .7f : Vector3.one;
        }

        void RefreshCollection()
        {
            if (collectionStatus == null) return;
            collectionStatus.text = collected ?
                (displayMode == TicketDisplayMode.Sticker ? "大联贴纸" : "夹板大联") :
                (displayMode == TicketDisplayMode.Sticker ? "大联贴纸" : "夹板大联");
        }

        void Invalidate()
        {
            ticketWasGrabbed = false;
            ticketHint?.Hide();
            issued = false; printing = false; waitingForKioskReveal = false;
            waitingForRestoredVisibility = false; scanned = false; collected = false;
            attachedToCabin = false;
            recordId = null;
            if (ticket != null) { ticket.localScale = Vector3.one; ticket.gameObject.SetActive(false);
                if (originalTicketParent != null) ticket.SetParent(originalTicketParent,true);
                ticket.GetComponent<TicketTearInteract>()?.ResetTear(); }
            SetStatus("航线或偏好已变更，请重新确认并出票", false);
            RefreshCollection();
        }

        public void CancelRestoredTicket()
        {
            Invalidate();
        }

        void AttachMainTicketToCabin()
        {
            var cabin = FindAnyObjectByType<CabinExperienceController>(FindObjectsInactive.Include);
            if (cabin == null || !cabin.started || cabin.cabinAnchor == null || ticket == null) return;
            var camera = Camera.main;
            if (camera != null)
            {
                ticket.position = camera.transform.position + camera.transform.forward * .45f +
                    camera.transform.right * .18f - camera.transform.up * .15f;
                ticket.rotation = camera.transform.rotation;
            }
            ticket.SetParent(cabin.cabinAnchor,true);
            attachedToCabin = true;
        }

        void CapturePreferences()
        {
            issuedNickname = session.nickname;
            issuedSeatRegion = session.seatRegion;
            issuedSeatSide = session.seatSide;
            issuedMeal = session.meal;
            issuedDrink = session.drink;
            issuedRest = session.rest;
            issuedMood = session.mood;
        }

        bool PreferencesCurrent() => issuedNickname == session.nickname &&
            issuedSeatRegion == session.seatRegion && issuedSeatSide == session.seatSide &&
            issuedMeal == session.meal && issuedDrink == session.drink &&
            issuedRest == session.rest && issuedMood == session.mood;

        void SetStatus(string text, bool valid)
        {
            lastTicketStatus = text;
        }
    }
}
