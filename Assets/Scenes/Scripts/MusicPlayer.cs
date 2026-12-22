using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays the game's music across scene changes. It creates itself when the game starts, so no scene needs it.
// Which track goes with which scene is in Assets/Resources/GameData/music.json; the tracks are in
// Assets/Resources/Music/. When the next scene uses the same track it keeps playing; a different track
// crossfades in. Volume follows Settings > Music (GameSettings.MusicVolume) and the master volume.
public class MusicPlayer : MonoBehaviour
{
    [Serializable]
    class Entry
    {
        public string scene;
        public int chapter;
        public string track;
    }

    [Serializable]
    class Table
    {
        public float fadeSeconds = 1.2f;
        public float volume = 0.7f;
        public Entry[] scenes = Array.Empty<Entry>();
    }

    static MusicPlayer instance;

    Table table;
    readonly AudioSource[] sources = new AudioSource[2];
    int playing;            // which source holds the current track; the other one fades out
    string currentTrack;
    float fade = 1f;        // crossfade progress, 0 to 1
    int sceneHandle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        var player = new GameObject("MusicPlayer");
        DontDestroyOnLoad(player);
        instance = player.AddComponent<MusicPlayer>();
    }

    // Starts a scene's music before going there: the title scene plays the main menu's once its logo is up,
    // and the menu then finds its track already playing.
    public static void PlayMusicFor(string sceneName)
    {
        if (instance != null && instance.TryFindTrack(sceneName, out string track)) instance.Switch(track);
    }

    void Awake()
    {
        TextAsset json = Resources.Load<TextAsset>("GameData/music");
        if (json != null)
        {
            try { table = JsonUtility.FromJson<Table>(json.text); }
            catch (Exception exception) { Debug.LogError("music.json could not be read: " + exception.Message); }
        }
        table ??= new Table();
        table.scenes ??= Array.Empty<Entry>();

        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true; // keeps playing under a paused game
            sources[i] = source;
        }
    }

    void Update()
    {
        // Checking the active scene's handle each frame is cheap and catches every way a scene can change.
        Scene active = SceneManager.GetActiveScene();
        if (active.handle != sceneHandle)
        {
            sceneHandle = active.handle;
            if (TryFindTrack(MusicKey(active.name), out string track)) Switch(track);
        }

        float volume = Mathf.Clamp01(GameSettings.MusicVolume) * Mathf.Clamp01(table.volume);
        if (fade < 1f) fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, table.fadeSeconds));
        sources[playing].volume = volume * fade;
        AudioSource old = sources[1 - playing];
        if (old.isPlaying)
        {
            old.volume = volume * (1f - fade);
            if (fade >= 1f)
            {
                old.Stop();
                old.clip = null;
            }
        }
    }

    // A Boss node's fight happens in BattleScene but plays the boss stop's music (the "BossScene" line),
    // so the intro's track carries on into the fight without restarting.
    static string MusicKey(string sceneName) =>
        sceneName == "BattleScene" && GameSession.Instance != null && GameSession.Instance.InBossStop
            ? "BossScene"
            : sceneName;

    // A chapter-specific entry wins over a chapter 0 ("every chapter") one. False if the scene isn't listed.
    bool TryFindTrack(string sceneName, out string track)
    {
        int chapter = GameSession.Instance != null ? GameSession.Instance.chapter : 0;
        Entry anyChapter = null;
        foreach (Entry entry in table.scenes)
        {
            if (entry == null || entry.scene != sceneName) continue;
            if (chapter > 0 && entry.chapter == chapter)
            {
                track = entry.track;
                return true;
            }
            if (entry.chapter <= 0 && anyChapter == null) anyChapter = entry;
        }
        track = anyChapter?.track;
        return anyChapter != null;
    }

    void Switch(string track)
    {
        if (string.IsNullOrEmpty(track)) track = null;
        if (track == currentTrack) return; // same music: keep playing
        currentTrack = track;

        AudioClip clip = null;
        if (track != null)
        {
            clip = Resources.Load<AudioClip>("Music/" + track);
            if (clip == null) Debug.LogWarning($"Music track '{track}' is not in Assets/Resources/Music.");
        }

        // The current source becomes the one fading out, and the other one starts the new track.
        playing = 1 - playing;
        AudioSource next = sources[playing];
        next.Stop();
        next.clip = clip;
        next.volume = 0f;
        if (clip != null) next.Play();
        fade = 0f;
    }
}
