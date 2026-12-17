using System;
using System.Collections;
using System.Collections.Generic;
using AirplaneMode.Archive;
using AirplaneMode.Flights;
using AirplaneMode.CheckIn;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Home
{
    /// <summary>Paper pages fixed to the opened passport. All five edge tabs are independent buttons.</summary>
    public sealed class PassportArchiveView : MonoBehaviour
    {
        public PassportFlip cover;
        public PassportPageBook book;
        public FlightArchiveController archive;
        public Transform suitcase;
        public Transform clipboard;
        public Texture2D earthTexture;
        public Texture2D paperTexture;
        public Font font;
        public Material tabMaterial;
        public Material selectedTabMaterial;
        readonly List<GameObject> pages = new();
        readonly List<Image> tabImages = new();
        readonly List<Button> tabButtons = new();
        readonly List<Vector3> tabRest = new();
        readonly List<BoardingEntry> boardingEntries = new();
        RectTransform passList;
        RawImage mapImage;
        RawImage zoomMapRoutes;
        GameObject zoomMapRoot;
        Button quickModeButton, fullModeButton, clipboardButton, reopenRoomButton;
        Button endFocusButton;
        Text overviewText;
        Text mapCaption;
        RectTransform turningLeaf;
        Coroutine pageTurn;
        [Range(.25f,1.2f)] public float pageTurnSeconds = .58f;
        int current;
        int observedRecords = -1;
        int observedAirportCount=-1;
        static readonly Color ink = new(.10f,.19f,.33f);
        static readonly Color paper = new(.93f,.89f,.82f,1f);

        sealed class BoardingEntry
        {
            public GameObject root;
            public Text title, detail, marker;
            public Button button;
        }

        void Awake() => Build();
        void OnEnable() { ShowPage(0); Refresh(); }
        void Update()
        {
            UpdateFlowButtons();
            if (archive != null && (archive.RecordCount != observedRecords || (archive.session?.search?.Data?.airports?.Length??0)!=observedAirportCount)) Refresh();
        }

        void Build()
        {
            if(pages.Count>0)return;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 15;
            var root = (RectTransform)transform;
            root.sizeDelta = new Vector2(840,520);
            var left = Panel(root,"Decorated passport leaf",new Vector2(-218,0),new Vector2(392,500),paper);
            PaperTexture(left);
            Label(left,"Passport heading","AIRPLANE MODE\nPASSPORT",new Vector2(0,167),new Vector2(330,90),38,TextAnchor.MiddleCenter);
            Label(left,"Passport emblem","✈",new Vector2(0,5),new Vector2(250,170),112,TextAnchor.MiddleCenter);
            Label(left,"Passport subtitle","FLIGHT RECORD",new Vector2(0,-190),new Vector2(330,36),22,TextAnchor.MiddleCenter);
            var right = Panel(root,"Changeable passport leaf",new Vector2(186,0),new Vector2(392,500),paper);
            PaperTexture(right);
            string[] tabNames={"总览","登机牌","航线地图","成就","设置"};
            for (int i=0;i<tabNames.Length;i++)
            {
                int index=i;
                var page=Panel(right,tabNames[i]+" page",Vector2.zero,new Vector2(374,480),new Color(1,1,1,0));
                pages.Add(page.gameObject);
                var tab=Panel(root,tabNames[i]+" bookmark",new Vector2(420+(i%2)*13,190-i*92),new Vector2(104,74),Color.white);
                tab.localPosition+=new Vector3(0,0,4+i*1.4f);
                tabRest.Add(tab.localPosition);
                tabImages.Add(tab.GetComponent<Image>());
                tab.GetComponent<Image>().raycastTarget=true;
                var button=tab.gameObject.AddComponent<Button>();
                tabButtons.Add(button);
                button.transition=Selectable.Transition.ColorTint;
                button.onClick.AddListener(()=>RequestPage(index));
                Label(tab,"Bookmark label",tabNames[i],Vector2.zero,new Vector2(100,70),21,TextAnchor.MiddleCenter).color=Color.white;
                var collider=tab.gameObject.AddComponent<BoxCollider>();
                collider.size=new Vector3(104,74,4);
                tab.gameObject.AddComponent<HandPressTarget>().button=button;
            }
            var turnGo=new GameObject("Turning paper leaf",typeof(RectTransform),typeof(RawImage));
            turnGo.transform.SetParent(root,false);
            turnGo.transform.SetSiblingIndex(2);
            turningLeaf=(RectTransform)turnGo.transform;
            turningLeaf.pivot=new Vector2(0,.5f);
            turningLeaf.sizeDelta=new Vector2(392,500);
            turningLeaf.anchoredPosition=new Vector2(-10,0);
            turningLeaf.localPosition+=new Vector3(0,0,9);
            var turnImage=turnGo.GetComponent<RawImage>();
            turnImage.texture=paperTexture;
            turnImage.color=paper;
            turnImage.raycastTarget=false;
            turnGo.SetActive(false);
            overviewText=Label(pages[0].transform,"Overview values","",new Vector2(0,-12),new Vector2(338,420),25,TextAnchor.MiddleLeft);
            var passPage=pages[1].transform;
            Label(passPage,"Boarding collection","登机牌",new Vector2(0,206),new Vector2(320,48),30,TextAnchor.MiddleCenter);
            var viewport=Panel(passPage,"Boarding pass viewport",new Vector2(0,-24),new Vector2(344,400),new Color(1,1,1,0));
            viewport.sizeDelta=new Vector2(344,335);
            viewport.anchoredPosition=new Vector2(0,4);
            viewport.gameObject.AddComponent<RectMask2D>();
            passList=Panel(viewport,"Boarding pass content",Vector2.zero,new Vector2(326,400),new Color(1,1,1,0));
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content=passList; scroll.viewport=viewport; scroll.horizontal=false; scroll.vertical=true;
            scroll.scrollSensitivity=32;
            clipboardButton=PaperButton(passPage,"Show full-pass clipboard","展示登机牌夹板",new Vector2(0,-203),new Vector2(292,44),ToggleClipboard);
            var mapPage=pages[2].transform;
            Label(mapPage,"Map heading","航线地图",new Vector2(0,207),new Vector2(320,44),29,TextAnchor.MiddleCenter);
            var map=Panel(mapPage,"2D Earth",new Vector2(0,10),new Vector2(344,300),new Color(.05f,.18f,.32f));
            var mapGraphic=new GameObject("Earth texture",typeof(RectTransform),typeof(RawImage));
            mapGraphic.transform.SetParent(map,false);
            var mapRect=(RectTransform)mapGraphic.transform;
            mapRect.sizeDelta=map.sizeDelta;
            mapImage=mapGraphic.GetComponent<RawImage>();
            mapImage.texture=earthTexture;
            mapImage.color=new Color(.42f,.65f,.85f);
            mapImage.raycastTarget=false;
            var mapButton=map.gameObject.AddComponent<Button>();
            map.GetComponent<Image>().raycastTarget=true;
            mapButton.onClick.AddListener(ShowZoomMap);
            var mapTouch=map.gameObject.AddComponent<BoxCollider>();
            mapTouch.size=new Vector3(344,300,3);
            map.gameObject.AddComponent<HandPressTarget>().button=mapButton;
            mapCaption=Label(mapPage,"Route count","",new Vector2(0,-181),new Vector2(330,35),22,TextAnchor.MiddleCenter);
            Label(pages[3].transform,"Achievement title","成就",new Vector2(0,188),new Vector2(330,50),32,TextAnchor.MiddleCenter);
            Label(pages[3].transform,"Achievement value","已完成的每一段航程，都留在护照里。",new Vector2(0,0),new Vector2(320,180),24,TextAnchor.MiddleCenter);
            Label(pages[4].transform,"Settings title","设置",new Vector2(0,188),new Vector2(330,50),32,TextAnchor.MiddleCenter);
            quickModeButton=PaperButton(pages[4].transform,"Quick study mode","快速模式",new Vector2(0,55),new Vector2(318,72),
                ()=>SetFlowMode(BoardingFlowMode.QuickStudy));
            fullModeButton=PaperButton(pages[4].transform,"Full check-in mode","值机模式",new Vector2(0,-55),new Vector2(318,72),
                ()=>SetFlowMode(BoardingFlowMode.FullCheckIn));
            reopenRoomButton=PaperButton(pages[4].transform,"Reopen room setup","重新设置房间",new Vector2(0,-160),new Vector2(318,62),ReopenRoomSetup);
            endFocusButton=PaperButton(pages[4].transform,"End current focus session","结束本次自习",new Vector2(0,-222),new Vector2(318,42),()=>archive?.cabin?.EndFocusSession());
            BuildZoomMap(root);
            UpdateFlowButtons();
        }

        public void ReopenRoomSetup()
        {
            if(archive?.cabin?.OwnsFocusSession==true)return;
            FindAnyObjectByType<FlightSelectionPanelController>(FindObjectsInactive.Include)?.CloseForRoomSetup();
            var home = archive?.cabin?.home;
            if (home == null) home = FindAnyObjectByType<SpatialObjectMenu>(FindObjectsInactive.Include);
            if (home?.placement == null) return;
            home.placement.ResetConfirmation();
            home.card?.Hide();
            home.Refresh();
        }

        public void ShowPage(int page)
        {
            var shell=FindAnyObjectByType<AirplaneMode.PassportV4.PassportShellController>(FindObjectsInactive.Include);
            if(shell!=null){shell.OpenAt(page==1?AirplaneMode.PassportV4.PassportPage.T01:page==2?AirplaneMode.PassportV4.PassportPage.L01:page==4?AirplaneMode.PassportV4.PassportPage.S01:AirplaneMode.PassportV4.PassportPage.P01);return;}
            PresentPage(page,true);
        }

        void PresentPage(int page,bool refresh)
        {
            if(pages.Count==0)Build();
            current=Mathf.Clamp(page,0,pages.Count-1);
            for(int i=0;i<pages.Count;i++) pages[i].SetActive(i==current);
            for(int i=0;i<tabImages.Count;i++)
            {
                tabImages[i].material=i==current?selectedTabMaterial:tabMaterial;
                tabImages[i].color=i==current?new Color(.25f,.68f,1f):new Color(.10f,.19f,.33f);
                var rest=tabRest[i];
                tabImages[i].rectTransform.localPosition=rest+new Vector3(i==current?12f:0,0,i==current?7f:0);
            }
            if(cover!=null && !cover.IsOpen) cover.Toggle();
            if(book!=null) book.GoTo(Mathf.Min(current,book.PageCount));
            if(refresh)Refresh();
            UpdateFlowButtons();
        }

        public void RequestPage(int page)
        {
            if(page==current || pageTurn!=null)return;
            pageTurn=StartCoroutine(TurnPage(page));
        }

        IEnumerator TurnPage(int target)
        {
            foreach(var button in tabButtons)button.interactable=false;
            while(current!=target)
            {
                int next=current+(target>current?1:-1);
                bool forward=next>current;
                if(book!=null)book.GoTo(Mathf.Min(next,book.PageCount));
                turningLeaf.localRotation=Quaternion.identity;
                turningLeaf.gameObject.SetActive(true);
                float elapsed=0;
                bool changed=false;
                while(elapsed<pageTurnSeconds)
                {
                    elapsed+=Time.unscaledDeltaTime;
                    float t=Mathf.Clamp01(elapsed/Mathf.Max(.01f,pageTurnSeconds));
                    float eased=t*t*(3-2*t);
                    turningLeaf.localRotation=Quaternion.Euler(0,(forward?-178f:178f)*eased,0);
                    if(!changed && t>=.5f)
                    {
                        PresentPage(next,false);
                        changed=true;
                    }
                    yield return null;
                }
                if(!changed)PresentPage(next,false);
                turningLeaf.gameObject.SetActive(false);
                turningLeaf.localRotation=Quaternion.identity;
            }
            Refresh();
            foreach(var button in tabButtons)button.interactable=true;
            pageTurn=null;
        }

        void Refresh()
        {
            if(archive?.store==null)return;
            var records=archive.store.Data.records;
            observedRecords=records.Count;
            observedAirportCount=archive.session?.search?.Data?.airports?.Length??0;
            int minutes=0;
            var countries=new HashSet<string>();
            var cities=new HashSet<string>();
            var destinationCounts=new Dictionary<string,int>();
            var airports=archive.session?.search;
            foreach(var record in records)
            {
                if(record==null)continue;
                minutes+=record.focusMinutes;
                var parts=record.routeId?.Split('-');
                if(parts==null||parts.Length!=2||airports==null)continue;
                foreach(var code in parts)
                {
                    var airport=airports.Airport(code);
                    if(airport==null)continue;
                    cities.Add(code);
                    countries.Add(airport.country);
                }
                var destination=airports.Airport(parts[1]);
                if(destination!=null)
                {
                    destinationCounts.TryGetValue(destination.country,out int count);
                    destinationCounts[destination.country]=count+1;
                }
            }
            string favourite="—"; int highest=0;
            foreach(var pair in destinationCounts) if(pair.Value>highest){highest=pair.Value;favourite=pair.Key;}
            overviewText.text=$"我的飞行记录\n\n总飞行时长     {minutes/60} h {minutes%60:00} m\n\n总里程          {archive.store.TotalDistanceKm:N0} km\n\n飞行国家数     {countries.Count}\n\n飞行城市数     {cities.Count}\n\n最爱国家       {favourite}";
            mapCaption.text=$"已记录 {records.Count} 段航程";
            RefreshPasses(records);
            RefreshMap(records,airports);
            RestorePasted(records);
            if(clipboard!=null && clipboard.gameObject.activeSelf)PopulateClipboard(records);
        }

        void RefreshPasses(List<FlightRecord> records)
        {
            while(boardingEntries.Count<records.Count)
            {
                var root=Panel(passList,"Boarding pass card",Vector2.zero,new Vector2(310,94),new Color(.97f,.95f,.91f));
                var entry=new BoardingEntry { root=root.gameObject };
                Panel(root,"Airline red header",new Vector2(0,39),new Vector2(310,16),new Color(.55f,.13f,.19f));
                Label(root,"Airline motif","✈  AIRPLANE MODE",new Vector2(-18,39),new Vector2(265,16),12,TextAnchor.MiddleCenter).color=Color.white;
                Panel(root,"Ticket tear line",new Vector2(111,-7),new Vector2(1,70),new Color(.33f,.39f,.46f,.55f));
                for(int bar=0;bar<7;bar++)
                    Panel(root,"Barcode stripe "+bar,new Vector2(119+bar*4,-18),new Vector2(bar%3==0?2:1,29),ink);
                entry.title=Label(root,"Route", "",new Vector2(-32,14),new Vector2(220,31),23,TextAnchor.MiddleCenter);
                entry.detail=Label(root,"Airline and date","",new Vector2(-32,-22),new Vector2(220,24),16,TextAnchor.MiddleCenter);
                entry.marker=Label(root,"Pasted marker","",new Vector2(137,16),new Vector2(35,32),20,TextAnchor.MiddleCenter);
                entry.button=root.gameObject.AddComponent<Button>();
                boardingEntries.Add(entry);
            }
            passList.sizeDelta=new Vector2(326,Mathf.Max(400,records.Count*102));
            for(int i=0;i<boardingEntries.Count;i++)
            {
                var entry=boardingEntries[i];
                bool visible=i<records.Count && records[i]!=null;
                entry.root.SetActive(visible);
                if(!visible)continue;
                var record=records[i];
                ((RectTransform)entry.root.transform).anchoredPosition=new Vector2(0,passList.rect.height*.5f-55-i*102);
                entry.title.text=record.routeId.Replace("-","  →  ");
                entry.detail.text=record.completedUtc.Length>=10?record.completedUtc.Substring(0,10):record.completedUtc;
                entry.marker.text=record.pasted?"✓":"◇";
                entry.button.onClick.RemoveAllListeners();
                entry.button.onClick.AddListener(()=>SpawnPass(record));
            }
        }

        void RefreshMap(List<FlightRecord> records,FlightSearchSession search)
        {
            if(mapImage==null||earthTexture==null||search==null)return;
            var texture=new Texture2D(1024,512,TextureFormat.RGBA32,false);
            var pixels=new Color32[1024*512];
            for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(0,0,0,0);
            foreach(var record in records)
            {
                var pair=record?.routeId?.Split('-');
                if(pair==null||pair.Length!=2)continue;
                var from=search.Airport(pair[0]); var to=search.Airport(pair[1]);
                if(from==null||to==null)continue;
                Vector3 a=FlightRouteMath.Surface(from.latitude,from.longitude);
                Vector3 b=FlightRouteMath.Surface(to.latitude,to.longitude);
                for(int s=0;s<=128;s++)
                {
                    Vector3 v=Vector3.Slerp(a,b,s/128f).normalized;
                    float lon=Mathf.Atan2(v.x,-v.z)*Mathf.Rad2Deg;
                    float lat=Mathf.Asin(v.y)*Mathf.Rad2Deg;
                    int x=Mathf.Clamp(Mathf.RoundToInt((lon+180)/360*1023),0,1023);
                    int y=Mathf.Clamp(Mathf.RoundToInt((lat+90)/180*511),0,511);
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                        pixels[Mathf.Clamp(y+dy,0,511)*1024+Mathf.Clamp(x+dx,0,1023)]=new Color32(75,220,255,255);
                }
            }
            texture.SetPixels32(pixels); texture.Apply();
            var overlay=mapImage.transform.Find("Archived routes overlay")?.GetComponent<RawImage>();
            if(overlay==null)
            {
                var go=new GameObject("Archived routes overlay",typeof(RectTransform),typeof(RawImage));
                go.transform.SetParent(mapImage.transform,false);
                var rect=(RectTransform)go.transform;
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                overlay=go.GetComponent<RawImage>();overlay.raycastTarget=false;
            }
            if(overlay.texture!=null && overlay.texture!=Texture2D.whiteTexture)Destroy(overlay.texture);
            overlay.texture=texture;
            if(zoomMapRoutes!=null)zoomMapRoutes.texture=texture;
        }

        void BuildZoomMap(RectTransform root)
        {
            var panel=Panel(root,"Expanded journey map",Vector2.zero,new Vector2(790,495),new Color(.055f,.105f,.18f,.98f));
            zoomMapRoot=panel.gameObject;
            var earth=Panel(panel,"Expanded Earth backing",new Vector2(0,-8),new Vector2(745,405),new Color(.05f,.15f,.28f));
            var imageGo=new GameObject("Expanded Earth texture",typeof(RectTransform),typeof(RawImage));
            imageGo.transform.SetParent(earth,false);
            ((RectTransform)imageGo.transform).sizeDelta=earth.sizeDelta;
            var image=imageGo.GetComponent<RawImage>();
            image.texture=earthTexture;image.color=new Color(.42f,.65f,.85f);image.raycastTarget=false;
            var routesGo=new GameObject("Expanded journey lines",typeof(RectTransform),typeof(RawImage));
            routesGo.transform.SetParent(earth,false);
            ((RectTransform)routesGo.transform).sizeDelta=earth.sizeDelta;
            zoomMapRoutes=routesGo.GetComponent<RawImage>();
            zoomMapRoutes.raycastTarget=false;
            PaperButton(panel,"Confirm expanded map","✓",new Vector2(352,222),new Vector2(46,42),()=>zoomMapRoot.SetActive(false));
            zoomMapRoot.SetActive(false);
        }

        public void ShowZoomMap()
        {
            if(zoomMapRoot==null)return;
            zoomMapRoot.SetActive(true);
            zoomMapRoot.transform.SetAsLastSibling();
        }

        public void ToggleClipboard()
        {
            if(clipboard==null)return;
            bool show=!clipboard.gameObject.activeSelf;
            clipboard.gameObject.SetActive(show);
            if(show && archive?.store!=null)PopulateClipboard(archive.store.Data.records);
            else if(!show)ClearClipboardPreviews();
            UpdateClipboardButton();
        }

        void PopulateClipboard(List<FlightRecord> records)
        {
            if(clipboard==null)return;
            ClearClipboardPreviews();
            for(int i=0;i<records.Count;i++)
            {
                var record=records[i];
                if(record==null)continue;
                var pass=CreatePass(record);
                if(pass==null)continue;
                pass.name="Clipboard preview · "+record.routeId;
                pass.transform.SetParent(clipboard,false);
                int slot=i%6;
                pass.transform.localPosition=new Vector3(slot%2==0?-.048f:.048f,.052f-(slot/2)*.062f,-.009f-(i/6)*.002f);
                pass.transform.localRotation=Quaternion.identity;
                pass.transform.localScale=new Vector3(.105f,.053f,.002f);
            }
        }

        void ClearClipboardPreviews()
        {
            if(clipboard==null)return;
            for(int i=clipboard.childCount-1;i>=0;i--)
                if(clipboard.GetChild(i).name.StartsWith("Clipboard preview ·",StringComparison.Ordinal))
                    Destroy(clipboard.GetChild(i).gameObject);
        }

        void UpdateClipboardButton()
        {
            var text=clipboardButton?.GetComponentInChildren<Text>();
            if(text!=null)text.text=clipboard!=null && clipboard.gameObject.activeSelf?"收起登机牌夹板":"展示登机牌夹板";
        }

        void SetFlowMode(BoardingFlowMode mode)
        {
            if(archive?.session==null || !archive.session.SetFlowMode(mode))return;
            UpdateFlowButtons();
        }

        void UpdateFlowButtons()
        {
            bool focused=archive?.cabin?.OwnsFocusSession==true;
            if(endFocusButton!=null)endFocusButton.gameObject.SetActive(focused);
            if(quickModeButton!=null)quickModeButton.interactable=!focused;
            if(fullModeButton!=null)fullModeButton.interactable=!focused;
            if(reopenRoomButton!=null)reopenRoomButton.interactable=!focused;
            var mode=archive?.session==null?FlightUserSettingsStore.Load().flowMode:archive.session.flowMode;
            var quickImage=quickModeButton!=null?quickModeButton.GetComponent<Image>():null;
            var fullImage=fullModeButton!=null?fullModeButton.GetComponent<Image>():null;
            if(quickImage!=null)quickImage.color=mode==BoardingFlowMode.QuickStudy?
                new Color(.25f,.66f,.94f):new Color(.11f,.22f,.37f);
            if(fullImage!=null)fullImage.color=mode==BoardingFlowMode.FullCheckIn?
                new Color(.25f,.66f,.94f):new Color(.11f,.22f,.37f);
        }

        Button PaperButton(Transform parent,string name,string title,Vector2 position,Vector2 size,UnityEngine.Events.UnityAction action)
        {
            var rect=Panel(parent,name,position,size,new Color(.11f,.22f,.37f));
            var image=rect.GetComponent<Image>();image.raycastTarget=true;image.material=tabMaterial;
            var button=rect.gameObject.AddComponent<Button>();
            button.onClick.AddListener(action);
            Label(rect,"Button text",title,Vector2.zero,size,22,TextAnchor.MiddleCenter).color=Color.white;
            var collider=rect.gameObject.AddComponent<BoxCollider>();collider.size=new Vector3(size.x,size.y,3);
            rect.gameObject.AddComponent<HandPressTarget>().button=button;
            return button;
        }

        void RestorePasted(List<FlightRecord> records)
        {
            int index=0;
            foreach(var record in records)
            {
                if(record==null||!record.pasted)continue;
                bool exists=false;
                foreach(var pass in FindObjectsByType<ArchivedBoardingPass>(FindObjectsInactive.Include))
                    if(pass.recordId==record.recordId && !pass.name.StartsWith("Clipboard preview ·",StringComparison.Ordinal))
                    {exists=true;break;}
                if(!exists)
                {
                    var pass=CreatePass(record);
                    var surface=pass?.suitcase;
                    if(surface!=null)
                    {
                        pass.transform.position=surface.transform.TransformPoint(new Vector3(
                            index%2==0?-.035f:.035f,.13f+(index/2)*.065f,surface.surfaceZ));
                        surface.TrySnap(pass);
                    }
                }
                index++;
            }
        }

        void SpawnPass(FlightRecord record)
        {
            if(record==null)return;
            foreach(var existing in FindObjectsByType<ArchivedBoardingPass>(FindObjectsInactive.Include))
                if(existing.recordId==record.recordId && !existing.name.StartsWith("Clipboard preview ·",StringComparison.Ordinal))return;
            CreatePass(record);
        }

        ArchivedBoardingPass CreatePass(FlightRecord record)
        {
            if(record==null||suitcase==null)return null;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name="Archived boarding pass · "+record.routeId;
            go.transform.position=transform.position+new Vector3(0,.07f,-.16f);
            go.transform.localScale=new Vector3(.18f,.095f,.002f);
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color=new Color(.94f,.9f,.82f);
            go.GetComponent<Renderer>().material=material;
            var pass=go.AddComponent<ArchivedBoardingPass>();
            pass.recordId=record.recordId;pass.archive=archive;pass.passport=this;
            pass.suitcase=suitcase.GetComponentInChildren<SuitcaseStickerSurface>();
            pass.BuildLabel(record,font);
            return pass;
        }

        static RectTransform Panel(Transform parent,string name,Vector2 position,Vector2 size,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;rect.sizeDelta=size;rect.anchoredPosition=position;
            var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;
            return rect;
        }
        Text Label(Transform parent,string name,string value,Vector2 position,Vector2 size,int fontSize,TextAnchor align)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;rect.sizeDelta=size;rect.anchoredPosition=position;
            var text=go.GetComponent<Text>();text.font=font;text.text=value;text.fontSize=fontSize;
            text.alignment=align;text.color=ink;text.raycastTarget=false;return text;
        }
        void PaperTexture(RectTransform page)
        {
            if(paperTexture==null)return;
            var go=new GameObject("Ivory paper texture",typeof(RectTransform),typeof(RawImage));
            go.transform.SetParent(page,false);
            go.transform.SetAsFirstSibling();
            var rect=(RectTransform)go.transform;rect.sizeDelta=page.sizeDelta;
            var image=go.GetComponent<RawImage>();image.texture=paperTexture;
            image.color=new Color(1,1,1,.82f);image.raycastTarget=false;
        }
    }
}
