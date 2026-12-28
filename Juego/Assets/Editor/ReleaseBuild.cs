using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

// Windows build for the GitHub releases: Unity.exe -batchmode -projectPath Juego -executeMethod ReleaseBuild.Windows -quit
public static class ReleaseBuild
{
    const string Output = "Builds/GuildMasterRespawn/GuildMaster Respawn.exe";
    const string PublicName = "GuildMaster Respawn"; // window title and the players' save folder; the editor keeps «Juego» so the author's saves and prefs stay put
    const string ReleaseVersion = "0.4.0";

    static void EnsureWindowsDirect3D11First()
    {
        if (!PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64))
        {
            GraphicsDeviceType[] current = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            if (current != null && current.Length > 0 && current[0] == GraphicsDeviceType.Direct3D11)
                return;
        }
        GraphicsLevelsMenu.PrioritizeDirect3D11OnWindows();
    }

    static void EnsureWindowsIl2CppWhenInstalled()
    {
        string il2cppVariation = System.IO.Path.Combine(
            EditorApplication.applicationContentsPath,
            "PlaybackEngines", "WindowsStandaloneSupport", "Variations", "win64_player_nondevelopment_il2cpp");
        if (System.IO.Directory.Exists(il2cppVariation))
        {
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            Debug.Log("ReleaseBuild: Windows scripting backend set to IL2CPP.");
        }
        else
        {
            Debug.LogWarning("ReleaseBuild: Windows Build Support (IL2CPP) module is not installed; falling back to Mono.");
        }
    }

    public static void Windows()
    {
        EnsureWindowsDirect3D11First();
        EnsureWindowsIl2CppWhenInstalled();
        GraphicsLevelsMenu.EnsureGraphicsLevelsForBuild();
        PlayerSettings.bundleVersion = ReleaseVersion;
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        string editorName = PlayerSettings.productName;
        PlayerSettings.productName = PublicName;
        string output = System.Environment.GetEnvironmentVariable("GREMIO_BUILD_OUTPUT");
        if (string.IsNullOrWhiteSpace(output)) output = Output;
        string outDir = System.IO.Path.GetDirectoryName(output);
        if (!string.IsNullOrEmpty(outDir)) System.IO.Directory.CreateDirectory(outDir);
        BuildReport report;
        try { report = BuildPipeline.BuildPlayer(scenes, output, BuildTarget.StandaloneWindows64, BuildOptions.None); }
        finally { PlayerSettings.productName = editorName; }
        // The third-party credits travel with the game: CC-BY assets (the goblin model) must name their authors.
        if (report.summary.result == BuildResult.Succeeded)
        {
            try
            {
                System.IO.File.Copy("Assets/Terceros/LEEME.md", System.IO.Path.Combine(outDir, "CREDITOS.md"), true);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"ReleaseBuild: the credits were not copied ({e.Message})"); // the exit below must still run
            }
        }
        Debug.Log($"ReleaseBuild: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB");
        // Unity still says Succeeded with the disk full, and the game crashes as it opens: the file's end is left in zeros
        // (0.4.0's first builds). Past 4 GB it cannot be read either.
        var resources = new System.IO.FileInfo(System.IO.Path.ChangeExtension(output, null) + "_Data/resources.assets");
        bool sound = resources.Exists && resources.Length <= uint.MaxValue && EndsInData(resources);
        Debug.Log($"ReleaseBuild: resources.assets {(resources.Exists ? resources.Length / (1024 * 1024) : 0)} of 4095 MB, {(sound ? "sound" : "BROKEN: free the disk that holds Library")}");
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded && sound ? 0 : 1);
    }

    static bool EndsInData(System.IO.FileInfo file)
    {
        var tail = new byte[1024 * 1024];
        using var stream = file.OpenRead();
        stream.Seek(-System.Math.Min(tail.Length, file.Length), System.IO.SeekOrigin.End);
        int read = stream.Read(tail, 0, tail.Length);
        return tail.Take(read).Any(b => b != 0);
    }
}
