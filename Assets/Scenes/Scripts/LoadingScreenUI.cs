using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScreenUI : MonoBehaviour
{
    [SerializeField] Image progressBar;
    [SerializeField] TMP_Text dotsText;
    [SerializeField] TMP_Text clockText;
    [SerializeField] TMP_Text tipText;
    [Min(0f)] [SerializeField] float minimumDisplaySeconds = 1.5f;
    [Min(0.05f)] [SerializeField] float dotInterval = 0.35f;
    [Min(0.1f)] [SerializeField] float barFillSpeed = 1.2f;
    [TextArea(2, 5)] [SerializeField] string[] tips = {
        "Tips Placeholder"
    };

    static readonly string[] Dots = { "", ".", "..", "..." };
    static LoadingScreenUI current;
    EventSystem previousEventSystem;
    bool previousEventSystemEnabled;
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

    void Awake()
    {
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
        visibleSince = Time.realtimeSinceStartupAsDouble;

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
        while (true)
        {
            // Unity stops at 0.9 while activation is held. Spread the presentation
            // over the minimum duration and never show progress ahead of loading.
            float loaded = Mathf.Clamp01(operation.progress / 0.9f);
            float elapsed = (float)(Time.realtimeSinceStartupAsDouble - visibleSince);
            float timeProgress = minimumDisplaySeconds <= 0f
                ? 1f : Mathf.Clamp01(elapsed / minimumDisplaySeconds);
            float target = Mathf.Max(shown, Mathf.Min(loaded, timeProgress));
            shown = Mathf.MoveTowards(shown, target,
                Mathf.Max(0.1f, barFillSpeed) * Time.unscaledDeltaTime);
            if (progressBar != null) progressBar.fillAmount = shown;
            if (loaded >= 1f && elapsed >= minimumDisplaySeconds && shown >= 1f) break;
            yield return null;
        }

        // Show the completed white bar for a frame before activating the scene.
        yield return null;
        operation.allowSceneActivation = true;
        while (!operation.isDone) yield return null;
        // Keep the overlay through the destination scene's first startup frame.
        yield return null;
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
        if (previousEventSystem != null)
            previousEventSystem.enabled = previousEventSystemEnabled;
        if (current == this) current = null;
    }
}
