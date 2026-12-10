using System.Collections.Generic;
using UnityEngine;

public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    // Every node scene returns here when it finishes.
    public const string MapScene = "MapScene";

    public int gold;
    public List<string> characterIds = new();
    public List<string> itemIds = new();

    [Tooltip("Drives the map, event picks and chance rolls. Same seed = same run.")]
    public int runSeed;
    [Min(1)] public int chapter = 1;
    [Min(1)] public int stage = 1;
    [Min(2)] public int stagesPerChapter = 4;
    [SerializeField] string activeStageScene;
    [SerializeField] bool battleRewardPending;
    [SerializeField] bool bossRewardPending;

    [Header("Chapter map")]
    [SerializeField] MapData map;
    [SerializeField] int currentNodeId = -1; // last node finished; -1 = chapter start
    [SerializeField] int activeNodeId = -1;  // node being played; -1 = none (or a scene tested directly)
    [SerializeField] List<int> visitedNodeIds = new();

    public bool IsBossStage => stage >= stagesPerChapter;
    public bool HasPendingReward => battleRewardPending;
    public string ActiveStageScene => activeStageScene;
    public MapData Map => map;
    public int CurrentNodeId => currentNodeId;
    public int ActiveNodeId => activeNodeId;
    public IReadOnlyList<int> VisitedNodeIds => visitedNodeIds;

    // ---- Saving (see SaveSystem.cs) ----
    // Set by the main menu's Continue; the next GameSession created picks it up in Awake.
    public static RunSave PendingLoad;
    // The run as it was at the last safe point, as JSON. SAVE writes this, not the live state.
    string checkpointJson;

    public RunSave CheckpointCopy()
    {
        if (string.IsNullOrEmpty(checkpointJson)) Checkpoint();
        return JsonUtility.FromJson<RunSave>(checkpointJson);
    }

    void Checkpoint() => checkpointJson = JsonUtility.ToJson(Snapshot());

    RunSave Snapshot()
    {
        // A stop that's in progress isn't saved: resume on the map before it. A won fight's reward is.
        bool rewardWaiting = battleRewardPending && activeStageScene == "LootScene";
        return new RunSave
        {
            runSeed = runSeed,
            chapter = chapter,
            stage = stage,
            stagesPerChapter = stagesPerChapter,
            gold = gold,
            characterIds = new List<string>(characterIds),
            itemIds = new List<string>(itemIds),
            map = map,
            currentNodeId = currentNodeId,
            activeNodeId = rewardWaiting ? activeNodeId : -1,
            visitedNodeIds = new List<int>(visitedNodeIds),
            activeStageScene = rewardWaiting ? activeStageScene : null,
            battleRewardPending = rewardWaiting,
            bossRewardPending = rewardWaiting && bossRewardPending,
        };
    }

    void Apply(RunSave save)
    {
        runSeed = save.runSeed;
        chapter = save.chapter;
        stage = save.stage;
        stagesPerChapter = save.stagesPerChapter;
        gold = save.gold;
        characterIds = save.characterIds ?? new List<string>();
        itemIds = save.itemIds ?? new List<string>();
        map = save.map != null && save.map.nodes != null && save.map.nodes.Count > 0 ? save.map : null;
        currentNodeId = save.currentNodeId;
        activeNodeId = save.activeNodeId;
        visitedNodeIds = save.visitedNodeIds ?? new List<int>();
        activeStageScene = save.activeStageScene;
        battleRewardPending = save.battleRewardPending;
        bossRewardPending = save.bossRewardPending;
    }

    public static GameSession GetOrCreate()
    {
        if (Instance == null)
            new GameObject("GameSession").AddComponent<GameSession>();
        return Instance;
    }

    public static string SceneFor(MapNodeType type) => type switch
    {
        MapNodeType.Fight => "BattleScene",
        MapNodeType.Event => "ExploreScene",
        MapNodeType.Rest => "RestScene",
        MapNodeType.Loot => "LootScene",
        MapNodeType.Boss => "BossScene",
        _ => null
    };

    // The chapter map, generated from the run seed the first time it is needed in each chapter.
    public MapData EnsureMap(MapSettings settings)
    {
        if (map == null || map.nodes == null || map.nodes.Count == 0 || map.chapter != chapter)
        {
            map = MapGenerator.Generate(RunRandom.Hash(runSeed, chapter, RunRandom.MapSalt), chapter, settings);
            currentNodeId = -1;
            activeNodeId = -1;
            visitedNodeIds.Clear();
        }
        stagesPerChapter = map.columns;
        MapNode current = map.Get(currentNodeId);
        if (string.IsNullOrEmpty(activeStageScene))
            stage = current == null ? 1 : Mathf.Min(current.column + 2, map.columns);
        Checkpoint();
        return map;
    }

    public bool IsVisited(int nodeId) => visitedNodeIds.Contains(nodeId);

    // Nodes the player may enter next: column 1 at chapter start, otherwise the lines out of the
    // current node.
    public bool CanEnter(int nodeId)
    {
        MapNode node = map?.Get(nodeId);
        if (node == null || !string.IsNullOrEmpty(activeStageScene)) return false;
        MapNode current = map.Get(currentNodeId);
        return current == null ? node.column == 0 : current.next.Contains(nodeId);
    }

    // Starts a map node and returns the scene to load, or null if it can't be entered.
    public string BeginNode(int nodeId)
    {
        if (!CanEnter(nodeId)) return null;
        MapNode node = map.Get(nodeId);
        activeNodeId = nodeId;
        activeStageScene = SceneFor(node.type);
        stage = node.column + 1;
        return activeStageScene;
    }

    // Called by each node scene's Start. Normally the map has already begun the stage; when a scene
    // is played directly in the editor (no map node) it starts a free test stage instead.
    public bool BeginStage(string sceneName)
    {
        if (!string.IsNullOrEmpty(activeStageScene))
            return activeStageScene == sceneName;

        if (sceneName != "ExploreScene" && sceneName != "RestScene" && sceneName != "LootScene" &&
            sceneName != "BattleScene" && sceneName != "BossScene") return false;

        activeNodeId = -1;
        activeStageScene = sceneName;
        return true;
    }

    // Random numbers for the node being played. Same seed + chapter + node + salt = same numbers.
    public System.Random NodeRandom(int salt, int extra = 0) =>
        RunRandom.Create(runSeed, chapter, activeNodeId, salt, extra);

    public bool RecordBattleVictory()
    {
        if (activeStageScene != "BattleScene" && activeStageScene != "BossScene") return false;
        bossRewardPending = activeStageScene == "BossScene";
        battleRewardPending = true;
        activeStageScene = "LootScene";
        Checkpoint();
        return true;
    }

    public bool CompleteStage(string sceneName)
    {
        if (string.IsNullOrEmpty(activeStageScene) || activeStageScene != sceneName ||
            sceneName == "BossScene" || sceneName == "BattleScene")
            return false;

        if (activeNodeId >= 0)
        {
            currentNodeId = activeNodeId;
            if (!visitedNodeIds.Contains(activeNodeId)) visitedNodeIds.Add(activeNodeId);
        }

        if (bossRewardPending)
        {
            // Next chapter: a new map is generated when the map scene opens.
            chapter++;
            stage = 1;
            map = null;
            currentNodeId = -1;
            visitedNodeIds.Clear();
        }
        else if (activeNodeId < 0) stage = Mathf.Min(stage + 1, stagesPerChapter);

        activeNodeId = -1;
        activeStageScene = null;
        battleRewardPending = false;
        bossRewardPending = false;
        Checkpoint();
        return true;
    }

    public void CancelStage(string sceneName)
    {
        // Keep earned battle rewards available if their screen cannot load. A cancelled node stays
        // unvisited, so the player is back on the map at the same spot.
        if (activeStageScene == sceneName && !battleRewardPending)
        {
            activeStageScene = null;
            activeNodeId = -1;
            Checkpoint();
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (PendingLoad != null)
        {
            Apply(PendingLoad);
            PendingLoad = null;
            Checkpoint();
        }
        if (runSeed <= 0) runSeed = RunRandom.NewSeed();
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
