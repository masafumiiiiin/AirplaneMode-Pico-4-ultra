using System;
using AirplaneMode.CheckIn;
using AirplaneMode.Flights;
using AirplaneMode.Home;
using AirplaneMode.Tickets;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.XR.PXR;
#endif

namespace AirplaneMode.Cabin
{
    public enum CabinMode { None, MRWindow, VRCabin }

    public sealed class CabinExperienceController : MonoBehaviour
    {
        public FlightSessionManager session;
        public TicketPrintController ticket;
        public SpatialObjectMenu home;
        public FlightSearchPanel flightSearch;
        public CheckInPanel checkIn;
        public Transform cabinAnchor, mrWindow, vrWindow;
        public Transform hudRoot;
        public GameObject mrRoot, vrRoot;
        public GameObject[] desktopObjects;
        public GameObject[] boardingPanels;
        public Material skyMaterial;
        public Material progressRingMaterial;
        public Light cabinLight;
        public AudioSource ambience;
        public CanvasGroup fadeOverlay;
        public Text timerText, statusText, routeText, pauseLabel;
        public Text routeOriginText, routeDestinationText, routeDepartureTimeText, routeArrivalTimeText;
        public Text elapsedText, remainingText;
        public Text distanceText, nextMealText, songPlayingState;
        public Button mealButton, musicButton;
        public AudioSource musicSource;
        internal const float DefaultCabinVolume = .045f;
        bool musicPaused;
        public CabinServiceController service;
        public bool musicEnabled;
        [Range(0f,.2f)] public float musicVolume = .035f;
        public Button mrButton, vrButton, pauseButton, exitButton;
        [Tooltip("Fade to black and back when entering or switching cabin modes, seconds.")]
        [Range(.15f, 3f)] public float transitionSeconds = .8f;
        [Tooltip("Scale of the virtual cabin around the seated head.")]
        [Range(.8f, 1.4f)] public float cabinScale = 1f;
        [Tooltip("Local eye height used to anchor the cabin; metres.")]
        [Range(1f, 1.7f)] public float seatedEyeHeightMetres = 1.25f;
        [Tooltip("Local vertical position of the focus HUD, metres above the cabin anchor.")]
        [Range(.9f, 1.3f)] public float hudHeightMetres = 1.07f;
        [Tooltip("Required virtual clearance above the current head, metres; does not assess the real room.")]
        [Range(.25f, .8f)] public float minimumVirtualHeadClearanceMetres = .4f;
        [Tooltip("Window sky brightness.")]
        [Range(.3f, 1.7f)] public float windowBrightness = 1f;
        [Tooltip("Cabin audio level controlled by Passport settings.")]
        [Range(0f, .25f)] public float ambienceVolume = DefaultCabinVolume;
        public bool ambienceEnabled = true;
        public bool reducedMotion;
        public CabinMode mode = CabinMode.None;
        public bool started, paused;
        public float elapsedSeconds;
        [HideInInspector] public float resumeElapsedSeconds;
        CabinMode pendingMode;
        float transitionElapsed;
        bool transitioning, midpointApplied;
        int displayedRemaining = -1, displayedProgress = -1;
        CabinMode displayedMode = (CabinMode)(-1);
        string displayedRoute;
        bool? displayedPaused;
        bool completionStatusShown;
        bool hudPresented;
        internal bool SeatWindowPreviewActive { get; private set; }
        Vector3 savedWindowPosition, savedWindowScale;
        Quaternion savedWindowRotation;
        Collider previewWindowCollider;
        UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable previewWindowGrab;
        SpatialGrabTarget previewWindowHandGrab;
        bool colliderWasEnabled, grabWasEnabled, handGrabWasEnabled;

        public float TotalSeconds => session == null ? 0 : session.FocusMinutes * 60f;
        public float RemainingSeconds => Mathf.Max(0, TotalSeconds - elapsedSeconds);
        public float Progress => TotalSeconds <= 0 ? 0 : Mathf.Clamp01(elapsedSeconds / TotalSeconds);
        public AirplaneMode.Flights.VerifiedJourneyCoordinator verifiedJourney;
        public float JourneyProgress=>verifiedJourney?.Current!=null?verifiedJourney.RouteProgress:Progress;

