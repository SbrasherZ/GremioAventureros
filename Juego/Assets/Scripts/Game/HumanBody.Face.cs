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
    float[] faceMoodWeights, faceGestureWeights;

    public int FaceMood => faceMood;
    public bool FaceGesturePlaying => faceGesture >= 0;

    public void SetFaceMood(int mood)
    {
        mood = FaceMoods.ValidMood(mood);
        if (mood == faceMood && faceKeys != null) return;
        faceMood = mood;
        EnsureFaceKeys();
        Fill(faceMoodWeights, FaceMoods.Moods[faceMood]);
        faceDirty = true;
    }

    public void PlayFaceGesture(int gesture)
    {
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
            if (faceKeys[i].StartsWith("Fcl_EYE_") || faceKeys[i] == "Blink") w *= BlinkScale;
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
        faceMoodWeights = new float[faceKeys.Length];
        faceGestureWeights = new float[faceKeys.Length];
        Fill(faceMoodWeights, FaceMoods.Moods[faceMood]);
    }

    void Fill(float[] weights, FaceMoods.Face face)
    {
        System.Array.Clear(weights, 0, weights.Length);
        foreach (var (k, w) in face.Keys) weights[System.Array.IndexOf(faceKeys, k)] = w;
    }
}
