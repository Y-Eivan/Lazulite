using System;
using System.Collections.Generic;
using UnityEngine;

// Heroes, items and enemies, read from Assets/Resources/GameData/ (characters.json, items.json,
// enemies.json). Designers change those files; code looks things up here by id.

[Serializable]
public class HeroDef
{
    public string id, name;
    [Tooltip("PartyCharacterType name: ShadowReaper, SilverStriker, CatRogue or CrimsonMage.")]
    public string characterType;
    public int maxHp = 100, maxSp = 50, attack = 20;
}

[Serializable]
public class HeroFile
{
    public string[] startingHeroes;
    public HeroDef[] heroes;
}

[Serializable]
public class ItemDef
{
    public string id, name, description;
    public int price;          // coins at a Shop node
    public bool forDowned;     // used on a downed ally (revives); otherwise on the character who uses it
    public int turns;          // how many turns the effect lasts
    public float amount;       // the item's main number, usually a percent (see its description)
    public float enemyAmount;  // a second number aimed at the enemies (War Potion)
    public float chance;       // percent chance, for items that roll
    public float bossChance;   // the chance against bosses, when it differs
    public string icon;        // "heal", "sp" or "buff": which battle icon to borrow until it has its own
}

[Serializable]
public class ItemFile
{
    public string[] startingItems;
    public ItemDef[] items;
}

[Serializable]
public class EnemyDef
{
    public string id, name;
    public int maxHp = 100, attack = 15;
    public bool isBoss;
    [Tooltip("Bosses: the chapter whose Boss node fights it (0 = not a chapter boss).")]
    public int chapter;
    [Tooltip("BossType name for the art and animations. Bosses: Experiment819, SludgeCore or WastesUnit (also picks " +
             "the background). Regular enemies: LoaderBot, LazerDrone, TzerCrab or ToxicSlime.")]
    public string bossType;
    [Tooltip("Bosses: the line shown before the fight.")]
    public string intro;
}

// How many enemies a map Fight node has: the percent chance of 1, 2 and 3 enemies, at the chapter's
// first fight stage and at its last. Stages in between are blended.
[Serializable]
public class GroupChance
{
    public int chapter;
    public float[] firstStage, lastStage;
}

// Extra HP and attack, in percent. Chapter 1 has none; it's a total, so it doesn't stack.
[Serializable]
public class EnemyScaling
{
    public float afterFirstBoss; // chapter 2
    public float perChapter;     // added to the total for every chapter after that
}

// The maths on these (group sizes, scaling) is in EnemyBalance.
[Serializable]
public class EnemyFile
{
    public EnemyDef[] enemies;
    public string[] mapFightEnemies;
    public GroupChance[] groupChances;
    public EnemyScaling scaling;
}

public static class GameData
{
    const string Folder = "GameData/";

    static HeroFile heroFile;
    static ItemFile itemFile;
    static EnemyFile enemyFile;

    public static IReadOnlyList<HeroDef> Heroes => HeroData.heroes;
    public static IReadOnlyList<string> StartingHeroes => HeroData.startingHeroes;
    public static IReadOnlyList<ItemDef> Items => ItemData.items;
    public static IReadOnlyList<string> StartingItems => ItemData.startingItems;

    public static HeroDef Hero(string id) => Find(HeroData.heroes, id, h => h.id);
    public static ItemDef Item(string id) => Find(ItemData.items, id, i => i.id);
    public static EnemyDef Enemy(string id) => Find(EnemyData.enemies, id, e => e.id);
    public static EnemyFile EnemySettings => EnemyData; // for EnemyBalance

    // The boss a chapter's Boss node fights: the boss with that chapter number in enemies.json. A later
    // chapter without its own boss gets the last numbered boss. Null if no boss has a chapter number.
    public static EnemyDef ChapterBoss(int chapter)
    {
        EnemyDef best = null;
        foreach (EnemyDef enemy in EnemyData.enemies ?? Array.Empty<EnemyDef>())
        {
            if (enemy == null || !enemy.isBoss || enemy.chapter <= 0 || enemy.chapter > chapter) continue;
            if (best == null || enemy.chapter > best.chapter) best = enemy;
        }
        return best;
    }

    public static string HeroName(string id) => Hero(id)?.name ?? id;
    public static string ItemName(string id) => Item(id)?.name ?? id;

    // Item art lives in Assets/Resources/ItemIcons/<item id>.png. Null for items without art yet.
    static readonly Dictionary<string, Sprite> itemIcons = new();

    public static Sprite ItemIcon(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (!itemIcons.TryGetValue(id, out Sprite icon))
            itemIcons[id] = icon = Resources.Load<Sprite>("ItemIcons/" + id);
        return icon;
    }

    static HeroFile HeroData
    {
        get
        {
            if (heroFile == null)
            {
                heroFile = Load<HeroFile>("characters") ?? new HeroFile();
                heroFile.heroes ??= Array.Empty<HeroDef>();
                heroFile.startingHeroes ??= Array.Empty<string>();
            }
            return heroFile;
        }
    }

    static ItemFile ItemData
    {
        get
        {
            if (itemFile == null)
            {
                itemFile = Load<ItemFile>("items") ?? new ItemFile();
                itemFile.items ??= Array.Empty<ItemDef>();
                itemFile.startingItems ??= Array.Empty<string>();
            }
            return itemFile;
        }
    }

    static EnemyFile EnemyData
    {
        get
        {
            if (enemyFile == null)
            {
                enemyFile = Load<EnemyFile>("enemies") ?? new EnemyFile();
                enemyFile.enemies ??= Array.Empty<EnemyDef>();
                enemyFile.mapFightEnemies ??= Array.Empty<string>();
                enemyFile.groupChances ??= Array.Empty<GroupChance>();
                enemyFile.scaling ??= new EnemyScaling();
            }
            return enemyFile;
        }
    }

    static T Find<T>(T[] list, string id, Func<T, string> idOf) where T : class
    {
        if (string.IsNullOrEmpty(id) || list == null) return null;
        foreach (T entry in list)
            if (entry != null && idOf(entry) == id) return entry;
        return null;
    }

    static T Load<T>(string fileName) where T : class
    {
        TextAsset asset = Resources.Load<TextAsset>(Folder + fileName);
        if (asset == null)
        {
            Debug.LogError($"Missing Assets/Resources/{Folder}{fileName}.json");
            return null;
        }
        try
        {
            return JsonUtility.FromJson<T>(asset.text);
        }
        catch (Exception exception)
        {
            Debug.LogError($"{fileName}.json is not valid JSON: {exception.Message}");
            return null;
        }
    }
}
