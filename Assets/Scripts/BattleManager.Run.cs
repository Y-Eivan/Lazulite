using System;
using System.Collections.Generic;
using UnityEngine;

// The battle's link to the run (GameSession): who fights, with how much HP, which enemies, and the bag.
// Played on its own in the editor (not from a map node or an event), the battle keeps the scene's
// own party and enemy and gives a test bag with one of every item, so items can be tried quickly.
public partial class BattleManager
{
    // True when this fight belongs to a run: a map Fight node or a fight started by an event.
    bool runMode;

    // The original three party slots, kept so unused ones can be hidden and brought back on Restart.
    List<Unit> slotUnits;
    readonly Dictionary<Unit, string> heroInSlot = new();
    readonly List<Item> bag = new();

    // The bag shown in the battle's Items menu.
    public List<Item> BagItems
    {
        get
        {
            bag.RemoveAll(item => item == null || item.count <= 0);
            return bag;
        }
    }

    // Called at Start and on Restart.
    void LoadFromRun()
    {
        ClearStatuses();
        GameSession session = GameSession.Instance;
        runMode = session != null && (session.HasEventFight || session.InBossStop ||
            (session.ActiveStageScene == "BattleScene" && session.ActiveNodeId >= 0));

        if (!runMode)
        {
            UseSceneEnemy();
            foreach (Unit member in partyMembers ?? new List<Unit>())
                if (member != null) member.attack = new HeroDef().attack; // also takes off Buffs on Restart
            LoadTestBag();
            return;
        }

        LoadRunParty(session);
        LoadRunEnemies(session);
        LoadRunBag(session);
        ApplyRunBuffs(session);
    }

    void LoadRunParty(GameSession session)
    {
        if (partyMembers == null) return;
        slotUnits ??= new List<Unit>(partyMembers);
        List<HeroState> lineup = session.BattleLineup();
        heroInSlot.Clear();

        for (int i = 0; i < slotUnits.Count; i++)
        {
            Unit unit = slotUnits[i];
            if (unit == null) continue;

            HeroState hero = i < lineup.Count ? lineup[i] : null;
            bool used = hero != null;
            unit.gameObject.SetActive(used);
            if (uiController != null && i < uiController.partyCardButtons.Count && uiController.partyCardButtons[i] != null)
                uiController.partyCardButtons[i].gameObject.SetActive(used);
            partyMembers[i] = used ? unit : null;
            if (!used) continue;

            HeroDef def = GameData.Hero(hero.id);
            var animator = unit.GetComponent<PartyCharacterAnimator>();
            if (animator != null && def != null && Enum.TryParse(def.characterType, out PartyCharacterType type))
                animator.ApplyCharacterPreset(type);

            unit.unitName = def != null ? def.name : hero.id;
            unit.attack = def != null ? def.attack : unit.attack;
            unit.maxHp = Mathf.Max(1, hero.maxHp);
            unit.currentHp = Mathf.Clamp(hero.hp, 0, unit.maxHp);
            unit.maxSp = Mathf.Max(0, hero.maxSp);
            unit.currentSp = Mathf.Clamp(hero.sp, 0, unit.maxSp);
            unit.isDowned = unit.currentHp <= 0;
            heroInSlot[unit] = hero.id;
            unit.GetComponent<UnitVisuals>()?.UpdateVisuals();
        }
    }

    // Boss nodes fight the chapter's boss, event fights their enemies, and map Fight nodes 1-3 random
    // ones, all from enemies.json. A Fight node always gets the same enemies (seeded by the run and
    // node), so Restart or Continue can't reroll them. Later chapters scale their HP and attack.
    void LoadRunEnemies(GameSession session)
    {
        ApplyChapterBackground(session.chapter);

        if (session.InBossStop)
        {
            EnemyDef boss = GameData.ChapterBoss(session.chapter);
            if (boss == null) Debug.LogWarning($"enemies.json has no boss for chapter {session.chapter}; the boss node fights the scene's enemy.");
            LoadEnemies(new[] { boss }, session.chapter, 100f);
            return;
        }

        EventFight fight = session.EventFight;
        string[] ids = fight != null ? fight.enemyIds : EnemyBalance.PickGroup(GameData.EnemySettings, session.chapter,
            session.stage, session.stagesPerChapter, session.NodeRandom(RunRandom.MapFightSalt));
        if (ids == null || ids.Length == 0) Debug.LogWarning("This fight lists no enemies; it uses the scene's enemy.");

        var defs = new List<EnemyDef>();
        foreach (string id in ids ?? Array.Empty<string>())
        {
            EnemyDef def = GameData.Enemy(id);
            if (def == null) Debug.LogWarning($"Unknown enemy id '{id}' in a fight.");
            else defs.Add(def);
        }
        LoadEnemies(defs, session.chapter, fight != null && fight.enemyHpPercent > 0f ? fight.enemyHpPercent : 100f);
    }

