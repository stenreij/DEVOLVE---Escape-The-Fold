using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DevolveRelease
{
    private static readonly string[] Scenes = {
        "Assets/Scenes/Intro.unity", "Assets/Scenes/Level01.unity",
        "Assets/Scenes/Level02.unity", "Assets/Scenes/Level03.unity" };

    [MenuItem("DEVOLVE/Build Release/Windows")]
    public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/DEVOLVE.exe");

    [MenuItem("DEVOLVE/Build Release/WebGL")]
    public static void WebGL()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        Build(BuildTarget.WebGL, "Builds/WebGL");
    }

    private static void Build(BuildTarget target, string output)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before exporting.");
        DevolvePuzzleChecks.CheckAll();
        PlayerSettings.productName = "DEVOLVE - Escape The Fold";
        PlayerSettings.runInBackground = true;
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = Scenes, target = target, locationPathName = output, options = BuildOptions.None });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("DEVOLVE export failed: " + report.summary.result);
        Debug.Log("DEVOLVE release built: " + Path.GetFullPath(output) + " (" + report.summary.totalSize + " bytes)");
    }

    [MenuItem("DEVOLVE/Capture Gameplay Screenshot (Play Mode)")]
    public static void Screenshot()
    {
        if (!EditorApplication.isPlaying) return;
        Directory.CreateDirectory("Builds/Media");
        string path = "Builds/Media/" + SceneManager.GetActiveScene().name + ".png";
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("DEVOLVE gameplay screenshot requested: " + Path.GetFullPath(path));
    }

    [MenuItem("DEVOLVE/Capture Gameplay Screenshot (Play Mode)", true)]
    private static bool CanScreenshot() => EditorApplication.isPlaying && !PaperTransition.IsBusy;
}
