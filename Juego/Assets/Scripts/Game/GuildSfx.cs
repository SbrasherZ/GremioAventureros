using System;
using AdventurersGuild.Core;
using UnityEngine;

// Synthesized tactile "game juice" SFX for guild interactions: coin chimes, wax-seal stamp,
// wooden furniture placement, auction gavel knock, and ascending gacha chimes scaled by rarity.
public static class GuildSfx
{
    const int SampleRate = 44100;
    static AudioSource hostSource;
    static AudioClip hoverClip, clickClip, openClip, coinClip, stampClip, woodClip, gavelClip;
    static readonly AudioClip[] gachaClips = new AudioClip[6];

    static void EnsureSource()
    {
        if (hostSource) return;
        var go = new GameObject("GuildSfxHost");
        UnityEngine.Object.DontDestroyOnLoad(go);
        hostSource = go.AddComponent<AudioSource>();
        hostSource.playOnAwake = false;
        hostSource.spatialBlend = 0f;
    }

    static void Play(AudioClip clip, float volume, float pitch = 1f)
    {
        if (!clip || BatchMute.Active || GameSettings.UnderTest) return;
        EnsureSource();
        hostSource.pitch = pitch;
        hostSource.PlayOneShot(clip, volume * GameAudio.SfxVolume);
    }

    // The menus under the hand: a tick on what lights up, a tap on what is pressed, a breath as a window opens.
    public static void PlayMenuHover()
    {
        if (!hoverClip) hoverClip = BuildClip("sfx_menu_hover", 0.04f, t => Mathf.Exp(-t * 130f) * Mathf.Sin(2f * Mathf.PI * 1500f * t) * 0.6f);
        Play(hoverClip, 0.10f);
    }

    public static void PlayMenuClick()
    {
        if (!clickClip)
            clickClip = BuildClip("sfx_menu_click", 0.09f, t => (Mathf.Exp(-t * 70f) * Mathf.Sin(2f * Mathf.PI * 620f * t) + 0.5f * Mathf.Exp(-t * 90f) * Mathf.Sin(2f * Mathf.PI * 1240f * t)) * 0.6f);
        Play(clickClip, 0.28f);
    }

    public static void PlayMenuOpen()
    {
        if (!openClip)
            openClip = BuildClip("sfx_menu_open", 0.20f, t => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.20f)) * Mathf.Sin(2f * Mathf.PI * (340f * t + 1100f * t * t)) * 0.5f);
        Play(openClip, 0.16f);
    }

    public static void PlayCoinClink()
    {
        if (!coinClip)
            coinClip = BuildClip("sfx_coin", 0.28f, t =>
            {
                float a = Mathf.Exp(-t * 14f) * Mathf.Sin(2f * Mathf.PI * 1980f * t);
                float t2 = Mathf.Max(0f, t - 0.065f);
                float b = t > 0.065f ? Mathf.Exp(-t2 * 12f) * Mathf.Sin(2f * Mathf.PI * 2640f * t2) : 0f;
                return (a * 0.45f + b * 0.55f) * 0.7f;
            });
        Play(coinClip, 0.48f);
    }

    public static void PlayWaxStamp()
    {
        if (!stampClip)
            stampClip = BuildClip("sfx_stamp", 0.22f, t =>
            {
                float body = Mathf.Exp(-t * 22f) * Mathf.Sin(2f * Mathf.PI * (140f - 70f * t) * t);
                float thud = Mathf.Exp(-t * 48f) * Mathf.Sin(2f * Mathf.PI * 420f * t) * 0.35f;
                return (body + thud) * 0.85f;
            });
        Play(stampClip, 0.65f);
    }

    public static void PlayWoodPlace()
    {
        if (!woodClip)
            woodClip = BuildClip("sfx_wood_place", 0.20f, t =>
            {
                float low = Mathf.Exp(-t * 26f) * Mathf.Sin(2f * Mathf.PI * (185f - 85f * t) * t);
                float knock = Mathf.Exp(-t * 60f) * Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.28f;
                return (low + knock) * 0.8f;
            });
        Play(woodClip, 0.55f);
    }

    public static void PlayGavelBang()
    {
        if (!gavelClip)
            gavelClip = BuildClip("sfx_gavel", 0.36f, t =>
            {
                float k1 = Mathf.Exp(-t * 32f) * Mathf.Sin(2f * Mathf.PI * 210f * t);
                float t2 = Mathf.Max(0f, t - 0.14f);
                float k2 = t > 0.14f ? Mathf.Exp(-t2 * 30f) * Mathf.Sin(2f * Mathf.PI * 235f * t2) : 0f;
                return (k1 * 0.8f + k2 * 0.9f) * 0.85f;
            });
        Play(gavelClip, 0.65f);
    }

    public static void PlayGachaChime(Rarity rarity)
    {
        int idx = Mathf.Clamp((int)rarity, 0, gachaClips.Length - 1);
        if (!gachaClips[idx])
        {
            float[] notes = rarity switch
            {
                Rarity.Mythic => new[] { 523f, 659f, 784f, 1046f, 1318f },
                Rarity.Legendary => new[] { 523f, 659f, 784f, 1046f },
                Rarity.Epic => new[] { 440f, 554f, 659f, 880f },
                Rarity.Rare => new[] { 392f, 494f, 587f },
                Rarity.Uncommon => new[] { 349f, 440f },
                _ => new[] { 330f },
            };
            float dur = 0.25f + notes.Length * 0.12f;
            gachaClips[idx] = BuildClip($"sfx_gacha_{idx}", dur, t =>
            {
                float sum = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float start = i * 0.09f;
                    if (t < start) continue;
                    float lt = t - start;
                    sum += Mathf.Exp(-lt * 4.5f) * Mathf.Sin(2f * Mathf.PI * notes[i] * lt) * 0.35f;
                }
                return sum;
            });
        }
        Play(gachaClips[idx], 0.58f);
    }

    static AudioClip BuildClip(string name, float seconds, Func<float, float> sample)
    {
        int len = Mathf.Max(64, (int)(SampleRate * seconds));
        var data = new float[len];
        for (int i = 0; i < len; i++)
            data[i] = Mathf.Clamp(sample(i / (float)SampleRate), -1f, 1f);
        var clip = AudioClip.Create(name, len, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
