using System;
using AirplaneMode.CheckIn;
using AirplaneMode.RoomSetup;
using AirplaneMode.UI;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace AirplaneMode.Cabin
{
    public sealed class CabinServiceController : MonoBehaviour
    {
        public CabinExperienceController cabin;
        public FlightSessionManager session;
        public DeskPlacementManager placement;
        public RoomSurfaceProvider surface;
        public Transform vrTrayAnchor, mrFallbackAnchor;
        public GameObject[] mealPrefabs, drinkPrefabs;
        public GameObject restPrefab;
        public RectTransform cardRoot;
        public Text cardTitle, cardDetails, cardStatus, promptText;
        public Button drinkButton, restButton, confirmMealButton, snoozeButton, skipButton, disableButton, closeButton;
        public AudioSource chimeSource;
        [Tooltip("Drink reminder cadence, minutes of active focus time.")]
        [Range(5f, 90f)] public float drinkEveryMinutes = 25f;
        [Tooltip("First meal service as a fraction of the focus period.")]
        [Range(.15f, .85f)] public float mealAtProgress = .50f;
        [Tooltip("Delay after the user chooses later, minutes of active focus time.")]
        [Range(1f, 30f)] public float snoozeMinutes = 10f;
        [Tooltip("Maximum service objects simultaneously present.")]
        [Range(1, 3)] public int maximumActiveItems = 2;
        [Tooltip("Offset on the confirmed desk from the surface centre, metres.")]
        public Vector2 mrDeskOffsetMetres = new Vector2(0f, -.20f);
        [Tooltip("Movable circular desk target for meal placement.")]
        public Transform mealSpawnAnchor;
        [Tooltip("Distance between concurrent items, metres.")]
        [Range(.10f, .25f)] public float itemSpacingMetres = .16f;
        [Tooltip("Spawn scale animation time; reducedMotion bypasses animation.")]
        [Range(.05f, 1f)] public float spawnSeconds = .28f;
        [Tooltip("Meal and drink scan reveal duration; does not change existing rest-item scale timing.")]
        [Range(.1f,3f)] public float serviceScanSeconds=.6f;
        [Tooltip("Meal and drink scan color.")] public Color serviceScanColor=new(.1f,.82f,1f,.75f);
        [Range(0f, .3f)] public float chimeVolume = .08f;
        public bool reducedMotion;
        public bool remindersEnabled = true;
        public string placementLabel;
        public int totalSpawned;
        public int activeCount => activeDrink == null ? 0 : 1;
        public double SecondsUntilBreak =>
            remindersEnabled && observedRecord != null && session != null &&
            FlightSessionManager.DrinkReminderDivisions(session.drink) > 0 &&
            nextBreakAt < JourneySeconds &&
            cabin.RemainingSeconds > nextBreakAt - FocusSeconds
                ? Math.Max(0, nextBreakAt - FocusSeconds) : double.PositiveInfinity;

        [Header("Drink Countdown")]
        [SerializeField] Canvas countdownPrefab;
        [Min(.05f)] public float countdownHeight = .24f;
        public const int DrinkDisplaySeconds = 300;
        GameObject activeDrink;
        RectTransform countdown;
        TMP_Text countdownText;
        double drinkExpiresAt;
        int displayedSeconds = -1;
        string observedRecord;
        double nextBreakAt;
        AudioClip chime;
        double FocusSeconds => cabin.verifiedJourney?.Current != null
            ? cabin.verifiedJourney.ActiveFocusSeconds : cabin.elapsedSeconds;
        double JourneySeconds => cabin.verifiedJourney?.Current?.simulationTargetSeconds ?? cabin.TotalSeconds;

        static double NextRegularBreak(double elapsed, double total, int divisions)
        {
            if (divisions <= 0 || total <= 0) return total;
            for (int marker = 1; marker < divisions; marker++)
            {
                double seconds = total * marker / divisions;
                if (seconds > elapsed) return seconds;
            }
            return total;
        }

        public bool endSoundEnabled = true;
        public void PlayFocusEndSound(){if(endSoundEnabled && chimeSource != null && chimeVolume > 0){if(chime==null)chime=MakeChime();chimeSource.PlayOneShot(chime,chimeVolume);}}
        void Update()
        {
            if (cabin == null || session == null) return;
            var coordinator = cabin.verifiedJourney;
            string id = cabin.started && cabin.ticket != null && cabin.ticket.scanned ? cabin.ticket.recordId : null;
            if (id != null && coordinator?.HandlesCurrent == true && coordinator.Current == null) return;
            int divisions = FlightSessionManager.DrinkReminderDivisions(session.drink);
            if (id != observedRecord)
            {
                ClearItems();
                observedRecord = id;
                totalSpawned = 0;
                var saved = coordinator?.Current;
                remindersEnabled = divisions > 0 && saved?.breakRemindersDisabled != true;
                nextBreakAt = saved != null && saved.nextFractionalBreakReminderSeconds > 0
                    ? saved.nextFractionalBreakReminderSeconds
                    : NextRegularBreak(FocusSeconds, JourneySeconds, divisions);
            }
            if (cabin.mode == CabinMode.None || id == null)
            {
                ClearItems();
                return;
            }
            RefreshCountdown(Time.unscaledTimeAsDouble);
            if (cabin.paused || !remindersEnabled || divisions <= 0 || cabin.RemainingSeconds <= 0 ||
                nextBreakAt >= JourneySeconds || FocusSeconds < nextBreakAt) return;

            double scheduled = NextRegularBreak(FocusSeconds, JourneySeconds, divisions);
            if (!SaveSchedule(scheduled)) return;
            if (activeDrink == null) Spawn();
        }

        bool SaveSchedule(double time, bool disabled = false)
        {
            if (cabin.verifiedJourney != null && !cabin.verifiedJourney.SaveBreakReminder(time, disabled))
            {
                cabin.paused = true;
                if (promptText != null) promptText.text = "无法保存提醒，请继续自习后重试";
                return false;
            }
            nextBreakAt = time;
            return true;
        }

        void Spawn()
        {
            int index = (int)session.drink;
            if (drinkPrefabs == null || index < 0 || index >= drinkPrefabs.Length || drinkPrefabs[index] == null) return;
            var go = Instantiate(drinkPrefabs[index], transform);
            activeDrink = go;
            totalSpawned++;
            PositionItem(go.transform, 0);
            if (!reducedMotion)
            {
                var scan = go.AddComponent<ModelScanReveal>();
                scan.duration = serviceScanSeconds;
                scan.scanColor = serviceScanColor;
                scan.Begin();
            }
            CreateCountdown(go.transform);
            drinkExpiresAt = Time.unscaledTimeAsDouble + DrinkDisplaySeconds;
            RefreshCountdown(Time.unscaledTimeAsDouble);
            if (chimeSource != null && chimeVolume > 0)
            {
                if (chime == null) chime = MakeChime();
                chimeSource.PlayOneShot(chime, chimeVolume);
            }
        }

        void PositionItem(Transform item, int index)
        {
            if (cabin.mode == CabinMode.VRCabin && vrTrayAnchor != null)
            {
                item.SetPositionAndRotation(vrTrayAnchor.position, vrTrayAnchor.rotation);
                placementLabel = "VR 虚拟托盘";
                return;
            }
            if (TryDeskPosition(index, out var point, out var label))
            {
                item.SetPositionAndRotation(point, surface.Rotation);
                placementLabel = label;
                return;
            }
            if (mrFallbackAnchor != null)
                item.SetPositionAndRotation(mrFallbackAnchor.position, mrFallbackAnchor.rotation);
            placementLabel = "虚拟服务位置";
        }

        public bool TryDeskPosition(int index, out Vector3 point, out string label)
        {
            point = default; label = null;
            if (placement == null || surface == null || !placement.Confirmed || !placement.LayoutValid ||
                !surface.TrackingValid) return false;
            float x = mrDeskOffsetMetres.x + (index - .5f) * itemSpacingMetres;
            float z = mrDeskOffsetMetres.y;
            float edgeX = surface.Size.x * .5f - surface.edgeMargin - .10f;
            float edgeZ = surface.Size.y * .5f - surface.edgeMargin - .09f;
            if (Mathf.Abs(x) > edgeX || Mathf.Abs(z) > edgeZ) return false;
            point = surface.Center + surface.Rotation * new Vector3(x, .03f, z);
            var hits = Physics.OverlapBox(point + Vector3.up * .025f, new Vector3(.07f,.035f,.07f),
                surface.Rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit == null || hit.transform.IsChildOf(transform) || hit.name == "DeskPreview" || hit.name == "Desk Preview") continue;
                // This only checks Unity colliders. It cannot detect a real keyboard or cup.
                return false;
            }
            label = surface.Source == SurfaceSource.PicoRoomCapture ?
                "已确认桌面 · 仅检查虚拟碰撞体" : "Editor/手动虚拟桌面";
            return true;
        }

        void CreateCountdown(Transform drink)
        {
            if (countdownPrefab != null && countdownPrefab.GetComponentInChildren<TMP_Text>(true) != null)
            {
                var instance = Instantiate(countdownPrefab, transform, false);
                countdown = (RectTransform)instance.transform;
                countdownText = instance.GetComponentInChildren<TMP_Text>(true);
                countdown.position = drink.position + Vector3.up * countdownHeight;
                displayedSeconds = -1;
                return;
            }

            var panel = new GameObject("DrinkCountdown", typeof(RectTransform), typeof(Canvas), typeof(Image));
            countdown = (RectTransform)panel.transform;
            countdown.SetParent(transform, false);
            countdown.sizeDelta = new Vector2(96, 40);
            countdown.localScale = Vector3.one * .001f;
            countdown.position = drink.position + Vector3.up * countdownHeight;
            panel.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var background = panel.GetComponent<Image>();
            background.color = new Color(.05f, .11f, .18f, .94f);
            background.raycastTarget = false;

            var text = new GameObject("Countdown", typeof(RectTransform), typeof(TextMeshProUGUI));
            countdownText = text.GetComponent<TextMeshProUGUI>();
            var rect = countdownText.rectTransform;
            rect.SetParent(countdown, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            countdownText.fontSize = 27;
            countdownText.alignment = TextAlignmentOptions.Center;
            countdownText.raycastTarget = false;
            displayedSeconds = -1;
        }

        void RefreshCountdown(double now)
        {
            if (activeDrink == null || countdown == null) return;
            int seconds = Mathf.CeilToInt((float)(drinkExpiresAt - now));
            if (seconds <= 0)
            {
                ClearItems();
                return;
            }
            if (seconds != displayedSeconds)
            {
                countdownText.text = $"{seconds / 60:00}:{seconds % 60:00}";
                displayedSeconds = seconds;
            }
            countdown.position = activeDrink.transform.position + Vector3.up * countdownHeight;
            var camera = Camera.main;
            if (camera != null)
            {
                var away = countdown.position - camera.transform.position;
                if (away.sqrMagnitude > .0001f) countdown.rotation = Quaternion.LookRotation(away);
            }
        }

        void OnDisable() => ClearItems();

        void ClearItems()
        {
            RemoveVisual(ref activeDrink);
            if (countdown != null)
            {
                var panel = countdown.gameObject;
                RemoveVisual(ref panel);
            }
            countdown = null;
            countdownText = null;
        }

        static void RemoveVisual(ref GameObject visual)
        {
            if (visual == null) return;
            visual.SetActive(false);
#if UNITY_EDITOR
            if (!Application.IsPlaying(visual) && UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(visual.scene))
                DestroyImmediate(visual);
            else
#endif
                if (Application.IsPlaying(visual)) Destroy(visual);
            visual = null;
        }

        static AudioClip MakeChime()
        {
            const int rate = 22050;
            var samples = new float[rate / 3];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                samples[i] = Mathf.Sin(2 * Mathf.PI * 660f * t) * Mathf.Exp(-12f * t) * .15f;
            }
            var clip = AudioClip.Create("Service reminder chime · generated", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
