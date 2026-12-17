using System;
using System.Linq;
using AirplaneMode.Archive;
using AirplaneMode.Flights;
using AirplaneMode.FlightSelection;
using AirplaneMode.PassportV4;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

namespace AirplaneMode.EditorTools
{
    public sealed class TicketLayoutWindow : EditorWindow
    {
        const string AssetPath = "Assets/AirplaneMode/Resources/TicketLayout.asset";
        TicketRegion region;
        string previewCity;
        TicketEdition previewEdition;
        TicketLayout layout;
        SerializedObject data;
        VisualElement fields;
        VisualElement maskLayerFields;
        Image image;
        HelpBox status;
        RenderTexture preview;

        [MenuItem("Tools/Airplane Mode/Ticket Layout")]
        public static void ShowWindow() => GetWindow<TicketLayoutWindow>("机票版式");

        public static TicketLayout GetOrCreateLayout()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TicketLayout>(AssetPath);
            if (existing != null) return existing;
            var asset = TicketLayout.CreateDefault();
            AssetDatabase.CreateAsset(asset, AssetPath);
            return asset;
        }

        public void CreateGUI()
        {
            layout = GetOrCreateLayout();
            data = new SerializedObject(layout);
            var scroll = new ScrollView();
            rootVisualElement.Add(scroll);
            scroll.Add(new Label("机票 · 1000 × 436"));
            scroll.Add(new PropertyField(data.FindProperty("paperColor"), "票纸底色"));
            scroll.Add(new PropertyField(data.FindProperty("paperGrain"), "纸张纹理（透明叠加）"));
            scroll.Add(new PropertyField(data.FindProperty("paperGrainOpacity"), "纸纹不透明度"));
            scroll.Add(new Label("遮罩 · 整张票面坐标 1000 × 436"));
            scroll.Add(new PropertyField(data.FindProperty("regionColorMask"), "正面区域着色遮罩（背面沿用大洲颜色）"));
            scroll.Add(new PropertyField(data.FindProperty("regionMaskChannel"), "区域遮罩通道"));
            scroll.Add(new PropertyField(data.FindProperty("continentColors"), "到达大洲颜色"));
            scroll.Add(new HelpBox("附加遮罩按列表从上到下叠加，最后一层显示在最上面。每层都绘制在文字下方。", HelpBoxMessageType.Info));
            maskLayerFields = new VisualElement();
            scroll.Add(maskLayerFields);
            scroll.Add(new PropertyField(data.FindProperty("ticketAlphaMask"), "整票透明度遮罩（按正面绘制）"));
            scroll.Add(new PropertyField(data.FindProperty("ticketAlphaChannel"), "整票透明度遮罩通道"));
            scroll.Add(new Label("背面城市浮雕 · 右侧垂直居中 · 同目录的 _normal 和 _alpha"));
            scroll.Add(new PropertyField(data.FindProperty("backReliefHeight"), "浮雕高度（px）"));
            scroll.Add(new PropertyField(data.FindProperty("backReliefStrength"), "法线强度"));
            var backOverlay = new Foldout { text = "背面全幅浮雕 · 1000 × 436" };
            backOverlay.Add(new HelpBox("以看到的背面为准，小联在左，大联在右。Alpha 控制浮雕范围。", HelpBoxMessageType.Info));
            backOverlay.Add(new PropertyField(data.FindProperty("backOverlayNormal"), "Normal 法线"));
            backOverlay.Add(new PropertyField(data.FindProperty("backOverlayAlpha"), "Alpha 遮罩"));
            backOverlay.Add(new PropertyField(data.FindProperty("backOverlayAlphaChannel"), "遮罩通道"));
            backOverlay.Add(new PropertyField(data.FindProperty("backOverlayStrength"), "法线强度"));
            scroll.Add(backOverlay);
            var editions = new Foldout { text = "Edition 浮雕 · 正面大联 700 × 436" };
            editions.Add(new HelpBox("Alpha 与 Normal 覆盖正面大联全幅，作为文字与其他遮罩上方的最后一层。Alpha 控制颜色与浮雕的作用范围。", HelpBoxMessageType.Info));
            foreach (var (name, title) in new[]
            {
                ("earthArt", "EARTH"), ("flightArt", "FLIGHT"),
                ("passportArt", "PASSPORT"), ("windowArt", "WINDOW")
            })
            {
                var entry = data.FindProperty(name);
                var edition = new Foldout { text = title };
                edition.Add(new PropertyField(entry.FindPropertyRelative("mask"), "Alpha 遮罩"));
                edition.Add(new PropertyField(entry.FindPropertyRelative("channel"), "遮罩通道"));
                edition.Add(new PropertyField(entry.FindPropertyRelative("color"), "图案颜色"));
                edition.Add(new PropertyField(entry.FindPropertyRelative("opacity"), "颜色不透明度"));
                edition.Add(new PropertyField(entry.FindPropertyRelative("normal"), "Normal 法线"));
                edition.Add(new PropertyField(entry.FindPropertyRelative("normalStrength"), "法线强度"));
                editions.Add(edition);
            }
            scroll.Add(editions);
            var editionPicker = new EnumField("预览版本", previewEdition);
            editionPicker.RegisterValueChangedCallback(evt =>
            {
                previewEdition = (TicketEdition)evt.newValue;
                RefreshPreview();
            });
            scroll.Add(editionPicker);
            var selection = FindAnyObjectByType<FlightSelectionPanelController>(FindObjectsInactive.Include);
            var routeCatalog = selection?.Catalog
                ?? (selection?.dataSettings?.routeCatalog != null
                    ? JsonUtility.FromJson<RouteCatalogData>(selection.dataSettings.routeCatalog.text) : null);
            var availableCities = new System.Collections.Generic.List<string>();
            if (routeCatalog != null)
            {
                var names = routeCatalog.cities.ToDictionary(city => city.cityId, city => city.name);
                availableCities.AddRange(routeCatalog.airports.OrderBy(airport => airport.airportId)
                    .Select(airport => $"{airport.airportId} · {names[airport.cityId]}"));
            }
            else
            {
                availableCities.AddRange((ArrivalCityArtworkCatalog.Load()?.cities ?? Array.Empty<ArrivalCityArtwork>())
                    .Where(city => city.airportCodes.Length > 0)
                    .Select(city => $"{city.airportCodes[0]} · {city.city}"));
            }
            if (availableCities.Count == 0) availableCities.Add("无目的地");
            if (!availableCities.Contains(previewCity)) previewCity = availableCities[0];
            var cityPicker = new PopupField<string>("预览到达城市", availableCities, availableCities.IndexOf(previewCity));
            cityPicker.RegisterValueChangedCallback(evt =>
            {
                previewCity = evt.newValue;
                RefreshPreview();
            });
            scroll.Add(cityPicker);
            status = new HelpBox("", HelpBoxMessageType.None);
            scroll.Add(status);
            scroll.Add(new Button(() => { AssetDatabase.SaveAssetIfDirty(layout); RefreshPreview(); })
                { text = "保存并刷新预览" });
            image = new Image { scaleMode = ScaleMode.ScaleToFit };
            image.style.height = 225;
            scroll.Add(image);
            var picker = new PopupField<string>("文字区域",
                new System.Collections.Generic.List<string> { "正面大联", "正面小联", "背面大联", "背面小联" },
                (int)region);
            picker.name = "ticketRegion";
            picker.RegisterValueChangedCallback(_ => { region = (TicketRegion)picker.index; BuildFields(); RefreshPreview(); });
            scroll.Add(picker);
            scroll.Add(new HelpBox("坐标从所选票联左下角起算。可输入固定文字，也可使用 {origin} 出发城市、{destination} 到达城市、{originCode}/{destinationCode} 机场代码、{passenger} 护照姓名、{date} 日期、{focus} 专注时长、{theme} 随机版名（EARTH / FLIGHT / PASSPORT / WINDOW）或 {id} 记录编号。中文留空时沿用默认文字。Font Size 是上限，过长的文字会自动缩小。", HelpBoxMessageType.Info));
            fields = new VisualElement();
            scroll.Add(fields);
            scroll.Bind(data);
            BuildFields();
            BuildMaskLayers();
            rootVisualElement.schedule.Execute(RefreshPreview);
        }

