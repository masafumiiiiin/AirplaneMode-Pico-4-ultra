# Airplane Mode XR 自习室｜开发交接手册

**2026-11-29 Stage10 更新**：当前入口已改为 `Assets/AirplaneMode/Scenes/Stage10_ReferenceFlightUI.unity`，当前 APK 为 `builds/Stage10_ReferenceFlightUI_AirplanemodeStudy.apk`。下文第 1–14 节主要记录 Stage09 及更早阶段；涉及“当前 Stage09”的表述请以末尾第 15 节和本更新为准。Stage10 已在 Unity Editor 运行并构建 Android APK，未做 PICO 模拟器或真机测试。

**工程** `D:\AmenUnityProject\AirplanemodeStudy`　**基线** 2026-11-29　**目标读者** 接手 Unity 工程的客户端、XR、技术美术与测试开发人员  
**文档依据** 工程中的实际 C#、场景、材质、包清单、`development-state.json` 与 `reports/stage-XX/`；概念图只用于设计意图，不作为运行证据。

## 1. 先看结论与交接边界

当前入口场景为 `Assets/AirplaneMode/Scenes/Stage10_ReferenceFlightUI.unity`。它从 `Stage09_ClearSpatialUI.unity` 生成，按参考图增加航班列表和大地球、L/R 剖面选座、双栏飞行专注 UI；Stage09 是回退点。阶段 0–8 的本地工作已完成；阶段 9–10 已完成 Unity Editor 内集成、UI 和 Android APK 构建，但 **PICO 4 Ultra 真机验收未做，不能标为设备完成**。用户明确要求暂不使用 PICO 模拟器，真机验收待后续指示。`EditorBuildSettings` 现指向 Stage10。

工程采用 Unity 6000.6.10f1、URP 17.6.0、uGUI World Space Canvas、PICO Integration SDK 3.4.0、XR Hands 1.10.0、XR Interaction Toolkit 3.7.0。PUI 是设备 OS 条件，不是 Unity 包。Android 使用 PXR Loader、IL2CPP/ARM64、minSdk 29。当前 APK 在 `builds/Stage10_ReferenceFlightUI_AirplanemodeStudy.apk`，只完成本地构建，没有安装和运行。Unity 6.6 高于该 PICO SDK 官方最高支持的 Unity 6.3，五个厂商原生库仍有 16 KB 对齐警告；请在设备接入后处理验证，不要将 Editor 结果写成真机结果。本工程当前是 Integration SDK XR/MR 应用，尚未证明为 PICO OS 6 多应用 Spatial 应用。

## 2. 工程目录和运行分层

| 位置 | 作用与接手时的检查点 |
|---|---|
| `Assets/AirplaneMode/Scenes/Stage01_...` 至 `Stage10_...` | 每阶段保留独立场景，后阶段在前阶段基础上扩展。Stage10 为当前入口，Stage09 可作本轮 UI 回退基线。 |
| `Assets/AirplaneMode/Scripts/` | 运行脚本按 RoomSetup、Home、Flights、Cabin、Archive 和空间抓取职责分层；Stage10 增加 `SeatCutawaySelection.cs`。 |
| `Assets/AirplaneMode/Editor/` | Stage02–10 场景构建与 UI 工具、Stage03–10 Android 构建器；只在编辑器运行。 |
| `Assets/AirplaneMode/Data/Stage03/` | `routes.json` 离线机场/航线样本和 `FlightSearchConfig.asset`。 |
| `Assets/AirplaneMode/Data/Stage04/` | `SeatSelectionConfig.asset`；座位区域和侧别预览参数。 |
| `Assets/AirplaneMode/Models/Stage02/` | 五个 Blender 原型 FBX；用户将自行替换正式模型。 |
| `Assets/AirplaneMode/Prefabs/Stage07/` | 三套餐食、三套饮品与休息提醒预制体。 |
| `Assets/AirplaneMode/Materials/`、`Shaders/` | URP 模型材质、玻璃 UI、窗外天空、进度环和模型外描边。 |
| `reports/stage-XX/` | 阶段测试、参数、视觉差异、截图与未验证项；证据来源需保持 Editor/设备分离。 |
| `Documentation/`、`development-state.json`、`DEVELOPMENT-RESUME.md` | 开发交接与恢复入口。任何后续阶段应同步更新状态和证据。 |

运行职责链：`RoomSurfaceProvider` 给出桌面状态 → `DeskPlacementManager` 计算可放置区域 → `SpatialObjectMenu` 管理五个实体入口；`FlightSearchSession` 保存当前航线和专注时长 → `FlightSessionManager` 保存本次值机偏好与航程状态 → `TicketPrintController` 管理模拟登机牌 → `CabinExperienceController` 使用同一计时源运行 MR/VR → `CabinServiceController` 根据计时生成提醒 → `FlightArchiveController` 经 `FlightArchiveStore` 保存快照、完成记录与历史。多个面板只展示或编辑这条链中的状态，不能把面板显隐当成航程状态。

状态枚举在 `FlightSessionManager.JourneyState`：`Home / FlightSearch / CheckIn / SeatSelect / TicketPrinting / Boarding / InFlight / Arrival / Archived / Paused / Interrupted / ResumePending`。RoomSetup 属于前置空间流程，不在该枚举内。当前专注秒数由 `CabinExperienceController.elapsedSeconds` 持有；航线与分钟数由 `FlightSearchSession` 持有；`FlightSessionManager` 的 `RouteId`、`FocusMinutes` 从搜索会话读取。避免增加第二套计时器或重复的航线真值。

