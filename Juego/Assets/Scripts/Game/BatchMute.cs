using UnityEngine;

// Test runs in batch mode play every sound out loud on the author's speakers: silence the output there.
// Sources still play, so tests that check a sound was started keep working.
static class BatchMute
{
    public static bool Active =>
        Application.isBatchMode || System.Environment.GetEnvironmentVariable("AGY_MUTE_PLAYMODE") == "1";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Mute()
    {
        if (Active) AudioListener.volume = 0;
    }
}
