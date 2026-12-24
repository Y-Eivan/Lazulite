using UnityEngine;
using UnityEngine.SceneManagement;

// Boss node: a short intro that names the chapter's boss, then the real fight in BattleScene.
// The stop stays "BossScene" during the fight (GameSession.InBossStop), so the battle loads the
// chapter's boss from enemies.json (GameData.ChapterBoss) and a win gives the boss reward:
// a new hero joins and the next chapter's map opens.
public class BossController : MonoBehaviour
{
    const string DefaultIntro = "Something huge blocks the way forward. There's no going around it.";

    [SerializeField] VNDialogueUI vnUI;
    [SerializeField] LoadingScreenUI loadingScreenPrefab;

    string bossName = "the boss";
    bool leaving;

    void Start()
    {
        GameSession session = GameSession.GetOrCreate();
        if (!session.BeginStage("BossScene"))
        {
            SceneManager.LoadScene(GameSession.MapScene);
            return;
        }

        EnemyDef boss = GameData.ChapterBoss(session.chapter);
        if (boss != null && !string.IsNullOrEmpty(boss.name)) bossName = boss.name;

        vnUI.speakerText.text = $"Chapter {session.chapter} Boss";
        string intro = boss != null && !string.IsNullOrEmpty(boss.intro) ? boss.intro : DefaultIntro;
        vnUI.ShowDialogue(intro, ShowChoices);
    }

    void ShowChoices()
    {
        vnUI.BeginChoices($"{bossName} blocks the way.");
        vnUI.AddChoice($"Fight {bossName}", StartFight);
        vnUI.AddChoice("Back to the map", ReturnWithoutVictory);
    }

    // The battle sees the boss stop (GameSession.InBossStop) and loads this chapter's boss.
    // If the battle can't load, the choices still work.
    public void StartFight()
    {
        if (leaving) return;
        leaving = true;
        if (!LoadingScreenUI.TryLoadScene(loadingScreenPrefab, "BattleScene", onFailure: _ => leaving = false))
            SceneManager.LoadScene("BattleScene");
    }

    public void ReturnWithoutVictory()
    {
        if (leaving) return;
        leaving = true;
        GameSession.GetOrCreate().CancelStage("BossScene");
        LoadingScreenUI.LoadScene(loadingScreenPrefab, GameSession.MapScene);
    }
}
