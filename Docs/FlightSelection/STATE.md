# 航班选择重构状态

更新：2026-12-04。当前阶段：**阶段 2 Editor 实现与回归已收尾，等待用户截图验收；阶段 3 已批准并进行中。**

## 阶段 1 完成项

- 基线提交 `37fa431`，工程源文件、Assets、Packages、ProjectSettings、SourceAssets 和 Documentation 已纳入本地 Git；Library、Temp、Logs、builds 等不纳入。Git LFS 在当前沙箱中无法启动过滤进程，本次采用普通 Git。恢复基线：`git switch --detach 37fa431`，请在单独工作副本中执行，避免覆盖当前工程/用户更改。
- 新增 `RouteRecord`、`CityRecord`、`AirportRecord`、`RouteCatalogData` 和 `RouteRepository`。严格检查机场城市映射、来源、检索时间、时长口径、有效期、演示数据标志。`demoSynthetic` 只允许演示目录；当前数据配置资产的 `enableDemoInEditor=false`，Player 构建始终不接受演示数据。
- 新增纯函数 `FlightMatcher.Recommend`：按出发城市过滤、同目的城市多机场去重、默认 `epsilon=min(0.1T,15)`、`abs(D-T)` 与 routeId 排序、最多 3 条；无近似结果时优先较长航程并加入一条较短候选。参考 D 不改写。
- 新增纯函数 `JourneyProgressMath`：Focus Flight 近似适配、部分航程、提前抵达后继续专注、恢复时锁定模拟目标。仅累计调用方提供的有效专注秒数；抵达事件与本次专注完成独立。
- 新增 `JourneyStoreV2` 的**独立侧车文件**契约：多个未完成航程、完整航线快照、固定模拟目标、累计专注、舱内偏好、lastArrival/homeAirport。首次读旧 v1 时先创建字节一致的 `.pre-v2-backup`，旧文件仍保留，v2 使用 `.tmp/.bak` 恢复；v2 损坏时不会用空档覆盖。迁移后的旧 active 因缺可信 D 标记 `needsRouteResolution=true`，不能直接续飞，须阶段 4 解析。
- 新数据配置资产在 `Assets/AirplaneMode/Data/FlightSelection/FlightSelectionDataSettings.asset`。演示数据源仅供 Editor 开发和测试；**没有已验证的生产航线数据**。

## 测试结果

Unity 6000.6.10f1 Editor 编译成功，`script recompile_status` 为 `completed, failed=false`。13 个 EditMode 测试全部 Passed，测试类 `AirplaneMode.FlightSelection.Tests.FlightSelectionStage01Tests`，覆盖：D=65/T=15、60、90；容差边界；同城多机场；无数据；演示数据门禁；过期源；多未完成航程迁移；v1 原文备份；v2 损坏保护；只在持久化抵达后更新落地城市；恢复不计离线时间。测试仅在临时目录创建档案，**未读取或修改用户实际 persistentDataPath**。

复现：打开本工程，运行 Unity Test Runner 的 `AirplaneMode.FlightSelection.Tests` EditMode 组，或 `unity command test run --mode editor --filter AirplaneMode.FlightSelection.Tests --filter-type testName --project-path D:\AmenUnityProject\AirplanemodeStudy`。

## 数据来源与 Inspector 参数

- `Assets/AirplaneMode/Data/FlightSelection/Fixtures/demo-routes.json` 的五条路线为 **人工合成测试 fixture**，`demoData=true`、`durationType=demoSynthetic`、`sourceUrlOrDatasetId=fixture:stage01`；65 分钟 SIN→KUL 等数值不能作为真实时刻表。现有 `Assets/AirplaneMode/Data/Stage03/routes.json` 原封保留，旧 URL、D 和时效未逐项核实，不接入新 Repository。真实数据接入与核验属于阶段 4。
- `FlightSelectionDataSettings.asset`：`routeCatalog=demo-routes.json`，`enableDemoInEditor=false`，`cacheFileName=flight-routes-v2.json`；focus min/default/max 为 5/25/720 分；tolerance ratio/cap 为 0.1/15 分；candidateCount 为 3。该资产目前没有挂到现有运行时 UI，阶段 2/4 接线。因源数据是演示数据且门禁关闭，当前新 Repository 不会给生产推荐结果。
- `JourneyStoreV2` 计划路径为 `Application.persistentDataPath/airplane-mode/journeys-v2.json`，旧路径 `.../flight-archive-v1.json`。目前新 store 尚未由旧 `FlightArchiveController` 调用，故本阶段**不会在真实应用启动时迁移任何用户档案**。

## 阶段截图和限制

- `Screenshots/Stage01/Baseline_UI_Editor.png`：阶段 1 Play Mode 的**既有 Room Setup UI 基线**，未新增新 UI；运行帧数经 `Time.frameCount` changed 验证。图中 Room Setup 与旧“继续航程”面板重叠，是现有布局问题，留待独立 UI/Room Setup 环节处理。
- `Screenshots/Stage01/Baseline_Spatial_Editor.png`：阶段 1 Scene View 空间基线。二者均为 Editor，不是真机截图。
- Inspector 配置资产已生成且 YAML 参数可核查；使用 `capture editor_window --window Inspector` 时 Unity Editor 在 `D3D12CommandList::MarkResourceAccess → D3D12Texture::AccessTexture → GrabIntoRenderTexture` 发生原生崩溃，Inspector PNG **未生成**。13 个测试与编译发生在崩溃前，不将截图失败写成成功。`Logs/Editor.log` 末尾记录了原生栈。当前 Editor 进程已退出。
- 没有 PICO 模拟器或真机验收，也没有构建 APK。未导入昼夜天空参考。

## Git 变更和后续

阶段 1 提交 `31c87fc`，新增目录：`Assets/AirplaneMode/Scripts/FlightSelection/`、`Assets/AirplaneMode/Data/FlightSelection/`、`Assets/AirplaneMode/Tests/EditMode/`、`Docs/FlightSelection/`。现有 Stage11 场景在 Unity 编译/Play Mode 后出现独立的 Canvas/RectTransform 序列化差异，两个现有材质的运行时 `_Progress` 值也与基线不同；这些都未作为阶段 1 功能修改，不纳入本阶段提交，也不回滚用户可能已有的编辑。其他未跟踪的既有工程说明/工具文件同样未纳入阶段 1 提交。

