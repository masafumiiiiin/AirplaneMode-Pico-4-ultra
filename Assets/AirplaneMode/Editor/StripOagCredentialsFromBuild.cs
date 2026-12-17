using AirplaneMode.Flights;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace AirplaneMode.EditorTools
{
    // Only build-scene copies are changed. The developer's Editor configuration stays intact.
    public sealed class StripOagCredentialsFromBuild : IProcessSceneWithReport
    {
        public int callbackOrder => 1000;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;
            StripSceneCredentials(scene);
        }
        public static void StripSceneCredentials(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var client in root.GetComponentsInChildren<OagFlightDataClient>(true))
                {
                    client.subscriptionKey = "";
                    client.refreshWhenOriginChanges = false;
                }
        }
    }
}
