using UnityEditor;
using UnityEditor.SceneManagement;

// Menu "Gremio": open the combat arena (or the guild) in the editor, or open it and press Play in one go.
static class ArenaMenu
{
    const string Arena = "Assets/Scenes/Arena.unity", Guild = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Gremio/Jugar la arena de combate")]
    static void PlayArena()
    {
        if (!Open(Arena)) return;
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Gremio/Abrir la arena de combate")]
    static void OpenArena() => Open(Arena);

    [MenuItem("Gremio/Abrir el gremio")]
    static void OpenGuild() => Open(Guild);

    static bool Open(string path)
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        EditorSceneManager.OpenScene(path);
        return true;
    }
}
