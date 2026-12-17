# 阶段 3：地球适配与目录联动验收

日期：2026-12-05（北京时间）。状态：Editor 范围实现与验证完成，待用户视觉验收；未进入阶段 4。

## 范围与保留项

场景：`Assets/AirplaneMode/Scenes/Stage12_FlightSelectionUI.unity`。沿用阶段 2 六个独立 Prefab、共享 draft 和当前地球材质。未修改用户已调整的材质、模型位置或面板尺寸。左侧面板 Y=-10°、右侧 Y=+10°。本阶段新增的 Reset 按钮和地理图层参数可单独调整。

真实全球航线与可信参考时长仍属于阶段 4。目前城市/机场/航线交互使用明确标注 Demo 的 fixture；Natural Earth 只提供地理边界，不提供航线或时长。正式开始按钮的阶段 4 限制保持不变。

## 实现

| 文件 | 本阶段职责 |
|---|---|
| Scripts/FlightSelectionGlobeAdapter.cs | IGlobeAdapter、自动定位/手动中断、1–3 逻辑缩放、分级滞回、候选/选中/保存航线、飞机切线姿态、城市点选与优先级、切平面标签、屏幕重叠过滤、淡入淡出、Reset |
| Scripts/GlobeGeographicLayers.cs | Natural Earth 国家/大洲标签、合并边界网格、球面局部聚焦、运行时细分副本、销毁时恢复原网格；国家标签避让城市标签 |
| Scripts/GlobeControllerInput.cs | XRI 单控制器旋转、双控制器缩放、UI 命中优先过滤、选择期间屏蔽城市点击 |
| Scripts/GlobeSpinInput.cs | Editor 鼠标二维拖动/滚轮与原有手势入口共用适配器，UI 优先 |
| Scripts/HandPinchInteract.cs | 手指捏合旋转、双手距离缩放、第二只手加入时禁止误点城市、双手时禁止叠加单手旋转、释放一只手后仍保持交互锁 |
| Scripts/FlightSelectionPanelController.cs | continent-tab/destination-directory/route-card/globe/origin-panel 来源事件；城市选中样式、清搜索、切 Tab、滚动定位；改时间清除旧目的地高亮 |
| Scripts/FlightSelection/GlobeGeometry.cs | 经纬度球面坐标、大圆弧、近对跖点处理、球面聚焦函数、切平面标签方向、分级滞回纯函数 |
| Shaders/GlobeGeographicLines.shader | URP 国界透明线、背面剔除、instancing/stereo 宏。Shader 引用序列化到组件，避免仅 Shader.Find 导致发布剥离 |
| Data/FlightSelection/FlightSelectionSDF.asset | 保留新增国家文字产生的动态字形、图集与字距缓存；未改字体调节参数 |

以上路径均相对 `Assets/AirplaneMode/`。

地球保持固定物理范围，放大中心地理区域，而不是缩放 FlightSelectionRoot。底图、全息层、国界、城市、轨道和飞机使用相同球面投影。原始 Mesh、材质不被写入；地球两层各使用运行时细分副本。近邻起终点标签可错开并用引线连接真实锚点；航线端点始终使用机场坐标，不随标签避让移动。没有轨道中间球标，飞机副本禁用底座和支架。

预览飞机沿航线循环演示；保存航程飞机根据持久化进度定位，点击打开恢复态。当前旧 v1 存档使用旧流程锁定的 focusMinutes 作为模拟分母，不冒用 Demo 的 D；v2 的真实 D/simulationTargetSeconds 业务接入仍归阶段 4。大圆弧是可视化示意，不代表真实航管飞行路径。

## Inspector 调节位置

选择 `FlightSelectionRoot/GlobeRoot · Stage 2 layout preview`（保留旧对象名，避免重建引用）。

