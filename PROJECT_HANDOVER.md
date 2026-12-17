# Airplane Mode XR 工程交接

更新：2026-12-15。本文件根据旧会话、当前文件与项目内验收记录整理。继续现有工程，不重新初始化。最新执行结果以“2026-12-15 Phase6 Batch12”一节为准，前文保留 Batch11 历史背景。

## 工程目标与现状

- 项目根目录：`D:\AmenUnityProject\AirplanemodeStudy`。Unity 6000.6.10f1、URP 17.6.0、PICO Integration SDK release_3.4.0、XR Hands 1.10.0、XRI 3.7.0。构建场景指向 `Assets/AirplaneMode/Scenes/Stage12_FlightSelectionUI.unity`。
- 产品面向 PICO 4 Ultra，是手势优先的 MR/VR 飞行自习室。主流程：房间和桌面确认 → 实体模型入口 → 选航班 → 模拟值机和前中后、左右选座 → 打印与扫描登机牌 → 舷窗或客舱专注及服务提醒 → 抵达、盖章、历史和收藏。航程和用户偏好本地持久化，恢复不得重复计数。机票不是真实航空凭证，不收集真实证件资料。
- 原需求在项目外《原始开发指令_保留版.md》和增量《Codex_模型交互版_完整补充指令.md》。后续用户更正优先。项目内以 `Docs/PassportV4/STATE.md`、`Docs/FlightSelection/STATE.md` 及最新批次报告为准；根目录 `DEVELOPMENT-RESUME.md` 开头阶段状态已过时。

## 已确认设计决策

- 护照、地球仪、行李箱、飞机和值机台为桌面主入口，UI 按需展开。保留用户已调的 Inspector、材质、W1 参数。选座仅分前中后与左右，决定机翼可见位置；倾斜不得摇晃 XR 相机。
- 航班涉及的机场优先，适合的日本数据用 PLATEAU，其余以 OSM 为主。运行时只读本地 Resources，没有 Cesium 在线回退。9×9 km 是机场周边范围，不是整座城市。后续每批新增十个不同城市，直接采 9×9 km；网络失败保留旧包，不误判为无数据。
- 晴天为主；雨雪低概率且互斥，可和倾斜同步，不弹天气提醒，不中断专注。最终倾斜上限 **10°**；早先 30° 已撤回。沿途名胜事件暂不执行。
- 天空、地景、雾、太阳和机翼光照仅作用窗外。实体打印票与护照 UI 票面共享动态纹理；城市插画有 City Artwork 接口，尚未批量生成。

## 已完成及当前文件核对

- Room Setup、航班选择、值机、出票、专注、抵达、Passport V4 历史与设置已有实现及 Editor 阶段记录，详见 `Docs/PassportV4/STATE.md`。历史 Editor 验证不等于 PICO 头显验收。
- Phase6 已接天空和云、W1 与机翼、天气、双轴轻微倾斜以及本地离线地景。Batch09 报告有 413 项逻辑断言、5000 次调度统计与 200 帧雨雪互斥验证。
- 最后完成的批次是 **Batch11**。当前实读 `Assets/AirplaneMode/Resources/OfflineCities/catalog.json`：76 个唯一机场，75 OSM、1 PLATEAU，全部 `radiusMetres=4500`；OSM 目录有 76 个 `.bytes` 文件。`Docs/PassportV4/Verification/Phase06-Batch11/Summary.json` 记录 76 个 9 km 区域、25 个本批补齐，506 航线、280 端点机场、274 城市，尚有 **204 个端点没有本地包**。本次未逐包重做 SHA 或 Unity 加载。
- Batch11 当前代码可见深绿连续底地、边缘溶解、高度雾、约 1100 m 低空飞越；端点约 120 m，巡航约 9500 m。`Window-Checks.json` 记录 565 帧 Editor Play；`Editor-Final-State.json` 记录当时 Play 停止、场景不脏、隔离存储关闭。报告：`Docs/PassportV4/Phase06-Batch11-Regions-Horizon-Storage.md`；截图：`Docs/PassportV4/Screenshots/Phase06/Batch11/`。本次未复测 Editor。
- Batch11 报告测得 Resources 离线城市源资源约 1.259 GB，其中 OSM 网格约 841.8 MB。这不是 APK 大小；旧 APK 早于此次扩区。

