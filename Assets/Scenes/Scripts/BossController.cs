using UnityEngine;
using UnityEngine.SceneManagement;

public class BossController : MonoBehaviour
{
    [SerializeField] VNDialogueUI vnUI;

    void Start()
    {
        GameSession session = GameSession.GetOrCreate();
        if (!session.BeginStage("BossScene"))
        {
            SceneManager.LoadScene(GameSession.MapScene);
            return;
        }

        vnUI.speakerText.text = $"Chapter {session.chapter} Boss";
        vnUI.ShowDialogue("The chapter boss blocks your path. Combat is still being built; use the test win to try the reward and chapter flow.", ShowChoices);
    }

    void ShowChoices()
    {
        vnUI.BeginChoices("Boss combat placeholder");
        vnUI.AddChoice("Win boss (test)", WinBoss);
        vnUI.AddChoice("Return to choices", ReturnWithoutVictory);
    }

    public void WinBoss()
    {
        if (GameSession.GetOrCreate().RecordBattleVictory())
            SceneManager.LoadScene("LootScene");
    }

    public void ReturnWithoutVictory()
    {
        GameSession.GetOrCreate().CancelStage("BossScene");
        SceneManager.LoadScene(GameSession.MapScene);
    }
}
