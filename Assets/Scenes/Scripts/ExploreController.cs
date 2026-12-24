using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Plays one event from Assets/Data/encounters.json: intro lines, choices, then a result. A "fight"
// choice opens the battle; after a win the scene opens again and shows the fight's winResult.
public class ExploreController : MonoBehaviour
{
    [SerializeField] TextAsset encountersJson;
    [SerializeField] VNDialogueUI vnUI;
    [SerializeField] LoadingScreenUI loadingScreenPrefab;
    EncounterData selected;
    EncounterResult currentResult;
    string rewardSummary;
    string costSummary;
    UnityAction afterResult;
    int lineIndex;
    bool chosen;
    bool resolved;

    void Start()
    {
        GameSession session = GameSession.GetOrCreate();
        if (!session.BeginStage("ExploreScene"))
        {
            SceneManager.LoadScene(GameSession.MapScene);
            return;
        }
        if (vnUI == null)
        {
            Debug.LogError("ExploreScene needs a VNDialogueUI reference.");
            return;
        }

        if (!EncounterCatalog.TryLoad(encountersJson, out EncounterData[] encounters, out string error))
        {
            Debug.LogError(error);
            ShowError(error);
            return;
        }

        // Back from a fight this event started: show how it ended.
        EventFight wonFight = session.TakeWonEventFight();
        if (wonFight != null && ShowFightWin(encounters, wonFight)) return;
        session.CancelEventFight();

        // Events that need a hero the party doesn't have can't appear.
        EncounterData[] available = Array.FindAll(encounters,
            encounter => string.IsNullOrEmpty(encounter.requiresHero) || session.HasHero(encounter.requiresHero));
        if (available.Length == 0)
        {
            ShowError("No event in encounters.json can appear with the current party.");
            return;
        }

        selected = ChooseWeighted(available);
        vnUI.speakerText.text = selected.displayName;
        lineIndex = 0;
        ShowIntroLine();
    }

    EncounterData ChooseWeighted(EncounterData[] encounters)
    {
        long totalWeight = 0;
        foreach (EncounterData encounter in encounters)
            totalWeight += encounter.weight;

        // Seeded: the same run seed and node always pick the same event.
        double roll = GameSession.GetOrCreate().NodeRandom(RunRandom.EventPickSalt).NextDouble() * totalWeight;
        foreach (EncounterData encounter in encounters)
        {
            roll -= encounter.weight;
            if (roll < 0) return encounter;
        }
        return encounters[encounters.Length - 1];
    }

    void ShowIntroLine()
    {
        ShowDialogue(selected.introLines[lineIndex], () =>
        {
            lineIndex++;
            if (lineIndex < selected.introLines.Length) ShowIntroLine();
            else ShowChoices();
        });
    }

    void ShowChoices()
    {
        GameSession session = GameSession.GetOrCreate();
        vnUI.BeginChoices("What will you do?");
        int shown = 0;
        for (int i = 0; i < selected.choices.Length; i++)
        {
            EncounterChoice currentChoice = selected.choices[i];
            int choiceIndex = i;

            // A choice that names a hero only shows up when that hero is in the party.
            if (!string.IsNullOrEmpty(currentChoice.requiresHero) && !session.HasHero(currentChoice.requiresHero))
                continue;

            Button button = AddButton(currentChoice.label, () => Choose(currentChoice, choiceIndex));
            if (button != null && currentChoice.goldCost > session.gold) button.interactable = false;
            shown++;
        }

        // Every choice needed a hero the party doesn't have: let the player move on.
        if (shown == 0)
            AddButton("Move on", () => ShowResult(new EncounterResult { lines = new[] { "You move on." } }, 0, FinishEvent));
    }

    void Choose(EncounterChoice choice, int choiceIndex)
    {
        if (chosen) return;
        chosen = true;
        costSummary = PayCosts(choice);

        if (choice.kind == "puzzle") ShowPuzzle(choice.puzzle, choiceIndex);
        else if (choice.kind == "chance")
        {
            EncounterChance chance = choice.chance;
            bool succeeded = chance.successRate >= 1f ||
                (chance.successRate > 0f && ChanceRoll(choiceIndex) < chance.successRate);
            ShowResult(succeeded ? chance.successResult : chance.failureResult, choiceIndex, FinishEvent);
        }
        else if (choice.kind == "fight") StartFight(choice, choiceIndex);
        else ShowResult(choice.result, choiceIndex, FinishEvent);
    }