## 未完成、已知问题与最后一轮任务

1. **最后收到但未实施的功能请求**：2026-12-14 23:49、23:56（北京时间），用户两次要求夜间起落点建筑材质自发光，地面微弱自发光。原会话请求后没有执行记录。当前 `FlightWindowCityScenery.cs` 只通过 `nightTint` 调 `_BaseColor`；四个离线城市 Shader 的文本检索未见 emission 属性。下一步按起落点当地时间驱动，只作用窗外，涵盖 OSM、HND PLATEAU 与 NRT 试验材质，并保留用户参数；需要昼夜截图与隔离验证。不得称此任务完成。
2. Phase6 仍在进行，Batch11 待用户视觉验收。204 个端点缺地景。多数 OSM 仅建筑挤出网格与基础地表，没有摄影外墙、道路、DEM、照片地面；NRT 屋顶影像取色和墙色仍是试验。沿途名胜暂缓。
3. 全部 Resources 入包会显著增大 APK。分城市离线包、网格压缩或 LOD、扩区后的 Android 包大小尚未验证。没有 PICO 双目、性能、真实手势、Room Capture 或天气长期自然触发验收。旧 PICO SDK 与 Unity 6.6 兼容问题仍须设备验证。
4. 曾尝试 Cesium，但 Unity TLS 失败；后改为纯离线 OSM/PLATEAU 并移除运行包。OSM `.json`/`.bytes` 同名 Resources 键冲突已修复。Batch11 Console 文件记录最后增量无新错误，但有旧累计错误；本次未查实时 Console。
5. Passport V4 正式个人重置、设备验收、实体票头显外观和 RenderTexture 内存等限制，逐项见 `Docs/PassportV4/STATE.md`。

## 续接与核查边界

先确认当前 Editor 场景、Console、Play、测试路径和用户新调参数，再处理夜间地景自发光；之后依据 `SourceAssets/CityLibrary/BatchPolicy.json` 继续采集。关键入口为 `FlightWindowCityScenery.cs`、`FlightWindowAtmosphere.cs`、四个离线城市 Shader 和 Batch11 验证目录。恢复点在 `Docs/PassportV4/Restoration/Phase06-Batch11/`，不得覆盖后续用户参数。

本次只读检查旧会话、需求、项目配置、代码文本、数据目录与存档验证。当前沙箱无法在 D: 工程执行 Git 工作树查询，**未确认未提交改动**。未重新编译、Play、构建或头显测试；历史记录与本次核对已在上文区分。


## 2026-12-15 Phase6 Batch12：当前最新状态

- 夜间起落点建筑自发光与弱地面自发光已接入 `FlightWindowCityScenery.cs` 和四个离线城市 Shader。由 `FlightWindowAtmosphere` 按记录的航班 UTC 和经度计算 daylight，白天发光为零、巡航地景隐藏。NRT/HND 受控 Editor Play 截图和开关对照通过；修正取证脚本后的复验无新增 Console Error，旧脚本留下的144条 Error 仍在历史 Console，详见 Batch12 报告。Inspector 可调建筑/地面颜色与强度。未做真实航班时间自然触发、Android 或头显双目验收。
- 由76个机场包扩至 **100个**，新增24个不同城市的航班端点，每个均为九块3×3 km；100份原始XML与切片SHA、100份AMOC二进制、Unity Editor Resources逐包读取通过。航线仍506条/280端点/274城市，剩余180端点只有天空兜底。最新队列在 `SourceAssets/CityLibrary/ExpansionQueue-9000m.json`。
- 用户批准 2026-12-14 UTC 当日下载上限临时提高到2560 MiB；本批完成，未来 UTC 日默认1280 MiB。没有新APK，Resources网格原始体积约1.196 GB，并非安装包大小。
- 验收、参数、恢复点与限制详见 `Docs/PassportV4/Phase06-Batch12-NightEmission-100Airports.md`、`Verification/Phase06-Batch12/` 和 `Screenshots/Phase06/Batch12-Night/`。阶段6继续；下一步为用户视觉审核、未覆盖端点分批采集、Android/PICO性能及安装包体积评估。


