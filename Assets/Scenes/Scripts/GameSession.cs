using System.Collections.Generic;
using UnityEngine;

public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    public int gold;
    public List<string> characterIds = new();
    public List<string> itemIds = new();

    [Min(1)] public int chapter = 1;
    [Min(1)] public int stage = 1;
    [Min(2)] public int stagesPerChapter = 4;
    [SerializeField] string activeStageScene;
    [SerializeField] bool battleRewardPending;
    [SerializeField] bool bossRewardPending;

    public bool IsBossStage => stage >= stagesPerChapter;
    public bool HasPendingReward => battleRewardPending;
    public string ActiveStageScene => activeStageScene;

    public static GameSession GetOrCreate()
    {
        if (Instance == null)
            new GameObject("GameSession").AddComponent<GameSession>();
        return Instance;
    }

    public bool BeginStage(string sceneName)
    {
        if (!string.IsNullOrEmpty(activeStageScene))
            return activeStageScene == sceneName;

        bool boss = sceneName == "BossScene";
        if (boss != IsBossStage) return false;
        if (!boss && sceneName != "ExploreScene" && sceneName != "RestScene" &&
            sceneName != "LootScene" && sceneName != "BattleScene") return false;

        activeStageScene = sceneName;
        return true;
    }

    public bool RecordBattleVictory()
    {
        if (activeStageScene != "BattleScene" && activeStageScene != "BossScene") return false;
        bossRewardPending = activeStageScene == "BossScene";
        battleRewardPending = true;
        activeStageScene = "LootScene";
        return true;
    }

    public bool CompleteStage(string sceneName)
    {
        if (string.IsNullOrEmpty(activeStageScene) || activeStageScene != sceneName ||
            sceneName == "BossScene" || sceneName == "BattleScene")
            return false;

        if (bossRewardPending)
        {
            chapter++;
            stage = 1;
        }
        else stage = Mathf.Min(stage + 1, stagesPerChapter);

        activeStageScene = null;
        battleRewardPending = false;
        bossRewardPending = false;
        return true;
    }

    public void CancelStage(string sceneName)
    {
        // Keep earned battle rewards available if their screen cannot load.
        if (activeStageScene == sceneName && !battleRewardPending)
            activeStageScene = null;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        stagesPerChapter = Mathf.Max(2, stagesPerChapter);
        chapter = Mathf.Max(1, chapter);
        stage = Mathf.Clamp(stage, 1, stagesPerChapter);
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
