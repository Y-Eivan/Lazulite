using System;
using System.Collections.Generic;
using UnityEngine;

public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    // Every node scene returns here when it finishes.
    public const string MapScene = "MapScene";

    // How many heroes fight at once. With more heroes than this, BattleLineup() picks who fights.
    public const int BattleSlots = 3;

    public int gold;
    [Tooltip("The heroes in this run, in the order they joined. A run starts with characters.json's startingHeroes; each boss beaten adds one.")]
    public List<HeroState> party = new();
    public List<string> itemIds = new();
    [Tooltip("Bonuses that last a number of stages (from events).")]
    public List<RunBuff> buffs = new();
    [Tooltip("Antley (the shop robot) has said hello this run; the greeting shows on the first shop only.")]
    public bool metAntley;
    // A fight started by an event choice; not saved (a save resumes on the map before the event).
    [NonSerialized] EventFight eventFight;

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
    // True for the whole boss stop: its intro (BossScene) and its fight (BattleScene).
    public bool InBossStop => activeStageScene == "BossScene";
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

    // Records the safe point and writes it to disk: the game saves itself after each finished stage and
    // each won fight (there's no Save button). Continue on the main menu resumes from here.
    void CheckpointAndSave()
    {
        Checkpoint();
        SaveSystem.Save(this, out _, out _); // a failure is logged by SaveSystem; the run carries on
    }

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
            party = new List<HeroState>(party),
            itemIds = new List<string>(itemIds),
            buffs = new List<RunBuff>(buffs),
            metAntley = metAntley,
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
        party = save.party ?? new List<HeroState>();
        party.RemoveAll(hero => hero == null || string.IsNullOrEmpty(hero.id));
        itemIds = save.itemIds ?? new List<string>();
        itemIds.RemoveAll(id => id == "protein_powder"); // removed from the game 23 Dec 2026; older saves can still hold one
        buffs = save.buffs ?? new List<RunBuff>();
        metAntley = save.metAntley;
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
        MapNodeType.Shop => "ShopScene",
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
            sceneName != "BattleScene" && sceneName != "BossScene" && sceneName != "ShopScene") return false;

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
        CheckpointAndSave();
        return true;
    }

    public bool CompleteStage(string sceneName)
    {
        if (string.IsNullOrEmpty(activeStageScene) || activeStageScene != sceneName ||
            sceneName == "BossScene" || sceneName == "BattleScene")
            return false;

        TickBuffs();
        eventFight = null;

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
        CheckpointAndSave();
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
            eventFight = null;
            Checkpoint();
        }
    }

    // ---- Party ----

    public bool HasHero(string id) => Hero(id) != null;

    public HeroState Hero(string id)
    {
        foreach (HeroState hero in party)
            if (hero != null && hero.id == id) return hero;
        return null;
    }

    // Adds a hero at full HP/SP. Returns false if they're unknown or already in the party.
    public bool AddHero(string id)
    {
        HeroDef def = GameData.Hero(id);
        if (def == null || HasHero(id)) return false;
        party.Add(new HeroState { id = id, hp = def.maxHp, maxHp = def.maxHp, sp = def.maxSp, maxSp = def.maxSp });
        return true;
    }

    // Heroes from characters.json who haven't joined yet (offered after a boss).
    public List<HeroDef> MissingHeroes()
    {
        var missing = new List<HeroDef>();
        foreach (HeroDef def in GameData.Heroes)
            if (def != null && !HasHero(def.id)) missing.Add(def);
        return missing;
    }

    // Who fights: the first BattleSlots heroes. The character selection screen will set this later.
    public List<HeroState> BattleLineup()
    {
        var lineup = new List<HeroState>();
        foreach (HeroState hero in party)
        {
            if (lineup.Count >= BattleSlots) break;
            if (hero != null) lineup.Add(hero);
        }
        return lineup;
    }

    // Events and rests. Damage outside battle never drops a hero below 1 HP.
    public void ChangePartyHp(int delta)
    {
        foreach (HeroState hero in party) ChangeHp(hero, delta);
    }

    public void ChangeHeroHp(string id, int delta) => ChangeHp(Hero(id), delta);

    static void ChangeHp(HeroState hero, int delta)
    {
        if (hero == null) return;
        hero.hp = Mathf.Clamp(hero.hp + delta, 1, hero.maxHp);
    }

    public void HealPartyPercent(float percent)
    {
        foreach (HeroState hero in party)
            ChangeHp(hero, Mathf.CeilToInt(hero.maxHp * percent / 100f));
    }

    public void RestorePartySpPercent(float percent)
    {
        foreach (HeroState hero in party)
            hero.sp = Mathf.Clamp(hero.sp + Mathf.CeilToInt(hero.maxSp * percent / 100f), 0, hero.maxSp);
    }

    // Permanent max HP change; current HP moves by the same amount.
    public void ChangePartyMaxHp(int delta)
    {
        foreach (HeroState hero in party)
        {
            hero.maxHp = Mathf.Max(1, hero.maxHp + delta);
            hero.hp = Mathf.Clamp(hero.hp + delta, 1, hero.maxHp);
        }
    }

    // ---- Bag ----

    public void AddItem(string id) => itemIds.Add(id);
    public bool RemoveItem(string id) => itemIds.Remove(id);
    public int CountItem(string id) => itemIds.FindAll(item => item == id).Count;

    // ---- Buffs that last a number of stages ----

    public void AddBuff(string heroId, string stat, float amount, int stages)
    {
        if (stages < 1 || string.IsNullOrEmpty(stat)) return;
        buffs.Add(new RunBuff { heroId = heroId ?? "", stat = stat, amount = amount, stagesLeft = stages });
    }

    // Total bonus for one hero (party-wide buffs included), e.g. BuffAmount("raven", "atk") = 30.
    public float BuffAmount(string heroId, string stat)
    {
        float total = 0f;
        foreach (RunBuff buff in buffs)
            if (buff.stat == stat && (string.IsNullOrEmpty(buff.heroId) || buff.heroId == heroId))
                total += buff.amount;
        return total;
    }

    // A stop was finished: buffs from earlier stops lose a stage; ones from this stop start counting.
    void TickBuffs()
    {
        for (int i = buffs.Count - 1; i >= 0; i--)
        {
            RunBuff buff = buffs[i];
            if (!buff.armed) { buff.armed = true; continue; }
            buff.stagesLeft--;
            if (buff.stagesLeft > 0) continue;
            if (buff.stat == "gold") gold = (int)Math.Min(int.MaxValue, (long)gold + Mathf.RoundToInt(buff.amount));
            buffs.RemoveAt(i);
        }
    }

    // ---- Fights started by events ----

    public EventFight EventFight => eventFight;
    public bool HasEventFight => eventFight != null;
    public bool IsBossReward => bossRewardPending;

    // Called by the Explore scene. The event stays the active stop; the battle reads the fight.
    public bool BeginEventFight(EventFight fight)
    {
        if (fight == null || activeStageScene != "ExploreScene") return false;
        fight.won = false;
        eventFight = fight;
        return true;
    }

    // The battle was won: returns the scene that shows the event's result.
    public string WinEventFight()
    {
        if (eventFight == null) return MapScene;
        eventFight.won = true;
        return "ExploreScene";
    }

    // Read by the Explore scene when it reopens after the fight.
    public EventFight TakeWonEventFight()
    {
        if (eventFight == null || !eventFight.won) return null;
        EventFight won = eventFight;
        eventFight = null;
        return won;
    }

    public void CancelEventFight() => eventFight = null;

    void StartParty(bool newRun)
    {
        foreach (string id in GameData.StartingHeroes) AddHero(id);
        if (party.Count == 0 && GameData.Heroes.Count > 0) AddHero(GameData.Heroes[0].id);
        if (newRun) itemIds.AddRange(GameData.StartingItems);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        bool loaded = PendingLoad != null;
        if (loaded)
        {
            Apply(PendingLoad);
            PendingLoad = null;
        }
        // A new run (or a save from before parties existed) starts with characters.json's starting heroes.
        if (party.Count == 0) StartParty(newRun: !loaded);
        if (loaded) Checkpoint();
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
