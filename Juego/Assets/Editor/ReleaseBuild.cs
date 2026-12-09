using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Windows build for the GitHub releases: Unity.exe -batchmode -projectPath Juego -executeMethod ReleaseBuild.Windows -quit
public static class ReleaseBuild
{
    const string Output = "Builds/GuildMasterRespawn/GuildMaster Respawn.exe";
    const string PublicName = "GuildMaster Respawn"; // window title and the players' save folder; the editor keeps «Juego» so the author's saves and prefs stay put

    public static void Windows()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        string editorName = PlayerSettings.productName;
        PlayerSettings.productName = PublicName;
        BuildReport report;
        try { report = BuildPipeline.BuildPlayer(scenes, Output, BuildTarget.StandaloneWindows64, BuildOptions.None); }
        finally { PlayerSettings.productName = editorName; }
        // The third-party credits travel with the game: CC-BY assets (the goblin model) must name their authors.
        if (report.summary.result == BuildResult.Succeeded)
        {
            try
            {
                System.IO.File.Copy("Assets/Terceros/LEEME.md", System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Output), "CREDITOS.md"), true);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"ReleaseBuild: the credits were not copied ({e.Message})"); // the exit below must still run
            }
        }
        Debug.Log($"ReleaseBuild: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB");
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