## 3. 阶段 0–1：工具链、房间扫描与桌面确认

**阶段 0（配置）**：`Packages/manifest.json` 声明 URP、uGUI、XR Hands、XRI 和 PICO SDK；`ProjectSettings` 配置 Android PXR Loader。`PicoMrSceneBootstrap.cs` 在 Editor 启用预览相机和地面并关闭 Android rig；Android Player 反向切换，并请求 PICO 视频透视效果。该条件编译行为使 Editor 的可见桌面只是预览，不是 Room Capture 真数据。

**`RoomSurfaceProvider.cs`**：Android 端启动 Scene Capture 数据提供者，查询语义为 Table 的 scene anchors，读取 3D box、锚姿态和尺寸，筛选最大合格水平平面；`minimumArea`、`maximumTiltDegrees`、`edgeMargin`、`refreshSeconds` 均为 Inspector 参数。刷新锚时若跟踪失败，设置 `TrackingValid=false` 并发出 `Changed`。`StartNewRoomScan()` 触发系统扫描，`UseVirtualFallback()` 明确标记 `[VIRTUAL]`；Editor 启动默认虚拟桌面。它**没有证明能识别真实桌面上的键盘/杯子**。

**`DeskPlacementManager.cs`**：订阅 `surface.Changed`，把 `Desk Preview` 的 BoxCollider/可视网格和真实桌面边界放在桌面顶面；按五个固定 footprint、`edgeMargin` 与 `itemSpacing` 计算 `LayoutValid`，更新 `Footprints/Passport|Globe|Collection|Airplane|CheckIn` 标记。`ConfirmSurface()` 仅在有效且正在跟踪时置 `Confirmed=true`；跟踪丢失或平面不足时撤销确认。替换模型时必须复核 footprint 与实际外包围盒。

**`RoomSetupDisplay.cs`**：绑定 `surface`、`placement`、状态 Text 和三枚 Button。`OnEnable` 订阅两个 `Changed` 事件，`OnDisable` 解除；按钮运行时分别连接 `UseVirtualFallback`、`StartNewRoomScan`、`ConfirmSurface`。若重做 UI，要把 `statusText`、`virtualDeskButton`、`scanButton`、`confirmButton` 拖回对应字段；按钮点击处理是在脚本 `Awake` 注册的，不必在 Inspector 再重复 OnClick。

**绑定路径**：场景根中的 `RoomSurfaceProvider` → `DeskPlacementManager.surface` → `RoomSetupDisplay.surface/placement` → `SpatialObjectMenu.placement/surface/roomSetupCanvas`。桌面确认后才显示五个主菜单物件；状态文字应能明确区分真实锚和虚拟兜底。真机扫描、重定位和碰撞仍需设备验收。

## 4. 阶段 2：实体物件主菜单、护照和行李箱

**`SpatialObjectMenu.cs`**：持有桌面放置管理器、表面状态、五项 `SpatialMenuItem[]`、局部卡片和扫描 Canvas；根据 `placement.Confirmed` 切换物件/房间设置显示。`Select()` 把被选物件交给局部卡，`Refresh()` 同步桌面状态。Editor 的 `editorAutoConfirm` 是预览便利逻辑，不等同于设备空间确认。

**`SpatialMenuItem.cs`**：每个物件根上的入口脚本。`kind` 对应 Passport、Globe、Collection、Airplane、CheckIn；`modelRoot` 指模型视觉，`slot` 指桌面吸附位，`menu` 指上级。XRI `XRGrabInteractable` 的 hover/select 事件在运行时注册为高亮、抓取激活、放下吸附；手势代码也可调用 `BeginHandGrab/EndHandGrab`。`PlaceOrSnap()` 判断物件是否回槽，`SnapToSlot()` 恢复初始位置。模型替换时保留交互根、Collider、Rigidbody、XRGrabInteractable 与这些字段。

**`HandPinchInteract.cs`**：读取 XR Hands 左右手关节，使用 `pinchStart`、`pinchRelease` 的滞回阈值与 `touchRadius` 识别抓取、放下、地球旋转；未确认桌面时释放当前手持目标。它还处理双手缩放地球仪。请在真机检查关节有效性、手势距离、释放后的安全放置；Editor 无法证明物理手势可靠。

**`SpatialHomeCard.cs`**：只在选中模型旁打开 World Space 信息卡。`Show(item)` 设置标题/说明，`Primary()` 根据物件类别执行：护照开合、地球搜索、行李箱开合、飞机新航程、值机入口；`nextPageButton/previousPageButton` 调用护照页组件，`historyButton` 打开归档。`actionButton`、`closeButton` 在 `Awake` 注册；`cardRoot` 必须指向可单独显隐的局部面板，而不是模型根。

**`PassportFlip.cs`**：封面铰链的开合插值和 `recordPage` 显隐；`Toggle/Close` 为外部入口。**`PassportPageBook.cs`**：管理 `pageHinges[]`、当前页、`Next/Previous/ResetPages`，由局部卡的翻页按钮调用。替换护照网格时必须保持书脊 pivot 与每页 hinge 的旋转方向，不能把整本书作为一块网格来替换，否则翻页失效。

