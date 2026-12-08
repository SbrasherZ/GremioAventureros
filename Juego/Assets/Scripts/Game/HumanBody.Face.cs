using AdventurersGuild.Core;
using UnityEngine;

// Resting face and facial gestures (FaceMoods): the VRoid Fcl_* keys mixed per frame. A gesture eases in over the
// resting face and back; time is unscaled so it also plays in the creator and the inventory, where the world is frozen.
public sealed partial class HumanBody
{
    int faceMood;
    int faceGesture = -1;
    float faceGestureStart;
    bool faceDirty = true;
    string[] faceKeys;     // every Fcl key any face uses, in a fixed order
    int[] faceKeyIndex;    // blend shape index on this body, -1 when the model lacks it
    bool[] faceKeyIsEye;   // an eye key (scaled by BlinkScale), worked out once with the keys
    float[] faceMoodWeights, faceGestureWeights;

    public int FaceMood => faceMood;

    public void SetFaceMood(int mood)
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        mood = FaceMoods.ValidMood(mood);
        if (mood == faceMood && faceKeys != null) return;
        faceMood = mood;
        EnsureFaceKeys();
        Fill(faceMoodWeights, FaceMoods.Moods[faceMood]);
        faceDirty = true;
    }

    public void PlayFaceGesture(int gesture)
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        if (gesture < 0 || gesture >= FaceMoods.Gestures.Length) return;
        EnsureFaceKeys();
        faceGesture = gesture;
        faceGestureStart = Time.unscaledTime;
        Fill(faceGestureWeights, FaceMoods.Gestures[gesture]);
        faceDirty = true;
    }

    void UpdateFace()
    {
        if (faceKeys == null || skinnedRenderer == null) return;
        float env = 0f;
        if (faceGesture >= 0)
        {
            env = FaceMoods.GestureEnvelope(Time.unscaledTime - faceGestureStart);
            if (env <= 0f && Time.unscaledTime - faceGestureStart > FaceMoods.GestureIn) faceGesture = -1;
            faceDirty = true;
        }
        if (!faceDirty) return;
        faceDirty = faceGesture >= 0;
        for (int i = 0; i < faceKeys.Length; i++)
        {
            int idx = faceKeyIndex[i];
            if (idx < 0) continue;
            float w = Mathf.Lerp(faceMoodWeights[i], faceGesture >= 0 ? faceGestureWeights[i] : 0f, env);
            // a heavy lid already closes part of the eye: the eye keys close only what is left (as the blink would)
            if (faceKeyIsEye[i]) w *= BlinkScale;
            skinnedRenderer.SetBlendShapeWeight(idx, w);
        }
    }

    void EnsureFaceKeys()
    {
        if (faceKeys != null) return;
        var keys = new System.Collections.Generic.List<string>();
        foreach (var f in FaceMoods.Moods) foreach (var (k, _) in f.Keys) if (!keys.Contains(k)) keys.Add(k);
        foreach (var f in FaceMoods.Gestures) foreach (var (k, _) in f.Keys) if (!keys.Contains(k)) keys.Add(k);
        faceKeys = keys.ToArray();
        faceKeyIndex = new int[faceKeys.Length];
        var mesh = skinnedRenderer != null ? skinnedRenderer.sharedMesh : null;
        for (int i = 0; i < faceKeys.Length; i++) faceKeyIndex[i] = mesh != null ? mesh.GetBlendShapeIndex(faceKeys[i]) : -1;
        faceKeyIsEye = new bool[faceKeys.Length];
        for (int i = 0; i < faceKeys.Length; i++) faceKeyIsEye[i] = faceKeys[i].StartsWith("Fcl_EYE_") || faceKeys[i] == "Blink";
        faceMoodWeights = new float[faceKeys.Length];
        faceGestureWeights = new float[faceKeys.Length];
        Fill(faceMoodWeights, FaceMoods.Moods[faceMood]);
    }

    void Fill(float[] weights, FaceMoods.Face face)
    {
        System.Array.Clear(weights, 0, weights.Length);
        foreach (var (k, w) in face.Keys) weights[System.Array.IndexOf(faceKeys, k)] = w;
    }

    // Fangs (creator «Colmillos», look id "fangs"): VRoid keys, hidden behind closed lips, seen in a laugh or a gasp.
    public const string FangsLookId = "fangs";
    static readonly string[][] FangKeys =
    {
        new string[0],                                  // Sin colmillos
        new[] { "Fcl_HA_Fung1_Up" },                    // Arriba
        new[] { "Fcl_HA_Fung1_Low" },                   // Abajo
        new[] { "Fcl_HA_Fung1" },                       // Arriba y abajo
        new[] { "Fcl_HA_Fung2_Up" },                    // Grandes arriba
        new[] { "Fcl_HA_Fung2" },                       // Grandes, arriba y abajo
    };
    static readonly string[] AllFangKeys =
        { "Fcl_HA_Fung1", "Fcl_HA_Fung1_Up", "Fcl_HA_Fung1_Low", "Fcl_HA_Fung2", "Fcl_HA_Fung2_Up", "Fcl_HA_Fung2_Low" };

    void ApplyFangs(CharacterLook look)
    {
        if (skinnedRenderer == null) return;
        var mesh = skinnedRenderer.sharedMesh;
        int choice = look != null ? Mathf.Clamp(look.Get(FangsLookId), 0, FangKeys.Length - 1) : 0;
        foreach (var key in AllFangKeys)
        {
            int idx = mesh.GetBlendShapeIndex(key);
            if (idx >= 0) skinnedRenderer.SetBlendShapeWeight(idx, System.Array.IndexOf(FangKeys[choice], key) >= 0 ? 100f : 0f);
        }
    }
}