| 组件/参数 | 当前值与用途 |
|---|---|
| Flight Selection Globe Adapter / Selection、Font、Route Material、Aircraft Template | 绑定已有 Controller、FlightSelectionSDF、RoutePulse 与飞机模板 |
| Aircraft Length / Preview Lap Seconds | .025 m / 12 s；模型目标大小与演示周期 |
| Surface Radius / Arc Height | .323 m / .045 m；机场表面锚点半径与抬升高度 |
| Logical Zoom | 1–3；中心球面放大，物理 scale 不变 |
| Regional Enter/Exit | 1.45 / 1.30 |
| City Enter/Exit | 2.25 / 2.05 |
| Label Budget / Label Fade Seconds | 20 / .15 s；城市标签预算与淡入淡出 |
| Label Screen Size | 100×30 设计基准；生成标签矩形为该值×1.5，重叠按实际投影矩形计算 |
| Label Reference Distance / Label Scale Limits | 1.5 m / .8–1.6；按观看距离补偿标签角尺寸，限制最大放大；国家标签使用相同补偿 |
| Rotate Seconds / Route Draw Seconds | .5 s / .4 s；自动定位与航线绘制 |
| Drag Degrees Per Pixel / Hand Degrees Per Metre | .35 / 500；鼠标与近场手势灵敏度 |
| Candidate Color | 未选候选航线颜色/透明度 |
| Globe Geographic Layers / Geography Json、Boundary Shader、Surface Visuals | natural-earth-110m、Globe Geographic Lines、两个现有球面 MeshFilter |
| Boundary Color / Width / Surface Offset | 国界颜色、.0007 m 线宽、.006 m 浮离量；运行时可调 |
| Country/Continent Font Size | 18 / 26；新增地理标签字号 |
| Country Label Budget / Label Fade Seconds | 12 / .15 s |
| XR Simple Interactable / Colliders | 仅地球 SphereCollider；Multiple 选择由输入组件在运行时设置 |
| Globe Controller Input / Globe | 本地适配器引用；不改 XR Loader 或 SDK |

完整值见 [Inspector-Parameters.json](Screenshots/Stage03/Inspector-Parameters.json)。实际 Editor 窗口截图：[适配器](Screenshots/Stage03/Inspector_Adapter_Editor.png)、[缩放参数](Screenshots/Stage03/Inspector_Zoom_Editor.png)、[地理图层与绑定](Screenshots/Stage03/Inspector_Geography_Editor.png)。未使用曾造成 D3D12 崩溃的 Inspector capture 命令。

## 截图验收

所有图片为 Unity Editor Play Mode 相机渲染或实际 Editor 窗口截图。独立图隔离目标层；空间布局图隔离 FlightSelectionRoot，保留真实组件姿态和尺寸，深色背景便于检查布局。这些不是 PICO 截图，不是生图，也不是完整 MR 房间画面。相机仅在测试运行时调整，退出后恢复场景参数。

| 证据 | 截图 |
|---|---|
| Global / Regional / City | [Global](Screenshots/Stage03/Global_Independent_Editor.png) · [Regional](Screenshots/Stage03/Regional_Independent_Editor.png) · [City](Screenshots/Stage03/City_Independent_Editor.png) |
| A 首页 / B 三条候选 / B2 确认 | [A](Screenshots/Stage03/Layout_A_Global_Editor.png) · [B](Screenshots/Stage03/Layout_B_Candidates_Editor.png) · [B2](Screenshots/Stage03/Layout_B2_Confirmed_Editor.png) |
| C 欧洲 / C 已选巴黎 / C 城市缩放 | [Regional](Screenshots/Stage03/Layout_C_Regional_Editor.png) · [Paris](Screenshots/Stage03/Layout_C_Selected_Editor.png) · [City](Screenshots/Stage03/Layout_C_City_Editor.png) |
| D 保存航程 | [Resume](Screenshots/Stage03/Layout_D_Resume_Editor.png) |
| 六个独立面板 | [UI01](Screenshots/Stage03/UI01_Home_Independent_Editor.png) · [UI02](Screenshots/Stage03/UI02_Duration_Independent_Editor.png) · [UI03](Screenshots/Stage03/UI03_Candidates_Independent_Editor.png) · [UI04](Screenshots/Stage03/UI04_GlobeCitySync_Independent_Editor.png) · [UI04A](Screenshots/Stage03/UI04A_Origin_Independent_Editor.png) · [UI05](Screenshots/Stage03/UI05_SelectedCity_Independent_Editor.png) |
| UI03 滚动到底，展示第三张完整卡片 | [UI03 scrolled](Screenshots/Stage03/UI03_Candidates_Scrolled_Independent_Editor.png) |