        void Start()
        {
            if (mrButton != null) mrButton.onClick.AddListener(() => TryEnter(CabinMode.MRWindow));
            if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
            if (exitButton != null)
            {
                exitButton.onClick.AddListener(ExitToDesk);
                var exitLabel = exitButton.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (exitLabel != null) exitLabel.text = "Save and leave";
                var legacyExitLabel = exitButton.GetComponentInChildren<Text>(true);
                if (legacyExitLabel != null) legacyExitLabel.text = "Save and leave";
            }
            if (musicButton != null) musicButton.onClick.AddListener(ToggleMusic);
            if (mrRoot != null) mrRoot.SetActive(false);
            if (vrRoot != null) vrRoot.SetActive(false);
            if (mode == CabinMode.VRCabin) mode = CabinMode.None;
            SetFadeVisible(false);
            if (ambience != null)
            {
                ambience.clip = MakeCabinHum();
                ambience.loop = true;
                ambience.playOnAwake = false;
            }
            if (musicSource != null)
            {
                if (musicSource.clip == null)
                    musicSource.clip = MakeQuietMusic();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }
            var passport = FindAnyObjectByType<AirplaneMode.PassportV4.PassportShellController>(FindObjectsInactive.Include);
            if (passport != null && passport.settings != null && !passport.PreviewEnabled)
                passport.settings.ApplyCabinAudio(this);
            if (hudRoot != null) hudRoot.gameObject.SetActive(false);
            RefreshMusicState();
            Refresh();
        }

        // A paused session remains owned until explicitly ended; opening a passport
        // must not make it possible to replace the ticket underneath that session.
        public bool OwnsFocusSession => started;
        void LateUpdate()
        {
            var preview = !started && checkIn != null ? checkIn.ActiveSeatWindowPreview : null;
            UpdateSeatWindowPose(preview);
            bool visible = SeatWindowPreviewActive ||
                (started && mode == CabinMode.MRWindow && session != null &&
                 session.state == JourneyState.InFlight && ticket != null && ticket.scanned && ticket.IsCurrent());
            if (mrRoot != null && mrRoot.activeSelf != visible) mrRoot.SetActive(visible);
        }
        void UpdateSeatWindowPose(Transform preview)
        {
            if (mrWindow == null) return;
            if (preview == null)
            {
                if (!SeatWindowPreviewActive) return;
                mrWindow.SetLocalPositionAndRotation(savedWindowPosition, savedWindowRotation);
                mrWindow.localScale = savedWindowScale;
                if (previewWindowCollider != null) previewWindowCollider.enabled = colliderWasEnabled;
                if (previewWindowGrab != null) previewWindowGrab.enabled = grabWasEnabled;
                if (previewWindowHandGrab != null) previewWindowHandGrab.enabled = handGrabWasEnabled;
                SeatWindowPreviewActive = false;
                return;
            }

            if (!SeatWindowPreviewActive)
            {
                savedWindowPosition = mrWindow.localPosition;
                savedWindowRotation = mrWindow.localRotation;
                savedWindowScale = mrWindow.localScale;
                if (mrWindow.TryGetComponent(out previewWindowCollider))
                {
                    colliderWasEnabled = previewWindowCollider.enabled;
                    previewWindowCollider.enabled = false;
                }
                if (mrWindow.TryGetComponent(out previewWindowGrab))
                {
                    grabWasEnabled = previewWindowGrab.enabled;
                    previewWindowGrab.enabled = false;
                }
                if (mrWindow.TryGetComponent(out previewWindowHandGrab))
                {
                    handGrabWasEnabled = previewWindowHandGrab.enabled;
                    previewWindowHandGrab.enabled = false;
                }
                SeatWindowPreviewActive = true;
            }

            mrWindow.SetPositionAndRotation(preview.position, preview.rotation);
            mrWindow.localScale = savedWindowScale * checkIn.seatWindowPreviewScale;
        }

        public bool EndFocusSession()
        {
            var coordinator=FindAnyObjectByType<VerifiedJourneyCoordinator>();
            bool savesJourney = coordinator?.Current != null && coordinator.Current.status != "arrived";
            if(coordinator!=null&&!coordinator.EndCurrentFocusSession())return false;
            if (session != null)
                session.state = savesJourney ? JourneyState.Interrupted : JourneyState.Home;
            LeaveFocusMode();
            return true;
        }

        internal void LeaveFocusMode()
        {
            paused=true;started=false;hudPresented=false;transitioning=false;
            if(hudRoot!=null)hudRoot.gameObject.SetActive(false);
            SetFadeVisible(false);
            ApplyMode(CabinMode.None);
        }

