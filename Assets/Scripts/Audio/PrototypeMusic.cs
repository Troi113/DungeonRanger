using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Background music that follows the game: menu theme wherever the main menu shows, each
/// region's calm atmosphere with its battle layer rising over it in a fight (PrototypeMusicThemes,
/// PrototypeCombatIntensity), the region's boss song once a boss fight seals, and the victory fanfare on the ending screen.
/// Tracks load from Resources/Music (Assets/Audio/Resources/Music); replace a WAV/OGG/MP3
/// with the same name to swap a song. Crossfades between tracks; overall volume follows
/// Settings (AudioListener.volume). Created automatically and kept across scenes.
/// </summary>
public sealed class PrototypeMusic : MonoBehaviour
{
    public const string MenuTrack = "menu_theme";
    public const string VictoryTrack = "victory";

    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.55f;
    [SerializeField] private float fadeSeconds = 1.5f;
    [SerializeField] private float checkInterval = 0.25f;
    [Tooltip("How loud the calm atmosphere stays under the battle layer.")]
    [SerializeField, Range(0f, 1f)] private float calmUnderBattle = 0.6f;
    [SerializeField] private PrototypeCombatIntensity intensity = new();

    private static PrototypeMusic instance;
    private PrototypeMusicDeck current;
    private PrototypeMusicDeck previous;
    private string currentTrack;
    private AudioClip nextClip; // asked for, still loading; the old song plays on until it is ready
    private AudioClip nextLayer;
    private float fade = 1f;
    private float nextCheck;
    private PrototypeDungeonRun run;
    private PrototypePlayerStats hero;
    private PrototypeMainMenu menu;
    private bool menuLooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        var host = new GameObject("Music");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<PrototypeMusic>();
    }

    private void Awake()
    {
        current = new PrototypeMusicDeck(gameObject);
        previous = new PrototypeMusicDeck(gameObject);
        SceneManager.activeSceneChanged += (_, _) => { run = null; hero = null; menu = null; menuLooked = false; nextCheck = 0f; intensity.Reset(); };
    }

    private void Update()
    {
        // Unscaled time: music keeps fading and switching while the game is paused.
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + checkInterval;
            var wanted = WantedTrack();
            if (wanted != currentTrack) Request(wanted);
            intensity.Observe(run != null ? run.CurrentEnemies : null, hero);
            current.KeepInStep();
        }

        if (nextClip != null && PrototypeMusicDeck.IsReady(nextClip, nextLayer)) StartNext();
        if (fade < 1f) fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
        intensity.Tick(Time.unscaledDeltaTime);
        current.SetVolume(musicVolume * fade, intensity.Value, calmUnderBattle);
        previous.SetVolume(musicVolume * (1f - fade), intensity.Value, calmUnderBattle);
        if (fade >= 1f && previous.IsPlaying) previous.Stop();
    }

    private string WantedTrack()
    {
        var scene = SceneManager.GetActiveScene().name;
        if (scene == "MainMenu") return MenuTrack;
        // Other scenes can show the main menu too (the Showcase scene opens on it).
        if (!menuLooked) { menuLooked = true; menu = FindAnyObjectByType<PrototypeMainMenu>(); }
        if (menu != null && menu.isActiveAndEnabled) return MenuTrack;
        if (scene == "Victory") return VictoryTrack;
        if (run == null) run = FindAnyObjectByType<PrototypeDungeonRun>();
        if (hero == null) hero = FindAnyObjectByType<PrototypePlayerStats>(); // a restart brings a new ranger
        if (run == null) return currentTrack;
        // The boss song starts only once the ranger and the boss share a room (the fight seals).
        // During the boss intro it waits for the scary beat.
        var theme = PrototypeMusicThemes.Of(run.Floor);
        return run.IsBossSealed && !PrototypeBossIntro.HoldBossMusic ? theme.Boss : theme.Calm;
    }

    private void Request(string trackName)
    {
        currentTrack = trackName;
        CancelNext();
        if (string.IsNullOrEmpty(trackName)) return;
        var clip = Resources.Load<AudioClip>("Music/" + trackName);
        if (clip == null)
        {
            Debug.LogWarning($"Music track missing: Resources/Music/{trackName}");
            return;
        }

        if (current.IsPlayingClip(clip)) return; // changed its mind before the other song was ready
        var layerName = PrototypeMusicThemes.BattleLayerOf(trackName);
        var layer = layerName != null ? Resources.Load<AudioClip>("Music/" + layerName) : null;
        nextClip = clip;
        nextLayer = layer;
        PrototypeMusicDeck.Load(clip, layer);
    }

    private void CancelNext()
    {
        if (nextClip != null) nextClip.UnloadAudioData();
        if (nextLayer != null) nextLayer.UnloadAudioData();
        nextClip = null;
        nextLayer = null;
    }

    private void StartNext()
    {
        (previous, current) = (current, previous);
        current.Play(nextClip, nextLayer, currentTrack != VictoryTrack);
        nextClip = null;
        nextLayer = null;
        fade = 0f;
    }
}