## 2026-12-15 Phase6 Batch13：HND与城市外观

- HND新增100块GSI航空影像地面，已有地表Shader负责9×9 km边缘溶解；PLATEAU原浅色面片仍在，未全部具备同等材质级溶解。
- 99份OSM网格按本地渲染的OSM彩色地图坐标取色，NRT沿用GSI影像取色；100份AMCL侧车与网格SHA、Unity Resources读取通过。OSM地图色是制图样式，不是真实建筑照片色；HND PLATEAU保持原贴图。
- 墙面黑白窗户遮罩令夜间只在窗格增强；HND PLATEAU保持弱自发光（系数0.18）。Editor HND/CAN截图和运行检查通过，无新Console Error；Android/PICO待验收。
- 100个机场包对应99个城市；506参考航线中266条双端具备地景。完整列表与时间范围：`Docs/PassportV4/Phase06-Batch13-CityCoverage.md`；实现、限制和截图：`Docs/PassportV4/Phase06-Batch13-HndGround-MapColours-Windows.md`。

## 2026-12-15 Phase6 Batch14：当前最新状态

- 105机场／104城市已采齐9×9 km OSM；大阪ITM、KIX同一cityId。五个新增端点CTG/BOG/CUZ/LIM/UIO补齐原先三条两端无地景的航线。506条参考航线现在全部至少一端有包、273条双端有包；仍有175机场端点无包。
- 全部105机场具有OSM地图地面资源；103个普通OSM机场运行时使用地图地面，HND/NRT优先显示GSI航拍。HND地面发光额外系数0.2；参数位于场景 `04 · Runtime Systems & Code/Stage 06 · MR window` 的 `FlightWindowCityScenery`。HND PLATEAU prefab含92个渲染网格；用户正在Editor编辑场景，不能覆盖未保存更改。
- 旧暗日间截图由取证脚本强制太阳0和黑背景造成；已用正常白天太阳强度重新预览。窗外当前是高度雾与体积云，体积雾并未单独验收。航线时长范围30分钟至18小时15分钟，历史起飞UTC样本2026-12-05 16:10至2026-12-07 22:55，不是持续有效班期。
- 完整报告 `Docs/PassportV4/Phase06-Batch14-GroundCoverage-FiveRoutes.md`、城市清单 `Docs/PassportV4/Phase06-Batch14-CityCoverage.md`。未经用户审核，不删缺失城市或航线，不设置GitHub远端。

### 2026-12-15 · Phase6批次15：CAN清理、K2溶解与地标试验
- HND Prefab已删除 PLATEAU local mesh 1/7；CAN机场、城市及4条航线和全部CAN离线资源已删除。现有502参考航线、104机场包、103城市；269条双端有地景、233条仅单端有。
- 剩余104个OSM地面材质统一降低底色亮度；K2八材质已改用下半身溶解Shader，SpatialMenuItem Inspector可调Kiosk Dissolve Height（默认0.35米）。未做Play/头显视觉验收。
- 埃菲尔铁塔按OSM way 5013364高度330米及约174×175米轮廓生成独立粗略预览图，未并入CDG区域。
- 当前Stage12主场景仍未保存、未切换或进入Play；未连接GitHub。详见 Docs/PassportV4/Phase06-Batch15-CAN-K2-Landmark.md。


### 2026-12-15 · Phase6批次16：Stage12层级与双端航线
- 用户允许保留未保存编辑并保存主场景。Stage12已整理为 Lighting、XrOrigin、Models、Ui、Systems 五根节点，30个直属对象和扫描器、K2等关键对象改简洁 PascalCase。运行时和编辑器的名称查找已同步，命名约定写入 AGENTS.md。
- 运行时航班库仅保留269条双端有本地地景航线，104机场/103城市；删233条单端航线。flight-scope SHA与采集队列同步，旧本机持久化506条缓存保留但打开时拒绝并回退随包269条，Editor已验证。
- 扫描器GateScanner和GateStatusCanvas已从现有Stage12对象实拍；埃菲尔铁塔采集OSM way 5013364轮廓/高度330m与z16周边地图，独立机窗高度相机截图。无自建铁塔模型，通用挤出为实体，尚未接入W1运行时。详见 Docs/PassportV4/Phase06-Batch16-Hierarchy-Routes-Eiffel.md。


