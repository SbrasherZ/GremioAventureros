using UnityEngine;

/// <summary>
/// Player-configurable audio and input settings persisted in PlayerPrefs.
/// </summary>
public static class GameSettings
{
    public const string VolumeKey = "gremio.volume";
    public const string SensitivityKey = "gremio.sensibilidad";

    public const float DefaultVolume = 1f;
    public const float MinVolume = 0f;
    public const float MaxVolume = 1f;

    public const float DefaultSensitivity = 1f;
    public const float MinSensitivity = 0.25f;
    public const float MaxSensitivity = 3f;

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

    /// <summary>
    /// Applies persisted settings to Unity globals, keeping batch test runs muted.
    /// </summary>
    public static void Apply()
    {
        if (Application.isBatchMode) return;
        AudioListener.volume = Volume;
    }
}