**`CollectionCaseOpen.cs`**：对行李箱箱盖 hinge 进行开合；实体收藏入口在 Stage05/08 后接票据和历史。替换箱体时保持箱盖独立 pivot 与 `lidHinge` 引用。**`GlobeFocus.cs`**：地球仪的展开/收起动画状态，由卡片主操作触发。**`HandPressTarget.cs`**：给 World Space uGUI Button 外加可被 3D 手指碰到的 BoxCollider；`Press()` 检查 `button.interactable` 后调用同一 Button 的 `onClick`，因此手指与鼠标共享行为。

**编辑器构建器 `BuildStage02.cs`**：在 Stage01 上创建五个物件根，按顺序配置 `kind/modelRoot/slot/menu`，加入 Collider、运动学 Rigidbody、`XRGrabInteractable`；给护照、地球和行李箱添加动画组件；创建 `Selected Object · Local Spatial Card`、`EventSystem/InputSystemUIInputModule`，连接 `SpatialObjectMenu.card` 与卡片的 Text/Button。重做模型时一般只换 `modelRoot` 子层；重建场景会覆盖手工场景改动，先备份或用新阶段构建器。

## 5. 阶段 3：离线航线、地球仪轨迹与搜索 UI

**`FlightSearchConfig.cs`** 是 ScriptableObject，暴露 25–4320 分钟、容差 30 分钟、5 分钟舍入、候选数、地球半径/轨迹高度/线宽/分段数、旋转敏感度与双手缩放上下限。资源路径 `Data/Stage03/FlightSearchConfig.asset`，不能把它误认为每次航程可持久化的用户数据。

**`FlightRouteCatalog.cs`** 定义 `AirportSample`、`FlightRouteSample`、`FlightRouteData` 数据结构，`FlightRouteMath.Surface` 经纬度到单位球坐标，`Arc` 用 Slerp+正弦抬升生成航线弧，`RoundedFocus` 处理时间步长，`Match` 按航班时长差和 ID 稳定排序并返回前 N 条。航线是离线样本，`publishedDurationMinutes` 用于匹配，不应写成实时航班承诺。

**`FlightSearchSession.cs`** 在 `Awake` 从 `routes.json` 解析离线样本，保存 `focusMinutes` 和 `selectedRouteId`，提供 IATA 机场查询。**`FlightSearchPanel.cs`** 管理 `daysField/hoursField/minutesField`、快捷时长、搜索按钮、候选按钮、状态/详情 Text；`Search()` 验证时长并调用 `Match`，候选点击写入 `selectedRouteId` 并通知地球仪，`ShowRoute` 展示当前路线。改变航线或分钟数后，后续值机确认与旧票据需要重新验证。

**`GlobeRouteDisplay.cs`** 持有可旋转地球、轨迹/选中/标记材质、飞机 token、可点 token target 与搜索面板；根据选中航线更新弧线和机标，`Rotate` 和 `SetTwoHandScale` 响应输入。**`GlobeSpinInput.cs`** 使用球形触碰区把单手拖动变成地球旋转。**`RoutePickTarget.cs`** 把地球表面或移动机标的 Collider 点击映射到 `GlobeRouteDisplay.Select(route)`；`useCurrentRoute` 可取动态当前路线。

**绑定路径**：`BuildStage03.cs` 载入 `FlightSearchConfig.asset` 和 `routes.json` 到 `FlightSearchSession`；`GlobeRouteDisplay.session/config/spinningEarth/airplaneToken/airplanePickTarget/panel`；搜索面板 `session/globe/root`，以及三输入框、3 个候选 Button/Text、快捷按钮、搜索/关闭按钮。地球模型子层的 `Earth · independently rotatable routes` 是旋转 pivot。改变航线数量时，候选数组长度、`candidateCount` 与 UI 行数必须同步；目前 UI 是三行。

## 6. 阶段 4：模拟值机、座位与服务偏好

**`SeatSelectionConfig.cs`** 是座位预览参数资产，含默认机中区、左舷窗及 reduced motion 设置。**`SeatSelectionPreview.cs`** 读取模型上的机头/机尾参考 Transform，`Point(region,side)` 计算座位标记位置，`Refresh` 平滑移动选中标记；它是示意位置，**没有真实座位编号**。替换飞机模型时重新绑定 `aircraftNose`、`aircraftTail`、`selectedMarker`。

**`FlightSessionManager.cs`** 是本次航程业务状态。`search` 提供航线与时间；昵称限定预设，座位为 Front/MidWing/Rear 与 LeftWindow/RightWindow，餐食 Standard/Vegetarian/Light，饮品 Water/Tea/Coffee，休息 Off/25/50 分钟，氛围 Quiet/Warm/Daylight。每个 Set 方法使 `preferencesConfirmed=false`；`ConfirmPreferences()` 校验航线和时间，`ConfirmationCurrent` 同时检查确认时保存的路线和时间。`RestoreConfirmedFlight` 为阶段 8 的恢复入口。不得新增证件号码、生日或真实支付数据。

**`CheckInPanel.cs`** 的 `Show()` 要求已有路线，显示座位、服务、确认三个页面；`Refresh()` 同步按钮选中态、预览标记和汇总文字。`Awake` 遍历 `tabButtons`、`nicknameButtons`、`regionButtons`、`sideButtons`、`mealButtons`、`drinkButtons`、`restButtons`、`moodButtons` 注册监听，并连接关闭、确认、出票按钮；按钮数组**顺序必须与 enum 值/预设数组一致**。`Confirm()` 只确认偏好，出票由 Stage05 的打印动作负责。

