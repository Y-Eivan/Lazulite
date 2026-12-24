using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// STAGE CLEARED after a won fight (Prefabs/StageClearedScreen.prefab, played by BattleFlowController). STAGE slides
// in from the right, CLEARED follows a moment later, and both keep drifting left, STAGE a little faster. Then the
// screen splits open onto the next scene, with no loading screen: the scene loads while the words are up.
// Bosses get the shattered words.
public class StageClearedScreen : MonoBehaviour
{
    [SerializeField] CanvasGroup shade;
    [SerializeField] RectTransform strip;
    [SerializeField] RectTransform stage;
    [SerializeField] RectTransform cleared;
    [Tooltip("Cuts the screen in two and slides the halves apart (same as the loading screen).")]
    [SerializeField] LoadingScreenSplit split;
    [Tooltip("Shown in normal fights.")]
    [SerializeField] GameObject[] wholeWords;
    [Tooltip("Shown instead after a boss.")]
    [SerializeField] GameObject[] shatteredWords;

    [Header("Timing (seconds)")]
    [Min(0.05f)] [SerializeField] float slideSeconds = 0.5f;
    [Tooltip("How long after STAGE the word CLEARED sets off.")]
    [Min(0f)] [SerializeField] float clearedDelay = 0.18f;
    [Tooltip("How long both words stay up after CLEARED has landed.")]
    [Min(0f)] [SerializeField] float holdSeconds = 1.6f;

    [Header("Slow drift to the left after landing (pixels per second)")]
    [Min(0f)] [SerializeField] float stageDrift = 26f;
    [Min(0f)] [SerializeField] float clearedDrift = 15f;

    const float OffScreen = 60f; // how far past the right edge everything starts

    public static void Play(StageClearedScreen prefab, bool boss, string nextScene)
    {
        if (prefab == null)
        {
            SceneManager.LoadScene(nextScene);
            return;
        }
        StageClearedScreen screen = Instantiate(prefab);
        DontDestroyOnLoad(screen.gameObject); // the split runs over the next scene
        screen.StartCoroutine(screen.Run(boss, nextScene));
    }

    IEnumerator Run(bool boss, string nextScene)
    {
        foreach (GameObject word in wholeWords) word.SetActive(!boss);
        foreach (GameObject word in shatteredWords) word.SetActive(boss);

        // Where the design has them. Everything is anchored to the right edge, so x = 0 is the edge of the screen.
        Vector2 stripAt = strip.anchoredPosition, stageAt = stage.anchoredPosition, clearedAt = cleared.anchoredPosition;
        float landed = clearedDelay + slideSeconds;
        AsyncOperation load = null;

        for (float t = 0f; t < landed + holdSeconds || (load != null && load.progress < 0.9f); t += Time.unscaledDeltaTime)
        {
            shade.alpha = Mathf.Clamp01(t / slideSeconds);
            strip.anchoredPosition = Slide(stripAt, t, 0f);
            stage.anchoredPosition = Slide(stageAt, t, stageDrift);
            cleared.anchoredPosition = Slide(clearedAt, t - clearedDelay, clearedDrift);

            // Load once the words have landed, so it can't make the slide stutter.
            if (load == null && t >= landed)
            {
                load = SceneManager.LoadSceneAsync(nextScene);
                if (load == null) break;
                load.allowSceneActivation = false;
            }
            yield return null;
        }

        if (load == null)
        {
            SceneManager.LoadScene(nextScene);
            Destroy(gameObject);
            yield break;
        }

        yield return split.TakePicture(); // from here the screen is a picture, so the scene can change behind it
        load.allowSceneActivation = true;
        while (!load.isDone) yield return null;
        yield return null; // the new scene's first frame
        yield return split.SlideApart();
        Destroy(gameObject);
    }

    // Fast in, soft landing. The drift runs the whole time and passes through the design's position on landing,
    // so the word never stops between the two.
    Vector2 Slide(Vector2 target, float t, float drift)
    {
        float back = 1f - Mathf.Clamp01(t / slideSeconds);
        float x = Mathf.Lerp(target.x, OffScreen, back * back * back) - drift * (t - slideSeconds);
        return new Vector2(x, target.y);
    }
}
