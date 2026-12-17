# Imported source

Source https://github.com/jiaozi158/UnityVolumetricCloudsURP
Commit 26c59bd371cc2af7b70741f6aea01adfdc8cc7bc
License MIT, preserved in LICENSE.txt.

Local compatibility changes in VolumetricCloudsURP.cs
- Guard legacy Execute and OnCameraSetup callbacks on Unity 6000.6+, preserving upstream RecordRenderGraph passes.
- Remove Obsolete attributes associated with those excluded callbacks.
- Limit AddRenderPasses to Flight window sky camera.
- Add nullable FlightTimeSeconds for deterministic wind offsets from accumulated flight progress.

The sky source is embedded under Packages/com.jiaozi158.unity-physically-based-sky-urp.
Its MIT license remains inside that package. Legacy callback guards and the camera scope filter are applied there.