        void Update()
        {
            if (hudPresented && (ticket == null || !ticket.scanned || !ticket.IsCurrent()))
            {
                hudPresented = false;
                if (hudRoot != null) hudRoot.gameObject.SetActive(false);
            }
            if (started && (ticket == null || !ticket.scanned || !ticket.IsCurrent()))
            {
                started = false; paused = true; elapsedSeconds = 0;
                hudPresented = false;
                if (hudRoot != null) hudRoot.gameObject.SetActive(false);
                if (session != null) session.state = JourneyState.FlightSearch;
                ApplyMode(CabinMode.None);
                transitioning = false;
                SetFadeVisible(false);
                if (statusText != null) statusText.text = "Flight changed. Check in and print a new pass.";
            }
            if (!hudPresented && ticket != null && ticket.scanned && ticket.IsCurrent() &&
                session != null && (session.state == JourneyState.Boarding || session.state == JourneyState.InFlight))
            {
                hudPresented = true;
                if (hudRoot != null) hudRoot.gameObject.SetActive(true);
            }
            if (transitioning) TickTransition();
            if (mode != CabinMode.None && started && !paused && !transitioning && elapsedSeconds < TotalSeconds)
                elapsedSeconds = Mathf.Min(TotalSeconds, elapsedSeconds + Time.deltaTime);
            if (skyMaterial != null)
            {
                skyMaterial.SetFloat("_Progress", JourneyProgress);
                skyMaterial.SetFloat("_Brightness", windowBrightness);
            }
            if (progressRingMaterial != null)
                progressRingMaterial.SetFloat("_Progress", Progress);
            RefreshAudioLevels();
            UpdateMusicPlayback();
            Refresh();
        }

        public void ToggleMusic()
        {
            musicEnabled = !musicEnabled;
            RefreshMusicState();
            UpdateMusicPlayback();
        }

        void RefreshMusicState()
        {
            if (songPlayingState != null) songPlayingState.text = musicEnabled ? "Playing" : "None";
            if (musicButton != null && musicButton.image != null)
                musicButton.image.color = musicEnabled ? Color.white : new Color(.40f,.52f,.65f,.7f);
        }

        internal void SetCabinAudio(bool humEnabled, float volume)
        {
            ambienceEnabled = humEnabled;
            ambienceVolume = volume;
            RefreshAudioLevels();
        }

        void RefreshAudioLevels()
        {
            if (ambience != null) ambience.volume = mode == CabinMode.None || !ambienceEnabled ? 0 : ambienceVolume;
            if (musicSource != null) musicSource.volume = Mathf.Clamp01(musicVolume * ambienceVolume / DefaultCabinVolume);
        }

        void UpdateMusicPlayback()
        {
            if (musicSource == null || musicSource.clip == null) return;
            if (!musicEnabled || mode == CabinMode.None)
            {
                if (musicSource.isPlaying || musicPaused) musicSource.Stop();
                musicPaused = false;
                return;
            }

            if (paused)
            {
                if (!musicSource.isPlaying) return;
                musicSource.Pause();
                musicPaused = true;
            }
            else if (!musicSource.isPlaying)
            {
                if (musicPaused) musicSource.UnPause();
                else musicSource.Play();
                musicPaused = false;
            }
        }
        public void CloseHud() { if (hudRoot != null) hudRoot.gameObject.SetActive(false); }
        public void OpenHud() { if (hudRoot != null && hudPresented) hudRoot.gameObject.SetActive(true); }

        public bool TryEnter(CabinMode target)
        {
            if (target != CabinMode.MRWindow || ticket == null || !ticket.scanned || !ticket.IsCurrent() ||
                session == null || (session.state != JourneyState.Boarding && session.state != JourneyState.InFlight &&
                session.state != JourneyState.ResumePending))
            {
                if (statusText != null) statusText.text = "请先抓住并拖开登机牌小联";
                return false;
            }
            if (!started)
            {
                AlignCabinToHead();
                elapsedSeconds = Mathf.Clamp(resumeElapsedSeconds, 0, TotalSeconds);
                resumeElapsedSeconds = 0;
                paused = false;
                started = true;
            }
            session.state = JourneyState.InFlight;
            checkIn?.Hide();
            flightSearch?.Hide();
            home?.card?.Hide();
            BeginTransition(target);
            return true;
        }

        public void TogglePause()
        {
            if (!started || mode == CabinMode.None) return;
            paused = !paused;
            if (paused) verifiedJourney?.Flush();
            UpdateMusicPlayback();
            Refresh();
        }

        public void ExitToDesk()
        {
            if (mode == CabinMode.None && !transitioning) return;
            paused = true;
            if (verifiedJourney?.Current != null)
            {
                if (!EndFocusSession() && statusText != null) statusText.text = "Could not save journey. Try again.";
                return;
            }
            BeginTransition(CabinMode.None);
        }

