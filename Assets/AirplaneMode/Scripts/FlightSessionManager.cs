using AirplaneMode.Flights;
using UnityEngine;

namespace AirplaneMode.CheckIn
{
    public enum JourneyState { Home, FlightSearch, CheckIn, SeatSelect, TicketPrinting, Boarding, InFlight, Arrival, Archived, Paused, Interrupted, ResumePending }
    public enum SeatRegion { Front, MidWing, Rear }
    public enum SeatSide { LeftWindow, RightWindow }
    public enum MealChoice { Standard, Vegetarian, Light, None }
    public enum DrinkChoice { Water, Cola, Coffee, Off }
    public enum RestChoice { Off, Every25Minutes, Every50Minutes }
    public enum CabinMood { Quiet, Warm, Daylight }

    public sealed class FlightSessionManager : MonoBehaviour
    {
        [Tooltip("Stage 03 offline route and focus duration source; do not duplicate these values.")]
        public FlightSearchSession search;
        public SeatSelectionConfig seatConfig;
        public SeatSelectionPreview seatPreview;
        [Tooltip("Optional, non-identifying preset label only. No legal name or document number.")]
        public string nickname = "旅客";
        public SeatRegion seatRegion = SeatRegion.MidWing;
        public SeatSide seatSide = SeatSide.LeftWindow;
        public MealChoice meal = MealChoice.Standard;
        public DrinkChoice drink = DrinkChoice.Water;
        public RestChoice rest = RestChoice.Every50Minutes;
        public CabinMood mood = CabinMood.Quiet;
        public BoardingFlowMode flowMode = BoardingFlowMode.FullCheckIn;
        public JourneyState state = JourneyState.Home;
        public bool preferencesConfirmed;
        string routeAtConfirmation;
        int focusAtConfirmation;

        public string RouteId => search == null ? null : search.selectedRouteId;
        public int FocusMinutes => search == null ? 0 : search.focusMinutes;
        public bool HasRoute => !string.IsNullOrEmpty(RouteId) && FocusMinutes > 0;
        public bool ConfirmationCurrent => preferencesConfirmed &&
            routeAtConfirmation == RouteId && focusAtConfirmation == FocusMinutes;

        void Start()
        {
            if (seatConfig != null)
            {
                seatRegion = seatConfig.defaultRegion;
                seatSide = seatConfig.defaultSide;
            }
            flowMode = FlightUserSettingsStore.Load().flowMode;
            seatPreview?.Refresh(seatRegion, seatSide);
        }

        void Update()
        {
            if (preferencesConfirmed && !ConfirmationCurrent)
            {
                preferencesConfirmed = false;
                state = JourneyState.FlightSearch;
            }
        }

        public bool BeginCheckIn()
        {
            if (!HasRoute) return false;
            state = JourneyState.CheckIn;
            return true;
        }

        public void BeginFlightSearch() => state = JourneyState.FlightSearch;

        public void SetNickname(string preset)
        {
            if (preset != "旅客" && preset != "云端学习者" && preset != "夜航者") return;
            nickname = preset; preferencesConfirmed = false;
        }

        public void SetSeat(SeatRegion region, SeatSide side)
        {
            seatRegion = region; seatSide = side;
            state = JourneyState.SeatSelect;
            preferencesConfirmed = false;
            seatPreview?.Refresh(region, side);
        }

        public void SetMeal(MealChoice choice) { meal = choice; preferencesConfirmed = false; }
        public void SetDrink(DrinkChoice choice) { drink = choice; preferencesConfirmed = false; }
        public void SetRest(RestChoice choice) { rest = choice; preferencesConfirmed = false; }
        public void SetMood(CabinMood choice) { mood = choice; preferencesConfirmed = false; }

        public bool SetFlowMode(BoardingFlowMode value)
        {
            if (value != BoardingFlowMode.FullCheckIn && value != BoardingFlowMode.QuickStudy) return false;
            var data = FlightUserSettingsStore.Load();
            data.flowMode = value;
            if (!FlightUserSettingsStore.Save(data)) return false;
            flowMode = value;
            return true;
        }

        public bool SaveServicePreset()
        {
            var data = FlightUserSettingsStore.Load();
            data.hasServicePreset = true;
            data.drink = (int)drink;
            return FlightUserSettingsStore.Save(data);
        }

        public bool LoadServicePreset()
        {
            var data = FlightUserSettingsStore.Load();
            if (!data.hasServicePreset || data.drink < 0 || data.drink > (int)DrinkChoice.Off) return false;
            drink = (DrinkChoice)data.drink;
            preferencesConfirmed = false;
            return true;
        }

