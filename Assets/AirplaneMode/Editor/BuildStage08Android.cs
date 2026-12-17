using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class BuildStage08Android
{
    public static string Build()
    {
        const string scene = "Assets/AirplaneMode/Scenes/Stage08_ArrivalArchive.unity";
        if (!File.Exists(scene)) throw new Exception("Stage 08 scene is missing");
        string output = Path.Combine(Directory.GetCurrentDirectory(), "builds", "Stage08_AirplanemodeStudy.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { scene }, locationPathName = output,
            target = BuildTarget.Android, options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Android build " + report.summary.result + ": " + report.summary.totalErrors +
                " errors, " + report.summary.totalWarnings + " warnings");
        return output + " | " + new FileInfo(output).Length + " bytes | " + report.summary.totalErrors +
            " errors, " + report.summary.totalWarnings + " warnings";
    }
}
