using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// The battle's link to the run (GameSession): who fights, with how much HP, which enemy, and the bag.
// Played on its own in the editor (not from a map node or an event), the battle keeps the scene's
// own party and enemy and gives a test bag with one of every item, so items can be tried quickly.
public partial class BattleManager
{
    // True when this fight belongs to a run: a map Fight node or a fight started by an event.
    bool runMode;
    // Deflect chances are lower against bosses. The scene's default enemy (Experiment 819) is a boss.
    bool enemyIsBoss = true;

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
            LoadTestBag();
            return;
        }

        LoadRunParty(session);
        LoadRunEnemy(session);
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

    // Boss nodes fight the chapter's boss, event fights their enemies, and map Fight nodes one of the
    // mapFights groups, all from enemies.json. A Fight node always gets the same group (seeded by the
    // run and node), so Restart or Continue can't reroll it.
    // The battle has one enemy slot, so several enemies (e.g. 2x Lazer Drone) are combined into one
    // stand-in with their total HP and attack and the first one's art, until fights support more than one enemy.
    void LoadRunEnemy(GameSession session)
    {
        enemyIsBoss = true;
        if (session.InBossStop)
        {
            LoadChapterBoss(session.chapter);
            return;
        }

        ApplyChapterBackground(session.chapter);
        EventFight fight = session.EventFight;
        if (fight != null) LoadEnemyGroup(fight.enemyIds, fight.enemyHpPercent);
        else LoadEnemyGroup(PickMapFight(session), 0f);
    }

    string[] PickMapFight(GameSession session)
    {
        IReadOnlyList<EnemyGroup> groups = GameData.MapFights;
        if (groups.Count == 0)
        {
            Debug.LogWarning("enemies.json has no mapFights; the Fight node fights the scene's enemy.");
            return null;
        }
        return groups[session.NodeRandom(RunRandom.MapFightSalt).Next(groups.Count)].enemyIds;
    }

    // Regular fights use the background of the chapter's boss (junkyard, lab, overpass).
    void ApplyChapterBackground(int chapter)
    {
        EnemyDef boss = GameData.ChapterBoss(chapter);
        if (backgroundController != null && boss != null && Enum.TryParse(boss.bossType, out BossType type))
            backgroundController.ApplyForBoss(type);
    }

    void LoadEnemyGroup(string[] enemyIds, float hpPercent)
    {
        if (bossUnit == null || enemyIds == null || enemyIds.Length == 0) return;

        int hp = 0, attack = 0;
        bool anyBoss = false;
        EnemyDef art = null;
        var counts = new Dictionary<string, int>();
        var order = new List<string>();
        foreach (string id in enemyIds)
        {
            EnemyDef def = GameData.Enemy(id);
            if (def == null) { Debug.LogWarning($"Unknown enemy id '{id}' in a fight."); continue; }
            hp += def.maxHp;
            attack += def.attack;
            anyBoss |= def.isBoss;
            if (art == null && !string.IsNullOrEmpty(def.bossType)) art = def;
            if (!counts.ContainsKey(def.name)) { counts[def.name] = 0; order.Add(def.name); }
            counts[def.name]++;
        }
        if (hp <= 0) return;
        if (art != null) ApplyEnemyArt(art);

        var name = new StringBuilder();
        foreach (string enemyName in order)
        {
            if (name.Length > 0) name.Append(" + ");
            if (counts[enemyName] > 1) name.Append(counts[enemyName]).Append("x ");
            name.Append(enemyName);
        }

        float startPercent = hpPercent > 0f ? Mathf.Min(100f, hpPercent) : 100f;
        bossUnit.unitName = name.ToString(); // after the art preset, which sets its own display name
        bossUnit.maxHp = hp;
        bossUnit.currentHp = Mathf.Max(1, Mathf.RoundToInt(hp * startPercent / 100f));
        bossUnit.attack = attack;
        bossUnit.isDowned = false;
        enemyIsBoss = anyBoss;
        UpdateBossHP();
    }

    // The enemy's sprite and animations: its BossAnimator preset in BattleScene.
    void ApplyEnemyArt(EnemyDef def)
    {
        if (bossAnimator == null) return;
        if (!Enum.TryParse(def.bossType, out BossType type))
            Debug.LogWarning($"Enemy '{def.id}' has bossType '{def.bossType}', which isn't a BossType; it keeps the scene's art.");
        else if (!bossAnimator.ApplyBossPreset(type))
            Debug.LogWarning($"BattleScene has no {type} art preset yet: run Lazulite > Build Enemy Animations.");
    }

    // A Boss node's fight: the chapter's boss (GameData.ChapterBoss), with its own art, animations and
    // background from its BossAnimator preset, and its HP and attack from enemies.json.
    void LoadChapterBoss(int chapter)
    {
        EnemyDef def = GameData.ChapterBoss(chapter);
        if (def == null || bossUnit == null)
        {
            Debug.LogWarning($"enemies.json has no boss for chapter {chapter}; the boss node fights the scene's enemy.");
            return;
        }

        if (Enum.TryParse(def.bossType, out BossType type))
        {
            if (bossAnimator != null) bossAnimator.ApplyBossPreset(type);
            if (backgroundController != null) backgroundController.ApplyForBoss(type);
        }
        else Debug.LogWarning($"Boss '{def.id}' has bossType '{def.bossType}', which isn't a BossType; it keeps the scene's boss art.");

        bossUnit.unitName = def.name; // after the preset, which sets its own display name
        bossUnit.maxHp = Mathf.Max(1, def.maxHp);
        bossUnit.currentHp = bossUnit.maxHp;
        bossUnit.attack = def.attack;
        bossUnit.isDowned = false;
        enemyIsBoss = true;
        UpdateBossHP();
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