**绑定路径**：`BuildStage04.cs` 将 `manager.search` 指向 Stage03 会话，绑定 `seatConfig`、`seatPreview`；飞机模型中找 `Airframe_nose`/`Tail_fairing` 并放置 marker。面板 `session/flightSearchPanel/root`、三页 RectTransform、上述 Button 数组、四类汇总 Text 和 `status` 均由构建器赋值。改 UI 时最容易漏的是按钮数组顺序和 `printButton`（Stage05 后添加）。

## 7. 阶段 5：出票、抓取、扫描与收藏显示

**`TicketPrintController.cs`** 校验 `session.ConfirmationCurrent` 后 `Print()`，生成本地模拟 record ID，票据从 `printerSlot` 动画移至 `printerTray`；`IsCurrent()` 比对当前路线、时长和确认偏好，防止改选后旧票继续登机。`RestoreScannedTicket(id)` 用于恢复；`TryScan()` 仅在票据接近扫描中心且仍有效时进入 Boarding；`ReleaseAt(position)` 依据放置位置处理扫描或收藏；`ToggleCollectionMode()` 在 Sticker 与 HangingPass 间切换。`ticketText/scannerStatus/collectionStatus` 与 `scannerLamp` 给出视觉状态。此流程没有真实订票、支付或登机权限。

**`TicketGrabInteract.cs`** 给登机牌模型接上抓取/释放处理，把释放位置交回 `TicketPrintController.ReleaseAt`。**`HandPressTarget.cs`** 也为出票和收藏切换按钮提供 3D 触碰到 uGUI 点击的桥接。实体扫描需要 `scannerTarget` 的世界位置与扫描半径准确，缩放模型后须重检。

**绑定路径**：`BuildStage05.cs` 在 `Stage 05 · Ticket printing and simulated gate` 根加入打印控制器；设置 `session`、票据 Transform、slot/tray、`Scan center`、`Sticker on suitcase`、`Full pass under clipboard clip`、scanner Lamp、三处状态 Text。可抓取票根上是 `BoxCollider + TicketGrabInteract.printer`。`CheckInPanel.ticketPrinter` 指向打印控制器，`printButton` 指向确认页中的 `Print simulated ticket`，并由 CheckInPanel 注册点击。收藏贴纸和完整票据共享同一 record ID，不应创建第二条航程记录。

## 8. 阶段 6：MR/VR 客舱、舷窗和统一计时

**`CabinExperienceController.cs`** 是飞行时段唯一计时控制器。`TryEnter(MRWindow/VRCabin)` 要求有效的已扫描票据，固定 `cabinAnchor` 到当前头部关系后切换 MR 或 VR 根；不对相机做强制位移。`Update` 推进 `elapsedSeconds`，从 `session.FocusMinutes` 计算 Total/Remaining/Progress，刷新 HUD、窗外天空和进度材质。`TogglePause()`、`ExitToDesk()` 保留或改变适当的航程状态；左右舷窗由 `session.seatSide` 镜像窗与 HUD，座位区域影响机翼视角。Android 模式切换尝试 PICO passthrough；Editor 只是本地视觉预览。

绑定字段分三组：①业务 `session/ticket/home/flightSearch/checkIn`，②场景 `cabinAnchor/mrWindow/vrWindow/mrRoot/vrRoot/desktopObjects/boardingPanels/cabinLight/ambience/fadeOverlay`，③ UI `hudRoot/timerText/statusText/routeText/pauseLabel/mrButton/vrButton/pauseButton/exitButton`。`Awake` 为四枚按钮注册进入 MR、进入 VR、暂停/继续、回桌面；不要在 Inspector 再重复同一监听。`reducedMotion` 可减弱转换；`skyMaterial` 和 Stage09 `progressRingMaterial` 是运行时驱动的材质引用，替换材质后核对 shader 属性名。

**`BuildStage06.cs`** 创建 `Fixed cabin anchor · no camera motion`，其下放 `MR local window · desktop remains visible` 和 `VR seated cabin · opaque environment`，创建左右窗框、天空材质、暖光、HUD Canvas、四枚按钮、舒适渐隐 CanvasGroup 和低音量客舱环境声。`desktopObjects` 与 `boardingPanels` 是切换可见性的对象数组；若增加对象，应显式加入正确数组，避免 MR/VR 切换时残留。

## 9. 阶段 7：机上餐饮与休息提醒

**`CabinServiceController.cs`** 读取 `cabin.elapsedSeconds` 和 Stage04 偏好，按 25 分钟饮品节奏、用户休息节奏和航程中段餐食触发提醒；同时最多两个活动物件。MR 优先用已确认桌面位置，先检查 Unity Collider 与已有服务物件间距，找不到位置则转入明确标示的虚拟位置；VR 放在 `vrTrayAnchor`。这个检测**不识别真实桌面上的所有实体障碍**。`OpenCard(item)` 展示物件旁局部卡；确认、延后、跳过、关闭均不暂停专注计时。

**`ServiceItemInteract.cs`** 附在运行时生成的饮品、餐食、休息预制体上，记录 `owner/kind/spawnedAt`；`Open()` 回调控制器。`mealPrefabs[]` 与 `drinkPrefabs[]` 必须按 Stage04 的枚举顺序对应标准/素食/轻食与水/茶/咖啡；不同套餐模型和材质应保持可辨。`restPrefab` 独立。

