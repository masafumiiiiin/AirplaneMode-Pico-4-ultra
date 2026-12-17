# 餐饮服务模型来源与导入说明

本目录中的源文件按原许可证保留；Unity 可加载的 FBX、贴图和材质在 `Assets/AirplaneMode/Models/ServiceMeals`。模型预制体位于 `Assets/AirplaneMode/Prefabs/Stage07`。服务选择预览与正式自习餐饮服务共用同一组预制体。

| 预制体 | 来源与作者 | 许可 | Blender 导出后三角面数 | 模型尺寸约值 |
| --- | --- | --- | ---: | --- |
| Meal_Standard | [In-flight tray food demo 2](https://sketchfab.com/3d-models/in-flight-tray-food-demo-2-7964f9526e4a421cbb209d6d05080974), xchen92 | CC BY | 138,391 | 0.20 × 0.06 × 0.29 m |
| Meal_Light | 同一餐盘资源中单独提取的三明治，xchen92 | CC BY | 50,061 | 0.15 × 0.07 × 0.15 m |
| Meal_Vegetarian | [Sweet Potato & Red Rice Bowl](https://sketchfab.com/3d-models/sweet-potato-red-rice-bowl-scaniverse-lidar-1eb7a2415dfc4d3f8efb9a5ca7696011), JFN/db4 | CC BY | 99,998 | 0.20 × 0.07 × 0.20 m |
| Drink_Water | [Plastic water bottle](https://sketchfab.com/3d-models/plastic-water-bottle-f94e72b7c06446cc85816492af416f8f), Numbian | CC BY | 35,041 | 0.06 × 0.19 × 0.06 m |
| Drink_Cola | [Coca Cola Cup Free](https://sketchfab.com/3d-models/coca-cola-cup-free-8207a093a1c749b2a39bdbd69b4669d6), neshallads | CC BY | 2,000 | 0.05 × 0.14 × 0.05 m |
| Drink_Coffee | [Cup of Coffee](https://sketchfab.com/3d-models/cup-of-coffee-f82264218618431d81b8a280076a786e), senorp3dro | CC BY | 39,616 | 0.10 × 0.05 × 0.13 m |

Blender 4.4.1 将原始 GLB 转为 FBX，统一立面方向、桌面尺度，并将过密网格简化；原始 GLB/ZIP 未改动，方便后期重新制作。运行时贴图最大边长保留到 4096 像素，原始资源中的高分辨率贴图仍保存在源文件内。可乐杯使用源模型提供的法线贴图。Unity 材质使用 URP Lit。

第二项饮品沿用原有枚举整数值 1，显示名称改为“可乐”，历史存档中的该位置也按可乐解释。`Drink_Tea.prefab` 改名为 `Drink_Cola.prefab`，Unity GUID 保持不变。`ModelScanReveal` 的扫描特效仍由现有服务预览和正式自习服务代码触发。

使用、分发模型时，请保留上表署名和链接，并按各原始模型页面的许可证及其所列第三方来源要求署名。
