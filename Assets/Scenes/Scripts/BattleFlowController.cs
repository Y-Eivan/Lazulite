using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Connects the battle (BattleScene / BattleManager) to the run. It sits next to BattleManager, which adds one
// itself if it's missing (then a win has no STAGE CLEARED screen).
//   - Start:  registers the fight with GameSession (or goes back to the map if it wasn't started there).
//             A Boss node's fight is already registered as the "BossScene" stop, so a win gives the boss reward.
//   - WinBattle:  records the victory, pauses a moment, plays STAGE CLEARED (StageClearedScreen), then
//                 opens the battle reward dialogue (LootScene)
//   - AbandonRun:  ends the run and returns to the main menu (defeat, or "Main Menu" buttons)
public class BattleFlowController : MonoBehaviour
{
    const string MainMenuScene = "MainMenuScene";

    [Tooltip("STAGE CLEARED. Without it, a win goes straight to the next scene.")]
    [SerializeField] StageClearedScreen stageClearedPrefab;
    [Tooltip("Seconds between the last enemy going down and STAGE CLEARED.")]
    [Min(0f)] [SerializeField] float pauseBeforeCleared = 0.5f;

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
    public void WinBattle()
    {
        if (leaving) return;
        leaving = true;
        Time.timeScale = 1f;
        GameSession session = GameSession.GetOrCreate();
        bool boss = !session.HasEventFight && session.InBossStop; // before the win is recorded: that ends the boss stop
        string next;
        if (session.HasEventFight) next = session.WinEventFight(); // back to the event for its result
        else next = session.RecordBattleVictory()
            ? "LootScene"
            : GameSession.MapScene; // fight wasn't registered: don't strand the player
        StartCoroutine(ShowStageCleared(boss, next));
    }

    IEnumerator ShowStageCleared(bool boss, string nextScene)
    {
        yield return new WaitForSecondsRealtime(pauseBeforeCleared);
        StageClearedScreen.Play(stageClearedPrefab, boss, nextScene);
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
