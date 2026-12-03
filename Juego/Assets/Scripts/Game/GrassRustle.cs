using System.Collections.Generic;
using UnityEngine;
using AdventurersGuild.Core;

public static class GrassRustleTuning
{
    public const int Tufts = 9;                 // tall grass plants in one shaking clump
    public const float Spread = 0.8f;           // metres from the clump's centre to a tuft
    public const float HeightScale = 1.2f;      // over the field's tall grass, so the shaking tips show above the wind's sway
    public const float ShakeSeconds = 0.6f;
    public const float MinGapSeconds = 3f, MaxGapSeconds = 5f; // still time between two shakes
    public const float ShakeDegrees = 30f;
    public const float ShakeHz = 9f;   
    public const float ShakeBob = 0.12f;        // the tufts stretch up this share at the height of a shake
    public const float LootShare = 0.5f;        // share of the pickups lying in tall grass whose clump shakes too
    public const float SoundVolume = 0.35f;
}

// A clump of tall grass that shakes now and then (author, 2026-12-03: «que la hierba se mueva tipo pokemon»): over a
// sleeping enemy hidden in tall grass, and over some of the pickups lying there, so from afar it could be either.
public sealed class GrassRustle : MonoBehaviour
{
    Transform follow;
    readonly List<(Transform t, Quaternion rest, Vector3 axis, float phase)> tufts = new();
    System.Random rng;
    float nextShake, shakeStart = -1f;

    public static GrassRustle Create(Transform parent, Vector3 at, int seed, Transform follow = null)
    {
        var kinds = Greenery.Ready ? Greenery.Of(GreeneryRole.TallGrass) : System.Array.Empty<int>();
        if (kinds.Length == 0) return null;
        var go = new GameObject("HierbaQueSeMueve");
        go.transform.SetParent(parent, false);
        go.transform.position = at;
        var r = go.AddComponent<GrassRustle>();
        r.follow = follow;
        r.rng = new System.Random(seed);
        int kind = kinds[r.rng.Next(kinds.Length)];
        float scale = GreeneryTuning.TallGrassHeight / Greenery.Kinds[kind].Height * GrassRustleTuning.HeightScale;
        for (int i = 0; i < GrassRustleTuning.Tufts; i++)
        {
            float a = (i + (float)r.rng.NextDouble() * 0.5f) / GrassRustleTuning.Tufts * Mathf.PI * 2f;
            float d = i == 0 ? 0f : GrassRustleTuning.Spread * Mathf.Lerp(0.6f, 1f, (float)r.rng.NextDouble());
            var tuft = new GameObject("Mata").transform;
            tuft.SetParent(go.transform, false);
            tuft.localPosition = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
            Greenery.SpawnPlant(tuft, kind, Vector3.zero, (float)r.rng.NextDouble() * 360f, scale);
            float axisYaw = (float)r.rng.NextDouble() * 360f;
            r.tufts.Add((tuft, tuft.localRotation, Quaternion.Euler(0f, axisYaw, 0f) * Vector3.right, (float)r.rng.NextDouble() * Mathf.PI));
        }
        r.nextShake = Time.time + Mathf.Lerp(0f, GrassRustleTuning.MaxGapSeconds, (float)r.rng.NextDouble());
        return r;
    }

    void Update()
    {
        if (follow) transform.position = follow.position;
        float now = Time.time;
        if (shakeStart < 0f)
        {
            if (now < nextShake) return;
            shakeStart = now;
            GameAudio.PlayAt(Snd.StepGrass, transform.position, GrassRustleTuning.SoundVolume);
        }
        float t = now - shakeStart;
        if (t >= GrassRustleTuning.ShakeSeconds)
        {
            shakeStart = -1f;
            nextShake = now + Mathf.Lerp(GrassRustleTuning.MinGapSeconds, GrassRustleTuning.MaxGapSeconds, (float)rng.NextDouble());
            for (int i = 0; i < tufts.Count; i++) { tufts[i].t.localRotation = tufts[i].rest; tufts[i].t.localScale = Vector3.one; }
            return;
        }
        float envelope = Mathf.Sin(Mathf.PI * t / GrassRustleTuning.ShakeSeconds);
        for (int i = 0; i < tufts.Count; i++)
        {
            var (tuft, rest, axis, phase) = tufts[i];
            float angle = GrassRustleTuning.ShakeDegrees * envelope * Mathf.Sin(t * GrassRustleTuning.ShakeHz * Mathf.PI * 2f + phase);
            tuft.localRotation = Quaternion.AngleAxis(angle, axis) * rest;
            tuft.localScale = new Vector3(1f, 1f + GrassRustleTuning.ShakeBob * envelope * Mathf.Abs(Mathf.Sin(t * GrassRustleTuning.ShakeHz * Mathf.PI * 2f + phase)), 1f);
        }
    }

    public bool Shaking => shakeStart >= 0f;
}
