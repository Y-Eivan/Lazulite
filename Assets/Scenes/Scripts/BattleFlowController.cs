using UnityEngine;
using UnityEngine.SceneManagement;

public class BattleFlowController : MonoBehaviour
{
    void Start()
    {
        if (!GameSession.GetOrCreate().BeginStage("BattleScene"))
            SceneManager.LoadScene(GameSession.MapScene);
    }

    // Call this from the real combat system when the player wins.
    public void WinBattle()
    {
        if (GameSession.GetOrCreate().RecordBattleVictory())
            SceneManager.LoadScene("LootScene");
    }

    public void ReturnWithoutVictory()
    {
        GameSession.GetOrCreate().CancelStage("BattleScene");
        SceneManager.LoadScene(GameSession.MapScene);
    }
}
