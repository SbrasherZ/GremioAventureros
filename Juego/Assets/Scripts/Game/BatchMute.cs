using UnityEngine;

// Test runs in batch mode play every sound out loud on the author's speakers: silence the output there.
// Sources still play, so tests that check a sound was started keep working.
static class BatchMute
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Mute()
    {
        if (Application.isBatchMode) AudioListener.volume = 0;
    }
}