### 2026-12-15 · Phase6批次17：机票撕拉与底图说明
- Stage12 已删 AirplaneMenuItem、AirplaneHoverLabel、Airplane 桌面足迹以及 GateScanner、GateStatusCanvas；菜单现为护照、地球仪、收藏箱、值机台四项。旧机票扫描引用已清空，出票后以撕完小票联作为进入自习的条件。`scanned` 字段沿用以兼容既有专注状态机，其语义现为“已完整撕开”。
- BoardingPass 票面拆为 75% 大联、25% 小联，虚线分隔；TicketTearInteract 支持鼠标和 XR 手指捏取从上至下逐步推进。撕完隐藏小联，调用 CabinExperienceController.TryEnter；大联跟随客舱锚点。收藏预览、贴纸和实物均裁切为大联。快速虚拟票和恢复流程仍沿用原逻辑。
- K2SelfCheckInKiosk 已挂 KioskLowerDissolve，全部使用溶解 Shader 的渲染器共享从机台整体最低点起算的世界高度阈值，Inspector 默认 0.52 米；原 SpatialMenuItem 每材质阈值代码已撤除。
- 相机核验：仅 VrXrOrigin/Main Camera 处于启用且活动状态；PicoXrOrigin/Tracked XR Camera 和 EditorPreviewCamera 不活动，Flight window sky camera 组件禁用，未发现双主相机冲突。
- OSMGroundTiles 共 104 张，均为离线 OSM 彩色矢量地图样式；HND/NRT 另有 GSI 航拍并在运行时优先显示。104 张总览与原图包交付于本会话 outputs。若要全部城市统一真实航拍，需先确定许可允许离线缓存与分发的全球影像源；矢量地图调色不能变成真实航拍。
- Unity 6000.6.10f1 Editor 编译零错误，Stage12 场景引用检查通过，Console 本批无新增 Error。尚未在 Play 模式或 PICO 头显验证撕拉手势、票面朝向和过渡视觉；应优先做交互验收。未连接 GitHub。

### 2026-12-15 · Phase6批次18：拖拽撕票、GSI核验与机台平切
- `TicketTearInteract` 改为抓住小联后按相对机票的拖动位移推进撕裂，允许从小联任意位置抓起；捏合仅作为抓取状态，位移才决定进度。手部数据沿用工程已用的 PICO `PXR_HandSubSystem` 所提供 `XRHandSubsystem` 的 IndexTip/ThumbTip 位姿，与 `HandPinchInteract` 一致。鼠标亦可拖动。未做 PICO 实机测试。
- 小联完全撕开时复制小联网格为临时 `TicketStubDissolveFx`，以 `Ticket Stub Dissolve` Shader 在 0.42 秒内溶解，随后删除该临时物体及材质、网格，并删除原小联的运行时物体；下次出票重建小联，大联保留。修正小联、碰撞体、虚线与原大联 90° 平面的对齐，并将大联抓取 Collider 调整到机票平面。
- K2 Shader 已移除随机噪声和软边宽度，仅按统一世界高度 `clip(worldY - threshold)` 硬切，形成平直切面；高度仍由 `KioskLowerDissolve.dissolveHeightMetres` 控制。
- GSI 官方地理院瓦片目录确认 `seamlessphoto` 高分辨率 14–18 级范围是日本；9–13 级是日本 Landsat8，2–8 级为世界卫星马赛克，不能当作所有海外机场的高分辨率航拍统一来源。该项位于官方目录第2类“注明来源即可使用”；使用时仍需按瓦片备注附加具体来源，且加工图标记加工。见 `Docs/PassportV4/Phase06-Batch18-Ticket-Gsi-Cut.md`。
- 以 Stage12 实际票面网格离屏渲染未撕、半撕、完成三状态截图，票面文本使用独立示例纹理，几何和虚线来自场景对象。场景未因截图而变脏。Unity Editor 0 编译错误、0 Shader 错误；Play 模式输入和 PICO 头显效果未验收。