        void BuildMaskLayers()
        {
            maskLayerFields.Unbind();
            maskLayerFields.Clear();
            var array = data.FindProperty("maskLayers");
            for (int i = 0; i < array.arraySize; i++)
            {
                int index = i;
                var layer = array.GetArrayElementAtIndex(i);
                var foldout = new Foldout { text = $"第 {i + 1} 层", value = true };
                foldout.Add(new PropertyField(layer.FindPropertyRelative("name"), "层名称"));
                foldout.Add(new PropertyField(layer.FindPropertyRelative("visible"), "显示"));
                foldout.Add(new PropertyField(layer.FindPropertyRelative("mask"), "遮罩贴图"));
                foldout.Add(new PropertyField(layer.FindPropertyRelative("color"), "颜色及透明度"));
                foldout.Add(new PropertyField(layer.FindPropertyRelative("channel"), "遮罩通道"));
                foldout.Add(new PropertyField(layer.FindPropertyRelative("sides"), "作用面"));

                var actions = new VisualElement();
                actions.style.flexDirection = FlexDirection.Row;
                var up = new Button(() => EditMaskLayers(list => list.MoveArrayElement(index, index - 1))) { text = "上移" };
                var down = new Button(() => EditMaskLayers(list => list.MoveArrayElement(index, index + 1))) { text = "下移" };
                up.SetEnabled(i > 0);
                down.SetEnabled(i < array.arraySize - 1);
                actions.Add(up);
                actions.Add(down);
                actions.Add(new Button(() => EditMaskLayers(list => list.DeleteArrayElementAtIndex(index))) { text = "删除" });
                foldout.Add(actions);
                maskLayerFields.Add(foldout);
            }

            maskLayerFields.Add(new Button(() => EditMaskLayers(list =>
            {
                int index = list.arraySize;
                list.InsertArrayElementAtIndex(index);
                var layer = list.GetArrayElementAtIndex(index);
                layer.FindPropertyRelative("name").stringValue = $"Overlay {index + 1}";
                layer.FindPropertyRelative("visible").boolValue = true;
                layer.FindPropertyRelative("mask").objectReferenceValue = null;
                layer.FindPropertyRelative("color").colorValue = Color.white;
                layer.FindPropertyRelative("channel").enumValueIndex = (int)TicketMaskChannel.Red;
                layer.FindPropertyRelative("sides").enumValueIndex = (int)TicketMaskSides.Both;
            })) { text = "添加遮罩层" });
            maskLayerFields.Bind(data);
        }

