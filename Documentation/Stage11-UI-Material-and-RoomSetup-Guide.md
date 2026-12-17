# Stage 11 UI 材质与 Room Setup 指引 / UI Material and Room Setup Guide

本次升级直接编辑 `Stage11_DigitalTwinUI.unity`，没有重建场景、重设既有材质数值，亦没有改动用户原先手调的参数。需要再次绑定组件时，调用 `UpgradeDigitalTwinScene.All()`；不要调用 `BuildDigitalTwinUI.All()`，后者从 Stage 10 重新生成场景。

## 面板材质 / Panel material

选择面板的 `Image > Material`，Shader 为 `AirplaneMode/DigitalTwinGlass`。属性以中英文分组显示：

| 区域 / Area | 参数 / Parameters | 功能 / Function |
| --- | --- | --- |
| 01 基础玻璃 / Base glass | `_Body`, `_Edge`, `_Color`, `_Aspect`, `_Radius`, `_Border` | 面板基色与透明度、边框基色、整体染色、宽高比、圆角与边框宽度。 `_Aspect` 应与面板宽高比一致。 |
| 02 边框渐变 / Border gradient | `_EdgeGradientStart`, `_EdgeGradientEnd`, `_EdgeGradientAngle` | 默认两色渐变。起色与终色乘以 `_Edge`，不会覆盖原边框基色。角度按 UI UV 计算。 |
| 03 边框走光 / Border flow | `_FlowColor`, `_FlowBrightness`, `_FlowSpeed`, `_FlowWidth` | 沿外框移动的流光颜色、亮度、速度和宽度。 |
| 04 上下闪烁 / Top-bottom blink | `_BlinkColor`, `_BlinkBrightness`, `_BlinkSpeed` | 上下边框交替闪烁的颜色、亮度和速度。 |
| 05 原有圆形渐变 / Original radial | `_RadialColor`, `_RadialBrightness`, `_RadialCenter`, `_RadialSpreadX`, `_RadialSpreadY` | 原有单个面板圆形渐变；保留现有调节值。中心用 0–1 UV，横纵扩散可独立设置。 |
| 06 透明度和选中 / Opacity and selection | `_BorderOpacity`, `_Selected`, `_Glow` | 边框透明度、选中发光强度及选中光色。 |

### 在材质中追加渐变圆 / Add radial circles in the material

在 Project 窗口选中实际的 `Panel_*.mat` 或其他使用 `AirplaneMode/DigitalTwinGlass` 的材质。材质 Inspector 底部有 **材质渐变圆 / Material gradient circles**，点击 **+ 面板圆 / Panel circle** 或 **+ 边框圆 / Border circle**。每个圆可编辑 **Color and alpha / 颜色与透明度**、**Brightness / 亮度**、**Center UV / 圆心坐标**、**Spread X / 横向扩散**、**Spread Y / 纵向扩散**，也可删除或更改作用区域。设置保存为材质旁的 `.gradients.asset`，Shader 直接读取同目录自动生成的 `.circles.asset` 纹理；无需给面板挂额外组件。`GradientCircleSample.mat` 包含面板圆和边框圆各一个，可在 Inspector 查看入口，未绑定到场景。

渐变圆现在只由材质 Inspector 管理。材质 Shader 直接采样渐变配置纹理，不需要在面板上添加额外组件。用户手调的旧材质字段不受新增圆列表影响。材质圆越多，像素 Shader 成本越高，请在 PICO 设备上按实际帧率控制数量。

### 多色边框渐变 / Multi-stop border gradient

在材质 Inspector 底部点击 **+ 边框多色 / Edge colors**，即可在 `边框色标 / Edge color stops` 中增加色标，并在材质里调整 `_EdgeGradientAngle`。色标会烘焙到同目录 `.edge-gradient.asset`，材质 Shader 直接采样。色标颜色乘以已有 `_Edge`；白色代表保持原基色，深色压低对应边框位置的颜色。取消 `多色边框 / Multi-stop edge` 后使用材质上的默认两色渐变。

### 悬停动效 / Hover motion

`SpatialPanelHoverTween` 使用 Unity 内置 `AnimationCurve`，默认 0.18 秒放大至 1.025 倍，退出时回到原始比例。可在组件中调节 `Hover Scale / 悬停缩放`、`Duration / 过渡时长`、`Easing / 动效曲线`。不会改动面板位置或材质。

## Room Setup 三个按钮 / Three buttons

| 按钮 / Button | 作用 / Action |
| --- | --- |
| `Use virtual desk` / 使用虚拟桌面 | 显式启用虚拟桌面和虚拟地板；Unity Editor 预览本身使用此回退数据，不代表真机识别成功。 |
| `Scan room` / 扫描房间 | Android 真机调用 PICO `StartSceneCaptureAsync`，随后查询桌面与地板锚点。Editor 中使用虚拟回退。 |
| `Confirm desk` / 确认平面 | 重新计算布局，只在桌面、地板追踪有效且摆放空间合格时确认。 |

桌面识别以 PICO Scene Capture 的 `Table` 语义锚点为输入：读取 3D box 和 anchor pose，桌面法线偏离竖直向上不得超过 `maximumTiltDegrees`（现有默认 12°）；桌面面积不得小于 `minimumArea`（默认 0.45 m²），并预留 `edgeMargin`（默认 0.08 m）。地板必须有 `Floor` 语义锚点、有效多边形和至少 `minimumFloorArea`（默认 1.5 m²），法线也需满足倾角阈值。`DeskPlacementManager.UpdateLayout()` 再检查桌面四件物体的横向占用、深度，以及地板行李箱落点在地板多边形内；只有 `LayoutValid` 且桌面与地板追踪有效，`ConfirmSurface()` 才将 `Confirmed` 置为 true。

这里的“识别到”是语义锚点通过几何与布局阈值，不是对真实桌面上所有杂物的视觉检测。真机 Room Capture 流程仍需设备验收。

## Service Selection 模型预览 / Service preview

`CheckInPanel` 中同一行的餐食、饮品、休息、氛围按钮分别写入一个枚举值，`Tint` 只标亮当前值，构成行内互斥。餐食、饮品和开启的休息项调用 `ServiceSelectionPreview`：在桌面偏移位置创建对应 Stage 07 prefab，暂时换成 `ServicePreviewScan` 扫描材质，扫描结束恢复原贴图材质。选择关闭休息提醒时没有对应物体，预览清除。氛围选项控制后续客舱设置，没有独立服务模型。切换页签或关闭选座界面会清除预览。

场景绑定：`CheckInPanel.servicePreview` → 同一 Canvas 上的 `ServiceSelectionPreview`；其 `service` → `CabinServiceController`，`surface` → `RoomSurfaceProvider`，`session` → `FlightSessionManager`。桌面偏移、扫描时长与颜色在组件 Inspector 可调。