        void AlignCabinToHead()
        {
            UpdateSeatWindowPose(null);
            var camera = Camera.main;
            if (camera == null) return;
            var yaw = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0);
            cabinAnchor.rotation = yaw;
            cabinAnchor.localScale = Vector3.one * cabinScale;
            cabinAnchor.position = camera.transform.position - yaw *
                (new Vector3(0, seatedEyeHeightMetres, -.15f) * cabinScale);
            float sign = session.seatSide == SeatSide.LeftWindow ? -1f : 1f;
            // The seated head is at local z = -.15 m. Keep each window exactly abreast
            // of that point so the user turns left or right rather than looking ahead.
            mrWindow.localPosition = new Vector3(sign * .78f, seatedEyeHeightMetres, -.15f);
            if (vrWindow != null) vrWindow.localPosition = new Vector3(sign * 1.05f, seatedEyeHeightMetres, -.15f);
            mrWindow.localRotation = Quaternion.Euler(0, sign * 90f, 0);
            if (vrWindow != null) vrWindow.localRotation = Quaternion.Euler(0, sign * 90f, 0);
            if (hudRoot != null) hudRoot.localPosition = new Vector3(-sign * .39f, hudHeightMetres, 1.11f);
            if (skyMaterial != null)
            {
                skyMaterial.SetFloat("_WingSide", sign);
                skyMaterial.SetFloat("_SeatRegion", (int)session.seatRegion);
            }
            if (cabinLight != null)
                cabinLight.color = session.mood == CabinMood.Warm ? new Color(1f, .72f, .50f) :
                    session.mood == CabinMood.Daylight ? new Color(.75f, .87f, 1f) : new Color(.65f, .78f, 1f);
            if (fadeOverlay != null)
            {
                fadeOverlay.transform.SetParent(camera.transform, false);
                fadeOverlay.transform.localPosition = new Vector3(0, 0, .48f);
                fadeOverlay.transform.localRotation = Quaternion.identity;
            }
        }

        void BeginTransition(CabinMode target)
        {
            pendingMode = target;
            transitionElapsed = 0;
            midpointApplied = false;
            transitioning = !reducedMotion && fadeOverlay != null;
            SetFadeVisible(transitioning);
            if (!transitioning) ApplyMode(target);
        }

        void TickTransition()
        {
            transitionElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(transitionElapsed / transitionSeconds);
            fadeOverlay.alpha = 1f - Mathf.Abs(t * 2f - 1f);
            if (t >= .5f && !midpointApplied)
            {
                midpointApplied = true;
                ApplyMode(pendingMode);
            }
            if (t >= 1f)
            {
                transitioning = false;
                SetFadeVisible(false);
            }
        }

        void SetFadeVisible(bool visible)
        {
            if (fadeOverlay == null) return;
            fadeOverlay.alpha = 0;
            fadeOverlay.gameObject.SetActive(visible);
        }

        void ApplyMode(CabinMode target)
        {
            mode = target;
            if (mrRoot != null) mrRoot.SetActive(target == CabinMode.MRWindow);
            if (vrRoot != null) vrRoot.SetActive(false);
            if (desktopObjects != null)
                foreach (var obj in desktopObjects)
                    if (obj != null && obj.GetComponent<SpatialMenuItem>() == null) obj.SetActive(true);
            home?.Refresh();
            if (boardingPanels != null)
                foreach (var panel in boardingPanels) if (panel != null) panel.SetActive(target == CabinMode.None);
#if UNITY_ANDROID && !UNITY_EDITOR
            PXR_Manager.EnableVideoSeeThrough = true;
            PXR_MixedReality.EnableVideoSeeThroughEffect(true);
#endif
            if (ambience != null)
            {
                if (target == CabinMode.None) ambience.Stop();
                else if (!ambience.isPlaying) ambience.Play();
            }
            RefreshAudioLevels();
            UpdateMusicPlayback();
            if (statusText != null) statusText.text = target == CabinMode.None && started ? "已暂停" : "";
        }

