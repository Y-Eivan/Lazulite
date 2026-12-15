using System;
using System.Collections.Generic;
using UnityEngine;

// The format of Assets/Data/encounters.json. ENCOUNTER_CONTENT_GUIDE.md explains every field.

[Serializable]
public class EncounterData
{
    public string id, type, displayName, hint;
    public int weight;
    public string requiresHero;      // the event only appears when this hero is in the party
    public string[] introLines;
    public EncounterChoice[] choices;
}

[Serializable]
public class EncounterChoice
{
    public string id, label, kind;   // kind: result, chance, puzzle or fight
    public string requiresHero;      // hidden unless this hero is in the party
    public int goldCost;             // paid when chosen; greyed out without enough gold
    public string[] costItemIds;     // pays one of the first item in this list that the party has...
    public int costPartyHp;          // ...or, with none of them (or no items listed), this much HP from each hero
    public EncounterResult result;   // kind "result"; for "fight", optional lines shown before the battle
    public EncounterPuzzle puzzle;
    public EncounterChance chance;
    public EncounterFight fight;
}

[Serializable]
public class EncounterChance
{
    public float successRate;
    public EncounterResult successResult;
    public EncounterResult failureResult;
}

[Serializable]
public class EncounterPuzzle
{
    public string prompt;
    public string[] options;
    public int correctOptionIndex;
    public EncounterResult successResult;
    public EncounterResult failureResult;
}

// A battle started by a choice. After a win, the event shows winResult.
[Serializable]
public class EncounterFight
{
    public string[] enemyIds;        // ids from Assets/Resources/GameData/enemies.json
    public float enemyHpPercent;     // enemies start with this % of their HP (0 = full)
    public string shieldHeroId;      // this hero starts the fight with a shield...
    public int shieldAmount;         // ...that absorbs this much damage
    public EncounterResult winResult;
}

[Serializable]
public class EncounterItemBundle
{
    public string[] itemIds;
}

[Serializable]
public class EncounterBuff
{
    public string heroId;            // empty = the whole party
    public string stat;              // atk, skill or def
    public float amount;             // percent
    public int stages;               // how many stops it lasts
}

[Serializable]
public class EncounterResult
{
    public string[] lines;
    public int goldDelta;
    public string[] itemIds;                 // all of these
    public EncounterItemBundle[] randomItems; // one of these bundles, picked at random ("X or Y")
    public int partyHpDelta;                 // every hero; damage never drops anyone below 1 HP
    public float partyHealPercent;           // heal every hero by this % of their max HP
    public float partySpPercent;             // restore this % of every hero's max SP
    public int partyMaxHpDelta;              // permanent max HP change for every hero
    public string heroId;                    // one hero's HP change:
    public int heroHpDelta;
    public EncounterBuff[] buffs;
    public int nextStageGold;                // paid when the next stop is finished
}

[Serializable]
public class EncounterFile
{
    public EncounterData[] encounters;
}

public static class EncounterCatalog
{
    static readonly HashSet<string> BuffStats = new() { "atk", "skill", "def" };

