using System;
using System.Linq;
using AirplaneMode.FlightSelection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AirplaneMode.Flights
{
    // Each field is a separate scene/prefab object so layout can be tuned without code.
    [ExecuteAlways]
    public sealed class RecommendedRouteView : MonoBehaviour, IMaterialModifier
    {
        public TMP_Text originCode,destinationCode,direction;
        public Image originFlag,destinationFlag;
        public TMP_Text legacyCodes;
        [Min(180), Tooltip("Minimum total height after expansion. The authored details can require more space.")]
        public float expandedCardHeight=278;
        [Min(0)] public float transitionSeconds = .24f;
        [Tooltip("Keep authored detail text/icon RectTransforms on data refresh.")] public bool preserveDetailLayout=true;
        [Header("Expanded separator / 展开分割线")]
        public Color dividerColor=new(.5f,.8f,1,.4f);
        [Min(.25f)]public float dividerThickness=1;
        [Min(0)]public float dividerHorizontalInset=15;
        public float dividerVerticalOffset;
        [SerializeField,HideInInspector]float collapsedHeight;
        [SerializeField,HideInInspector]RectTransform summary,detailRoot;
        static readonly int Aspect = Shader.PropertyToID("_Aspect");
        static readonly int[] HeightRelativeProperties =
        {
            Shader.PropertyToID("_Radius"), Shader.PropertyToID("_RadiusTL"),
            Shader.PropertyToID("_RadiusTR"), Shader.PropertyToID("_RadiusBL"),
            Shader.PropertyToID("_RadiusBR"), Shader.PropertyToID("_Border")
        };
        Material backgroundMaterial;
        RectTransform cardRect;
        LayoutElement layout;
        BoxCollider hitBox;
        float detailsHeight, authoredHitHeight;
        Vector3 authoredHitCenter;
        bool initialized, targetExpanded, transitioning;
        float startHeight, targetHeight, elapsed;
        string displayedRouteId;
        public float CollapsedHeight
        {
            get
            {
                if (initialized) return collapsedHeight;
                var element = GetComponent<LayoutElement>();
                return element != null && element.preferredHeight > 0 ? element.preferredHeight :
                    collapsedHeight > 0 ? collapsedHeight : 104;
            }
        }

        public Material GetModifiedMaterial(Material source)
        {
            if (!isActiveAndEnabled || source == null || !source.HasProperty(Aspect) ||
                !source.HasProperty(HeightRelativeProperties[0])) return source;

            var rect = ((RectTransform)transform).rect;
            if (rect.width <= 0 || rect.height <= 0) return source;
            if (backgroundMaterial == null || backgroundMaterial.shader != source.shader)
            {
                ReleaseBackground();
                backgroundMaterial = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
            }
            else backgroundMaterial.CopyPropertiesFromMaterial(source);
            backgroundMaterial.SetFloat(Aspect, rect.width / rect.height);
            float scale = CollapsedHeight / rect.height;
            foreach (int property in HeightRelativeProperties)
                if (source.HasProperty(property))
                    backgroundMaterial.SetFloat(property, source.GetFloat(property) * scale);
            return backgroundMaterial;
        }

        void OnEnable() => OnRectTransformDimensionsChange();

        void OnRectTransformDimensionsChange()
        {
            if (GetComponent<Image>() is Image background) background.SetMaterialDirty();
        }

        void OnDisable()
        {
            transitioning = false;
            if (Application.isPlaying && initialized)
            {
                targetExpanded = false;
                displayedRouteId = null;
                ApplyHeight(collapsedHeight);
            }
            ReleaseBackground();
            OnRectTransformDimensionsChange();
        }

        void ReleaseBackground()
        {
            if (backgroundMaterial == null) return;
            if (Application.isPlaying) Destroy(backgroundMaterial);
            else DestroyImmediate(backgroundMaterial);
            backgroundMaterial = null;
        }
        public void SetHeading(string text,bool reducedMotion)
        {
            var label=GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name=="DestinationName");
            if(label!=null)AirplaneMode.UI.OverflowNameTicker.Configure(label,text,"",reducedMotion);
        }
        public void SetExpanded(RouteRecord route, RouteCatalogData catalog, bool expanded, bool animate = false)
        {
            if (!initialized) InitializeLayout();
            string routeId = route?.routeId;
            bool sameRoute = displayedRouteId == routeId;
            displayedRouteId = routeId;
            if (expanded) BindDetails(route, catalog);

            if (sameRoute && targetExpanded == expanded && animate && transitioning) return;
            if (sameRoute && targetExpanded == expanded && !transitioning &&
                Mathf.Approximately(layout.preferredHeight, expanded ? ExpandedHeight : collapsedHeight)) return;

            targetExpanded = expanded;
            targetHeight = expanded ? ExpandedHeight : collapsedHeight;
            startHeight = layout.preferredHeight;
            elapsed = 0;
            transitioning = animate && sameRoute && isActiveAndEnabled && transitionSeconds > 0 &&
                !Mathf.Approximately(startHeight, targetHeight);
            if (transitioning)
            {
                if (!detailRoot.TryGetComponent<RectMask2D>(out var mask))
                    mask = detailRoot.gameObject.AddComponent<RectMask2D>();
                mask.padding = new Vector4(0, -Mathf.Max(0, .5f * dividerThickness + dividerVerticalOffset), 0, 0);
                ApplyHeight(startHeight);
            }
            else ApplyHeight(targetHeight);
        }

        float ExpandedHeight => Mathf.Max(expandedCardHeight, collapsedHeight + detailsHeight);

        void InitializeLayout()
        {
            collapsedHeight = CollapsedHeight;
            cardRect = (RectTransform)transform;
            layout = GetComponent<LayoutElement>();
            if (layout == null) layout = gameObject.AddComponent<LayoutElement>();
            if (summary == null)
            {
                var children = transform.Cast<Transform>().ToArray();
                summary = NewTopSection("Route summary");
                foreach (var child in children) child.SetParent(summary, false);
            }
            if (detailRoot == null)
            {
                detailRoot = NewTopSection("Inline route details");
                detailsHeight = Mathf.Max(167, expandedCardHeight - collapsedHeight);
            }
            else detailsHeight = detailRoot.rect.height;

            hitBox = GetComponent<BoxCollider>();
            if (hitBox != null)
            {
                authoredHitHeight = hitBox.size.y;
                authoredHitCenter = hitBox.center;
            }
            initialized = true;
            ApplyHeight(collapsedHeight);
        }

        RectTransform NewTopSection(string sectionName)
        {
            var section = new GameObject(sectionName, typeof(RectTransform)).GetComponent<RectTransform>();
            section.SetParent(transform, false);
            section.anchorMin = new Vector2(0, 1);
            section.anchorMax = Vector2.one;
            section.pivot = new Vector2(.5f, 1);
            return section;
        }

        void Update()
        {
            if (Application.isPlaying) AdvanceExpansion(Time.unscaledDeltaTime);
        }

        void AdvanceExpansion(float delta)
        {
            if (!transitioning) return;
            elapsed += delta;
            float progress = Mathf.Clamp01(elapsed / Mathf.Max(.0001f, transitionSeconds));
            if (progress >= 1) transitioning = false;
            ApplyHeight(Mathf.SmoothStep(startHeight, targetHeight, progress));
        }

        void ApplyHeight(float height)
        {
            layout.preferredHeight = height;
            cardRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            summary.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, collapsedHeight);
            detailRoot.anchoredPosition = new Vector2(detailRoot.anchoredPosition.x, -collapsedHeight);
            float extra = Mathf.Max(0, height - collapsedHeight);
            detailRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, extra);
            bool showDetail = extra > .001f;
            if (detailRoot.gameObject.activeSelf != showDetail) detailRoot.gameObject.SetActive(showDetail);
            if (hitBox != null)
            {
                var size = hitBox.size;
                size.y = height;
                hitBox.size = size;
                hitBox.center = authoredHitCenter + Vector3.up * (cardRect.pivot.y - .5f) * (height - authoredHitHeight);
            }
        }

        void BindDetails(RouteRecord route, RouteCatalogData catalog)
        {
            var divider=detailRoot.Find("Expanded separator")?.GetComponent<Image>();if(divider==null){var go=new GameObject("Expanded separator",typeof(RectTransform),typeof(Image));go.transform.SetParent(detailRoot,false);divider=go.GetComponent<Image>();divider.raycastTarget=false;}
            divider.color=dividerColor;var dr=divider.rectTransform;dr.anchorMin=new Vector2(0,1);dr.anchorMax=Vector2.one;dr.pivot=new Vector2(.5f,.5f);dr.anchoredPosition=new Vector2(0,dividerVerticalOffset);dr.sizeDelta=new Vector2(-2*dividerHorizontalInset,dividerThickness);
            var from=catalog.airports.First(a=>a.airportId==route.originAirportId);var to=catalog.airports.First(a=>a.airportId==route.destinationAirportId);
            Detail("Departure full name",from.name,4,40);Detail("Arrival full name","→ "+to.name,47,40);
            Detail("Recorded departure",RecordedTime(route.departureLocal,route.departureUtc,"Departs"),88,25);
            Detail("Recorded arrival",RecordedTime(route.arrivalLocal,route.arrivalUtc,"Arrives"),114,25);
            TimeIcon("Departure time icon",route.departureLocal,route.departureUtc,88);
            TimeIcon("Arrival time icon",route.arrivalLocal,route.arrivalUtc,114);
            int? day=ArrivalDayOffset(route);Detail("Arrival day offset",day.HasValue&&day.Value!=0?(day.Value>0?"+":"")+day.Value:"",114,25);
            var badge=detailRoot.Find("Arrival day offset").GetComponent<TMP_Text>();badge.gameObject.SetActive(day.HasValue&&day.Value!=0);badge.alignment=TextAlignmentOptions.MidlineRight;badge.color=new Color(1,.82f,.45f);var br=badge.rectTransform;if(!preserveDetailLayout||br.sizeDelta==new Vector2(-30,25)){br.anchorMin=br.anchorMax=Vector2.one;br.pivot=new Vector2(1,1);br.anchoredPosition=new Vector2(-15,-114);br.sizeDelta=new Vector2(40,25);}
            foreach(string name in new[]{"Recorded departure","Recorded arrival"}){if(preserveDetailLayout)continue;var tr=(RectTransform)detailRoot.Find(name);float inset=name=="Recorded arrival"&&badge.gameObject.activeSelf?100:54;tr.anchoredPosition=new Vector2(39-inset*.5f,tr.anchoredPosition.y);tr.sizeDelta=new Vector2(-inset,25);}
            float distance=Vector3.Angle(GlobeGeometry.Surface(from.latitude,from.longitude),GlobeGeometry.Surface(to.latitude,to.longitude))*Mathf.Deg2Rad*6371;
            Detail("Great circle distance","Distance "+Mathf.RoundToInt(distance).ToString("N0")+" km",142,25);
        }
        void Detail(string name,string value,float top,float height)
        {
            var t=detailRoot.Find(name)?.GetComponent<TMP_Text>();bool existing=t!=null;
            if(t==null){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(detailRoot,false);t=go.GetComponent<TextMeshProUGUI>();t.font=originCode.font;t.fontSize=13;t.color=new Color(.8f,.9f,1);t.raycastTarget=false;t.alignment=TextAlignmentOptions.MidlineLeft;t.textWrappingMode=TextWrappingModes.Normal;}
            t.text=value;if(existing&&preserveDetailLayout)return;var r=t.rectTransform;r.anchorMin=new Vector2(0,1);r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,1);r.anchoredPosition=new Vector2(0,-top);r.sizeDelta=new Vector2(-30,height);
        }
        public static string RecordedTime(string local,string utc,string label)
        {
            if(TryLocalClock(local,out var l))return label+" "+l.ToString("HH:mm")+" local";
            if(DateTime.TryParse(utc,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AssumeUniversal|System.Globalization.DateTimeStyles.AdjustToUniversal,out var u))return label+" "+u.ToString("HH:mm")+" UTC";
            return label+" —";
        }
        static bool TryLocalClock(string text,out DateTime value){value=default;if(!DateTimeOffset.TryParse(text,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var date))return false;value=date.DateTime;return true;}
        public static int? ArrivalDayOffset(RouteRecord route)
        {
            bool departureLocal=TryLocalClock(route.departureLocal,out var a),arrivalLocal=TryLocalClock(route.arrivalLocal,out var b);
            if(departureLocal&&arrivalLocal)return (b.Date-a.Date).Days;
            if(departureLocal||arrivalLocal)return null;
            // Compare like-for-like clocks only; do not mix a local date with a UTC date.
            if(DateTimeOffset.TryParse(route.departureUtc,out var u)&&DateTimeOffset.TryParse(route.arrivalUtc,out var v))return (v.UtcDateTime.Date-u.UtcDateTime.Date).Days;
            return null;
        }
        public static FlightIconKind PeriodForHour(int hour)=>hour<6?FlightIconKind.Dawn:hour<12?FlightIconKind.Morning:hour<18?FlightIconKind.Afternoon:FlightIconKind.Night;
        void TimeIcon(string name,string local,string utc,float top)
        {
            var icon=detailRoot.Find(name)?.GetComponent<FlightUIIcon>();bool existing=icon!=null;if(icon==null){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer));go.transform.SetParent(detailRoot,false);icon=go.AddComponent<FlightUIIcon>();icon.raycastTarget=false;}
            DateTime clock;bool valid=TryLocalClock(local,out clock);if(!valid&&DateTimeOffset.TryParse(utc,out var parsed)){clock=parsed.UtcDateTime;valid=true;}icon.gameObject.SetActive(valid);if(!valid)return;
            icon.kind=PeriodForHour(clock.Hour);icon.color=icon.kind==FlightIconKind.Morning?new Color(1,.8f,.4f):icon.kind==FlightIconKind.Afternoon?new Color(1,.92f,.6f):icon.kind==FlightIconKind.Night?new Color(.5f,.75f,1):new Color(.75f,.65f,1);icon.SetVerticesDirty();if(existing&&preserveDetailLayout)return;var r=icon.rectTransform;r.anchorMin=r.anchorMax=new Vector2(0,1);r.anchoredPosition=new Vector2(24,-top-12.5f);r.sizeDelta=new Vector2(18,18);
        }
        public void ClearRoute()
        {
            if(originCode!=null)originCode.text="";
            if(destinationCode!=null)destinationCode.text="";
            if(direction!=null)direction.text="";
            if(legacyCodes!=null)legacyCodes.text="";
            BindFlag(originFlag,null);
            BindFlag(destinationFlag,null);
        }
        public void Bind(RouteRecord route,RouteCatalogData catalog)
        {
            if(originCode==null||destinationCode==null)return;
            originCode.text=route.originAirportId;destinationCode.text=route.destinationAirportId;
            if(direction!=null)direction.text="→";
            BindFlag(originFlag,Country(catalog,route.originAirportId));BindFlag(destinationFlag,Country(catalog,route.destinationAirportId));
            if(legacyCodes!=null)legacyCodes.text="";
        }
        static string Country(RouteCatalogData catalog,string airportId)
        {
            string city=catalog.airports.FirstOrDefault(a=>a.airportId==airportId)?.cityId;
            return catalog.cities.FirstOrDefault(c=>c.cityId==city)?.countryCode;
        }
        static void BindFlag(Image target,string code)
        {
            if(target==null)return;
            target.sprite=string.IsNullOrEmpty(code)?null:Resources.Load<Sprite>("CountryFlags/"+code.ToLowerInvariant());
            if(target.sprite==null&&!string.IsNullOrEmpty(code))target.sprite=Resources.Load<Sprite>("Flags/"+code.ToLowerInvariant());
            target.enabled=target.sprite!=null;target.preserveAspect=true;target.raycastTarget=false;
        }
    }
}