**绑定路径**：`BuildStage07.cs` 设置 `service.cabin/session/placement/surface`、MR 兜底锚、VR 托盘锚、三餐三饮与休息 Prefab、chime AudioSource；局部卡绑定 `cardRoot/cardTitle/cardDetails/cardStatus`，HUD 绑定 `promptText`，七枚 Button 对应饮水、休息、确认餐食、延后、跳过、关闭提醒、关闭卡。按钮在脚本 `Awake` 注册。替换 UI 卡片时保留 `cardRoot` 显隐控制与 Text/按钮引用；替换预制体时保留 `ServiceItemInteract` 和触碰 Collider。

## 10. 阶段 8：抵达、护照盖章和离线归档

**`FlightArchiveStore.cs`** 是纯数据层，含 `FlightArchiveData(schemaVersion/hasActive/active/records)`、进行中 `FlightSessionSnapshot` 和完成 `FlightRecord`。`Load()` 尝试主文件、备份和临时文件；`Save()` 用临时文件与备份降低写入中断风险；`CommitCompleted(id,session,...)` 以 recordId 去重、清除活动快照，按机场经纬度推导距离，城市数量由完成记录去重计算，不存第二套可累加计数。文件位于 `Application.persistentDataPath` 下，`FlightArchiveController.SavePath` 可查看实际路径。没有保存证件或联系方式。

**`FlightArchiveController.cs`** 管理场景状态和落盘时机：飞行中定期及暂停/退出时 `SaveSnapshot`；启动时识别活动快照并进入恢复提示；`ResumeFlight` 恢复航线、偏好、扫描票与秒数；`FinishFlight()` **先持久化完成记录，再进入 Arrival 显示**；`StampCurrent`、`SkipStamp`、`CollectCurrent` 更新同一条记录。`OpenHistory/CloseHistory/RefreshHistory` 生成历史与统计 UI。盖章与收藏重复点击不应复制记录。

**绑定路径**：`BuildStage08.cs` 设置 `archive.session/ticket/cabin/passport`，`arrivalCanvas` 和 `historyCanvas`；抵达 Text 为 `arrivalTitle/arrivalDetails/arrivalStatus`，历史 Text 为 `historyText`，按钮为 `stampButton/skipStampButton/collectButton/historyButton/closeHistoryButton/resumeButton`，护照内页加 `stampVisual`。`SpatialHomeCard.archive` 和历史按钮连接同一 archive。`historyOffset` 控制历史卡靠护照的位置。运行时按钮监听由 archive 在 `Awake` 注册；构建器也直接给卡片历史按钮注册 `archive.OpenHistory`，改卡片时须避免重复注册。

## 11. 阶段 9：当前 UI、Shader 与 Android 打包

**`PolishStage09UI.cs`** 从 Stage08 打开并保存独立 `Stage09_LocalUIPolish.unity`；重设 HUD 650×520 的布局、字级、1.18 m HUD 高度，给抵达/历史卡更深的蓝色玻璃，并创建 `FocusProgressRing.mat` 和 `Shader focus progress arc` Image。按钮沿 RectTransform 局部 z 向前移动 18 个 UI 单位，形成视觉深度。`EditorBuildSettings.scenes` 只启用 Stage09。再次运行该构建工具前先备份，因为其逻辑是场景再生成和修改，不是对用户手改内容的无损合并。

**`ApplyStage09ClarityAndGrab.cs`** 从上述场景另存当前 `Stage09_ClearSpatialUI.unity`：定位十个独立 World Space 面板，为每个面板下缘添加固定 128×24 mm 的水平胶囊抓手；隐藏冗余静态说明并缩短标题、按钮文案；给 MR/VR 窗根添加可抓取碰撞体和 XRI 组件。新抓手网格在 `Meshes/Stage09/FixedCapsuleGrip.asset`，材质在 `Materials/Stage09/FixedCapsuleGrip.mat`。抓手 Transform 缩放必须为 `(1,1,1)`，不可通过非等比缩放修改形状。新场景的登机口、收藏切换和 HUD 按业务动作出现，启动时保持桌面物件清晰。

**`SpatialGrabTarget.cs`** 是运行时抓取桥梁：面板抓手是独立物件，`target/panelRect` 指向整个面板 RectTransform；XRI select 时记录相对位姿并让面板跟随抓手，XR Hands pinch 由 `HandPinchInteract` 调用 `BeginHandDrag/MoveHand/EndHandDrag`。当面板隐藏时关闭抓手渲染与 Collider。窗根自身使用同组件，`target` 指向窗根且不设置 `panelRect`；用户抓取后可在空间中重新摆放。窗的初始中心与坐姿头部同一前后平面：MR 左/右 x=±0.78 m，VR x=±1.05 m，z=-0.15 m；正面朝向座位。真实手势和设备 XRI 路径仍需真机验收。