    public static bool TryLoad(TextAsset source, out EncounterData[] encounters, out string error)
    {
        encounters = null;
        error = null;

        if (source == null)
        {
            error = "Assign encounters.json to the scene controller.";
            return false;
        }

        EncounterFile file;
        try
        {
            file = JsonUtility.FromJson<EncounterFile>(source.text);
        }
        catch (Exception exception)
        {
            error = $"encounters.json is not valid JSON: {exception.Message}";
            return false;
        }

        if (file?.encounters == null || file.encounters.Length == 0)
        {
            error = "encounters.json needs at least one encounter.";
            return false;
        }

        HashSet<string> encounterIds = new();
        for (int i = 0; i < file.encounters.Length; i++)
        {
            EncounterData encounter = file.encounters[i];
            string location = $"encounters[{i}]";

            //Checks if encounter or encounter parameters are missing
            if (encounter == null || Missing(encounter.id) || Missing(encounter.type) ||
                Missing(encounter.displayName) || Missing(encounter.hint))
            {
                error = $"{location} is missing a(n) id, type, displayName, and hint";
                return false;
            }
            //Checks for duplicated IDs
            if (!encounterIds.Add(encounter.id))
            {
                error = $"Duplicate encounter id: {encounter.id}";
                return false;
            }
            //Verifies if encounter has a weight of 1 or more than 1
            if (encounter.weight < 1)
            {
                error = $"{encounter.id}: weight must be at least 1";
                return false;
            }
            if (!KnownHero(encounter.requiresHero))
            {
                error = $"{encounter.id}: requiresHero '{encounter.requiresHero}' isn't in characters.json";
                return false;
            }

            //Checks if there's intro lines for the choices
            //And if choices are already written and is less than 3 and or more than 1
            if (!HasLines(encounter.introLines) || encounter.choices == null ||
                encounter.choices.Length == 0 || encounter.choices.Length > 3)
            {
                error = $"{encounter.id}: add introLines and 1-3 choices";
                return false;
            }

            HashSet<string> choiceIds = new();
            for (int j = 0; j < encounter.choices.Length; j++)
            {
                EncounterChoice choice = encounter.choices[j];
                string choiceLocation = $"{encounter.id}.choices[{j}]";

                //Checks if choice or choice parameters are missing
                if (choice == null || Missing(choice.id) || Missing(choice.label) || !choiceIds.Add(choice.id))
                {
                    error = $"{choiceLocation} needs a unique id and a label";
                    return false;
                }
                if ((error = ChoiceCostError(choice, choiceLocation)) != null) return false;

                if (choice.kind == "result")
                {
                    if ((error = ResultError(choice.result, $"{choiceLocation}.result")) != null) return false;
                    continue;
                }

                if (choice.kind == "chance")
                {
                    EncounterChance chance = choice.chance;
                    if (chance == null || float.IsNaN(chance.successRate) ||
                        chance.successRate < 0f || chance.successRate > 1f)
                    {
                        error = $"{choiceLocation}.chance needs successRate from 0 - 1 and complete success/failure results";
                        return false;
                    }
                    if ((error = ResultError(chance.successResult, $"{choiceLocation}.chance.successResult")) != null ||
                        (error = ResultError(chance.failureResult, $"{choiceLocation}.chance.failureResult")) != null)
                        return false;
                    continue;
                }

                if (choice.kind == "fight")
                {
                    if ((error = FightError(choice, choiceLocation)) != null) return false;
                    continue;
                }

                if (choice.kind != "puzzle")
                {
                    error = $"{choiceLocation}.kind must be result, chance, puzzle, or fight.";
                    return false;
                }

                EncounterPuzzle puzzle = choice.puzzle;
                if (puzzle == null)
                {
                    error = $"{choiceLocation}.puzzle is missing.";
                    return false;
                }
                if (Missing(puzzle.prompt) || puzzle.options == null || puzzle.options.Length < 2 ||
                    puzzle.options.Length > 3 ||
                    puzzle.correctOptionIndex < 0 || puzzle.correctOptionIndex >= puzzle.options.Length)
                {
                    error = $"{choiceLocation}.puzzle needs a prompt, two or three options, and a valid correctOptionIndex.";
                    return false;
                }
                foreach (string option in puzzle.options)
                {
                    if (Missing(option))
                    {
                        error = $"{choiceLocation}.puzzle has an empty option.";
                        return false;
                    }
                }
                if ((error = ResultError(puzzle.successResult, $"{choiceLocation}.puzzle.successResult")) != null ||
                    (error = ResultError(puzzle.failureResult, $"{choiceLocation}.puzzle.failureResult")) != null)
                    return false;
            }
        }

        encounters = file.encounters;
        return true;
    }

