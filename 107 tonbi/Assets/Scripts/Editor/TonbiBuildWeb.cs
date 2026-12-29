using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class TonbiBuildWeb
{
    [MenuItem("Tonbi/Build WebGL (トンビ急降下)")]
    public static void Build()
    {
        PlayerSettings.productName = "トンビ急降下";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/TonbiPlayable.unity" },
            locationPathName = "Builds/Web",
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        BuildReport r = BuildPipeline.BuildPlayer(opts);
        string msg = "TonbiBuildWeb: " + r.summary.result + " errors=" + r.summary.totalErrors + " size=" + r.summary.totalSize;
        Debug.Log(msg);
        System.IO.File.WriteAllText("Builds/build_result.txt", msg + "\n" + System.DateTime.Now);
    }
}
