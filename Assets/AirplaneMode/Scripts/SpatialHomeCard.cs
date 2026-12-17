using UnityEngine;
using UnityEngine.UI;
using AirplaneMode.Flights;
using AirplaneMode.CheckIn;
using AirplaneMode.Archive;

namespace AirplaneMode.Home
{
    public sealed class SpatialHomeCard : MonoBehaviour
    {
        [Tooltip("World-space Canvas transform.")] public RectTransform cardRoot;
        public Text heading;
        public Text details;
        public Text actionLabel;
        public Button actionButton;
        public Button closeButton;
        public Button nextPageButton;
        public Button previousPageButton;
        public Button historyButton;
        public GameObject collectionCanvas;
        public FlightArchiveController archive;
        public FlightSearchPanel flightSearch;
        public CheckInPanel checkIn;
        [Tooltip("Horizontal gap from selected object, in metres.")][Range(.15f,.4f)] public float sideOffset = .27f;
        [Tooltip("Vertical gap above the desktop, in metres.")][Range(.1f,.4f)] public float heightOffset = .28f;
        [Tooltip("Depth nearer the user than the object, in metres.")][Range(.05f,.3f)] public float forwardOffset = .14f;
        SpatialMenuItem current;

        void Start()
        {
            if (actionButton != null) actionButton.onClick.AddListener(Primary);
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (nextPageButton != null) nextPageButton.onClick.AddListener(() => { current?.GetComponentInChildren<PassportPageBook>()?.Next(); Refresh(); });
            if (previousPageButton != null) previousPageButton.onClick.AddListener(() => { current?.GetComponentInChildren<PassportPageBook>()?.Previous(); Refresh(); });
            if (cardRoot != null) cardRoot.gameObject.SetActive(false);
            if (collectionCanvas != null) collectionCanvas.SetActive(false);
        }

        public void Show(SpatialMenuItem item)
        {
            current = item;
            if (cardRoot == null || item == null) return;
            cardRoot.gameObject.SetActive(true);
            if (collectionCanvas != null) collectionCanvas.SetActive(item.kind == HomeObjectKind.Collection);
            var p=item.transform.position;
            float side=p.x>=0 ? 1f : -1f;
            bool central=Mathf.Abs(p.x)<.13f;
            cardRoot.position=p+new Vector3(central?0:side*sideOffset,central?heightOffset+.18f:heightOffset,-forwardOffset);
            if (Camera.main != null)
            {
                var away=cardRoot.position-Camera.main.transform.position; away.y=0;
                if (away.sqrMagnitude>.01f) cardRoot.rotation=Quaternion.LookRotation(away.normalized);
            }
            Refresh();
        }

        public void Hide()
        {
            current=null;
            if (cardRoot != null) cardRoot.gameObject.SetActive(false);
            if (collectionCanvas != null) collectionCanvas.SetActive(false);
        }

        public void Primary()
        {
            if (current == null) return;
            if (current.kind == HomeObjectKind.Passport)
            {
                var shell=FindAnyObjectByType<AirplaneMode.PassportV4.PassportShellController>(FindObjectsInactive.Include);
                if(shell!=null){shell.Toggle();Hide();return;}
                var flip=current.GetComponentInChildren<PassportFlip>();
                if (flip != null)
                {
                    flip.Toggle();
                    if (flip.IsOpen) current.GetComponentInChildren<PassportArchiveView>(true)?.ShowPage(0);
                    if (!flip.IsOpen) current.GetComponentInChildren<PassportPageBook>()?.ResetPages();
                }
            }
            else if (current.kind == HomeObjectKind.Globe)
            {
                if(archive?.cabin?.OwnsFocusSession==true)return;
                var focus=current.GetComponentInChildren<GlobeFocus>();
                if(focus!=null)focus.Toggle();
                var selection=FindAnyObjectByType<FlightSelectionPanelController>(FindObjectsInactive.Include);
                if(selection!=null)selection.ToggleJourneyFlow(); else flightSearch?.Show();
                Hide();
                return;
            }
            else if (current.kind == HomeObjectKind.Collection)
            {
                var collection=current.GetComponentInChildren<CollectionCaseOpen>();
                if(collection!=null)collection.Toggle();
            }
            else if (current.kind == HomeObjectKind.CheckIn)
            {
                if (checkIn == null || !checkIn.Show()) flightSearch?.Show();
                Hide();
                return;
            }
            Refresh();
        }

        void Refresh()
        {
            if (current == null) return;
            bool pagesVisible = current.kind == HomeObjectKind.Passport &&
                current.GetComponentInChildren<PassportFlip>()?.IsOpen == true;
            if (nextPageButton != null) nextPageButton.gameObject.SetActive(pagesVisible);
            if (previousPageButton != null) previousPageButton.gameObject.SetActive(pagesVisible);
            if (historyButton != null) historyButton.gameObject.SetActive(
                current.kind == HomeObjectKind.Passport || current.kind == HomeObjectKind.Collection);
            switch (current.kind)
            {
                case HomeObjectKind.Passport:
                    heading.text="我的护照";
                    var book=current.GetComponentInChildren<PassportPageBook>();
                    details.text=pagesVisible && book!=null ?
                        book.CurrentPage + " / " + book.PageCount + "  ·  " + ArchiveSummary() :
                        ArchiveSummary();
                    actionLabel.text=current.GetComponentInChildren<PassportFlip>()?.IsOpen == true ? "合上护照" : "翻开护照";
                    break;
                case HomeObjectKind.Globe:
                    heading.text="地球仪";
                    details.text="航线与目的地";
                    actionLabel.text="搜索航线";
                    break;
                case HomeObjectKind.Collection:
                    heading.text="旅行收藏";
                    details.text=ArchiveSummary();
                    actionLabel.text=current.GetComponentInChildren<CollectionCaseOpen>()?.IsOpen==true ? "合上行李箱" : "打开行李箱";
                    break;
                default:
                    heading.text="值机台";
                    details.text="";
                    actionLabel.text="选择值机偏好";
                    break;
            }
        }

        string ArchiveSummary() => archive?.store == null ? "当前尚无已完成航程" :
            "已完成 " + archive.RecordCount + " 次  ·  " +
            archive.store.TotalDistanceKm + " km  ·  " + archive.store.UniqueCityCount + " 城市";
    }
}