**`SpatialGlassUI.shader`**：URP 空间 UI 材质，使用 `_Aspect`、四角独立半径、底色/边色、透明度实现非对称圆角蓝玻璃和带亮边的按钮。Stage09 深蓝材料设置 `_Opacity=.985`、`_BaseColor` 与 `_EdgeColor`；按钮 `.99`。面板 Image 与按钮 Image 均需使用相应材质，Text 使用独立 uGUI Text 以保持可读性。**`FlightProgressRing.shader`** 画专注环，由 `CabinExperienceController` 将 Progress 写入材质；`CabinWindowSky.shader` 画客舱窗外动态天空；`SpatialModelOutline.shader` 为原型模型轻微外描边，不能当成通用后处理。

**`BuildStage09Android.cs`** 用当前 Stage09 场景构建 Android APK；`BuildStage03Android.cs` 至 `BuildStage08Android.cs` 分别为阶段快照打包。所有 BuildStageXX 与 Android 构建脚本为 Editor 代码，不应挂到运行场景。最终 APK 包名 `com.amen.airplanemodestudy`，minSdk29、targetSdk36；ZIP 检查成功不等于厂商 `.so` 已满足 16 KB page。当前截图见 `reports/stage-09/runtime-polished-hud.png`、`runtime-polished-arrival.png`、`runtime-polished-history.png`。

## 12. 全量运行脚本索引与关键调用

| 脚本（33） | 所属阶段 | 组件绑定位置 / 关键责任 |
|---|---:|---|
| `PicoMrSceneBootstrap` | 1 | 场景根；Editor 预览相机/地面与 Android rig 切换，Android 视频透视请求。 |
| `RoomSurfaceProvider` | 1 | 场景根；PICO Table anchor 筛选、跟踪更新、显式虚拟兜底与 `Changed` 事件。 |
| `DeskPlacementManager` | 1 | 桌面根；连接 surface，桌面边框/Collider/五个 footprint/确认门控。 |
| `RoomSetupDisplay` | 1 | 房间扫描 Canvas；连接 surface、placement、状态 Text 和扫描/兜底/确认 Button。 |
| `SpatialObjectMenu` | 2 | 五物件根；连接 placement、surface、items、局部卡与扫描 Canvas。 |
| `SpatialMenuItem` | 2 | 每物件；kind、modelRoot、slot、XRI grab、放下吸附。 |
| `HandPinchInteract` | 2 | 物件根；XR Hands 双手 pinch、拖动、地球旋转/缩放。 |
| `SpatialHomeCard` | 2/8 | 局部卡 Canvas；模型类别操作、护照翻页、历史入口。 |
| `PassportFlip` | 2 | 护照视觉根；封面 hinge、内页显隐。 |
| `PassportPageBook` | 3 | 护照视觉根；页 hinge 数组与逐页翻动。 |
| `CollectionCaseOpen` | 2 | 行李箱视觉根；箱盖 hinge 动画。 |
| `GlobeFocus` | 2 | 地球视觉根；局部放大/收起。 |
| `HandPressTarget` | 2–8 | World Space Button；把 3D 触碰转发到同一 uGUI Button。 |
| `SpatialGrabTarget` | 9 | 十个底部胶囊抓手及 MR/VR 窗根；XRI/手势抓取并移动整个目标。 |
| `FlightSearchConfig` | 3 | ScriptableObject；时间匹配与地球轨迹参数。 |
| `FlightRouteCatalog` | 3 | 静态数据/数学；机场、航线、弧线、候选匹配。 |
| `FlightSearchSession` | 3 | 搜索根；解析 routes.json，保留路线/专注时间。 |
| `FlightSearchPanel` | 3 | 搜索 Canvas；输入、候选、详情、状态与按钮事件。 |
| `GlobeRouteDisplay` | 3 | 地球根；轨迹、机场点、飞机 token、旋转与缩放。 |
| `GlobeSpinInput` | 3 | 地球根；SphereCollider 单手拖动。 |
| `RoutePickTarget` | 3 | 航线/飞机 Collider；将点选映射为 `Select(route)`。 |
| `SeatSelectionConfig` | 4 | ScriptableObject；座位预览参数。 |
| `SeatSelectionPreview` | 4 | 飞机模型；机头/机尾/marker 与区域侧别的显示坐标。 |
| `SeatCutawaySelection` | 10 | 选座剖面根；按机头/机中/机尾与 L/R 移动金色区域高亮。 |
| `FlightSessionManager` | 4 | 值机根；航程状态、偏好、确认版本、恢复入口。 |
| `CheckInPanel` | 4/5 | 值机 Canvas；三页、数组化选项、确认和出票。 |
| `TicketPrintController` | 5 | 出票/扫描根；出票动画、有效性、扫描、收藏样式。 |
| `TicketGrabInteract` | 5 | 登机牌根；抓放与释放目标回调。 |
| `CabinExperienceController` | 6/9 | 客舱根；唯一计时、MR/VR、左右舷窗、HUD/Shader/音频。 |
| `CabinServiceController` | 7 | 提醒根；调度、MR/VR 放置、卡片动作、最多两个物件。 |
| `ServiceItemInteract` | 7 | 三餐三饮/休息 Prefab；触碰回调、提醒种类。 |
| `FlightArchiveStore` | 8 | 非 MonoBehaviour；离线 JSON、备份、快照、记录去重。 |
| `FlightArchiveController` | 8/9 | 归档根；恢复、完成落盘、盖章收藏、历史面板。 |

## 13. UI 与组件绑定操作手册

