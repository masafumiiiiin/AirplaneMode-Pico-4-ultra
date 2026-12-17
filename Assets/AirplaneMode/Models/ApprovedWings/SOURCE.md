# User-provided WINGS.fbx

Source: D:/AmenWork/比赛/PICO Space Program/Models/wings/WINGS.fbx
Imported on 2026-12-13; user requested replacement of the old window wing.
The supplied FBX has both wings, 46 renderers and 45,202 triangles. ApprovedWingPortal.prefab preserves both source sides. WindowSeatWingController selects the left half (24 renderers) or right half (22 renderers), hides both for Front seats, and applies middle/rear poses. Source colors are shared by 13 portal materials. No source mesh or W1 transform was edited.

The FBX references two JPEGs in the exporter's temporary directories (3041d4430adf5b25.jpg and 4df9430526b37b38.jpg); those files are not supplied/embedded. ExtractTextures did not produce textures. Current portal materials use FBX base colors and mesh details. The unrelated numbered JPEGs supplied beside the model are archived under SourceAssets/ApprovedWings/UnusedSuppliedTextures, not used as invented mappings.

Adjust placement through WindowSeatWingController on ApprovedWingPortal.prefab (scene instance supplies the FlightSessionManager). Middle anchor (-0.4,0.05,0.55), rear anchor (-1.8,-0.08,2.3), both uniform scale0.13. Anchor X mirrors for left windows. Source left/right anchors and rotations are separately editable. The model child Transform is controlled at runtime; tune the component fields instead. The previous Near aircraft wing · parallax parent position/scale and W1 parameters are unchanged.

Material: AirplaneMode/WindowPortalWorld, stencil ref3 / Equal, depth writing1, queue3040, no cast/receive shadows. Additions to the shared shader only supply XR stereo/instance macros; no existing material values were changed. Headset stereo acceptance is still pending.

SHA256: 4489d922ac256833c10f9304450c34f356795a2bf9b87a6183c30a239ae7e161
