using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public enum PrototypeGraphicsQuality { Low, Medium, High }

/// <summary>
/// Persistent user settings (PlayerPrefs): master volume, fullscreen, screen shake, and battle
/// text (the floating damage numbers and words like "dodged", "ALARM!" or "LEVEL UP!"), and
/// graphics quality (Low / Medium / High: render scale, anti-aliasing, shadow distance and cascades,
/// HDR). Quality edits the active URP asset; in the editor its original values come back when
/// play mode ends so the project asset is not changed.
/// Applied automatically when the game starts.
/// </summary>
public static class PrototypeSettings
{
    private const string VolumeKey = "settings.volume";
    private const string FullscreenKey = "settings.fullscreen";
    private const string ScreenShakeKey = "settings.screenShake";
    private const string BattleTextKey = "settings.battleText";
    private const string GraphicsKey = "settings.graphics";

    public static float Volume { get; private set; } = 1f;
    public static bool Fullscreen { get; private set; } = true;
    public static bool ScreenShake { get; private set; } = true;
    public static bool BattleText { get; private set; } = true;
    public static PrototypeGraphicsQuality Graphics { get; private set; } = PrototypeGraphicsQuality.High;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadOnStart()
    {
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        ScreenShake = PlayerPrefs.GetInt(ScreenShakeKey, 1) == 1;
        BattleText = PlayerPrefs.GetInt(BattleTextKey, 1) == 1;
        Graphics = (PrototypeGraphicsQuality)Mathf.Clamp(PlayerPrefs.GetInt(GraphicsKey, (int)PrototypeGraphicsQuality.High), 0, 2);
        Apply();
        ApplyGraphics();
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

    public static void SetGraphics(PrototypeGraphicsQuality value)
    {
        Graphics = value;
        PlayerPrefs.SetInt(GraphicsKey, (int)value);
        PlayerPrefs.Save();
        ApplyGraphics();
    }

    public static string GraphicsName(PrototypeGraphicsQuality value) => value switch
    {
        PrototypeGraphicsQuality.Low => "Low",
        PrototypeGraphicsQuality.Medium => "Medium",
        _ => "High"
    };

    // The URP asset's own values, restored when the editor leaves play mode.
    private static UniversalRenderPipelineAsset pipeline;
    private static float baseScale, baseShadowDistance;
    private static int baseMsaa, baseCascades;
    private static bool baseHdr;

    private static void ApplyGraphics()
    {
        if (pipeline == null)
        {
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null) return;
            baseScale = pipeline.renderScale;
            baseShadowDistance = pipeline.shadowDistance;
            baseMsaa = pipeline.msaaSampleCount;
            baseCascades = pipeline.shadowCascadeCount;
            baseHdr = pipeline.supportsHDR;
            if (Application.isEditor) Application.quitting += RestorePipeline;
        }
        switch (Graphics)
        {
            case PrototypeGraphicsQuality.Low:
                pipeline.renderScale = 0.7f;
                pipeline.msaaSampleCount = 1;
                pipeline.shadowDistance = 20f;
                pipeline.shadowCascadeCount = 1;
                pipeline.supportsHDR = false;
                break;
            case PrototypeGraphicsQuality.Medium:
                pipeline.renderScale = 0.9f;
                pipeline.msaaSampleCount = 2;
                pipeline.shadowDistance = 35f;
                pipeline.shadowCascadeCount = 2;
                pipeline.supportsHDR = baseHdr;
                break;
            default:
                pipeline.renderScale = 1f;
                pipeline.msaaSampleCount = 4;
                pipeline.shadowDistance = Mathf.Max(50f, baseShadowDistance);
                pipeline.shadowCascadeCount = 4;
                pipeline.supportsHDR = baseHdr;
                break;
        }
    }

    private static void RestorePipeline()
    {
        if (pipeline == null) return;
        pipeline.renderScale = baseScale;
        pipeline.msaaSampleCount = baseMsaa;
        pipeline.shadowDistance = baseShadowDistance;
        pipeline.shadowCascadeCount = baseCascades;
        pipeline.supportsHDR = baseHdr;
    }

    private static void Apply()
    {
        AudioListener.volume = Volume;
        // The editor ignores fullscreen; standalone builds switch modes.
        if (!Application.isEditor) Screen.fullScreen = Fullscreen;
    }
}