        void Refresh()
        {
            if (timerText != null)
            {
                int remaining = Mathf.CeilToInt(RemainingSeconds);
                bool free = verifiedJourney?.Current?.freeFocusSession == true;
                if (remaining != displayedRemaining || free)
                {
                    displayedRemaining = remaining;
                    int elapsed = Mathf.FloorToInt(elapsedSeconds);
                    int value = free ? elapsed : remaining;
                    timerText.text = $"{value / 3600:00}:{value / 60 % 60:00}:{value % 60:00}";
                }
            }
            if (elapsedText != null)
            {
                int elapsed = Mathf.FloorToInt(elapsedSeconds);
                elapsedText.text = $"{elapsed / 3600:00}:{elapsed / 60 % 60:00}:{elapsed % 60:00}";
            }
            if (remainingText != null)
            {
                remainingText.text = $"{Mathf.FloorToInt(Progress * 100f)}%";
            }
            if (distanceText != null && session?.search?.Data != null)
            {
                foreach (var route in session.search.Data.routes)
                    if (route.id == session.RouteId)
                    {
                        int distance = FlightRouteMath.DistanceKm(session.search.Airport(route.from),
                            session.search.Airport(route.to));
                        distanceText.text = $"{Mathf.RoundToInt(distance * JourneyProgress):N0} km";
                        break;
                    }
            }
            if (nextMealText != null)
            {
                double seconds = service?.SecondsUntilBreak ?? double.PositiveInfinity;
                nextMealText.text = double.IsFinite(seconds) ? Mathf.CeilToInt((float)seconds) + " s" : "—";
            }
            if (routeText != null)
            {
                string route = session?.RouteId ?? "未选航线";
                int progress = Mathf.RoundToInt(Progress * 100);
                if (route != displayedRoute || progress != displayedProgress || mode != displayedMode)
                {
                    displayedRoute = route;
                    displayedProgress = progress;
                    displayedMode = mode;
                    if (session?.search?.Data?.routes != null)
                        foreach (var sample in session.search.Data.routes)
                            if (sample.id == route) { route = sample.from + "  →  " + sample.to; break; }
                    routeText.text = route;
                }
            }
            if (routeOriginText != null || routeDestinationText != null ||
                routeDepartureTimeText != null || routeArrivalTimeText != null)
            {
                FlightRouteSample selected = null;
                var search = session?.search;
                if (search?.Data?.routes != null)
                    foreach (var sample in search.Data.routes)
                        if (sample.id == session.RouteId) { selected = sample; break; }
                SetRouteField(routeOriginText, selected?.from ?? "---");
                SetRouteField(routeDestinationText, selected?.to ?? "---");
                DateTime departureUtc = search == null ? DateTime.MinValue : search.SimulatedDepartureUtc;
                DateTime arrivalUtc = departureUtc == DateTime.MinValue || selected == null ?
                    DateTime.MinValue : departureUtc.AddMinutes(selected.publishedDurationMinutes);
                SetRouteField(routeDepartureTimeText, departureUtc == DateTime.MinValue ? "--:--" :
                    departureUtc.ToString("MM-dd HH:mm") + " UTC");
                SetRouteField(routeArrivalTimeText, arrivalUtc == DateTime.MinValue ? "--:--" :
                    arrivalUtc.ToString("MM-dd HH:mm") + " UTC");
            }
            if (pauseLabel != null && displayedPaused != paused)
            {
                displayedPaused = paused;
                pauseLabel.text = paused ? "▶" : "Ⅱ";
            }
            bool complete = started && mode != CabinMode.None && RemainingSeconds <= 0;
            if (complete && !completionStatusShown && statusText != null)
                statusText.text = "本次专注时段完成 · 正在保存抵达记录";
            completionStatusShown = complete;
        }

        static void SetRouteField(Text field, string value)
        {
            if (field != null && field.text != value) field.text = value;
        }

        static AudioClip MakeCabinHum()
        {
            const int rate = 22050;
            var samples = new float[rate * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                samples[i] = .023f * Mathf.Sin(2 * Mathf.PI * 84f * t) +
                    .008f * Mathf.Sin(2 * Mathf.PI * 126f * t);
            }
            var clip = AudioClip.Create("Quiet cabin hum · generated", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip MakeQuietMusic()
        {
            const int rate = 22050, seconds = 16;
            var samples = new float[rate * seconds];
            float[] notes = { 196f, 246.94f, 293.66f, 220f, 261.63f, 329.63f };
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                int chord = t < 8f ? 0 : 3;
                float envelope = Mathf.Sin(Mathf.PI * (t % 8f) / 8f);
                float value = 0;
                for (int n = 0; n < 3; n++)
                    value += Mathf.Sin(2*Mathf.PI*notes[chord+n]*t) * (.32f-.07f*n);
                samples[i] = value * envelope * .12f;
            }
            var clip = AudioClip.Create("Quiet focus music · generated",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
