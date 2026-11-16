using TMPro;
using UnityEngine;

public class RunStatusUI : MonoBehaviour
{
    public TMP_Text label;
    int lastChapter = -1, lastStage = -1, lastGold = -1, lastStageCount = -1;

    void LateUpdate()
    {
        GameSession session = GameSession.Instance;
        if (session == null || label == null) return;
        if (lastChapter == session.chapter && lastStage == session.stage &&
            lastGold == session.gold && lastStageCount == session.stagesPerChapter) return;

        lastChapter = session.chapter;
        lastStage = session.stage;
        lastGold = session.gold;
        lastStageCount = session.stagesPerChapter;
        label.text = $"Stage {session.chapter}-{session.stage}" +
            (session.IsBossStage ? " (Boss)" : "") + $"  |  Gold {session.gold}";
    }
}
