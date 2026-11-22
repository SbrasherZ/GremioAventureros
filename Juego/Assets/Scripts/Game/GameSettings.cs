using AdventurersGuild.Core;
using UnityEngine;

/// <summary>
/// Player-configurable audio, input and Twitch chat settings persisted in PlayerPrefs.
/// </summary>
public static class GameSettings
{
    public const string VolumeKey = "gremio.volume";
    public const string SensitivityKey = "gremio.sensibilidad";
    public const string StyleKey = "gremio.estilo";
    public const string TwitchChannelKey = "gremio.twitch";

    public const float DefaultVolume = 1f;
    public const float MinVolume = 0f;
    public const float MaxVolume = 1f;

    public const float DefaultSensitivity = 1f;
    public const float MinSensitivity = 0.25f;
    public const float MaxSensitivity = 3f;

    public const UiStyle DefaultStyle = UiStyle.Isekai;

    public static float Volume
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume), MinVolume, MaxVolume);
        set
        {
            float clamped = Mathf.Clamp(value, MinVolume, MaxVolume);
            if (PlayerPrefs.HasKey(VolumeKey) && Mathf.Approximately(Volume, clamped)) return;
            PlayerPrefs.SetFloat(VolumeKey, clamped);
            PlayerPrefs.Save();
            Apply();
        }
    }

    public static float MouseSensitivity
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity), MinSensitivity, MaxSensitivity);
        set
        {
            float clamped = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            if (PlayerPrefs.HasKey(SensitivityKey) && Mathf.Approximately(MouseSensitivity, clamped)) return;
            PlayerPrefs.SetFloat(SensitivityKey, clamped);
            PlayerPrefs.Save();
        }
    }

    public static UiStyle Style
    {
        get => (UiStyle)Mathf.Clamp(PlayerPrefs.GetInt(StyleKey, (int)DefaultStyle), (int)UiStyle.Isekai, (int)UiStyle.Ledger);
        set
        {
            UiStyle clamped = (UiStyle)Mathf.Clamp((int)value, (int)UiStyle.Isekai, (int)UiStyle.Ledger);
            if (!PlayerPrefs.HasKey(StyleKey) || Style != clamped)
            {
                PlayerPrefs.SetInt(StyleKey, (int)clamped);
                PlayerPrefs.Save();
            }
            UiTheme.Rebuild();
        }
    }

    public static string TwitchChannel
    {
        get => TwitchIrc.NormalizeChannel(PlayerPrefs.GetString(TwitchChannelKey, "")) ?? "";
        set
        {
            string normalized = TwitchIrc.NormalizeChannel(value) ?? "";
            if (PlayerPrefs.HasKey(TwitchChannelKey) && PlayerPrefs.GetString(TwitchChannelKey, "") == normalized) return;
            PlayerPrefs.SetString(TwitchChannelKey, normalized);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Applies persisted settings to Unity globals, keeping batch test runs muted.
    /// </summary>
    public static void Apply()
    {
        if (Application.isBatchMode) return;
        AudioListener.volume = Volume;
    }
}