    static string ChoiceCostError(EncounterChoice choice, string location)
    {
        if (!KnownHero(choice.requiresHero))
            return $"{location}: requiresHero '{choice.requiresHero}' isn't in characters.json";
        if (choice.goldCost < 0 || choice.costPartyHp < 0)
            return $"{location}: goldCost and costPartyHp can't be negative";
        string itemError = ItemIdsError(choice.costItemIds, $"{location}.costItemIds");
        return itemError;
    }

    static string FightError(EncounterChoice choice, string location)
    {
        EncounterFight fight = choice.fight;
        if (fight == null || fight.enemyIds == null || fight.enemyIds.Length == 0)
            return $"{location}.fight needs enemyIds";
        foreach (string enemyId in fight.enemyIds)
            if (GameData.Enemy(enemyId) == null)
                return $"{location}.fight: enemy '{enemyId}' isn't in enemies.json";
        if (fight.enemyHpPercent < 0f || fight.enemyHpPercent > 100f)
            return $"{location}.fight.enemyHpPercent must be 0 - 100";
        if (!KnownHero(fight.shieldHeroId))
            return $"{location}.fight: shieldHeroId '{fight.shieldHeroId}' isn't in characters.json";
        // The lines before the fight are optional.
        if (choice.result != null && HasLines(choice.result.lines))
        {
            string before = ResultError(choice.result, $"{location}.result");
            if (before != null) return before;
        }
        return ResultError(fight.winResult, $"{location}.fight.winResult");
    }

    static string ResultError(EncounterResult result, string location)
    {
        if (result == null || !HasLines(result.lines)) return $"{location} needs lines";
        string itemError = ItemIdsError(result.itemIds, $"{location}.itemIds");
        if (itemError != null) return itemError;
        if (result.randomItems != null)
        {
            for (int i = 0; i < result.randomItems.Length; i++)
            {
                EncounterItemBundle bundle = result.randomItems[i];
                if (bundle?.itemIds == null || bundle.itemIds.Length == 0)
                    return $"{location}.randomItems[{i}] needs itemIds";
                itemError = ItemIdsError(bundle.itemIds, $"{location}.randomItems[{i}]");
                if (itemError != null) return itemError;
            }
        }
        if (result.heroHpDelta != 0 && (Missing(result.heroId) || GameData.Hero(result.heroId) == null))
            return $"{location}: heroHpDelta needs a heroId from characters.json";
        if (result.partyHealPercent < 0f || result.partySpPercent < 0f)
            return $"{location}: partyHealPercent and partySpPercent can't be negative";
        if (result.buffs != null)
        {
            foreach (EncounterBuff buff in result.buffs)
            {
                if (buff == null || !BuffStats.Contains(buff.stat) || buff.stages < 1 || !KnownHero(buff.heroId))
                    return $"{location}.buffs: each buff needs stat atk, skill or def, stages of 1 or more, and a known heroId (or none for the party)";
            }
        }
        return null;
    }

    // Item ids must be in items.json. Ids ending in _TBD are placeholders: shown, never added.
    static string ItemIdsError(string[] itemIds, string location)
    {
        if (itemIds == null) return null;
        foreach (string itemId in itemIds)
        {
            if (Missing(itemId)) return $"{location} has an empty item id";
            if (itemId.EndsWith("_TBD", StringComparison.OrdinalIgnoreCase)) continue;
            if (GameData.Item(itemId) == null) return $"{location}: item '{itemId}' isn't in items.json";
        }
        return null;
    }

    static bool KnownHero(string heroId) => Missing(heroId) || GameData.Hero(heroId) != null;

    static bool Missing(string value) => string.IsNullOrWhiteSpace(value);

    static bool HasLines(string[] lines)
    {
        if (lines == null || lines.Length == 0) return false;
        foreach (string line in lines)
            if (Missing(line)) return false;
        return true;
    }
}