1. 先打开 Stage10 场景，检查 Hierarchy 中 Stage01–08 的功能根和 World Space Canvas。运行脚本大多是 `public` Inspector 引用；若显示 `Missing` 或 `None`，从对应功能根或子物件重新拖入。建议先修业务依赖，再修 Canvas/按钮/文字，再修材质和模型 pivot。
2. Canvas 与交互：局部卡、搜索、值机、客舱、服务、抵达和历史都是 uGUI World Space；每枚空间 Button 需 `RectTransform + Image + Button + BoxCollider(isTrigger) + HandPressTarget`。`HandPressTarget.button` 指向同物件 Button。`GraphicRaycaster`、`EventSystem/InputSystemUIInputModule` 要保留；Button `targetGraphic` 指向 Image。3D 手指用 Collider/HandPressTarget，鼠标/XR 射线用 uGUI，最终汇合到 `Button.onClick`。
3. Button 监听主要由运行组件在 `Awake` 中 `AddListener`，不要在 Inspector 中再挂相同回调。数组按钮按脚本 enum 顺序填入，不能凭视觉排列随意调换。`SpatialMenuItem` 的 XRI hover/select 监听也是运行时绑定；检查 `XRGrabInteractable`、Rigidbody 和 Collider 均在物件交互根上。
4. 更新 UI 时用 `Image.material` 绑定玻璃和 raised 按钮材质；保留非对称角半径与足够的面板/按钮深度差。十个面板的抓手是独立 MeshRenderer/Collider/XRGrabInteractable/SpatialGrabTarget，目标指向面板根，不是 Canvas 根；改面板名称或尺寸后复核 `panelRect` 和底部 27 个 Canvas 单位的间隙。调整 Canvas 缩放、Collider 尺寸和文本可读性后，在 Unity Play Mode 看真实运行截图；概念图不能当成运行截图。Stage09 两个构建工具都按名字查找节点，改名需要同步更新。
5. 更新模型时只替换视觉网格与贴图，不要删除交互根、slot、hinge、token/collider。保留护照页/箱盖 pivot、地球旋转 pivot、飞机机头尾参考点、票据出纸口/托盘/扫描中心。模型比例应按米制校准；重新检查抓取 Collider、桌面五物件 footprint 与票据扫描距离。Blender 原型当前仍在工程中，Tripo 正式模型尚未导入。
6. 数据绑定流程测试：搜索路线/专注时长 → 值机确认 → 打印本次票 → 票据接近扫描中心 → MR/VR 入舱 → 提醒 → 时间完成 → 保存归档 → 盖章/收藏 → 历史。改变路线、时间或偏好后，应检查确认和旧票失效；重复完成/盖章/收藏后，记录数不增加。

## 14. 运行与验证、已知限制和下一步

在 Unity Hub 用 6000.6.10f1 打开工程；确认 Android Build Support 与 URP/PXR 依赖解析完成；打开 `Stage10_ReferenceFlightUI.unity` 进入 Play Mode。Editor 启用预览相机和虚拟桌面，可验证 UI、业务流程、Shader、动画与保存逻辑，但不能替代 PICO Room Capture、手追踪、透视、真实桌面避障、舒适性和帧率测试。Stage10 Editor Play Mode 的控制台新增 0 error；本地 Android 构建为 0 error/17 warning。Stage09 的详细历史证据见 `reports/stage-09/ui-clarity-and-grab.md`。不要无条件重跑旧 Stage 构建器覆盖当前场景。

继续开发时先读 `DEVELOPMENT-RESUME.md`、`development-state.json`、`reports/stage-09/compatibility.md`、`test-results.md` 与 `next-plan.md`，确认真实设备和 OS6 路线。优先补真机 Room Capture/手势/左右窗/服务放置/恢复/性能验收，同时处理 Unity 6.6 与 SDK 支持区间、原生库对齐问题；不使用 PICO 模拟器，除非用户后续改变约束。正式模型由用户另行替换；替换后按第 13 节逐项检查连接。

**交接判断标准**：当前工程的 Editor 可运行性与 Android 可构建性已有本地证据；设备上的功能、OS6 Spatial 属性和真实 72Hz 性能尚无证据。任何新结论需在对应 `reports/stage-XX/` 写清测试日期、场景、设备/Editor 来源、日志和截图。

## 附录 A. 编辑器脚本索引

`BuildStage02.cs` 构建物件主菜单；`BuildStage03.cs` 构建航线搜索/地球交互；`BuildStage04.cs` 构建值机与座位；`BuildStage05.cs` 构建出票/扫描/收藏；`BuildStage06.cs` 构建 MR/VR 客舱；`BuildStage07.cs` 构建服务提醒；`BuildStage08.cs` 构建归档；`PolishStage09UI.cs` 复制 Stage08 并打磨蓝玻璃与进度环；`ApplyStage09ClarityAndGrab.cs` 生成 Stage09 可移动 UI；`BuildStage10ReferenceUI.cs` 从 Stage09 生成当前参考图 UI。`BuildStage03Android.cs` 至 `BuildStage10Android.cs` 各自打包对应阶段；没有 Stage02 Android 构建脚本，旧 APK 是其他构建流程产物。各构建器通过 `EditorSceneManager` 打开上阶段场景、创建 GameObject/组件、赋值引用、保存新场景、设置 BuildSettings，调用前应确认源场景与资源路径。

## 附录 B. 源代码和证据起点