    // Seeded per node and choice: reloading and picking the same choice gives the same result.
    static double ChanceRoll(int choiceIndex) =>
        GameSession.GetOrCreate().NodeRandom(RunRandom.ChanceSalt, choiceIndex).NextDouble();

    void ShowPuzzle(EncounterPuzzle puzzle, int choiceIndex)
    {
        vnUI.BeginChoices(puzzle.prompt);
        for (int i = 0; i < puzzle.options.Length; i++)
        {
            int optionIndex = i;
            AddButton(puzzle.options[i], () => ShowResult(
                optionIndex == puzzle.correctOptionIndex ? puzzle.successResult : puzzle.failureResult,
                choiceIndex, FinishEvent));
        }
    }

    // ---- Fights started by a choice ----

    void StartFight(EncounterChoice choice, int choiceIndex)
    {
        EncounterFight data = choice.fight;
        var fight = new EventFight
        {
            encounterId = selected.id,
            choiceIndex = choiceIndex,
            enemyIds = data.enemyIds,
            enemyHpPercent = data.enemyHpPercent > 0f ? data.enemyHpPercent : 100f,
            shieldHeroId = data.shieldHeroId,
            shieldAmount = data.shieldAmount,
        };

        UnityAction begin = () =>
        {
            if (!GameSession.GetOrCreate().BeginEventFight(fight))
            {
                ShowError("The fight could not start.");
                return;
            }
            LoadingScreenUI.LoadScene(loadingScreenPrefab, "BattleScene");
        };

        // Optional lines before the battle (e.g. "The Loader Bot's eyes light up.").
        EncounterResult before = choice.result;
        if (before != null && before.lines != null && before.lines.Length > 0) ShowResult(before, choiceIndex, begin);
        else if (!string.IsNullOrEmpty(costSummary)) ShowResult(new EncounterResult { lines = new[] { "" } }, choiceIndex, begin);
        else
        {
            resolved = true;
            begin();
        }
    }

    bool ShowFightWin(EncounterData[] encounters, EventFight fight)
    {
        EncounterData encounter = Array.Find(encounters, e => e.id == fight.encounterId);
        if (encounter == null || fight.choiceIndex < 0 || fight.choiceIndex >= encounter.choices.Length) return false;
        EncounterChoice choice = encounter.choices[fight.choiceIndex];
        if (choice.kind != "fight" || choice.fight?.winResult == null) return false;

        selected = encounter;
        chosen = true;
        vnUI.speakerText.text = encounter.displayName;
        // A different reward roll from the lines before the fight.
        ShowResult(choice.fight.winResult, 100 + fight.choiceIndex, FinishEvent);
        return true;
    }

    // ---- Results ----

    void ShowResult(EncounterResult result, int rewardRoll, UnityAction after)
    {
        if (resolved) return;
        resolved = true;
        currentResult = result;
        afterResult = after;
        rewardSummary = Join(costSummary, ApplyResult(result, rewardRoll));
        costSummary = null;
        lineIndex = 0;
        ShowResultLine();
    }

    void ShowResultLine()
    {
        bool lastLine = lineIndex == currentResult.lines.Length - 1;
        string line = currentResult.lines[lineIndex];
        if (lastLine && !string.IsNullOrEmpty(rewardSummary))
            line = string.IsNullOrEmpty(line) ? rewardSummary : line + "\n\n" + rewardSummary;

        ShowDialogue(line, () =>
        {
            if (lastLine) afterResult?.Invoke();
            else
            {
                lineIndex++;
                ShowResultLine();
            }
        });
    }

    void FinishEvent()
    {
        GameSession.GetOrCreate().CompleteStage("ExploreScene");
        LoadingScreenUI.LoadScene(loadingScreenPrefab, GameSession.MapScene);
    }

    // Gold, items or HP a choice costs, paid when it's picked.
    string PayCosts(EncounterChoice choice)
    {
        GameSession session = GameSession.GetOrCreate();
        var paid = new List<string>();

        if (choice.goldCost > 0)
        {
            int cost = Math.Min(choice.goldCost, session.gold);
            session.gold -= cost;
            paid.Add($"Gold -{cost}");
        }

        string itemPaid = null;
        if (choice.costItemIds != null)
            itemPaid = Array.Find(choice.costItemIds, id => session.CountItem(id) > 0);
        if (itemPaid != null)
        {
            session.RemoveItem(itemPaid);
            paid.Add($"{GameData.ItemName(itemPaid)} -1");
        }
        else if (choice.costPartyHp > 0)
        {
            session.ChangePartyHp(-choice.costPartyHp);
            paid.Add($"Party HP -{choice.costPartyHp}");
        }
        return string.Join("\n", paid);
    }