        public void ApplyQuickDefaults(string settingsDirectory = null)
        {
            nickname = "旅客";
            seatRegion = seatConfig == null ? SeatRegion.MidWing : seatConfig.defaultRegion;
            seatSide = seatConfig == null ? SeatSide.LeftWindow : seatConfig.defaultSide;
            meal = MealChoice.None; drink = DrinkChoice.Water;
            var settings = new AirplaneMode.PassportV4.PassportSettingsStore(settingsDirectory ?? System.IO.Path.Combine(Application.persistentDataPath, "airplane-mode"));
            if (settings.Load() && settings.File.HasAnyFile) seatSide = (SeatSide)settings.Data.windowSide;
            ApplyDrinkDefault(settings.Data);
            rest = RestChoice.Off; mood = CabinMood.Quiet;
            preferencesConfirmed = false;
            seatPreview?.Refresh(seatRegion, seatSide);
        }

        internal void ApplyDrinkDefault(AirplaneMode.PassportV4.PassportSettingsData settings)
        {
            drink = settings == null ? DrinkChoice.Water :
                settings.spatialReminders ? (DrinkChoice)settings.defaultDrink : DrinkChoice.Off;
        }

        public bool ConfirmPreferences()
        {
            if (!HasRoute) return false;
            state = JourneyState.SeatSelect;
            preferencesConfirmed = true;
            routeAtConfirmation = RouteId;
            focusAtConfirmation = FocusMinutes;
            return true;
        }

        public void RestoreConfirmedFlight(string routeId, int focusMinutes, SeatRegion region, SeatSide side,
            MealChoice mealChoice, DrinkChoice drinkChoice, RestChoice restChoice, CabinMood cabinMood, string preset)
        {
            if (search == null || string.IsNullOrEmpty(routeId) || focusMinutes <= 0) return;
            search.selectedRouteId = routeId;
            search.focusMinutes = focusMinutes;
            seatRegion = region; seatSide = side; meal = mealChoice; drink = drinkChoice;
            rest = restChoice; mood = cabinMood;
            nickname = preset == "云端学习者" || preset == "夜航者" ? preset : "旅客";
            routeAtConfirmation = routeId;
            focusAtConfirmation = focusMinutes;
            preferencesConfirmed = true;
            state = JourneyState.ResumePending;
            seatPreview?.Refresh(region, side);
        }

        public void CancelRestoredFlight()
        {
            if (state != JourneyState.ResumePending) return;
            preferencesConfirmed = false;
            routeAtConfirmation = null;
            focusAtConfirmation = 0;
            if (search != null) search.selectedRouteId = null;
            state = JourneyState.Home;
        }

        public string ReviewText => (RouteId ?? "No flight selected") + "  ·  " + (FocusMinutes / 60) + "h " + (FocusMinutes % 60) + "m\n" +
            SeatRegionName(seatRegion) + " · " + SideName(seatSide);

        public static string SeatRegionName(SeatRegion value) => value switch
        {
            SeatRegion.Front => "机头", SeatRegion.MidWing => "机翼附近", _ => "机尾"
        };
        public static string SideName(SeatSide value) => value == SeatSide.LeftWindow ? "左舷窗" : "右舷窗";
        public static string MealName(MealChoice value) => value switch
        {
            MealChoice.Standard => "标准套餐", MealChoice.Vegetarian => "素食套餐", MealChoice.None => "无餐食", _ => "轻食套餐"
        };
        public static string DrinkName(DrinkChoice value) => value switch
        {
            DrinkChoice.Water => "饮水", DrinkChoice.Cola => "可乐", DrinkChoice.Coffee => "咖啡", _ => "不提醒"
        };
        public static int DrinkReminderDivisions(DrinkChoice value) => value switch
        {
            DrinkChoice.Water => 4, DrinkChoice.Cola => 3, DrinkChoice.Coffee => 2, _ => 0
        };

        public static string DrinkReminderLabel(DrinkChoice value, bool chinese = true)
        {
            int divisions = DrinkReminderDivisions(value);
            if (chinese) return divisions == 0 ? "不提醒" : $"{DrinkName(value)} · 每 1/{divisions} 航程";
            string name = value == DrinkChoice.Water ? "Water" : value == DrinkChoice.Cola ? "Cola" : "Coffee";
            return divisions == 0 ? "No reminders" : $"{name} · every 1/{divisions} of the flight";
        }

        public static string RestName(RestChoice value) => value switch
        {
            RestChoice.Off => "关闭", RestChoice.Every25Minutes => "每25分钟", _ => "每50分钟"
        };
        public static string MoodName(CabinMood value) => value switch
        {
            CabinMood.Quiet => "安静", CabinMood.Warm => "暖光", _ => "日光"
        };
    }
}