### 2026-12-15 · 机票两联与官方正射影像样区
- 机票票面改为 1000×436；700×436 大联与 300×436 小联，分隔线 x=700。两联独立运行时材质及 `_AlphaMask`，文字先渲染到同一 RenderTexture 后由各联 UV 裁切，随小联细分网格弯折。小联 24×8 网格从上往下逐行剥离；半撕时两联仍完整；撕完小联先溶解再删除。示例离屏截图见本会话 TicketFull 1/2/3；Play/PICO 实机拖拽仍待验收。本轮补齐了溶解阶段对小联透明度遮罩和不透明度的继承。
- 官方影像源已核验 FR IGN/GeoPF、NL PDOK、ES IGN PNOA、CH swisstopo、CZ ČÚZK 的服务图层；USGS NAIP 服务探测成功但 REST 返回 504。CDG、AMS、MAD、ZRH、PRG 五个机场样区已取得官方正射影像并叠加 OSM 建筑轮廓，证明样区基本平面对齐，尚未完成整片 9×9 km、许可核对或 Unity 运行时替换。详见 `Docs/PassportV4/Phase06-Official-Ortho-Source-Audit.md`。
- 当前 `ExpansionQueue-9000m.json` 实读 104 机场、**55** 国家/地区代码；上一轮摘要记作 63 有误。现有 104 份 OSM 地图样式底图仍保留；国外官方航拍没有导入 Resources。
- `Visible printer slot` 是旧机台红色可见装饰狭缝；真正 `printerSlot` 引用 `Ticket slot`。当前世界坐标分别约 (-0.72,0.05,1.17) 与 (-0.63,0.56,1.07)，未对齐；尚未移动或删除，以免在 K2 模型槽口未经视觉核验时误改。

### 2026-12-15 · 机票三维折叠与六机场官方航拍接入
- `TicketTearInteract` 已将小联的半撕形态从面内顶点拉伸改为沿动态斜折线的两块刚性票面旋转：保留原始 UV 和面内长度，折线以上绕三维轴转动，半撕时两联仍完整。用户拖拽驱动进度不变。新的离屏侧视示例为本会话 `TicketFoldSide-2-Half.png`；仍需 Play/PICO 手部实际验证。
- Stage12 当前场景的旧装饰物 `Visible printer slot` 已删除并保存；旧 `BuildStage05.cs` 的生成语句也已移除。逻辑出票锚点 `Ticket slot` 保留。
- 已核验法国 BD ORTHO 的 Licence Ouverte、荷兰 PDOK 影像的 CC BY 4.0/Beeldmateriaal.nl 署名、西班牙 PNOA WMS 的 CC BY 4.0、瑞士 swisstopo 的可分发与署名条款。按现有 ENU 中心采集 CDG/BVA/AMS/EIN/MAD/ZRH 六个机场，每城 3×3 块、完整 9×9 km、1024² JPEG；54块 SHA 全通过并导入 `Resources/OfflineCities/Appearance/OfficialOrtho`，catalog 的 `groundResource` 和署名已更新。Unity Editor 六 prefab/54 Renderer 加载及包围盒 ±4500 m 通过。完整来源、许可、坐标方法、未覆盖范围见 `Docs/PassportV4/Phase06-Official-Ortho-Source-Audit.md`。
- BCN 已采 9 块但 PNOA 两块海域有大片白色无数据，因此未导入，继续使用 OSM 地图底图。捷克 PRG 只核实了服务和样区，未证明离线再分发权，未导入。其余国家/地区也未批量采集；目前 104 机场中 8 个使用航拍（原 HND/NRT + 新6），96个仍用 OSM 地图样式。
- 本轮 Unity 编译和相关 Shader 检查零错误，Console 无新增 Error；旧 TMP 字形警告持续。Play、Android/PICO 视觉与性能尚未验收，影像入包体积未测。