    string ApplyResult(EncounterResult result, int rewardRoll)
    {
        GameSession session = GameSession.GetOrCreate();
        List<string> updates = new();

        int previousGold = session.gold;
        long requestedGold = (long)previousGold + result.goldDelta;
        session.gold = (int)Math.Max(0L, Math.Min(int.MaxValue, requestedGold));
        int actualGoldChange = session.gold - previousGold;
        if (actualGoldChange != 0)
            updates.Add(actualGoldChange > 0 ? $"Gold +{actualGoldChange}" : $"Gold {actualGoldChange}");

        if (session.itemIds == null) session.itemIds = new List<string>();
        foreach (string itemId in result.itemIds ?? Array.Empty<string>())
            GiveItem(session, itemId, updates);

        // "X or Y": one bundle, picked with the run seed so a reload gives the same one.
        if (result.randomItems != null && result.randomItems.Length > 0)
        {
            int pick = session.NodeRandom(RunRandom.RewardSalt, rewardRoll).Next(result.randomItems.Length);
            foreach (string itemId in result.randomItems[pick].itemIds ?? Array.Empty<string>())
                GiveItem(session, itemId, updates);
        }

        if (result.partyMaxHpDelta != 0)
        {
            session.ChangePartyMaxHp(result.partyMaxHpDelta);
            updates.Add($"Party Max HP {Signed(result.partyMaxHpDelta)}");
        }
        if (result.partyHpDelta != 0)
        {
            session.ChangePartyHp(result.partyHpDelta);
            updates.Add($"Party HP {Signed(result.partyHpDelta)}");
        }
        if (result.heroHpDelta != 0 && session.HasHero(result.heroId))
        {
            session.ChangeHeroHp(result.heroId, result.heroHpDelta);
            updates.Add($"{GameData.HeroName(result.heroId)} HP {Signed(result.heroHpDelta)}");
        }
        if (result.partyHealPercent > 0f)
        {
            session.HealPartyPercent(result.partyHealPercent);
            updates.Add($"Party healed {result.partyHealPercent:0}% HP");
        }
        if (result.partySpPercent > 0f)
        {
            session.RestorePartySpPercent(result.partySpPercent);
            updates.Add($"Party SP +{result.partySpPercent:0}%");
        }

        foreach (EncounterBuff buff in result.buffs ?? Array.Empty<EncounterBuff>())
        {
            // A buff for a hero who isn't in the party does nothing.
            if (!string.IsNullOrEmpty(buff.heroId) && !session.HasHero(buff.heroId)) continue;
            session.AddBuff(buff.heroId, buff.stat, buff.amount, buff.stages);
            updates.Add(new RunBuff { heroId = buff.heroId, stat = buff.stat, amount = buff.amount, stagesLeft = buff.stages }.Describe());
        }
        if (result.nextStageGold > 0)
        {
            session.AddBuff("", "gold", result.nextStageGold, 1);
            updates.Add($"+{result.nextStageGold} Gold after the next stop");
        }

        return string.Join("\n", updates);
    }

    void GiveItem(GameSession session, string itemId, List<string> updates)
    {
        if (itemId.EndsWith("_TBD", StringComparison.OrdinalIgnoreCase))
        {
            updates.Add("Artifact reward pending item data.");
            Debug.LogWarning($"Encounter {selected?.id} uses placeholder item ID {itemId}; no item was added.");
            return;
        }
        session.AddItem(itemId);
        updates.Add($"Got: {GameData.ItemName(itemId)}");
    }

    static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

    static string Join(string first, string second)
    {
        if (string.IsNullOrEmpty(first)) return second;
        if (string.IsNullOrEmpty(second)) return first;
        return first + "\n" + second;
    }

    void ShowError(string error)
    {
        GameSession.GetOrCreate().CancelStage("ExploreScene");
        vnUI.speakerText.text = "Explore";
        ShowDialogue("Encounter data error:\n" + error,
            () => SceneManager.LoadScene(GameSession.MapScene));
    }

    void ShowDialogue(string text, UnityAction next)
    {
        vnUI.ShowDialogue(text, next);
    }

    Button AddButton(string label, UnityAction action)
    {
        return vnUI.AddChoice(label, action);
    }
}
