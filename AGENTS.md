<!-- pico-cli:plugin-context:pico-unity-agentic-tools:start -->
## Plugin Context

Also read `./PICO-UNITY-AGENTIC-TOOLS.AGENTS.md` for PICO Unity plugin guidance.
<!-- pico-cli:plugin-context:pico-unity-agentic-tools:end -->

## AirplanemodeStudy scene naming

- New Unity GameObjects use concise PascalCase (upper camel case), such as `GateScanner`, `GateStatusCanvas`, and `FlightSelectionController`. Keep descriptive words only when they distinguish the object's role.
- The Stage12 main scene uses five root groups: `Lighting`, `XrOrigin`, `Models`, `Ui`, and `Systems`. Put lights, sky and Volume objects under `Lighting`; XR rigs and cameras under `XrOrigin`; visible world models under `Models`; Canvas/UI under `Ui`; and controller objects under `Systems`.
- Before renaming an existing GameObject, search for `Transform.Find`, `GameObject.Find`, name comparisons, Editor builders, and serialized references. Update name-based lookups together with the scene. Preserve imported FBX mesh names and archival stage scenes unless that asset is explicitly being migrated.

## Window capture orientation

- For requested W1 window screenshots, use the reverse side of the frame as in `Tools/CityLibrary/CaptureAirportWindows.cs`. Keep the city image in camera-right UV order.