        void EditMaskLayers(Action<SerializedProperty> edit)
        {
            data.UpdateIfRequiredOrScript();
            edit(data.FindProperty("maskLayers"));
            data.ApplyModifiedProperties();
            BuildMaskLayers();
            RefreshPreview();
        }

        void BuildFields()
        {
            fields.Unbind();
            fields.Clear();
            string property = region switch
            {
                TicketRegion.FrontMain => "frontMain",
                TicketRegion.FrontStub => "frontStub",
                TicketRegion.BackMain => "backMain",
                _ => "backStub"
            };
            if (TicketLayout.IsBack(region))
                fields.Add(new HelpBox("背面沿用正面同名字段的内容。可单独调整位置、字号、颜色和对齐。", HelpBoxMessageType.Info));
            fields.Add(new PropertyField(data.FindProperty(property), "文字列表"));
            fields.Bind(data);
        }

        void RefreshPreview()
        {
            if (image == null || layout == null) return;
            bool back = TicketLayout.IsBack(region);
            status.text = $"预览 · {(back ? "背面，分割线在 x=300" : "正面，分割线在 x=700")}";
            status.messageType = HelpBoxMessageType.None;
            string previewCode = previewCity?.Split('·')[0].Trim();
            var cityArt = back ? ArrivalCityArtworkCatalog.Load()?.Find(null, previewCode) : null;
            var factory = FindAnyObjectByType<PassportTicketTextureFactory>(FindObjectsInactive.Include);
            if (factory == null)
            {
                status.text = "打开包含机票系统的 Stage12 场景后可预览。";
                status.messageType = HelpBoxMessageType.Info;
                return;
            }

            string destinationRegion = factory.DestinationRegion(previewCode);
            if (!string.IsNullOrEmpty(destinationRegion)) status.text += $" · {destinationRegion}";

            var sample = new PassportTicketRecord
            {
                ticketId = "AM-0125", themeId = "classic", origin = "HND", destination = ArrivalCityArtworkCatalog.IsAirportCode(previewCode) ? previewCode : "CDG",
                issuedAtUtc = "2026-12-16T12:00:00Z", focusSeconds = 45 * 60
            };
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var next = factory.RenderLayoutPreview(layout, sample, back, scene, previewEdition);
                if (layout.ticketAlphaMask != null || (back && (layout.HasBackOverlay || (cityArt?.normal != null && layout.backReliefStrength > 0))))
                {
                    var artwork = next;
                    try { next = RenderSurfacePreview(layout, artwork, back, cityArt?.normal, cityArt?.alpha); }
                    finally { PassportTicketTextureFactory.Release(artwork); }
                }
                image.image = next;
                PassportTicketTextureFactory.Release(preview);
                preview = next;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        public static RenderTexture RenderSurfacePreview(TicketLayout template, RenderTexture artwork, bool back,
            Texture2D normal = null, Texture2D cityAlpha = null)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(1000, 436, 24, RenderTextureFormat.ARGB32);
            Material material = null;
            try
            {
                var paper = GameObject.CreatePrimitive(PrimitiveType.Quad);
                SceneManager.MoveGameObjectToScene(paper, scene);
                paper.transform.localScale = new Vector3(1, .436f, 1);
                material = new Material(Shader.Find("AirplaneMode/Passport Ticket Surface"));
                material.SetTexture(back ? "_BackMap" : "_BaseMap", artwork);
                material.SetFloat("_HasBackMap", back ? 1 : 0);
                template.BindBackRelief(material, normal, cityAlpha);
                template.BindTicketAlpha(material);
                paper.GetComponent<Renderer>().sharedMaterial = material;

                var cameraObject = new GameObject("TicketReliefCamera", typeof(Camera));
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.GetComponent<Camera>();
                camera.scene = scene;
                camera.enabled = false;
                camera.stereoTargetEye = StereoTargetEyeMask.None;
                camera.orthographic = true;
                camera.orthographicSize = .218f;
                camera.aspect = 1000f / 436f;
                Vector3 side = back ? Vector3.forward : Vector3.back;
                camera.transform.SetPositionAndRotation(side * 2, Quaternion.LookRotation(-side));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.04f, .05f, .06f, 1);
                camera.targetTexture = target;
                target.Create();
                camera.Render();
                camera.targetTexture = null;
                return target;
            }
            catch
            {
                PassportTicketTextureFactory.Release(target);
                throw;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                if (material != null) DestroyImmediate(material);
            }
        }

        void OnEnable() => Undo.undoRedoPerformed += RefreshMaskLayerUndo;

        void RefreshMaskLayerUndo()
        {
            if (maskLayerFields == null || data == null) return;
            data.Update();
            BuildMaskLayers();
            RefreshPreview();
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= RefreshMaskLayerUndo;
            PassportTicketTextureFactory.Release(preview);
        }
    }
}