### 2026-12-16 · 104机场摄影底图全部覆盖
- 用户查看 PVG Sentinel-2 10米样例后明确同意继续；缺少可离线分发航拍的地区采用官方 Sentinel-2 L2A 真彩色卫星回退。
- 当前 104 机场、103 城市标签、55 国家/地区代码：8 个航拍（原 HND/NRT GSI + CDG/BVA/AMS/EIN/MAD/ZRH），96 个 Sentinel-2 卫星；`catalog.json` 已无 OSMGround 地图回退引用。BCN 已用卫星补齐此前海域白块。
- 新增工具 `Tools/CityLibrary/acquire_sentinel_ground.py`：STAC 查找、按 HTTP Range 读取实际相交 COG 瓦片、读取 SCL 排除云/影/雪/无数据、相邻 MGRS 场景和多日期补齐、UTM→机场本地 ENU / Mercator UV 重投影；可复用缓存与 SHA。使用 bundled Python 的 numpy/Pillow，没有安装依赖。卫星影像实际日期 2024-01-06 至 2026-12-13，单区 1–11 个场景，可能有季节色差和少量分类漏检薄云。
- `BuildOfficialOrtho.cs` 已支持按完整 manifest 自动导入与跳过既有接入区域，NPOT卫星纹理保持实际分辨率。102 个本轮/上一轮新接入区域共918块，源与入包SHA、中心、9×9km边界通过；HND/NRT原221块GSI保持。`VerifyImageryResources.cs` 在当前Editor逐包读取104个ground prefab、1139个Renderer通过，全部使用原边缘溶解Shader。
- Copernicus官方法律声明明确允许复制/分发/加工/组合，原文保存 `SourceAssets/CityLibrary/OfficialOrtho/Licenses/` 并打包 `Resources/OfflineCities/ImageryLicenses.txt`。每区日期、来源、许可与署名保存在 manifest、Resources `ImageryCoverage.json` 与 `Docs/PassportV4/Phase06-Global-Imagery-Coverage.md`。原始HTTP缓存放SourceAssets，不进入Resources。
- 与摄影导入前catalog备份对比，104条目除groundResource和attribution外完全相同；建筑、颜色侧车、航班数据未改。卫星JPEG源66,214,615字节，六个新航拍加卫星共81,450,717字节；不代表APK增量。
- 取证：`Docs/PassportV4/Verification/GlobalImagery/UnityResources.json`；本会话 `outputs/PVG-Satellite-Unity-Alignment.png` 是独立PreviewScene的真实OSM网格+卫星地面离屏图，5张Global-Ground-Gallery覆盖全部104机场。
- Editor资源/Shader检查完成；没有进入Play、Android构建或PICO验收。本轮Console出现1条Unity Inspector已销毁UI.Image引用异常（ObjectPreview/PropertyEditor堆栈），无导入器或地景堆栈。未保存或切换用户主场景，未连接GitHub。


### 2026-12-16 · UI保护、四角半径、IconPark与104机场日夜取证
- Normal_65支持独立TL/TR/BR/BL圆角，均初始化原值0.075；旧属性无变，GPU旧效果像素差0，四角独立象限测试通过。
- 保留原1302个RectTransform和489个TMP文字样式；IconPark官网32个本地PNG、SVG源与Apache-2.0许可已保存，独立40个图标绑定及TMP行内图片，程序图标也用PNG。当前enabled文本无emoji。
- 清除已删UI引用与legacyPages/closeHudButton代码依赖，Rescan直接走现有房间设置；当前主场景missing refs=0，Inspector缓存已刷新，后续无新增该Image异常。不要重建已删UI。
- HND90个PLATEAU材质改程序化窗户遮罩发光，原贴图与用户弱发光倍率保留；NRT屋顶不发光。不是照片语义识别，真实窗户对齐和设备观感仍需验收。
- 104机场×日夜=208张W1低空Editor离屏图，1100m/俯视22度，已核对尺寸、SHA和日夜差异。当前Console 0 Error/39 Warning，编译通过；未Play/PICO/Android验收。
- 详情Docs/FlightSelection/UI-City-Delivery-2026-12-16.md；导航Docs/FlightSelection/Current-UI-Navigation.md；核验Docs/PassportV4/Verification/GlobalDayNight/Final-Verification.json。图像与zip在当前会话outputs；重新生成工具Tools/CityLibrary/CaptureAirportWindows.cs。
- 主场景图标修改已保存到磁盘，最终现场dirty=true，保留未保存状态，未强制再保存；未连接GitHub。地点模式match duration不改变focusMinutes，EditTime隐藏是现有局限。


