using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PixeliveBuild
{
    public static void Run()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        bool web = target == BuildTarget.WebGL;
        if (!web && target != BuildTarget.StandaloneWindows64) throw new BuildFailedException("Expected WebGL or Win64");
        var http = PlayerSettings.insecureHttpOption;
        var compression = PlayerSettings.WebGL.compressionFormat;
        try
        {
            Pixelive.Editor.PixeliveTailorAssetImporter.ConfigureAll();
            PlayerSettings.insecureHttpOption = InsecureHttpOption.DevelopmentOnly;
            if (web) PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] {"Assets/Scenes/SampleScene.unity"}, target = target,
                locationPathName = web ? "Builds/Web" : "Builds/Win/Pixelive.exe",
                options = BuildOptions.Development
            });
            if(report.summary.result != BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
        }
        finally
        {
            PlayerSettings.insecureHttpOption = http;
            PlayerSettings.WebGL.compressionFormat = compression;
        }
    }
}
