using AirplaneMode.Flights;
using AirplaneMode.Tickets;
using AirplaneMode.UI;
using AirplaneMode.Cabin;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.CheckIn
{
    public sealed class CheckInPanel : MonoBehaviour
    {
        public FlightSessionManager session;
        public FlightSearchPanel flightSearchPanel;
        public RectTransform root;
        public RectTransform seatPage, servicePage, reviewPage;
        public Button[] tabButtons;
        public Button[] nicknameButtons, regionButtons, sideButtons;
        public Button[] mealButtons, drinkButtons, restButtons, moodButtons;
        public Button closeButton, confirmButton;
        public Button printButton;
        public Button advanceButton, previousButton, nextButton;
        public Text reviewRoute, reviewTime, seatCaption, reviewSeat, reviewDrink;
        bool HasPageButtons => previousButton != null && nextButton != null;
        Text advanceLabel;
        public Button savePresetButton, loadPresetButton;
        public TicketPrintController ticketPrinter;
        public Text seatSummary, serviceSummary, reviewSummary, status;
        public Transform seatWindowPreviewAnchor;
        [Min(.01f)] public float seatWindowPreviewScale = .6f;
        internal Transform ActiveSeatWindowPreview =>
            showRequested && tab == 0 && seatPage != null && seatPage.gameObject.activeInHierarchy
                ? seatWindowPreviewAnchor : null;
        public ServiceSelectionPreview servicePreview;
        static readonly string[] SeatRegionLabels = { "Front", "Middle", "Rear" };
        static readonly string[] DrinkNames = { "Water", "Cola", "Coffee", "No reminders" };
        int tab;
        bool showRequested;

        void Start()
        {
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                tabButtons[i].onClick.AddListener(() => SelectTab(index));
            }
            string[] nicknames = { "旅客", "云端学习者", "夜航者" };
            for (int i = 0; i < nicknameButtons.Length; i++)
            {
                int index = i;
                nicknameButtons[i].onClick.AddListener(() => { session.SetNickname(nicknames[index]); Refresh(); });
            }
            for (int i = 0; i < regionButtons.Length; i++)
            {
                int index = i;
                regionButtons[i].onClick.AddListener(() => { session.SetSeat((SeatRegion)index, session.seatSide); Refresh(); });
            }
            for (int i = 0; i < sideButtons.Length; i++)
            {
                int index = i;
                sideButtons[i].onClick.AddListener(() => { session.SetSeat(session.seatRegion, (SeatSide)index); Refresh(); });
            }
            foreach (var button in mealButtons) if (button != null) button.gameObject.SetActive(false);
            foreach (var button in restButtons) if (button != null) button.gameObject.SetActive(false);
            foreach (var label in servicePage.GetComponentsInChildren<Text>(true))
            {
                if (label.name == "Meal label" || label.name == "Rest label") label.gameObject.SetActive(false);
                if (label.name == "Drink label")
                {
                    if (seatWindowPreviewAnchor == null)
                    {
                        label.text = "饮品休息提醒";
                        label.rectTransform.anchoredPosition = new Vector2(0, 140);
                    }
                }
            }
            for (int i = 0; i < drinkButtons.Length; i++)
            {
                var option = (DrinkChoice)i;
                var button = drinkButtons[i];
                if (button == null) continue;
                if (!HasPageButtons)
                {
                    if (seatWindowPreviewAnchor == null) PositionDrinkChoice(button, i);
                    var label = button.GetComponentInChildren<Text>(true);
                    if (label != null)
                    {
                        label.text = seatWindowPreviewAnchor == null
                            ? FlightSessionManager.DrinkReminderLabel(option).Replace(" · ", "\n")
                            : DrinkNames[i] + "\nEvery 1/" + FlightSessionManager.DrinkReminderDivisions(option) + " of the flight";
                        label.resizeTextForBestFit = true;
                        label.resizeTextMinSize = 13;
                        label.resizeTextMaxSize = 18;
                    }
                }
                button.onClick.AddListener(() => SelectDrink(option));
            }
            if (restButtons.Length > 0 && restButtons[0] != null)
            {
                var off = restButtons[0];
                if (seatWindowPreviewAnchor == null) PositionDrinkChoice(off, (int)DrinkChoice.Off);
                if (!HasPageButtons && off.GetComponentInChildren<Text>(true) is Text label && label != null)
                    label.text = FlightSessionManager.DrinkReminderLabel(DrinkChoice.Off, seatWindowPreviewAnchor == null);
                off.onClick.AddListener(() => SelectDrink(DrinkChoice.Off));
                off.gameObject.SetActive(true);
            }
            if(serviceSummary!=null)serviceSummary.gameObject.SetActive(false);
            if(closeButton!=null)closeButton.onClick.AddListener(Back);
            if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
            if (advanceButton != null)
            {
                if (HasPageButtons) advanceButton.onClick.AddListener(PrintTicket);
                else
                {
                    advanceLabel = advanceButton.GetComponentInChildren<Text>(true);
                    advanceButton.onClick.AddListener(AdvanceStep);
                }
            }
            if (HasPageButtons)
            {
                previousButton.onClick.AddListener(() => ChangePage(-1));
                nextButton.onClick.AddListener(() => ChangePage(1));
            }
            if (printButton != null) printButton.onClick.AddListener(PrintTicket);
            if (savePresetButton != null) savePresetButton.onClick.AddListener(SavePreset);
            if (loadPresetButton != null) loadPresetButton.onClick.AddListener(LoadPreset);
            if (root != null && !showRequested) root.gameObject.SetActive(false);
        }

        public bool Show()
        {
            if (session == null || !session.BeginCheckIn()) return false;
            showRequested = true;
            flightSearchPanel?.Hide();
            var canvas = root.GetComponentInParent<Canvas>(true);
            if (canvas != null) canvas.gameObject.SetActive(true);
            root.gameObject.SetActive(true);
            session.seatPreview?.SetVisible(true);
            status.text = "";
            SelectTab(0);
            return true;
        }

        public void Hide()
        {
            showRequested = false;
            if (root != null) root.gameObject.SetActive(false);
            servicePreview?.Clear();
            session?.seatPreview?.SetVisible(false);
        }

        void SelectTab(int index)
        {
            tab = Mathf.Clamp(index, 0, 2);
            seatPage.gameObject.SetActive(tab == 0);
            servicePage.gameObject.SetActive(tab == 1);
            reviewPage.gameObject.SetActive(tab == 2);
            if (tab == 1) servicePreview?.ShowCurrentDrink();
            else servicePreview?.Clear();
            if (advanceButton != null)
            {
                advanceButton.gameObject.SetActive(HasPageButtons ? tab == 2 : tab < 2);
                if (advanceLabel != null)
                    advanceLabel.text = tab == 0 ? "Continue to Drink" : "Review Check-in";
            }
            if (HasPageButtons)
            {
                previousButton.gameObject.SetActive(tab > 0);
                nextButton.gameObject.SetActive(tab < 2);
            }
            if (printButton != null) printButton.gameObject.SetActive(!HasPageButtons && tab == 2);
            Refresh();
        }

        public void Back()
        {
            if (!HasPageButtons && tab > 0) { SelectTab(tab - 1); return; }
            Hide();
            var selection=FindAnyObjectByType<FlightSelectionPanelController>(FindObjectsInactive.Include);
            selection?.ReturnFromCheckIn();
        }

        static void PositionDrinkChoice(Button button, int index)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(index % 2 == 0 ? -106 : 106, index < 2 ? 79 : 7);
        }

        void SelectDrink(DrinkChoice option)
        {
            session.SetDrink(option);
            Refresh();
            servicePreview?.ShowCurrentDrink();
        }

        public void AdvanceFromSeat() => SelectTab(1);

        void AdvanceStep() => ChangePage(1);

        void ChangePage(int direction)
        {
            int page = tab + direction;
            if (page >= 0 && page <= 2) SelectTab(page);
        }

        public void Refresh()
        {
            if (session == null) return;
            if (seatSummary != null && seatWindowPreviewAnchor == null)
                seatSummary.text = FlightSessionManager.SeatRegionName(session.seatRegion) + "   ·   " +
                    (session.seatSide == SeatSide.LeftWindow ? "L" : "R");
            if (reviewSummary != null) reviewSummary.text = session.ReviewText;
            RefreshReview();
            Tint(nicknameButtons, session.nickname == "旅客" ? 0 : session.nickname == "云端学习者" ? 1 : 2);
            Tint(regionButtons, (int)session.seatRegion);
            Tint(sideButtons, (int)session.seatSide);
            Tint(drinkButtons, (int)session.drink);
            Tint(restButtons, session.drink == DrinkChoice.Off ? 0 : -1);
            Tint(tabButtons, tab);
        }

        void RefreshReview()
        {
            if (tab != 2) return;
            string side = session.seatSide == SeatSide.LeftWindow ? "leftwindow" : "rightwindow";
            string seat = SeatRegionLabels[(int)session.seatRegion] + "/" + side;
            var routes = session.search?.Data?.routes;
            var flight = routes == null ? null : System.Array.Find(routes, item => item.id == session.RouteId);
            if (reviewRoute != null) reviewRoute.text = flight == null ? session.RouteId ?? "—" : flight.from + " → " + flight.to;
            if (reviewTime != null) reviewTime.text = FlightSelectionPanelController.FormatDuration(session.FocusMinutes);
            if (seatCaption != null) seatCaption.text = seat;
            if (reviewSeat != null) reviewSeat.text = seat;
            if (reviewDrink != null)
            {
                int divisions = FlightSessionManager.DrinkReminderDivisions(session.drink);
                reviewDrink.text = DrinkNames[(int)session.drink] + (divisions > 0 ? " · 1/" + divisions : "");
            }
        }

        void Confirm()
        {
            if (!session.ConfirmPreferences())
            {
                status.text = "请先从地球仪选择航线与专注时长";
                return;
            }
            status.text = ticketPrinter == null ? "偏好已确认" : "已确认，可打印登机牌";
            Refresh();
        }

        void PrintTicket()
        {
            if (ticketPrinter == null || (HasPageButtons && tab != 2)) return;
            if (advanceButton != null && !session.ConfirmationCurrent && !session.ConfirmPreferences())
            {
                if (status != null) status.text = "Choose a flight first";
                return;
            }
            bool printed = ticketPrinter.Print();
            if (status == null) return;
            if (printed) status.text = "Printing ticket…";
            else if (advanceButton == null)
                status.text = session.preferencesConfirmed ? "登机牌已出票" : "请先确认偏好";
        }

        public void SavePreset()
        {
            status.text = session != null && session.SaveServicePreset() ? "餐食偏好已保存" : "保存偏好失败";
        }

        public void LoadPreset()
        {
            bool loaded = session != null && session.LoadServicePreset();
            status.text = loaded ? "餐食偏好已载入" : "尚无可载入的偏好";
            if (loaded) { Refresh(); servicePreview?.ShowCurrentDrink(); }
        }

        static void Tint(Button[] buttons, int selected)
        {
            if (buttons == null) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                var colors = buttons[i].colors;
                colors.normalColor = i == selected ? new Color(.49f, .83f, 1f) : Color.white;
                buttons[i].colors = colors;
            }
        }
    }
}