### 2026-12-16 · GIS 建筑取色、反面舷窗与玻璃浮雕

- 104 个机场的 OSM 建筑基础色已迁移到实际地面航拍或卫星底图。按机场本地坐标从每个建筑较大屋顶三角形内取最多五点，选取亮度居中的实际 RGB，墙身和屋顶共享这个基础色。由 8 个航拍源和 96 个 10 米 Sentinel‑2 底图区域提供颜色。覆盖边界之外的建筑取最近边界像素。垂直影像会混合低分辨率小建筑与周围地面，不能给出真实立面颜色。HND 的 PLATEAU 原照片贴图仍用在 PLATEAU 网格上，新增 GIS 取色覆盖 HND 的 OSM 补充网格。
- Tools/CityLibrary/bake_gis_building_colours.py 可按当地影像 manifest 重新生成颜色数据。104 份 AMCL 与原 AMOC 网格 SHA、顺序和顶点数均核对通过，共 2,154,375 个建筑对象、102,978,117 个顶点。颜色数据报告在 Docs/PassportV4/Verification/GisColorReverseWindow/BuildingColours.json。采样基础 RGB 与材质旧的基础着色分开，日夜 tint、窗户遮罩和光照照常工作。
- 舷窗截图采用 W1 窗框反面。CaptureAirportWindows.cs 已改变窗框相机朝向和孔洞 U 坐标保持地景方位，给反面单独设置预览光。ACC、HND、NRT、PVG 已重新渲染日夜样例。主场景和运行时相机未编辑。
- 已有 Arrival glass/CityImage 通过原材质引用使用 AirplaneMode/Arrival Glass Relief。材质在 Assets/AirplaneMode/Materials/ArrivalCityPaintings/ArrivalCityPaintings.mat。Diffuse 与 Normal 沿用用户的阿克拉图，新增由原图 A 通道导出的 AccraReliefAlpha，三图使用相同的 UV 和尺寸。World Space Canvas 的 Image 保持 Simple、Sprite 留空，材质读取整张图片。若用 Quad，采用完整 0–1 UV 并让透明层排在底板前。Opacity 调透明度，Relief strength 调法线，View-dependent image shift 调视差，Highlight strength 调高光。实现是片元光照和轻微视差的浅浮雕观感，轮廓仍为平面。Editor 正面和斜角 Image 预览、Shader 检查通过。PICO 实机尚未验收。

### 机票双面版式编辑

- Unity 菜单 Tools > Airplane Mode > Ticket Layout 打开票面编辑器。资源为 Assets/AirplaneMode/Resources/TicketLayout.asset。正反底图各 1000 × 436，正面在 x=700 分界，背面以正常阅读方向排版并在 x=300 分界。Shader 按面和 UV 取用贴图，保留原两联网格。
- 每区可增删文字框，调整内容、中文、局部坐标和尺寸、字号上限、主题墨色或自定义颜色及对齐。可用动态字段见工具。出票和收藏实物共用双面渲染，小联溶解继承背面。收藏缩略图仍使用大联正面。用户底图待提供，当前使用默认票纸与字段示例。
- Editor 已验证正反两面、四色测试底图对应、文字未镜像、Shader 支持以及 C# 编译。当前未做 PICO 实机或完整手势验证。

### 当前运行场景

- 当前开发、Editor Play 和 Android/PICO 构建统一使用 Assets/AirplaneMode/Scenes/Stage12_FlightSelectionUI.unity。Build Profiles 的 Scene List 仅启用这一项，Build Index 0。Stage12 保留原 GUID 和内容。
- 已从项目移除 Stage01–11 的 12 个历史阶段场景（Stage09 有两个）。24 份原始文件（.unity 和 .meta）及 SHA256 清单在本会话 outputs/Retired-Stage01-to-11-Scenes.zip。需要重跑旧阶段的 Editor 构建工具时，从 ZIP 恢复相应场景与 .meta 到原路径。项目内 Samples 和 _Recovery 目录未调整。

