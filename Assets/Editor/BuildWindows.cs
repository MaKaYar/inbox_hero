#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class BuildWindows
{
    [MenuItem("InboxHero/Build Win64 (Prototype)")]
    public static void BuildWin64()
    {
        var scenes = new[] { "Assets/Scenes/Run.unity" };
        var outPath = "Builds/Win64/InboxHero.exe";

        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"Build result: {report.summary.result} | {report.summary.outputPath}");
    }
}
#endif