    // Every fight uses the background of the chapter's boss (junkyard, lab, overpass).
    void ApplyChapterBackground(int chapter)
    {
        EnemyDef boss = GameData.ChapterBoss(chapter);
        if (backgroundController != null && boss != null && Enum.TryParse(boss.bossType, out BossType type))
            backgroundController.ApplyForBoss(type);
    }

    void LoadRunBag(GameSession session)
    {
        bag.Clear();
        var counts = new Dictionary<string, int>();
        var order = new List<string>();
        foreach (string id in session.itemIds)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (!counts.ContainsKey(id)) { counts[id] = 0; order.Add(id); }
            counts[id]++;
        }
        foreach (string id in order)
        {
            ItemDef def = GameData.Item(id);
            if (def == null) { Debug.LogWarning($"Item '{id}' isn't in items.json; it stays in the bag but can't be used."); continue; }
            bag.Add(MakeBagItem(def, counts[id]));
        }
    }

    void LoadTestBag()
    {
        bag.Clear();
        foreach (ItemDef def in GameData.Items)
            if (def != null) bag.Add(MakeBagItem(def, 1));
    }

    Item MakeBagItem(ItemDef def, int count) => new Item
    {
        itemId = def.id,
        name = def.name,
        description = def.description,
        type = ItemType.CONSUMABLE,
        targetType = def.forDowned ? TargetType.SINGLE_ALLY : TargetType.SELF,
        count = count,
        icon = GameData.ItemIcon(def.id) ?? PlaceholderIcon(def.icon),
    };

    // For items without art yet (Resources/ItemIcons/<id>.png): borrow one of the three old battle item icons.
    Sprite PlaceholderIcon(string kind) => kind switch
    {
        "heal" => healthPotion?.icon,
        "sp" => spElixir?.icon,
        _ => atkBooster?.icon,
    };

    // Buffs from events ("Raven +30% ATK for 2 stages") and event fight bonuses (Yves's shield).
    void ApplyRunBuffs(GameSession session)
    {
        foreach (var slot in heroInSlot)
        {
            Unit unit = slot.Key;
            float atk = session.BuffAmount(slot.Value, "atk");
            float skill = session.BuffAmount(slot.Value, "skill");
            float def = session.BuffAmount(slot.Value, "def");
            if (atk != 0f) AddStatus(unit, StatusType.DamageUp, Forever, atk);
            if (skill != 0f) AddStatus(unit, StatusType.SkillDamageUp, Forever, skill);
            if (def != 0f) AddStatus(unit, StatusType.DamageTakenDown, Forever, def);
        }

        EventFight fight = session.EventFight;
        if (fight != null && fight.shieldAmount > 0)
            foreach (var slot in heroInSlot)
                if (slot.Value == fight.shieldHeroId)
                    AddStatus(slot.Key, StatusType.Shield, Forever, fight.shieldAmount);
    }

    // After a win: HP, SP, max HP and the bag go back to the run. Downed heroes get back up at 1 HP.
    void SaveRunParty()
    {
        GameSession session = GameSession.Instance;
        if (!runMode || session == null) return;

        foreach (var slot in heroInSlot)
        {
            HeroState hero = session.Hero(slot.Value);
            Unit unit = slot.Key;
            if (hero == null || unit == null) continue;
            hero.maxHp = Mathf.Max(1, unit.maxHp);
            hero.hp = unit.isDowned || unit.currentHp <= 0 ? 1 : Mathf.Min(unit.currentHp, hero.maxHp);
            hero.maxSp = unit.maxSp;
            hero.sp = Mathf.Clamp(unit.currentSp, 0, unit.maxSp);
        }

        // Items the battle doesn't know (not in items.json) were never shown, so they're kept as they were.
        var kept = session.itemIds.FindAll(id => GameData.Item(id) == null);
        foreach (Item item in bag)
            for (int i = 0; i < item.count; i++) kept.Add(item.itemId);
        session.itemIds = kept;
    }

    // For the pause screen (SharedGameHUD): the fighting heroes as they are right now, in slot order.
    // Null when the battle is played on its own, so the pause screen shows the run's party instead.
    public List<HeroState> LiveLineup()
    {
        if (!runMode || slotUnits == null) return null;
        var lineup = new List<HeroState>();
        foreach (Unit unit in slotUnits)
        {
            if (unit == null || !heroInSlot.TryGetValue(unit, out string id)) continue;
            lineup.Add(new HeroState
            {
                id = id,
                hp = Mathf.Max(0, unit.currentHp),
                maxHp = unit.maxHp,
                sp = Mathf.Max(0, unit.currentSp),
                maxSp = unit.maxSp,
            });
        }
        return lineup;
    }

    // The bag as it is now in this fight, in the run's format (one id per item), like SaveRunParty writes it.
    public List<string> LiveItemIds()
    {
        GameSession session = GameSession.Instance;
        if (!runMode || session == null) return null;
        var ids = session.itemIds.FindAll(id => GameData.Item(id) == null);
        foreach (Item item in BagItems)
            for (int i = 0; i < item.count; i++) ids.Add(item.itemId);
        return ids;
    }
}