### 到达城市贴图与收藏箱、地球仪 PBR

- 到达卡 CityImage 以到达记录的城市名或机场代码选择 Diffuse、Normal、Alpha，使用 ArrivalCityPaintings 的每实例材质。缺任一张时隐藏 Image，继续航程页也隐藏。当前三套为 Accra（ACC）、Addis Ababa（ADD）、Auckland（AKL）。往 Assets/AirplaneMode/Textures/ArrivalPainting/<城市名>/ 添加各一张 *_diffuse、*_normal、*_alpha 图后资源目录自动刷新，也可用 Tools > Airplane Mode > Refresh Arrival City Artwork。
- 实物机票和收藏票背面以同一目录的城市 Normal 渲染。从整个背面的左下角对齐，等比铺到436的票高。4:3图对应宽581.33，背面小联在左、x=300为撕线，两联UV保持，溶解沿用同一票面材质。缺图时关闭背面法线。Ticket Layout 可切换预览城市，原强度1.227保留。
- Stage12 收藏箱和地球仪使用独立的六份 URP Lit 材质，位于 Assets/AirplaneMode/Materials/PropPbr。候选源为 ambientCG Metal012、Metal051A、Plastic001、Rubber004、Metal034，CC0。颜色、NormalGL 与 Metallic/光滑度文件和来源清单位于 Textures/PropPbr。塑料颜色降低划痕对比，黄色金属降低饱和度。地球球面 NASA 贴图保留。
- Editor 已验证55个Renderer的新绑定、三城市切换、无图城市隐藏、票面起点和等比例以及 Shader 编译。独立预览在本会话 outputs，尚未做PICO实机验收。

### 到达贴图目录改用 IATA 代码

- ArrivalPainting 的子目录按实际航班机场代码查找，例如 ACC、ADD、AKL、AMS、ARN、AUH。已有机场代码时只按此代码匹配，KIX 与 ITM 分开。文件后缀仍是 _diffuse、_normal、_alpha，大小写均可。
- 已按当前269条航线的104个端点准备目录，六套贴图已读取，空目录不进入贴图索引。Tools > Airplane Mode > Create Arrival Airport Folders 可在机场库扩展后补建目录。代码与城市清单见本会话 outputs/ArrivalPainting-Airport-Folders.csv。

### 机票三层遮罩

- Ticket Layout 支持区域着色遮罩和整票透明度遮罩。两图以1000×436为坐标，并可选灰度红通道或PNG Alpha。区域图在正反阅读坐标分别取样，着色在动态文字下。默认 Asia 红、Europe 蓝、Africa 黄、North America 绿、South America 橙、Oceania 紫，各色可改。机场到大洲沿用航线机场目录。整票透明遮罩按正面绘制，背面自动与实体正面的缺口对齐。
- 背面城市浮雕取 ArrivalPainting/<IATA>/ 同目录的 _normal 和 _alpha，按现有左下角原比例等高UV采样。此遮罩只衰减法线，缺 Alpha 时使用完整法线，缺 Normal 时关闭。整票透明度、两联各自Alpha与小联溶解同时生效。
- 已用测试图验证顶端20px双色区、正反同一物理缺口、城市Alpha黑白区和六洲查询。项目默认两个整票图槽为空，等待用户提供正式图。

### 值机出票姿态和世界提示

- Stage12 实物登机牌使用托盘朝向，正面朝上沿出票轴滑出，起点比口中心向内移半张票深度。实际大联 Mesh 和小联网格朝向已配齐；左右仍126/54 mm、7:3。
- 出票完成后，TicketPickupHint 在票的世界Y上方7.5 cm面向相机，提示抓票。鼠标/手部成功抓主联或小联后切到撕下小联开始专注；提示随票移动，完成或取消后隐藏。英文单行、中文跟随 Passport 语言。
- 使用 Stage12 K2 模型、出票锚点、实际机票材料在 Editor 取证三状态，当前正式票面与遮罩已用于样例。PICO 手势尚未验收。先前测试图黑角是测试用的透明缺口露出深色取证背景。
