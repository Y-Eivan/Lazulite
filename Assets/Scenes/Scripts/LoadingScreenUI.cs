using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Covers a scene change for exactly as long as the scene takes to load: a quick one opens almost at once,
// a slow one fills the bar with its real progress.
public class LoadingScreenUI : MonoBehaviour
{
    [SerializeField] Image progressBar;
    [SerializeField] TMP_Text dotsText;
    [SerializeField] TMP_Text clockText;
    [SerializeField] TMP_Text tipText;
    [Min(0.05f)] [SerializeField] float dotInterval = 0.35f;
    [Tooltip("How fast the bar catches up with the real progress (1 = the whole bar in a second). It never delays the scene.")]
    [Min(0.1f)] [SerializeField] float barFillSpeed = 4f;
    [Tooltip("How it opens onto the next scene. Empty = it just disappears.")]
    [SerializeField] LoadingScreenSplit split;
    [TextArea(2, 5)] [SerializeField] string[] tips = {
        "Tips Placeholder"
    };

    static readonly string[] Dots = { "", ".", "..", "..." };
    static LoadingScreenUI current;
    EventSystem previousEventSystem;
    bool previousEventSystemEnabled;
    ThreadPriority previousPriority;
    Action<string> onFailure;
    double visibleSince;
    long clockSecond = -1;
    int dotIndex = -1;

    public static bool TryLoadScene(LoadingScreenUI prefab, string sceneName,
        bool resetSession = false, Action<string> onFailure = null)
    {
        if (current != null) return false;
        if (prefab == null || !Application.CanStreamedLevelBeLoaded(sceneName))
            return false;

        current = Instantiate(prefab);
        DontDestroyOnLoad(current.gameObject);
        current.onFailure = onFailure;
        current.StartCoroutine(current.LoadRoutine(sceneName, resetSession));
        return true;
    }

    // Same, for the end of a dialogue: if the loading screen can't be shown, the scene just opens.
    // A second call while one is loading does nothing.
    public static void LoadScene(LoadingScreenUI prefab, string sceneName)
    {
        if (current != null) return;
        if (!TryLoadScene(prefab, sceneName, onFailure: _ => SceneManager.LoadScene(sceneName)))
            SceneManager.LoadScene(sceneName);
    }

    void Awake()
    {
        previousPriority = Application.backgroundLoadingPriority;
        visibleSince = Time.realtimeSinceStartupAsDouble;
        if (progressBar != null) progressBar.fillAmount = 0f;
        if (tipText != null && tips != null && tips.Length > 0)
            tipText.text = tips[UnityEngine.Random.Range(0, tips.Length)];
        UpdateLabels();
    }

    void Update() { UpdateLabels(); }

    void UpdateLabels()
    {
        int nextDot = (int)((Time.realtimeSinceStartupAsDouble - visibleSince) /
            Math.Max(0.05f, dotInterval) % Dots.Length);
        if (nextDot != dotIndex)
        {
            dotIndex = nextDot;
            if (dotsText != null) dotsText.text = Dots[dotIndex];
        }

        // Read the device's current local clock, including timezone/clock changes.
        DateTime now = DateTime.Now;
        long second = now.Ticks / TimeSpan.TicksPerSecond;
        if (second == clockSecond) return;
        clockSecond = second;
        if (clockText != null)
            clockText.text = now.ToString("ddd HH:mm", CultureInfo.InvariantCulture).ToUpperInvariant();
    }

    IEnumerator LoadRoutine(string sceneName, bool resetSession)
    {
        previousEventSystem = EventSystem.current;
        if (previousEventSystem != null)
        {
            previousEventSystemEnabled = previousEventSystem.enabled;
            previousEventSystem.enabled = false;
        }

        // Draw the overlay before beginning work and let the old session finish
        // destruction before the new scene creates its own starting player data.
        if (resetSession)
        {
            VNDialogueHistory.Clear();
            if (GameSession.Instance != null) Destroy(GameSession.Instance.gameObject);
        }
        yield return null;

        // Nothing is being played behind the overlay, so loading may take most of each frame.
        Application.backgroundLoadingPriority = ThreadPriority.High;
        AsyncOperation operation = null;
        string failure = null;
        try { operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single); }
        catch (Exception exception) { failure = exception.Message; }
        if (operation == null)
        {
            Fail(failure ?? "The next scene could not be loaded.");
            yield break;
        }

        operation.allowSceneActivation = false;
        float shown = 0f;
        while (operation.progress < 0.9f) // Unity stops at 0.9 while activation is held
        {
            shown = Mathf.MoveTowards(shown, operation.progress / 0.9f,
                Mathf.Max(0.1f, barFillSpeed) * Time.unscaledDeltaTime);
            if (progressBar != null) progressBar.fillAmount = shown;
            yield return null;
        }

        // Loaded: show the full bar for one frame, then open the scene right away.
        if (progressBar != null) progressBar.fillAmount = 1f;
        yield return null;
        operation.allowSceneActivation = true;
        while (!operation.isDone) yield return null;
        Application.backgroundLoadingPriority = previousPriority;
        // Keep the overlay through the destination scene's first startup frame.
        yield return null;
        if (split != null)
        {
            current = null; // the next scene can be played now, and may start loading another one
            yield return split.Open();
        }
        Destroy(gameObject);
    }

    void Fail(string message)
    {
        Debug.LogError("Loading screen: " + message, this);
        onFailure?.Invoke("Loading failed. Please try New Game again.");
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (current == this) Application.backgroundLoadingPriority = previousPriority;
        if (previousEventSystem != null)
            previousEventSystem.enabled = previousEventSystemEnabled;
        if (current == this) current = null;
    }
}