`City_Linked_Editor.png` 为较早开发截图，不属于本轮最新验收图。

## 测试结果与复现

- 24 项 EditMode 测试通过：13 项数据/匹配/进度/持久化，11 项地理/标签方向/缩放测试。包括新加坡及巴黎、两极、日期变更线、近对跖点、三个 zoom 的半径和端点守恒。
- 31 项实际 Play Mode 检查通过，见 [FunctionalResults](Screenshots/Stage03/Stage03-FunctionalResults.txt)。包括帧在推进、首次 Reset、Europe Tab→Regional、目录 Paris→地球/UI05、地球 Kuala Lumpur→Asia/目录/UI05、标签切平面与避让、机场端点、弧高、缩放上下界、交互锁、自动定位中断、固定中心/scale、三条候选、时间修改清旧高亮、保存进度与恢复入口。
- XRI 合成控制器接线检查通过，见 [XRIResults](Screenshots/Stage03/Stage03-XRIResults.txt)。SelectEnter、单控制器旋转、双控制器距离缩放不叠加旋转、SelectExit 解锁。此测试不代表硬件追踪验收。
- 飞机回归：最大世界 AABB 边长约 .0289 m（随姿态变化），切线方向 dot=1.0000，无可见支架/底座，源模型不变。
- 运行查询 Regional 国家标签数为 12；只有有效航线目录里的城市可选择。
- 最终场景扫描缺失脚本=0，国界 Shader 编译错误=0，左右角度=-10°/+10°，Play Mode 已退出；见 [FinalAudit](Screenshots/Stage03/Stage03-FinalAudit.txt)。
- 最终控制台错误=0、编译失败=false，保留 1 条未知 Behaviour 缺脚本启动警告；较早运行还出现过 PICO Hands 重复 descriptor 提示。未清空用户控制台。编辑态及运行态的非持久化 GameObject 缺脚本扫描均为 0，未知提示未定位到场景对象；不把警告记为零。开发中曾出现的 iterator 编译错误已修复，历史日志仍保留。

验证脚本位于 `Docs/FlightSelection/Verification/`：`Stage03Acceptance.cs`、`Stage03ControllerAcceptance.cs`、`Stage03CurrentAcceptance.cs`、`Stage03FinalAudit.cs`。运行前确认 Stage12 场景。前三者需 Play Mode；FinalAudit 需 Edit Mode。可通过 `unity command script run --file <完整文件路径> --entry <类名>.Run --project-path D:\AmenUnityProject\AirplanemodeStudy` 执行。批量运行使用临时 archive 并在 finally 恢复 Home/Draft PlayerPrefs，不覆盖用户真实存档。辅助 BindStage03 仅用于首次接线，日常验收无需重跑。

人工复现：打开小地球仪；拖动球面和滚轮缩放；选 Destination→Europe→Paris；重置视角并点地球城市；选 Focus→25min 查看三条候选，滚动到第三条，选卡片并继续；使用 Reset 确认选择仍在。Editor 使用鼠标/系统键盘；PICO 原生中文 IME、真实手势/控制器射线、双目与性能未在本阶段设备上验收，按用户要求未启用模拟器或真机。

## 数据与下一阶段

Natural Earth 110m：177 个国家、287 个外环、8755 个简化点。来源、公共领域条款、原始文件 SHA256 与导入脚本在 `SourceAssets/FlightSelection/`；运行 JSON 在 `Assets/AirplaneMode/Data/FlightSelection/Geography/`。不新增大型 GIS 引擎或付费资产。

本阶段修改集中于上述脚本、GlobeGeometryTests、Stage12、地理数据、Shader、证据与状态记录。用户已有材质、Stage11、EditorBuildSettings 等未提交改动不纳入本阶段代码提交。

下一步等待用户验收批准阶段 4，再接入真实全球航线/时长及 v2 航程业务，并验证 cabin 信息、正式开始与恢复流程。当前不宣称这些阶段 4 功能已经完成。
