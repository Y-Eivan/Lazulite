using System;
using UnityEngine;

// Player preferences shared by every scene. Values are saved in PlayerPrefs and applied at startup.
// Music and SFX volume are stored for the audio system to read once music/sound effects exist.
public static class GameSettings
{
    const string MasterKey = "Lazulite.Volume";
    const string MusicKey = "Lazulite.MusicVolume";
    const string SfxKey = "Lazulite.SfxVolume";
    const string VSyncKey = "Lazulite.VSync";

    public static event Action VolumeChanged;

    public static float MasterVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
        set
        {
            PlayerPrefs.SetFloat(MasterKey, Mathf.Clamp01(value));
            AudioListener.volume = MasterVolume;
            VolumeChanged?.Invoke();
        }
    }

    public static float MusicVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); VolumeChanged?.Invoke(); }
    }

    public static float SfxVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
        set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); VolumeChanged?.Invoke(); }
    }

    public static bool VSync
    {
        get => PlayerPrefs.GetInt(VSyncKey, QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
        set
        {
            PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0);
            QualitySettings.vSyncCount = value ? 1 : 0;
        }
    }

    public static void Save() => PlayerPrefs.Save();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplySaved()
    {
        AudioListener.volume = MasterVolume;
        if (PlayerPrefs.HasKey(VSyncKey)) QualitySettings.vSyncCount = VSync ? 1 : 0;
        // Fullscreen mode and resolution are remembered by Unity itself in desktop builds.
    }
}
