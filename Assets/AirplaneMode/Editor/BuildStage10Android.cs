using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class BuildStage10Android
{
    public static string Build()
    {
        const string scene = "Assets/AirplaneMode/Scenes/Stage10_ReferenceFlightUI.unity";
        if (!File.Exists(scene)) throw new Exception("Stage 10 scene missing");
        string output = Path.Combine(Directory.GetCurrentDirectory(), "builds", "Stage10_ReferenceFlightUI_AirplanemodeStudy.apk");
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
