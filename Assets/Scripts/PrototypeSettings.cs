using UnityEngine;

/// <summary>
/// Persistent user settings (PlayerPrefs): master volume, fullscreen, screen shake, and battle
/// text (the floating damage numbers and words like "dodged", "ALARM!" or "LEVEL UP!").
/// Applied automatically when the game starts.
/// </summary>
public static class PrototypeSettings
{
    private const string VolumeKey = "settings.volume";
    private const string FullscreenKey = "settings.fullscreen";
    private const string ScreenShakeKey = "settings.screenShake";
    private const string BattleTextKey = "settings.battleText";

    public static float Volume { get; private set; } = 1f;
    public static bool Fullscreen { get; private set; } = true;
    public static bool ScreenShake { get; private set; } = true;
    public static bool BattleText { get; private set; } = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadOnStart()
    {
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        ScreenShake = PlayerPrefs.GetInt(ScreenShakeKey, 1) == 1;
        BattleText = PlayerPrefs.GetInt(BattleTextKey, 1) == 1;
        Apply();
    }

    public static void SetVolume(float value)
    {
        Volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumeKey, Volume);
        PlayerPrefs.Save();
        Apply();
    }

    public static void SetFullscreen(bool value)
    {
        Fullscreen = value;
        PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
        PlayerPrefs.Save();
        Apply();
    }

    public static void SetScreenShake(bool value)
    {
        ScreenShake = value;
        PlayerPrefs.SetInt(ScreenShakeKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetBattleText(bool value)
    {
        BattleText = value;
        PlayerPrefs.SetInt(BattleTextKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    private static void Apply()
    {
        AudioListener.volume = Volume;
        // The editor ignores fullscreen; standalone builds switch modes.
        if (!Application.isEditor) Screen.fullScreen = Fullscreen;
    }
}