**下一步须经用户批准阶段 2**：六个独立 UI Prefab、FlightSelectionRoot、状态机、A/B/B2/C/D 布局及逐页截图。阶段 4 前不把演示路线写成真实航班。用户批准的 [DayNightSkybox](https://github.com/Parrot222/DayNightSkybox) URP 参考实验排在独立飞机窗环节，不在阶段 1 引入。

## 阶段 2 进行中检查点（2026-12-05）

用户已批准阶段 2。当前不是阶段验收完成，尚不得进入阶段 3。

已生成 Stage12_FlightSelectionUI.unity 和 Prefabs/FlightSelection 下六个独立 Prefab；新增 FlightSelectionPanelController。新 UI 使用现有共享玻璃材质，已将六个 Prefab 的旧 Text 转为 TextMeshProUGUI；导入现有 uGUI 包附带 TMP Essential Resources，新增 FlightSelectionSDF.asset。转换代码编译通过，实画面文字比旧 Text 清晰。新增 UI01_SDF_Editor.png 和 Layout_B_SDF_Editor.png，仅为开发中 Editor 证据。

新增启动逻辑已在上一轮 Play Mode 验证：有旧未完成航程时 resume=True/arrival=True/room=False；在临时副本终止时 terminated=True/backup=True/v1Active=False；临时房间确认后 directModels=True，护照重新设置后 reopenedSetup=True。旧搜索面板 Start 清除选择导致恢复失败，已将恢复延至初始化后下一帧，同时在首帧以有效待恢复存档抑制 Room Setup。RoomSetupProgressStore 暂以同源、桌面/地板中心和尺寸容差匹配旧确认，尚不是可靠空间锚点 ID 匹配；设备持久定位须后续 Room Setup 环节验证。

尚需完成并验证：目录两列国家分组、国家全名/搜索、空大洲、出发地历史入口、目录滚动位置恢复、确认页分态与进度、Destination Edit 时间流程、动画/减少动效、面板抓取与 XR 输入、全部独立面板和 A/B/B2/C/D 截图、Inspector 参数证据和测试。当前图标中有缺失字形，需改用专用图形而不能显示方框；UI01 恢复卡片位置需要调整；第三条推荐卡片需检查滚动可达性。当前生成器 Build 方法中的 sdfFont 初始化也需整理，UpgradeText 已能转换现有 Prefab。直接修改 draft 不会自动重新匹配，验证应走按钮事件或增加统一草稿更新方法。

本轮测试结束已退出 Play Mode。阶段 2 未提交，现有 Stage11、材质用户调整不得回滚。继续时先查当前场景和 Git 状态，保留以上未完成项，不将开发截图当作验收通过。

### 阶段 2 后续进展（2026-12-05）
目录改为国家全名分组、两列城市卡片，城市名与机场代码分两行并限制文本矩形；无可用目的地的大洲按钮禁用。目的地模式修改时间保留选中路线；EditTime 复用 UI02 数字键盘。确认页按 Focus/Destination/Resume 调整标题、时间控件与预估进度，Focus 不重复快捷时间。代码编译通过。实际 UI 事件验证：DestinationButton → Destination，目录城市数 3；点击 City KUL_CITY → DEMO-SIN-KUL-65，确认面板激活；ReferenceTime=65 min，90 分钟预计进度=100%。六个独立面板相机渲染位于 Screenshots/Stage02/*_Independent_Editor.png，仅为 Editor 开发证据，尚不代表阶段验收完成。
仍需：专用图标替代临时箭头/符号、目录与推荐滚动状态恢复、出发地历史入口、动画和减少动效、XR 抓取/输入检查、完整 A/B/B2/C/D 空间截图、Inspector 证据和最终回归。当前 UI05 开始按钮仍按阶段约束禁用，真实数据与值机联动在阶段 4。阶段 2 继续进行中，不进入阶段 3。

### 阶段 2 本轮检查点
新增目录滚动位置字典及推荐列表滚动回退；出发地快捷入口读取实际历史与用户选择的 Home City，无记录不伪造。六个 Prefab 已绑定 FlightSelectionPanelMotion，默认 .2 秒淡入，支持 reducedMotion 立即切换。实际 UI 按钮回归脚本 Stage02Regression 已通过：B/B2 页面互斥、205 分钟、60 分钟推荐、选线与确认返回、目的地改时间保留路线、空大洲和关闭。
已生成并查看 Layout_A/B/B2/C/D_Editor.png；截图发现旧恢复面板残留及恢复参考时长串用新路线，已修复并在最终代码重新回归、重拍布局。恢复页旧 v1 档案缺可信 D，明确显示 Pending verification，阶段 4 解析前不得冒用演示 D。
仍未完成：专用图标、退出淡出/轻位移、XR 输入和面板抓放完整接线验证、Inspector 参数证据、首次 Home Airport 完整引导与状态参数集中、最终独立截图的全部复查。阶段 2 尚未完成，不申请阶段 3。验证脚本在 C:/Users/amen/Documents/Codex/Stage02Regression.cs、Stage02Evidence.cs、Stage02Layouts.cs；继续时保留现有用户参数和未提交变更。

## 阶段 3 已进入，开发中（2026-12-05）
用户授权“持续推进到阶段3”。阶段 2 尚有未闭环验收项；本次授权允许开始阶段 3 实现，但不据此把阶段 2 记为全部通过。
新增 IGlobeAdapter/FlightSelectionGlobeAdapter、GlobeGeometry 及三个 EditMode 测试。适配器已绑定 Stage12 地球：城市标签、背面剔除、候选点击过滤、目录/卡片选择事件到地球定位、地球城市到共享 draft/确认页、65 点大圆弧、固定球体范围、逻辑 Global/Regional/City 滞回、鼠标拖动/滚轮及现有 HandPinchInteract 的旋转/双手缩放桥接。保留原地球材质参数。
验证：原 13 项 EditMode 测试 Passed；新增 DateLineAndAntipodesRemainFinite、RouteEndpointsStayOnAirportSurface、ZoomHysteresisDoesNotFlicker 全 Passed。Play Mode：ChooseGlobeCity(KUL_CITY) 得 source=globe, route=DEMO-SIN-KUL-65, confirm=True；logicalZoom=2.5, Detail=City, globe localScale=(1,1,1), routePoints=65, cityLabels=5。仅 Editor 与合成 fixture，未验收头显手势/双目/性能。
尚缺：Natural Earth 国界/大洲与国家语义标签、局部地理放大呈现、标签重叠消除、完整候选/当前飞机语义交互、城市/国家搜索滚动定位、UI 命中及双手缩放互斥的实际验证、Global/Regional/City 独立截图全审查。当前没有 mini aircraft 的阶段3新实现，不将线采样当成完整飞机演示。阶段 2 的专用图标/首次 Home Airport 引导/面板抓放/退出动效与 Inspector 证据仍须完成。阶段 3 尚未完成，不进入阶段 4。

## 阶段 2 验收证据补充与城市标签朝向修正
阶段 2 已新增首次 Home Airport 选择、非法 4 分钟输入禁用、5/720 分钟边界、关闭淡出与 reducedMotion、独立矢量时钟/地球/飞机组件、六个面板背景抓取/拖动、手势按钮碰撞区和 TrackedDeviceGraphicRaycaster。Stage02Acceptance 的 12 组检查在 Editor Play Mode 通过（包含六个面板各自 BeginHandDrag/MoveHand 的 0.1m 位移断言）。此证据不等于真实手部追踪或手柄设备通过。
截图审核发现并修复了 Vector icon 缺少 CanvasRenderer、RectMask2D 与玻璃 shader 不兼容的问题；滚动区域改用现有 shader 支持的 stencil Mask。六张 *_Independent_Editor.png 和五张 Layout_A/B/B2/C/D_Editor.png 已生成；Inspector_Bindings_Editor.png 是实际 Windows 窗口截图，未使用曾触发 D3D12 崩溃的 Unity Inspector 抓取命令。UI05 Forecast 线与时间按钮间距仍需最终核对；现有原始截图保留，不把未复查内容记为通过。
用户最新要求保持已调参数，仅修改 Globe city 朝向：FlightSelectionGlobeAdapter 不再将标签 billboard 朝向相机，改用 GlobeGeometry.TangentLabelRotation，使 Canvas XY 平面平行当地球面切平面，文字正面(-Z)朝外、上方沿地理北向，两极使用稳定备用切线。未改写场景、Prefab 或材质参数。编译通过；五个新朝向测试（赤道、新加坡、巴黎、南极、北极）与三个原几何/缩放测试全部 Passed。
用户新增“所有有搜索栏功能的UI”尚缺具体调整内容，已请求补充，不据此擅自修改搜索栏。

## 全部搜索栏：系统键盘与中文输入
依据 PICO Integration 3.4.0 官方 System Keyboard 文档（https://developer.picoxr.com/document/unity/system-keyboard/），使用 World Space Canvas + TrackedDeviceGraphicRaycaster + TMP_InputField。核查本地 uGUI 2.6 TMP_InputField 源码：ActivateInputFieldInternal 调用 TouchScreenKeyboard.Open，原生键盘由 TMP 管理，不另开第二个实例。新增 SearchKeyboardInput 统一发现包括隐藏页面的搜索栏，配置 Default/Standard/CharacterValidation.None；点击、控制器 UI 事件和 HandPressTarget 手势均能激活字段。保留原文字、字体、尺寸、材质和现有碰撞盒尺寸，未覆盖用户布局参数。使用设备系统 IME，不能强行假定设备已装中文候选词；Editor 使用桌面输入法。
PICO CLI project detect 确认工程平台 unity、Integration 3.4.0 工程环境；当前知识图只暴露 unavailable graph_stats，缺 switch_workspace/query_graph，故未调用图查询。CLI 不接受资源工作区与工程位于不同盘的组合，项目单独 detect 成功。已检索 PICO 官方 GitHub、MicroWar、PICO-UISet 与 Unity uGUI；没有采用其他厂商虚拟键盘 API，也没有升级 SDK。参考：https://github.com/Unity-Technologies/uGUI/blob/main/com.unity.ugui/Runtime/TMP/TMP_InputField.cs。
Editor 结果：发现两个搜索栏；字段点击/手势入口获得 EventSystem 焦点；Default 键盘与不限 Unicode 配置正确；中文“马来西亚”保持并返回 2 个城市，“巴黎”跨洲返回 Paris。演示 CityRecord 新增可选 searchAliases，测试 fixture 包含中文城市/国家别名。测试使用临时存档并恢复 Home/Draft 偏好。系统键盘弹出、中文候选词、设备确认/取消焦点恢复未做真机验收，不能用程序赋值测试代替 IME 测试。
截图：Screenshots/Stage02/Search_Chinese_Paris_Editor.png。复现脚本：Verification/SearchKeyboardAcceptance.cs。阶段2仍按此前证据清单收尾，不将此单项接入视为全部阶段验收通过。


## 阶段 2 最终收尾（2026-12-05）
以 Stage02-Acceptance.md 为最新交付索引。大洲选项单选、旧焦点不残留高亮、搜索清理和空大洲禁用已回归与重拍。最终21项 EditMode、12组阶段2检查、大洲切换及中文搜索检查均通过。阶段2 Editor范围已交付，等待用户视觉验收；历史‘尚未完成’条目保留为过程记录，不代表最新状态。Stage03设备与功能缺口仍按前述清单执行。


## 阶段 3 启动及面板转角更正（2026-12-05）
用户已批准进入阶段3。真实航线/时长数据的来源核验与正式接入继续放在阶段4；阶段3用于地球/目录/航线交互，所需地理底图与国界可以在阶段3准备，不能把机场经纬度推算为真实飞行时长。
按用户明确要求，Recenter 中左面板旋转符号统一为负、右面板为正；当前场景已用 Undo 记录并只修改指定面板 localRotation：UI02_Duration/UI04_Destination/UI04A_Origin Y=-10°，UI03_Routes/UI05_Confirm Y=+10°，sidePanelInwardDegrees=10。未调用 Recenter 重置位置，未重建 Prefab，保留当前其他参数。编译通过，Editor 读取五个 signed local yaw 与请求完全一致。

### 阶段 3 本轮实际进展
新增飞机演示副本：只读引用现有大型航线地球的飞机模板，运行时副本禁用根球标记、支架与底座，关闭副本脚本/碰撞，按渲染边界中心归零并归一化至 aircraftLength=.025m。源模型、源地球参数和材质未改。飞机沿同一 GlobeGeometry.Arc 位置移动，朝向由前后采样的切线及径向上方向构造，没有轨道中间的圆球标记。
Stage03CurrentAcceptance 在真实 Play Mode 帧上通过：左侧三个面板=-10°，右侧两个=+10°；可见飞机副本最大包围盒边长 .0252m；机头 forward 与帧间移动方向 dot=1.0000；可见子节点中无 plinth/support。测试使用临时存档并恢复 Home/Draft 偏好，结束已停止 Play Mode。
真实全球航线/时长仍在阶段4接入；本次只检查 Natural Earth 数据许可和官方 GeoJSON 目录，没有导入地理数据或增加虚假可飞城市。Natural Earth 是公共领域数据，来源 https://www.naturalearthdata.com/about/terms-of-use/ 与 https://github.com/nvkelso/natural-earth-vector/tree/master/geojson 。阶段3国界/标签/缩放完整交互验收尚未完成。

## 阶段 3 最终 Editor 交付（2026-12-05）
最新依据：Docs/FlightSelection/Stage03-Acceptance.md。阶段3实现与Editor验证完成，待用户视觉验收；停止在阶段3，不自动进入阶段4。
已完成 Natural Earth 177国/287外环图层、大洲/国家/有效城市语义层级、固定物理范围的1–3球面局部聚焦、阈值滞回、标签淡入淡出/切平面朝向/背面剔除/优先级避让、候选/选中/已保存大圆航线、沿切线飞行的无底座飞机、目录/卡片/地球双向来源事件、目录滚动定位、大洲定位、Reset、不改视角的时长重算、清旧目的地高亮、鼠标/手部/XRI桥接及互斥。保留已调材质与布局，左Y=-10/右Y=+10。国家边界/原网格/全息层共用球面投影；原网格与材质不被写入。
测试：24项EditMode通过、31项PlayMode检查通过、XRI合成控制器接线通过；飞机回归AABB最大边约.0289m，切线dot=1，无支架底座。真实Play帧推进。当前scene missing scripts=0，geographic shader errors=0，当前consoleErrors=0；保留2条启动警告（Unknown Behaviour缺脚本提示、PICO Hands descriptor重复；实际编辑/运行扫描均0缺脚本）。开发中CS1622已修复，历史控制台未清空。最终已停止Play。
证据在 Docs/FlightSelection/Screenshots/Stage03/：Global/Regional/City独立图、六面板独立图及UI03滚动底部图、A/B/B2/C/D布局、3张实际Inspector截图、Inspector-Parameters.json、FunctionalResults/XRIResults/FinalAudit。测试脚本在Verification目录。测试使用临时archive并恢复Home/Draft偏好。较早City_Linked_Editor.png不是最新验收证据。
数据来自Natural Earth官方仓库GeoJSON（公共领域），原始数据、SHA256、来源、导入脚本位于SourceAssets/FlightSelection；运行JSON位于Assets/AirplaneMode/Data/FlightSelection/Geography。仍用明确Demo的航线fixture；机场坐标不推算真实时长。旧v1保存飞机使用旧锁定focusMinutes进度；可信D与v2 simulationTargetSeconds业务接入属于阶段4。未升级SDK或使用大型GIS。未做PICO模拟器/真机、硬件输入、双目或设备性能验收。
场景Assets/AirplaneMode/Scenes/Stage12_FlightSelectionUI.unity已保存。完整文件与参数、复现步骤、数据边界及Git范围见Stage03-Acceptance.md。下一步须用户确认阶段3后再进入阶段4真实全球数据和正式航程业务。

### 阶段 3 最终证据补记
最后一轮增加标签角尺寸补偿（参考距离1.5m，倍率.8–1.6）、当前飞机优先占位和按视线中心优先的国家标签排序，31项运行检查及截图已重新生成。当前最终控制台为0错误/1条Unknown Behaviour启动警告；此前出现过的PICO Hands重复提示保留历史，不计作当前仍有2条。实际编辑与运行对象扫描仍无缺脚本。FlightSelectionSDF.asset的新增动态字形/图集/字距缓存一并保留，未修改字体参数。阶段3主体检查点a5523ea；用户材质、Stage11、BuildSettings等既有修改仍保持未提交，不回滚。

## 阶段 4 进行中：OAG 真实数据与选航班环节（2026-12-06）
最新交接见 Docs/FlightSelection/Stage04-Progress.md；阶段4整体未完成，不进入阶段5。
用户指定 OAG，确认使用 Flight Info Key，并已在 Stage 12 · Flight Selection Logic 的 Oag Flight Data Client 填写。凭据只在本地配置/请求Header中；不要输出、截图、提交实际密钥，不要完整diff/序列化该场景。Connections/Master Data未使用。
真实请求已成功：SIN，2026-12-06，当日所有目的地，Scheduled/Passenger，Codeshare=Operating。当前免费档Limit最多10，先前1000返回400，快请求到10页曾429。现10/页、最多100页、7秒间隔、Retry-After处理、2小时断点、完成后原子写缓存；57页562实例完整处理，534条通过直飞/时长/UTC/坐标校验，28条未纳入。里约municipality大小写产生重复City ID，已合并保留GIG/SDU机场；利用完成断点重建，无重复57页请求。
正式缓存C:/Users/amen/AppData/LocalLow/DefaultCompany/AirplanemodeStudy/airplane-mode/flight-routes-v2.json（不在Assets，不提交OAG原始商业数据）。该范围不是全球全机场下载。机场目录OurAirports公共领域4134机场/4067municipality，后续服务城市名仍需完善（KUL当前Sepang等）。国旗flag-icons v7.3.2 MIT，257个128x96图标，原Flags未覆盖。
新增客户端/分页断点/响应映射/校验缓存/国旗复用组件，source目录脚本与license已保存。FlightMatcher现固定abs(D-T)<=15，最多3同城去重，无范围外补位；旧比例容差仅模拟适配。弧高随球面距离变化，保留原arcHeight上限；轨道/飞机同函数；所有选择源自动朝向航线中点。全球索引用字典/HashSet避免多层线性搜索。
32项EditMode重新通过。真实Play验证：25min无推荐；60min SIN->MKZ/KUL/KUA均60；90min PEN/KBR/KNO均90；120min HKT/KTI/CGK均120；205min精确输入与匹配；真实目的地/地球/UI05与国旗通过。截图 OAG_* 与结果/脱敏审计在 Screenshots/Stage04。DemoLogicOnly_*为先前隔离逻辑测试，不代表真实数据。验证脚本Verification/Stage04RealDataUIVerification.cs，恢复Home/Draft且用临时archive。
原测试因Scene(s) Have Been Modified模态阻塞，CLI测试/取消/Play脚本曾超时；原生UI Raise模态后Return保存，保留用户参数。重跑32测试通过，临时Untitled场景已退出，Stage12恢复。无强杀/重启Editor；当前Play停止，无API下载或测试任务执行。consoleErrors=0、warnings=3，console未清空。自动刷新/后台运行保留原设置。
尚需：StartButton仍门控禁用；新OAG路线进入现有FlightSearchSession/值机/机票/cabin；v2固定模拟目标、实际专注累计、部分/多条未完成旅程与恢复、抵达/额外专注、v1护照收藏兼容。旧CommitCompleted依赖routeId.Split('-')，不可直接传OAG opaque ID。出发地全局目录/按需查询与已验证缓存复用仍须做；不要把自习结束直接算成长航程抵达，不得宣称阶段4全流程完成。按用户长对话分轮约定，本轮保存交接后等待继续推进同一阶段4，不是申请下一阶段。
用户现有材质、UI01/UI02/UI03 Prefab、Stage11/Stage12、字体、BuildSettings等改动保留。本批未Git提交，尤其勿把带本地实际密钥的Scene提交。不要重跑老阶段3的25min三候选断言，新规则已覆盖它。

## 离线统计库更新（2026-12-06，本轮最新状态）
用户最新要求：无需实时数据，查询结果累积为本地统计库，正式运行不再请求API。本轮未进入阶段5；阶段4业务接线剩余项仍未完成。

已完成：OfflineReferenceLibrary及独立观测归档；实际航班自然身份去重；按机场对/时长类型取实际观测众数，保留样本数、范围、日期和代表样本，不用距离估算时长。已保存观测1198条，参考航程284条，出发SIN/KUL/PEN，目的机场170个；不是全球全机场覆盖。此前SIN已采集，本次KUL59页/PEN11页，共70次请求（预算100，余30）。统计值SIN->KUL从单次列表60变为众数65，是数据聚合的预期变化，不是覆盖D为T。

路径：persistentDataPath/airplane-mode/oag-reference-observations.json 与 flight-reference-library.json。工程内打包文件 Assets/AirplaneMode/Data/FlightSelection/OAG/flight-reference-library.json（1569123 bytes）；Production Settings引用该TextAsset，offlineReferenceOnly=true，refreshWhenOriginChanges=false。已有网络快照flight-routes-v2.json继续保留，24小时TTL仅适用于网络快照，不影响历史统计。Editor专用人工补采、可配置Origins/请求预算、429/断点/完整查询签名去重；Player中FetchAsync无条件拒绝联网。构建场景副本剥离本地订阅密钥，不改Editor原配置。勿提交/截图含真实密钥的场景，也不公开商业数据文件。

验证：36项EditMode通过，包含4项新增离线聚合/历史TTL/幂等/损坏保护测试。Play Mode真实帧推进，打包文件在无本地文件及20年后日期仍可读，损坏主文件备份恢复，SIN/KUL/PEN的90分钟推荐全部来自对应起点且±15min。原25/60/90/120/205输入匹配、国旗、目的地/地球/UI05通过，生成Offline_*独立与布局截图。重复完整KUL查询RequestsSent delta=0；构建剥离核心在临时dummy场景通过，未执行Android APK构建回调，不冒称APK安全验收。原Editor密钥状态保持。

验收脚本：Verification/Stage04OfflineUIVerification.cs、OfflineAcceptance.cs、OfflineNetworkGuardAcceptance.cs、ExportOfflineReference.cs。OfflineAcceptance初版直接设置draft时长未触发重算，因此SIN断言失败；改成实际Q90按钮后复测通过。测试不修改布局/材质参数。

控制台本轮出现2条UnityEditor.ObjectPreview已销毁Image的MissingReferenceException（Inspector预览栈，seq521/522），已清除失效Selection且不清空历史，后续检查须保留这两条事实，不宣称全程零错误。当前Stage12 EditMode，无下载/测试任务，未重启/强杀Editor，未运行模拟器/真机。

详细操作见Stage04-OfflineReferenceLibrary.md；覆盖/统计审计和结果在Screenshots/Stage04/Offline-*。下一轮继续同一阶段4：StartButton仍门控；OAG/REF opaque ID进旧session/ticket/护照兼容；v2固定目标/实际专注累计/部分多航程恢复/提前抵达与额外专注；全流程截图及Inspector证据后才可提交阶段4完成。所有用户已调参数继续保持。

## 阶段4跨洲补采与城市标签（2026-12-06 最新）
本轮用户继续授权后，上一轮自动审批额度故障解除；确认原补丁未落盘，再实施以下修改。未进入阶段5，仍不将阶段4整体记为完成。

离线统计库更新：1921条去重观测，331条唯一定向机场对（按起点+终点断言每对仅一行），31个出发机场、181个目的机场，24个出发国家/地区代码。六个有人居住大洲均有起飞与到达：Asia 294/251、Europe 11/30、Africa 7/10、Oceania 6/21、North America 6/12、South America 7/7。北美/南美审计拆分自UI的Americas，不改原大洲按钮参数。不是完整全球航空数据库，仍亚洲航线占主导；新增出发地通常只有本次指定热门机场对，不意味着该机场所有航线已下载。

执行52个定向热门航线查询，102次HTTP；首个JFK-LHR HttpRequestException，后续单独重试2页成功，合计104次请求。原始失败保留Global-Collection-Results.txt，重试结果在本说明。未通过校验的SFO-LAX两条观测不纳入。每次完整查询才合并、按实际班次众数保留D，正式运行继续offlineReferenceOnly=true、automaticRefresh=false，已导出打包JSON并保存Production引用，不提交本地含密钥场景/商业数据到公开仓库。

修改GlobeGeometry.ClampZoom与FlightSelectionGlobeAdapter：保持既有1–3逻辑缩放，入口、Update、OnValidate和Lens均保护，NaN返回1、超值clamp；鼠标/手部/XRI共用入口，未修改用户physicalScale、surfaceRadius或材质。既有Global/Regional/City语义层保留，不声称是地图瓦片流式LOD。

Globe city城市标签：地理锚点仍位于投影球面，卡片world up对齐地面法线、可见-Z面朝主摄像机水平投影，忽略相机俯仰，保障竖直阅读；球面切线方向与所有位置都竖直/朝相机不能同时成立，优先落实用户最新可读性要求，未强行倾斜城市文本。国家/大洲地理文字继续原球面切线朝向。本轮未改宽高/颜色/缩放补偿等用户参数。

验证：GlobeStage04Acceptance实际Play帧检查-100/1/1.7/2.6/100/NaN，显示Global/Regional/City，界限1–3、Inspector直接100被归正、球体物理scale恒定、当前构建4个城市标签world-up与朝向dot通过。331条生产库推荐25/60/90/120/205、国旗、目的地与UI05/地球联动回归通过；36项EditMode全部通过。最终console cursor549，since534无新增error、groundTruth errors0/warnings2。Play已停止，无API/测试任务，Stage12保存，原调参未重置，无模拟器/真机测试。

证据：Screenshots/Stage04/Global-Coverage.json、Offline-Library-Audit.json、Globe-Limits-Labels.txt、Offline-RealDataUIResults.txt、Offline_*截图。脚本Verification/CollectGlobalReference.cs、GlobalCoverage.cs、GlobeStage04Acceptance.cs。原OfflineAcceptance.cs有旧284数量硬编码，仅作当时证据，后续重跑应改为从当前库读预期，不要用旧数量判断回归。

仍需阶段4主线：StartButton仍禁用；REF/OAG ID进旧FlightSearchSession/Ticket/Passport的适配；v2固定目标、实际专注累计、多条部分航程与恢复、提前抵达及额外专注，全流程截图/Inspector验收。不得把本次LOD/数据补采通过写成阶段4整体完成。勿完整输出/截图本地OAG key。

## 阶段4旅游出发地扩充及旧session适配（2026-12-06 最新）
用户要求继续扩充旅游国家城市的起始机场并完成阶段4。本轮完成数据扩充和适配入口，阶段4整体仍未闭环，不进入阶段5。

当前库：2583条去重观测，394条唯一定向机场对，94个出发机场、182个目的机场，65个起始国家/地区代码。新增欧洲主要旅游目的地、非洲北部/西部/海岛、东南亚/南亚、加勒比海及中南美、斐济等。仍是指定机场对的稀疏覆盖；除SIN/KUL/PEN此前完整出港查询外，新起点并未全量下载所有航班，不能称全球完整库。

CollectTourismReference执行旅游机场对查询，99次HTTP；FCO-LHR初始HttpRequestException后单独重试1页成功，额外1次请求。PPT-AKL当日查询未产出可纳入直飞记录，未添加虚构路线、未计入出发机场覆盖。CMB-DXB排除4条，LAS-LAX/SEA-LAX各排除1条未通过校验观测。已更新打包JSON/Production设置及Global-Coverage.json，保留来源、样本统计，无实时请求。

FlightSearchSession新增ImportVerifiedRoute/VerifiedReference：校验非Demo及完整catalog；按catalog canonical ID重新定位来源，忽略调用方同ID伪造D；只导入两端机场及选中路线，legacy ID使用FROM-TO以兼容现有ticket/passport Split逻辑，另存完整REF来源快照；不改focusMinutes/selectedRouteId、不触发值机。该入口尚未从StartButton连接，不可声称已完成票据/恢复联动。

验证：VerifiedRouteBridgeAcceptance Play通过机场对ID、实际D/坐标、来源快照独立、伪造D忽略、Demo拒绝、原focus/selection未改。初测因第二次源码修改未完成重编译仍加载旧DLL，伪造D断言失败；显式停止Play/重编译、等待ready后重测通过。编译重载期间CLI曾EDITOR_NOT_RUNNING/connection closed，原PID83408恢复，没有重启/强杀Editor。最终394条生产库的25/60/90/120/205推荐/国旗/地球/UI05回归及36项EditMode通过。

证据：Tourism-Collection-Results.txt、Screenshots/Stage04/Global-Coverage.json、Offline-Library-Audit.json、Verified-Route-Bridge.txt、Offline-RealDataUIResults.txt及Offline_*截图。脚本Verification/CollectTourismReference.cs/VerifiedRouteBridgeAcceptance.cs。实际OAG密钥仍只在本地Inspector，不输出/截图/提交该场景。现有材质/布局参数保持，无模拟器/真机测试。Play停止、无API任务。

下一轮优先阶段4业务主线：不能再仅补采后宣布阶段4完成。StartButton仍门控；使用本次ImportVerifiedRoute接入FullCheckIn/QuickStudy，v2固定simulationTargetSeconds、实际专注累计、多条部分航程/恢复、抵达/额外专注、旧护照收藏兼容，完成全流程证据后才验收阶段4。

## 阶段4搜索航线显示与Isochrone可行性（2026-12-06）
用户明确Isochrone先说可行性不实现。实际地点流程已核对：从当前起点的有效航线目录选目的城市，右侧UI05保留选中城市/参考D，Q25等快捷时间/数字键盘调整T；DestinationJourney不会在SetFocus时清空路线，显示部分比例或抵达后额外专注。Start仍门控，不能声称全登机已完成。

搜索显示已修改：FindButton调用SearchFlights清选择、取消待重算、立即Recompute/Refresh并通知search-results；大地球FocusList未选中时显示全部返回候选，移除绘制器自身Mathf.Min(3)硬截断（推荐本身仍最多3）；选中任一卡片后隐藏全部候选，仅显示选中航线。再次搜索清选中并恢复全候选。旧已保存航程线路/飞机只在Home/Resume显示，避免混入搜索/选中航班画面。未改变布局/材质/球体参数。

SearchRouteDisplayAcceptance实际Play通过：90分钟SIN返回3条同时可见，逐个选第0/1/2条均仅选中线65点可见，重搜恢复3条，Destination模式选SIN-LHR后Q25保留routeId且T=25。证据Screenshots/Stage04/Search-Route-Display.txt，脚本Verification/SearchRouteDisplayAcceptance.cs。已停止Play，无API请求。

Isochrone建议（未制作）：固定起点找目的点，固定目的点反查起飞点；可选D<=T的预算可达或abs(D-T)<=15的等时匹配，与当前最多3条推荐分开。基于本地directed route索引画城市点/路线、必要时分时长档；稀疏航线不支持声称连续区域都可达，不按公里估算真实航程，不自动增加转机。当前城市可达数据覆盖不完整，需标识无数据与不可达的差别。Mapbox官方Isochrone API是driving/cycling/walking且分钟范围有限，不直接作为航空等时服务使用：https://docs.mapbox.com/api/navigation/isochrone/ 。用户未批准Isochrone实现，不制作其新UI/Shader/算法。

阶段4整体仍未完成：Start/值机/专注/v2恢复业务闭环继续待办，不进入阶段5。本轮完成用户新增搜索显示要求，不把局部测试等同全阶段验收。

## 阶段4推荐上限10及地点截图（2026-12-06）
用户要求最多10条、地点模式截图、Isochrone仅解释不制作。Production candidateCount=10；DataSettings Range1-10，FlightMatcher/RouteRepository默认10，Matcher硬上限10，±15窗口和城市去重不变。UI03沿用原Route0模板运行时复用生成Route3..9，原VerticalLayoutGroup/ContentSizeFitter/ScrollRect布局与用户材质不改。

DestinationTenAcceptance Play实测SIN在T80得到10候选，10张卡片/10条候选线，滚动内容超出viewport且可滚到底，第10卡片绑定正确。地点模式选择London后T25/T120均保持SIN-LGW、D870，预计本次比例约3%/14%。初版测试错误假定伦敦一定选择LHR，实际同城合并默认LGW；改按界面实际所选route做断言，未改地点选择产品逻辑。

截图：Destination_01_Browse_Editor.png、Destination_02_Selected_25min_Editor.png（已看图）、Destination_02_Confirm_25min_Editor.png、Destination_03_Confirm_120min_Editor.png（已看图）、Recommendations_10_Bottom_Editor.png。路径Screenshots/Stage04。截图呈现实际用户材质，未修改布局，Manchester长名称存在既有溢出，不能声称所有视觉细节已验收。当前Start仍门控，截图不是正式登机完成证明。

当前394条定向机场对，2583观测；路线端点机场去重215，其中94可作为起点、182作为终点（集合重合不能相加）。UI按城市聚合同城机场；目的地受所选起点有效航线限制。全球机场坐标目录4134不等于可选真实航程机场数。65起始国家/地区保持。

测试：Destination-Ten-Results.txt及Verification/DestinationTenAcceptance.cs；36项EditMode通过。旧SearchRouteDisplayAcceptance固定3断言/旧OfflineAcceptance固定284属于历史证据，后续不能原封重跑。已停止Play，无新增API请求。Isochrone未制作：预算可达D<=T，等时匹配abs(D-T)<=15，与本项目当前匹配一致；图示同心圈可作视觉参考，但不能把距离圈当作实际航行时间数据。

阶段4整体仍未闭环（Start、值机、v2专注与多航程恢复），本轮交付新增10条与截图需求，不进入阶段5。

## 阶段4名称滚动与地点模式三态规则（2026-12-06 最新）
用户已明确：同时指定起点/终点时不按时长筛航班；选定航班后仍可调整本次自习时长、允许分次完成。不是T=D锁定。目的地/出发地必须位于顶部。单目的地反查incoming、单起点查询outgoing；均可按自习时间匹配/范围或不限时长查询后升降排序。两端都未选不列全局路线。Isochrone仍未制作。

完成名称滚动：新增OverflowNameTicker；目录城市按钮原两行拆为上半区RectMask2D名称viewport和底部静止机场代码，不改按钮尺寸/字体参数。仅溢出名称按pixelsPerSecond=24、endpointPauseSeconds=1.2往返滚动，短名静止；reducedMotion时不滚。当前是可见项自动滚动，并非已实现hover优先。组件公共参数可调。NameTickerAcceptance实际Play确认Manchester溢出、停顿后负X移动、名称viewport裁剪、机场代码位置/文本不变、London短名静止。结果Screenshots/Stage04/Name-Ticker-Results.txt，脚本Verification/NameTickerAcceptance.cs。

新增纯查询模块LocationFlightQuery（尚未接到地点模式UI）：LocationTimeFilter Unrestricted/WithinFocusTime/NearFocusTime；LocationDurationSort BestMatch/ShortestFirst/LongestFirst；可选起/终城市过滤，双端指定忽略时间筛选，真实D不改，最多10条、稳定ID排序。不合并同城不同机场对，便于双端机场数据结果呈现。5项新增测试验证单目的地反查+时长降序、单起点±15过滤、双端忽略T筛选保留D180、两端空不倒出全库、预算/等时含义不同。41项EditMode全部通过。

尚未完成且必须继续：新地点三态规则的顶部双地点字段、选择器、时间查询入口、结果排序与确认页UI绑定；LocationFlightQuery目前没有调用方，现有地点界面仍沿用此前行为，不能声称新模式已可运行。Stage4 Start/FullCheckIn/QuickStudy/v2进度及多航程恢复闭环同样未完成。原用户调参未重置、未新增API请求、未进入阶段5。当前Play停止、Stage12保存。当前旧SearchRouteDisplayAcceptance固定3/旧OfflineAcceptance固定284不再有效，勿照旧断言跑。

## 阶段4地点三态UI接入与截图（2026-12-06 最新）
用户要求先截图验收地点模式，然后继续余下阶段4。已将LocationFlightQuery接入现有Controller（改为partial），新增LocationModePanelBindings.cs。顶部双地点字段、清除按钮；从Home进入地点模式两端默认不指定（不会偷偷锁SIN）；只选目的地反查incoming，只选起点查outgoing；两端都选忽略时长过滤且禁用查询Time/Filter，确认页仍可修改本次T。底部Search/All durations-Within time-Near time轮换/时长升降排序/时间键盘；无端点禁用搜索。搜索后右侧UI03与确认UI05互斥，选结果后确认，返回重新显示结果。Search按最多10条结果显示候选线，选中独显。Isochrone轮廓仍未实现。

SelectOrigin地点模式保留原目的地，选择器按目的地过滤可出发城市；SelectDestination不再自动选第一航班，需Search后选结果。选中航班只更新实际选中route；没有固定起点时，设置draft.originCityId到实际航线城市用于标签，但locationOriginSpecified=false保持Any语义。地点目录允许从任意出发地查目的地；候选Globe标签包含结果的两端。原FocusFlight匹配保留。

UI用既有材质和字体，新增控件参数位于LocationModePanelBindings；有针对性调整地点模式顶部OriginButton宽度/文本父级/碰撞盒，预留底部64像素控制行，DirectoryScroll视口改stretch跟随缩小区域。第一次截图发现顶部label原属panel而非button、原viewport固定高导致列表压到Tab/底部；已修正父级和viewport，重跑截图并查看最新Location_New_01。不要引用本轮早期同名图缓存作为最终截图。

LocationThreeStateAcceptance实际Play通过：无条件禁用Search；单目的地incoming；时长升序；双端真实SIN->London机场对且禁查询时间；选结果后右侧互斥、确认T120不改route；清目的地后起点onlyoutgoing。41项EditMode在最后viewport修正前通过；最后改动仅视口anchors，最终编译及上述Play回归重跑通过。最终since612无新增error，cursor647，当前errors0/warnings1，Play停止，无API/真机/模拟器操作。

证据：Screenshots/Stage04/Location_New_01_DestinationOnly_Editor.png（已看最终图）、Location_New_02_BothEndpoints_Editor.png、Location_New_03_Confirm_Editor.png、Location_New_04_OriginOnly_Editor.png；Location-Three-State-Results.txt；Verification/LocationThreeStateAcceptance.cs。旧DestinationTenAcceptance/OfflineUIVerification默认ChooseGlobeCity后直接有selectedRoute，现在地点新流程必须Search再选卡，不能照旧断言。

重要剩余：本轮只完成地点三态UI接入/截图，不代表阶段4整体完成。StartButton依然禁用，值机/QuickStudy/固定v2模拟目标、有效专注累计/多未完成航程/恢复、抵达与额外专注、护照兼容尚未接成完整业务。尚未开始这些闭环，不能写成已转入且完成。本轮已保留用户无关材质/空间调参；顶部/目录区域是用户新模式所需定向修改，无Prefab整体重建。不能提交带本地真实OAG密钥的场景。

## 地点模式时间/排序与搜索航线可见性修正（2026-12-06 最新）
按用户反馈，左侧顶部明确From/To；本次自习时间改为全宽显著Focus session: N min · Edit，点击后显示UI02小时/分钟/快捷时间和数字键盘。底部All durations过滤与Search flights各半宽，DirectoryScroll再预留102px控制区域。双端时查询时间disabled，选结果后确认页T仍可改。右侧排序移至原OriginButton位置，隐藏右侧OriginButton、独立OriginText（原来不在按钮下，曾叠字）和FocusText，不再重复起点信息。

候选航线：DigitalTwinRoute shader不读LineRenderer vertex color，改用运行时MaterialPropertyBlock覆盖候选_BaseColor，不写原routeMaterial或地球材质。新增可调searchRouteWidth .0035、searchRouteBrightness 2、searchRouteOpacity .9，保留旧candidateColor参数。搜索后无选中时逻辑zoom1、朝向所有候选中点平均方向；10条同时生成，每条65点。地球背面的线仍被球体自然遮挡，可旋转查看，不声称平面视角同时看见全部背面线路。独选仍隐藏其他候选。

修复过程：第一次把MaterialPropertyBlock放字段初始化，Unity CreateImpl不允许MonoBehaviour构造器调用，导致adapter后续字典未初始化、反复NullReference及GlobeGeographicLayers AddRange空引用。已移至Awake，重新编译进入Play复测通过。开发期历史控制台保留，不可宣称全程无错误；错误历史cursor截至4230。初次Sort测试因持久化sort状态不同误报，测试显式初始化BestMatch/Unrestricted后通过。

验证：LocationThreeStateAcceptance当前用左侧OriginButton及右侧LocationSort，真实点击LocationTime、输入90并确认，三态查询/升序/双端禁用查询时间/选航班后T120均通过；截图Capture宽2400避免数字键盘超出画面。SearchOverviewEvidence选SIN起点、最长优先，无selectedRouteId，验证10条active候选各65点并截图；已查看实际Location_All10_Unselected_Editor.png，可见多条明亮大圆弧。41项EditMode通过，最后Play停止，无API请求，无模拟器真机操作。

证据：Location_New_01_DestinationOnly_Editor.png（更新）、Location_Time_Entry_Editor.png（更新2400宽，已看）、Location_All10_Unselected_Editor.png（已看）、Search-Overview-Results.txt；Verification/SearchOverviewEvidence.cs/LocationThreeStateAcceptance.cs。这些截图证明地点输入与搜索概览，不是阶段4Start/值机/v2恢复完成证据；该业务闭环仍未完成，Start依然门控。

## 地点模式子页/加高及阶段4持久化核心（2026-12-06 最新）
用户要求删除重复Search、左侧可拉长/子页、起终点一行一个、地点模式不能显示Focus。已执行：LocationModePanelBindings.LayoutLocationPages把地点panel及Glass Background高度从600改800（实际UI单位），同步root/background抓取BoxCollider高度；顶部Places/Session时间子页入口，From/To每行400px宽，清除键在行右侧。搜索栏/大洲/城市目录重排，目录320px高；底部仅一处Search flights。未动无关材质/地球/右侧布局参数。

地点时间子页：HeaderTitle=DESTINATION >，SetTime=Session time，原FindButton文字变APPLY TIME且回调ApplyLocationTime，只应用当前T/返回地点或确认页面，不再次搜索。进入时间子页先隐藏数字键盘，点HoursValue/MinutesValue才打开；Q快捷时间/小时分钟箭头后可Apply。原Focus模式保留FOCUS FLIGHT和FIND FLIGHTS。确认页EditTime也走统一时间子页。地点双端指定查询Time仍disabled，选航线后的确认时间可调。

最新LocationThreeStateAcceptance加入地点时间页不存在FOCUS FLIGHT/FIND FLIGHTS断言、真实点击小时后输入，三态/排序/双端/确认T120回归通过。截图Location_New_01_DestinationOnly_Editor.png（最新加高背景，已看）、Location_Time_Entry_Editor.png（DESTINATION/APPLY TIME，已看），路径Screenshots/Stage04。截图复查曾发现只增root没增Glass Background，标题/底栏浮在玻璃外，现已同步背景并重拍，不能用旧缓存图。

阶段4业务新进展（不是仅UI）：新增纯数据持久化JourneyFocusRuntime，基于JourneyStoreV2的原子Upsert；JourneySnapshot新增sessionFocusMinutes/sessionFocusSeconds/mode。Begin保存独立route快照/D及锁定simulationTargetSeconds；Resume仅允许paused，保留累计与固定目标、重置本次session计时；Pause不改累计；Advance只接收显式active seconds（非专注/暂停为0），把本次结束与抵达分开，抵达及lastArrival同一次原子保存；抵达后本次额外专注进度封顶1不推进其他路线，ArrivalEvent不重复；多个journeyId记录共存。lastFocusDurationMinutes随Begin/Resume保存，失败回滚。

JourneyFocusRuntimeTests三项Passed：D65/T15部分完成后T60续航到达一次并额外专注；D65/T60适配目标3600恢复后改T25仍目标3600且原D65；暂停/非专注不增累计且2条记录保留。44项EditMode整体通过，另窄重跑该3项确认Passed；测试只在temporaryCachePath随机测试目录，不写用户档案。当前since4248无新增error，cursor4280，groundTruth errors0/warnings1，Play停止，无API/模拟器/真机。

关键未完成：JourneyFocusRuntime目前没有生产UI/MonoBehaviour调用方，尚未接到Cabin elapsed delta、Start/QuickStudy/FullCheckIn、实际恢复入口、护照归档；不能声称完整登机/恢复已实现。冷启动加载inFlight需要上层显式暂停/展示恢复，不能直接Resume重置正在进行session。StartButton仍门控。下一轮应优先制作生产协调器、旧v1票据/护照适配、未完成记录选择与完整短/近/长/恢复Play证据，不再把单纯UI调整当阶段4完成。Isochrone未制作。原实际OAG key仍不得输出/截图/提交场景。

## 地点时间条件分离与阶段4生产协调器推进（2026-12-07 最新）
用户已批准：左侧固定起终点，每行一个；时间条件区域随单/双端改变；两端都指定时不按航班时长过滤，但确认后仍可设置Session T。已完成：移除一直显示的Places/Time子页tab；单端且Within/Near时显示Match duration，Unrestricted隐藏输入；双端/无端点隐藏整个LocationFilter/LocationTime区域，Search扩为全宽，无端点Search禁用。顶部字段/底部Search位置固定，目录按有无时间条件腾出空间。新增draft.locationMatchMinutes=90，与draft.focusMinutes独立；查询走match，确认Session走focus。UI02时间编辑根据editingLocationQuery写不同字段，Header Flight duration或Session time，APPLY TIME返回不搜索；Focus模式仍保留原时长匹配流程。

验证脚本LocationThreeStateAcceptance更新：先点Within显示Match字段，真实时间输入90不得改变focusMinutes，截图Location_MatchDuration_Editor.png；双端断言两个区域gameObject inactive；确认Q120只改Session保持route；最后单端搜索通过。最终截图MatchDuration已看，Location_New_02_BothEndpoints_Editor.png是双端无时间区域截图。未实现Isochrone。

阶段4业务已从纯数据核心接到MonoBehaviour：新增VerifiedJourneyCoordinator并绑定Stage12 Logic，selection/archive/cabin引用已保存；enableStartButton=false（生产门控保留）。StartButton已接回调并受该flag+非Demo+有效route条件约束，只在Play测试临时开启。BeginSelected从Canonical参考库导入机场对legacyID，分FullCheckIn/QuickStudy；只有实际ticket.scanned且cabin.started才以票据recordId建立v2 journey。JourneyFocusRuntime.Begin新增可选journeyId，并拒绝重复ID。

协调器LateUpdate根据cabin.elapsedSeconds真实增加量累计pending；每10秒、暂停、抵达、Session结束时flush原子存档，失败保留pending并暂停。Archive Update/SaveSnapshot对协调器拥有的当前航程停用v1自动Finish，避免T结束算作D抵达。Cabin新增JourneyProgress（v2累积/固定target），地图/窗口天空/航程距离改用它；Session环仍用原Progress。Arrival后历史只写一次，Session结束更新包括额外专注的总分钟；FlightArchiveStore.CommitCompleted新增preservePending及verifiedFocusMinutes可选参数，保留旧v1未完成记录，不清旧active。

ResumeJourney(id,T)已接实际Session/Ticket/Cabin API：使用原snapshot route+D（不重用后来统计变化的D），保留target/累计/座位餐饮，恢复scanned ticket后直接MRWindow，不重复值机。冷启动/多记录选择UI尚未调用该方法。PresentVerifiedArrival接现有Arrival面板，部分Session结束只暂停保存，用户恢复入口仍待接。

VerifiedCoordinatorAcceptance在随机temporaryCachePath隔离存档通过：真实SIN-London D870，T15实际Start回调->QuickTicket->Cabin->v2；15min完成为paused且无抵达历史，环进度1而JourneyProgress<1；FullCheckIn可打开座位服务且登机前不建journey；同ID恢复T60累计75min，目标/settings不变、无重复check-in；第二条D60/T90在60min抵达、90min结束，历史1条且focus90、D60保持，旧v1 active older-pending未被清除。测试只在Play临时flag=true，结束EditMode=false。测试最后v.enabled=false后恢复原archive指针/路径和Home/Draft，避免写用户存档，临时测试档案留作证据。结果Screenshots/Stage04/Verified-Coordinator-Results.txt；Verification/VerifiedCoordinatorAcceptance.cs。

过程：ResumeJourney第一次验证时compile status仍triggered，脚本引用旧DLL报无该方法；等待completed后重跑通过，无重启/强杀Editor。44项EditMode整体通过；最后距离文本源Progress改JourneyProgress、单端条件精化后编译和地点Play回归通过。since4280无新增Console error，cursor4330（后续又跑一次纯截图）；当前Play停止，无API下载、无模拟器真机。实际密钥场景不输出/截图/提交。

未完成（阶段4不能标complete）：完整FullCheckIn出票/模型扫描/验票回归，冷启动识别v2并正确分流RoomSetup，未完成航程列表/Resume按钮实际绑定（包括legacy needsRouteResolution处理），暂停/重启真实恢复场景，现有Passport从新历史加载的最终验收与阶段4全套截图/Inspector参数。生产Start flag保持false直到这些闭环验证，不能把当前测试通路当用户已可使用。下一轮优先完成这些业务项，不再重复采集/重排已确认UI。

## Cabin完成百分比/圆环及冷启动验收补齐（2026-12-07 最新）
用户新增：自习环形进度条反向；Remaining focus time改百分比及% icon。先恢复上轮额度拒绝前遗留的EditMode archive.useTestPath/testPath（Stage04-ColdStart-Backup.json原值false/空），保存Stage12，防止停留在隔离测试路径。

CabinExperienceController：progressRingMaterial._Progress从1-Progress改为Progress，0空->100%满，Shader本来已从顶部顺时针推进，无改用户渐变/描边/颜色/半径参数。remainingText显示Floor(Progress*100)%（本次自习完成率，不是JourneyProgress）。场景对象重命名Focus completion percentage，引用不变。旧Remaining icon Text关闭，子对象Percent vector icon使用扩展FlightUIIcon.Percent（原Clock/Globe/Plane枚举序号保留，新项追加），原颜色位置沿用；不依赖百分号字体。BuildStage10ReferenceUI/BuildDigitalTwinUI未来生成名称/图标也更新，没有运行重建器覆盖参数。

CabinProgressAcceptance Play验证实际UI materialForRendering _Progress=0/.25/.5/1、文本0/25/50/100%，新Session置零，矢量Percent已绑定。第一次证据脚本误把hudRoot当RectTransform，脚本编译未执行；改为remainingText.canvas。第一次截图用临时ringMaterial只替换controller而没换Image，导致图中圆环空；已把临时材质同步绑定Image并验证materialForRendering，重拍Cabin_Completion_50percent_Editor.png（已查看半环和50%）。该截图是静态指标测试，不是完整Cabin视觉验收：map仍显示旧无登机状态的蓝色飞机占位方块，不应据此宣称地图已正确；不要把该问题归因于本次百分比修改。测试材质/时长只在Play临时替换、恢复；没有调用户材质参数。

完成上轮被自动审批额度拦住的ColdStartResumeAcceptance：使用最近full-board-*临时目录12条隔离记录（11条可信+1条needsRouteResolution），从EditMode配置测试路径后重新进入Play，coordinator.Start实际读文件并显示SavedJourneys；Room Setup与legacy arrivalCanvas均隐藏；第一页10条、第二页2条，其中旧缺可信D项disabled；卡片打开Resume确认，EditTime->Q60->APPLY返回Resume，终止按钮将一条记录标terminated且不删文件/其他航程。已生成ColdStart_Unfinished_List_Editor.png、ColdStart_Resume_Confirm_Editor.png（已看，forecast旧线仍横穿快捷按钮上缘，视觉收尾待处理），ColdStart-Resume-Results.txt。测试后再次停止Play并恢复正式archive字段false/空，保存Scene，productionLaunch仍false。

上轮新增但本轮才实际验收的代码：VerifiedJourneyResumeUI.cs，HasPending缓存读已存在v2（无v2文件不触发迁移），按archive路径隔离缓存；12记录分页、禁用未解析旧记录、选择/时间编辑/终止；终止是保留status=terminated，非删除。MainController新增SavedJourneys枚举（追加保留旧序号）、Home Continue入口/恢复确认回调/普通结果控件还原；FlightArchiveController.HasRestorablePendingSnapshot纳入v2，SpatialObjectMenu据此隐藏RoomSetup；coordinator.Start延后三帧打开列表。UI门控仍false，所以冷启动验证只查界面/终止，实际Start续航此前FullBoardingResumeUIAcceptance已在临时flag=true通过。

44项EditMode重跑全部Passed。ColdStart脚本因此前生成时class多一大括号，本轮先修正文档下脚本结构再执行。console since4330查询包含上轮配额中断前的异步脚本CanvasGroup销毁异常等历史，不清空；本次最终groundTruth errors0/warnings1。Play停止，没有新API/模拟器/真机调用。

当前阶段4剩余：Passport/历史在重启后对新增机场/路线的兼容与地图记录验证、恢复航程在地球上的v2线路/飞机可视化、无pending时RoomSetup已有/未建两种分流回归、forecast线等视觉问题和完整Scene/Inspector证据；随后再开放生产Start并完成阶段4验收。不要继续重复报告出票/扫码/冷启动完全没做：FullBoardingResumeUI与ColdStart已分别通过上述Editor隔离范围；也不能声称这些替代真实房间识别/头显验收。最后正式存档恢复已确认true（productionSaveRestored），本地OAG密钥场景仍不可输出/提交。
## 2026-12-07 阶段4最新状态（本节覆盖下文历史门控描述）

阶段4Editor业务已接通，供用户验收，未进入阶段5。详细参数、流程证据和边界见Stage04-Acceptance.md。Stage12的VerifiedJourneyCoordinator.enableStartButton已设true并保存；archive.useTestPath=false，正式路径已恢复。

本轮：地点右侧高度800/viewport560，5张原尺寸完整卡片、最多10条，Focus模式恢复原520；公开Destination Results Height/Viewport Height。10条候选轨迹同时显示截图已更新，独立右侧面板截图Location_Recommendations_Expanded_Editor.png已检查。地球Reset重置逻辑缩放/出发地方向，邻近图标重新定位整组面板。

FlightSearchSession新增全机场目录合并，TryOpenRepository与协调器启动均加载，解决先开护照或重启后新机场历史无法解析；PassportArchiveView检测机场目录变化刷新。v2保存的地球线路/飞机采用已保存机场对和accumulated/locked target；点击飞机打开相应保存记录。

最终44项EditMode通过；LocationThreeState、SearchOverview（含5完整卡片断言）、VerifiedCoordinator（增加全机场解析和v2地理/飞机进度断言）、FullBoardingResumeUI、RoomBootBranch、PassportVerifiedHistory、NearMatchFlow通过。近似流程实际D60/T65、源D保留、适配目标3900秒；短时D870/T15、恢复T60和长时D60/T90沿用完整测试。近似确认图与最终恢复确认图已查看。截图是Editor离屏相机，时间推进用于加速验证。恢复列表冷启动分页/终止之前已验证，本轮补拍恢复页。无新API请求。

最终重新运行测试曾被Scene(s) Have Been Modified挡住，editor status超时；用computer-use置前并Save保留场景后完成44项，未重启/强杀Editor。console since4391无新增error；最后采样编译错误0、warning2，历史日志未清空。结束前检查正式存档和场景Start门控；无模拟器/真机、无PDF、无Git提交。

最新源文件/验证脚本/Inspector值/场景与证据路径详列Stage04-Acceptance.md。Stage12包含本地OAG密钥，禁止输出全文或提交。数据394唯一机场对、94起点、182终点、215端点；机场目录4134不等于全部有航线。

下一步：用户验收阶段4；取得明确授权后才推进阶段5。Isochrone仍暂缓，真实房间识别、中文系统键盘、手势/双目及性能不在本次Editor通过范围内。不要再报告生产Start仍false或护照先开入口未修。

## 2026-12-07 最新补充：4.7条、航线展开与514条数据

此节优先于同日早期5条及立即确认的行为。详见Stage04-Revision-2026-12-07.md。

用户最新目标为至少500条航线；已完成Editor限额补采，实际514唯一机场对（新增120）、283端点机场、278城市分组、95国家/地区、98起点，持久库和随包库一致，所有记录保留起落UTC，0数据校验错误。29次请求，新增EVN/KGL/VTE/TIA，已停止补采。原394条随包备份保留在SourceAssets；无密钥输出。

推荐显示改为4.7（4完整+1部分），仍最多10条；Focus和地点均扩展右侧，地点底部控件各一行。点击航线/卡片在列表内自动滚动并增高展开，显示机场全名、采集时刻和大圆距离；同一条再次点击折叠恢复全部航线，Continue才确认。GlobeRouteClickTarget的16碰撞段跟随曲线，鼠标/手部近触/XRI入口共享选择，UI优先；没有头显输入验收。

舷窗仅自习阶段开启；started期间新旧航班选择入口均锁定，暂停不解锁，护照仍可用。护照设置的结束本次自习保存部分航程为paused，关闭舷窗并解锁选航班；流程/重设房间按钮在自习期间禁用。源departureUtc初始化舷窗时间，恢复清旧缓存。修复同帧打开即搜索的目录/地球聚焦时序。

44项EditMode通过；RoutePreviewRevisionAcceptance、StudyStageGuardAcceptance、FullBoardingResumeUIAcceptance通过。Focus总览/展开、右侧独立详情、地点分行截图已打开检查。since4461无新增error，编译错误0/warning1。正式存档路径恢复，无模拟器/真机/PDF，无Git提交；仍为阶段4。

## 2026-12-07 最新补充：出发地切换、展开分割线与时间图标

专注模式起点不是固定SIN。右侧OriginButton（显示当前城市，如Singapore ▾）打开UI04A，选择已有出发航线的城市后返回FocusList并重算推荐；已用实际UI切换EVN/Yerevan验证。起点可选范围为当前离线库有出发航线的城市，不是全部4134机场。

RecommendedRouteView新增展开区分割线，跟随Inline route details激活，折叠隐藏。Inspector参数：Divider Color、Divider Thickness、Divider Horizontal Inset、Divider Vertical Offset。未改既有材质和模型参数。

FlightUIIcon枚举末尾追加Morning/Afternoon/Night/Dawn，原枚举序号不变。时段按源记录当地小时：00:00–05:59凌晨（月/星+地平线），06:00–11:59上午（日出），12:00–17:59下午（太阳），18:00–23:59夜晚（月/星）；缺当地时间时明确显示UTC并按UTC分类，缺时间不显示图标。日期差按双方当地日期判断，仅跨日显示+1/+2/-1等。仅一端有当地日期时不混合UTC判断；双方无当地日期时才共同用UTC。DateTimeOffset.DateTime保持原壁钟时间，不随电脑时区转换。

RoutePreviewRevisionAcceptance.TimeDetails覆盖出发地实际切换、时段边界、含时区23:30保持、同日/+1/-1及真实ACC-LHR夜晚起飞/凌晨到达跨日显示，展开/折叠分割线断言。证据Focus_Changed_Origin_EVN_Editor.png、Focus_Time_Icons_NextDay_Editor.png、Focus_Time_Icons_Layout_Editor.png和Time-Details-Origin-Results.txt位于Screenshots/Stage04；截图已查看。没有API请求、模拟器/真机操作或PDF。


## 2026-12-07 最新补充：专注右侧选择、换批、多洲偏好及UI清理

此节覆盖旧的直接点城市即应用行为。专注出发地使用UI06右侧待确认页，可选任意/城市，确认才应用，返回取消。UI07在推荐面板右侧提供目的地洲多选，任意出发地时生效，无勾选不限，无结果不越界回退。UI08排序/偏好/换批均场景关联真实Prefab；动态城市目录和推荐卡片仍按数据生成。完整参数、源码职责、证据及局限见Stage04-FocusDiscovery-Prefabs.md。

换批使用本地完整合格池，先±15分钟/洲过滤与排序，再最多10条循环分批；不足一批禁用，条件变化重置首批。没有API请求。52项EditMode通过，DiscoveryControls、清理后完整值机恢复、自习门控回归通过；最终正式Start/路径恢复、无Missing Script、三项Prefab关联均已核查并保存。console since4592无新增error。

退休旧搜索玻璃UI与Selected flight旧详情已删除，保留FlightSearchPanel兼容代码并禁用旧UI，去除空Canvas外壳移入代码组。其余有业务引用的隐藏面板保留。截图Focus_Origin_Right_Prefab_Editor、Focus_Origin_Right_Layout_Editor、Focus_Refresh_Batch_Editor、Focus_Continent_Preferences_Prefab_Editor、Focus_Preferences_Layout_Editor已检查。仍为阶段4，无模拟器/真机/PDF，无Git提交，禁止输出或提交本地密钥场景。

## 2026-12-07 当前最高优先级状态：阶段4关口通过，阶段5已进入

本轮用户授权“阶段4均已完成则进入阶段5”。Stage04-Gate-Audit-2026-12-07.md已逐项核查阶段4真实数据/专注/值机/恢复的Editor证据，阶段4范围完成；Isochrone仍明确暂缓，设备验收不是阶段4已通过范围。最新实际库514/98起点/283端点/95国家地区、五洲，正式离线/非Demo、随包一致。最新UI刷新已为FlightUIIcon.Refresh循环箭头，无文字；不改原按钮位置/材质，DiscoveryControls复跑通过。

现在阶段5进行中：Android ARM64/IL2CPP验证APK已构建成功0错误20警告，build_ae0323c69792，builds/FlightSelection_Stage05_2026-12-07.apk，145587213 bytes。首次构建发现MealPlacementDisc无效，已拆同名文件、修正原局部MonoScript指针、绑定原来为空的surface，保留deskMargin/Transform；Editor桌面约束通过、最终APK警告消失。FinalAudit增强空Component检查并通过。TimeDetails/AnyOriginSort已改新UI06确认路径且复跑通过。

APK packedAssets包含Stage12/离线库/机场目录/MealPlacementDisc，Manifest min29/target36、ARM64，密钥字面值解压扫描0命中，Editor配置未丢失。16个native库中9个ELF PT_LOAD未达到16KB；Unity仅报其中5项，SDK两手prefab/outline等仍有警告。详情/产物hash/下一步见Stage05-Progress.md。阶段5未完成，真机/模拟器均未启用，仍等用户通知；无SDK升级/无PDF/无Git提交。

接手新聊天先读Docs/FlightSelection/HANDOFF.md。当前场景仍Stage12，生产Start=true、archive测试路径false、room测试路径false；不得输出或提交含本地OAG密钥的场景及备份。旧日志关于未进入阶段5、394条、原出发地即时选择和Start仍gated的说法已被本节覆盖。

## 2026-12-08 最新：整组模型开关、无关闭按钮与可编辑动态模板

此节优先于前述UI05含时间快捷/Change plan及点地球仪打开功能卡的旧行为。仍为阶段5本地优化；未进行模拟器/真机，旧阶段5APK不包含本节修改。

- SpatialObjectMenu.Select点击地球仪直接调用ToggleJourneyFlow：选航班/选座/服务整组开关，再开回UI01；自习/暂停仍禁止打开新航班，护照可用。JourneyFlowVisible用activeInHierarchy识别服务页实际可见，避免隐藏祖先子节点误判。
- UI01无关闭；其余航班子页无关闭且保留返回；UI05隐藏Close/Change plan/Q25...Q120/EditTime，保留顶部返回/主按钮，恢复态终止航程仍保留。隐藏的旧控件保留作兼容模板，不是可见入口。
- UI05新增FlightConfirmationDetails：机场全名、源当地起落时间/UTC回退、+1等日期差、时段icon及大圆公里，所有字段独立RectTransform，在UI05 prefab调，绑定不改位置；空route清残留。
- CheckInPanel原关闭改Back：复核->服务->选座->UI05；隐藏时清服务预览。旁侧洲偏好、辅助卡、历史和HUD收起改确认icon，护照动态放大地图也无叉号。
- 护照重开RoomSetup先CloseForRoomSetup，确保选航班/选座/服务不与房间设置重叠，自习中仍阻止。房间确认后RoomSetup隐藏。
- 新RouteCard_Recommendation.prefab已绑定Route Card Template，推荐行统一从真实模板生成，含可直接编辑的summary/details；Preserve Detail Layout=true，刷新数据不改详情布局。模板带真实数据预览文字。
- 新FlightDirectoryStyle.asset已绑定Directory Style，公开动态国家标题/城市字号、尺寸、列数、间距与状态色，初值保持原代码值；按钮材质仍调各页面CityTemplate。完整两模式左右Prefab映射和调整步骤见UI-Prefab-Navigation-Guide.md。

验证：52/52核心EditMode通过；DiscoveryControls、全新Play NavigationRevisionAcceptance、FullBoardingResumeUIAcceptance、RoomBootBranchAcceptance、StudyStageGuardAcceptance、RoomResetNavigationAcceptance、TimeDetails均通过。相应结果位于Screenshots/Stage04和Stage05；UI05_Confirm_Navigation_Editor.png、Focus_Confirmation_Navigation_Layout_Editor.png、UI05_Confirm_NextDay_Editor.png已查看，跨日真实ACC-LHR22:10->04:50+1/5100km。截图是Editor，不是真机。

开发时导航验收先暴露实际可见性判断及测试Start时序，已修复并用新Play会话复验。外部测试脚本曾有换行/括号编译诊断，已修正，生产源码编译成功。CLI重载期间短暂连接失效，确认同一Editor恢复后继续，没有重启强杀。最终EditMode、正式Start/存档路径、三项Prefab关联与实际空Component检查均通过；无新增控制台error（since4672），未清空历史。

当前新源码未重建APK，禁止拿旧包代表最新导航。新增源FlightSelectionNavigation.cs、FlightConfirmationDetails.cs、FlightDirectoryStyle.cs；更改SpatialObjectMenu/HomeCard、CheckInPanel、FlightSelectionPanelController、VerifiedJourneyResumeUI、RecommendedRouteView、FlightUIIcon、PassportArchiveView及相关prefab/场景。备份Library/FlightSelectionBackups/NavigationRevision/仅本地，场景可能含key，不提交/输出全文。无Git提交，无PDF。新聊天务必再读本节与指南。