运行代码：`Assets/AirplaneMode/Scripts/`；构建代码：`Assets/AirplaneMode/Editor/`；当前场景：`Assets/AirplaneMode/Scenes/Stage10_ReferenceFlightUI.unity`；阶段记录：`reports/stage-01/` 至 `reports/stage-09/` 和本手册第 15 节；恢复状态：`development-state.json`（可能仍记录 Stage09，以实际场景为准）。设计规范在原始附件 `Codex_模型交互版_完整补充指令.md` 与 `原始开发指令_保留版.md`；优先按实际运行代码判断“已实现”，按报告区分验证来源。

## 15. 阶段 10：参考图 UI、绑定与验证补充

**入口与构建**：`BuildStage10ReferenceUI.All()` 打开 `Stage09_ClearSpatialUI.unity`，写出 `Stage10_ReferenceFlightUI.unity` 并将它设为唯一启用的 BuildSettings 场景。它是再生成工具，重跑会覆盖 Stage10 场景中的手工修改；重跑前先备份。`BuildStage10Android.Build()` 打包此场景，输出 `builds/Stage10_ReferenceFlightUI_AirplanemodeStudy.apk`。2026-11-29 的本地构建结果为 88,567,114 字节、0 error、17 warning。警告包括平台 appID 未配置、厂商原生库 16 KB 对齐、厂商手部 Shader 及构建信息；没有本轮 UI Shader 编译错误。APK 未安装或运行。

**航班选择**：`FlightSearchPanel.root` 指向左侧玻璃面板。天/时/分输入、快捷时长键、搜索键和详情 Text 保留原绑定。五个 `candidateButtons/candidateLabels` 按顺序放在 `Route list scroll/Route list viewport/Scrollable routes`；ScrollRect 的 `content/viewport/verticalScrollbar` 指向对应对象，Content 上有 `VerticalLayoutGroup + ContentSizeFitter`，每行由 `LayoutElement` 保持 500×60。`FlightSearchConfig.candidateCount=5` 与当前五条离线样本一致；增加航线时需扩展行数组或改动态行预制体。`largeGlobe` 是右侧展示根，`globe` 指向它的 `GlobeRouteDisplay`。`Show/Hide` 同步显隐，`ShowRouteDetails` 选中路线并刷新地球。大地球复制现有 Blender 地球表面，按机场经纬度生成选中路线，同时在球体正面叠一条可读的示意光弧；示意弧不是真实航迹或实时位置数据。`faceSelectedRoute/selectedOnly` 只在展示地球启用，桌面小地球仍可独立旋转。

**选座**：`CheckInPanel.regionButtons[0..2]` 依次是机头/机中/机尾，`sideButtons[0..1]` 是 L/R。没有座位编号或逐椅数据；`FlightSessionManager.seatRegion/seatSide` 是唯一状态源。`SeatCutawaySelection` 挂在 `Aircraft cutaway · three cabin regions` 上，`marker` 指向金色高亮条，`CheckInPanel.Refresh()` 同步它。剖面座椅目前是可替换的几何原型；模型替换时保留组件、区域坐标和面板上的按钮数组。原桌面飞机的 `SeatSelectionPreview` 仍按同一状态显示侧别标记。可选昵称按钮在选座页隐藏，数据层默认昵称继续保留。

**飞行专注**：`CabinExperienceController.hudRoot` 改为 920×500，左侧使用 `CabinRouteDisplay.shader` 的地球局部与航线示意，显示所选起终点以及 `elapsedText/remainingText`；右侧沿用 `FlightProgressRing.shader` 和 `timerText`，下方保留 MR、VR、暂停、返回的真实按钮。新 Text 由控制器从 `elapsedSeconds/RemainingSeconds` 每帧更新。入舱、暂停、离舱、服务和归档仍由原运行组件处理。没有数据来源的飞行高度不显示，地图不是实时航班追踪。

**Shader 与按钮**：`SpatialGlassUI.shader` 新增 `_FrostNoise/_FlowStrength/_FlowSpeed`，Stage10 三套玻璃材质位于 `Materials/Stage10/`，用深蓝底、弱颗粒和细流光边表现科技磨砂玻璃。Shader 乘以 uGUI 顶点色，因此 Button ColorBlock 的 Default、Hover、Selected、Pressed、Disabled 状态会实际改变颜色。分组的持久选中状态仍由 `FlightSearchPanel.ShowRouteDetails()`、`CheckInPanel.Tint()` 写入 normalColor；不能仅依赖 EventSystem 的 selectedColor。此实现是渐变/微噪声模拟磨砂效果，没有真实场景后处理模糊。十个抓手继续使用固定尺寸胶囊网格，`FixedCapsuleGrip.mat` 为 Metallic=0、Smoothness=.08 的哑光材质；不得通过非等比缩放拉伸胶囊。

**验证和限制**：Unity Editor 脚本编译 0 error；Play Mode 帧持续推进，期间控制台新增 0 error。五行 ScrollRect 可滚动，点击第五行会切换 `GlobeRouteDisplay.CurrentRoute`；机尾/R 按钮将状态及剖面高亮同步为 `Rear/RightWindow`。航班、选座、专注三界面均用 Editor 画面检查，截图在交接工作区 `Stage10_FlightSearch_Final.png`、`Stage10_Seat_Final.png`、`Stage10_Focus.png`。正式高精度飞机剖面模型、真实背景模糊、PICO 4 Ultra 上的手势、帧率和舒适度尚未验收；本轮未启用 PICO 模拟器。
