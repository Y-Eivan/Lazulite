using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Connects the battle (BattleScene / BattleManager) to the run. BattleManager adds this component
// to itself at Start, so nothing has to be placed in the scene by hand.
//   - Start:  registers the fight with GameSession (or goes back to the map if it wasn't started there).
//             A Boss node's fight is already registered as the "BossScene" stop, so a win gives the boss reward.
//   - WinBattle:  records the victory, shows a tinted "FIGHT CLEARED:" screen, then opens the
//                 battle reward dialogue (LootScene)
//   - AbandonRun:  ends the run and returns to the main menu (defeat, or "Main Menu" buttons)
public class BattleFlowController : MonoBehaviour
{
    const string MainMenuScene = "MainMenuScene";

    [Header("Fight Cleared screen")]
    public Color clearedTint = new Color(0f, 0f, 0f, 0.85f);
    public Color clearedTextColor = Color.white;
    public Color clearedNameColor = new Color(0.45f, 0.78f, 1f);
    public float clearedFadeIn = 0.35f;
    [Tooltip("Seconds the FIGHT CLEARED screen stays fully visible.")]
    public float clearedHold = 3f;
    public float clearedFadeOut = 0.35f;

    bool leaving;

    void Start()
    {
        GameSession session = GameSession.GetOrCreate();
        if (session.HasEventFight) return; // an event started this fight; the event is the active stop
        if (session.InBossStop) return;    // a Boss node's intro (BossScene) began the stop; this is its fight
        if (!session.BeginStage("BattleScene"))
            SceneManager.LoadScene(GameSession.MapScene);
    }

    // Call this from the combat system when the player wins.
    // clearedName: shown under "FIGHT CLEARED:" (e.g. the enemy's name). font: optional, to match the battle UI.
    public void WinBattle(string clearedName = null, TMP_FontAsset font = null)
    {
        if (leaving) return;
        leaving = true;
        Time.timeScale = 1f;
        GameSession session = GameSession.GetOrCreate();
        string next;
        if (session.HasEventFight) next = session.WinEventFight(); // back to the event for its result
        else next = session.RecordBattleVictory()
            ? "LootScene"
            : GameSession.MapScene; // fight wasn't registered: don't strand the player
        StartCoroutine(FightClearedThenLoad(clearedName, font, next));
    }

    IEnumerator FightClearedThenLoad(string clearedName, TMP_FontAsset font, string nextScene)
    {
        // Full-screen overlay on top of everything in the battle (built in code, no prefab needed).
        var canvasObj = new GameObject("FightClearedOverlay", typeof(RectTransform));
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>(); // blocks clicks on the battle UI underneath
        var group = canvasObj.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        var tint = new GameObject("Tint", typeof(RectTransform)).AddComponent<Image>();
        tint.transform.SetParent(canvasObj.transform, false);
        Stretch(tint.rectTransform, Vector2.zero, Vector2.one);
        tint.color = clearedTint;

        TextMeshProUGUI title = AddText(canvasObj.transform, "Title", "FIGHT CLEARED:", 110f, clearedTextColor, font,
            new Vector2(0f, 0.5f), new Vector2(1f, 0.68f));
        title.characterSpacing = 8f;

        TextMeshProUGUI name = null;
        if (!string.IsNullOrEmpty(clearedName))
            name = AddText(canvasObj.transform, "Name", clearedName.ToUpper(), 64f, clearedNameColor, font,
                new Vector2(0f, 0.36f), new Vector2(1f, 0.5f));

        // Fade in while the title settles from slightly larger to its normal size.
        float t = 0f;
        while (t < clearedFadeIn)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / clearedFadeIn);
            float eased = 1f - (1f - p) * (1f - p);
            group.alpha = eased;
            title.transform.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, eased);
            if (name != null) name.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, eased);
            yield return null;
        }
        group.alpha = 1f;
        title.transform.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(clearedHold);

        // Fade the words out over the dark tint, then switch scenes.
        t = 0f;
        while (t < clearedFadeOut)
        {
            t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.Clamp01(t / clearedFadeOut);
            title.alpha = a;
            if (name != null) name.alpha = a;
            tint.color = Color.Lerp(Color.black, clearedTint, a); // ends fully black
            yield return null;
        }

        SceneManager.LoadScene(nextScene);
    }

    static TextMeshProUGUI AddText(Transform parent, string objName, string text, float size, Color color,
        TMP_FontAsset font, Vector2 anchorMin, Vector2 anchorMax)
    {
        var tmp = new GameObject(objName, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        tmp.transform.SetParent(parent, false);
        Stretch(tmp.rectTransform, anchorMin, anchorMax);
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Leave the fight without winning; the node stays unvisited.
    public void ReturnWithoutVictory()
    {
        Time.timeScale = 1f;
        GameSession session = GameSession.GetOrCreate();
        if (session.HasEventFight)
        {
            session.CancelEventFight();
            session.CancelStage("ExploreScene");
        }
        else session.CancelStage(session.InBossStop ? "BossScene" : "BattleScene");
        SceneManager.LoadScene(GameSession.MapScene);
    }

    // The run is over (party defeated, or the player quit to the menu). There's no Save/Continue yet,
    // so the run's data is cleared; New Game starts a fresh run.
    public void AbandonRun()
    {
        Time.timeScale = 1f;
        VNDialogueHistory.Clear();
        if (GameSession.Instance != null) Destroy(GameSession.Instance.gameObject);
        SceneManager.LoadScene(MainMenuScene);
    }
}
