using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class ExploreController : MonoBehaviour
{
    [SerializeField] TextAsset encountersJson;
    [SerializeField] VNDialogueUI vnUI;
    EncounterData selected;
    EncounterResult currentResult;
    string rewardSummary;
    int lineIndex;
    bool resolved;

    void Start()
    {
        if (!GameSession.GetOrCreate().BeginStage("ExploreScene"))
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

        selected = ChooseWeighted(encounters);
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
        vnUI.BeginChoices("What will you do?");
        for (int i = 0; i < selected.choices.Length; i++)
        {
            EncounterChoice currentChoice = selected.choices[i];
            int choiceIndex = i;
            AddButton(currentChoice.label, () =>
            {
                if (currentChoice.kind == "puzzle") ShowPuzzle(currentChoice.puzzle);
                else if (currentChoice.kind == "chance")
                {
                    EncounterChance chance = currentChoice.chance;
                    bool succeeded = chance.successRate >= 1f ||
                        (chance.successRate > 0f && ChanceRoll(choiceIndex) < chance.successRate);
                    ShowResult(succeeded ? chance.successResult : chance.failureResult);
                }
                else ShowResult(currentChoice.result);
            });
        }
    }

    // Seeded per node and choice: reloading and picking the same choice gives the same result.
    static double ChanceRoll(int choiceIndex) =>
        GameSession.GetOrCreate().NodeRandom(RunRandom.ChanceSalt, choiceIndex).NextDouble();

    void ShowPuzzle(EncounterPuzzle puzzle)
    {
        vnUI.BeginChoices(puzzle.prompt);
        for (int i = 0; i < puzzle.options.Length; i++)
        {
            int optionIndex = i;
            AddButton(puzzle.options[i], () => ShowResult(
                optionIndex == puzzle.correctOptionIndex ? puzzle.successResult : puzzle.failureResult));
        }
    }

    void ShowResult(EncounterResult result)
    {
        if (resolved) return;
        resolved = true;
        currentResult = result;
        rewardSummary = ApplyResult(result);
        lineIndex = 0;
        ShowResultLine();
    }

    void ShowResultLine()
    {
        bool lastLine = lineIndex == currentResult.lines.Length - 1;
        string line = currentResult.lines[lineIndex];
        if (lastLine && !string.IsNullOrEmpty(rewardSummary))
            line += "\n\n" + rewardSummary;

        ShowDialogue(line, () =>
        {
            if (lastLine)
            {
                GameSession.GetOrCreate().CompleteStage("ExploreScene");
                SceneManager.LoadScene(GameSession.MapScene);
            }
            else
            {
                lineIndex++;
                ShowResultLine();
            }
        });
    }

    string ApplyResult(EncounterResult result)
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
        {
            if (itemId.EndsWith("_TBD", StringComparison.OrdinalIgnoreCase))
            {
                updates.Add("Artifact reward pending item data.");
                Debug.LogWarning($"Encounter {selected.id} uses placeholder item ID {itemId}; no item was added.");
                continue;
            }

            session.itemIds.Add(itemId);
            updates.Add("Item received.");
        }
        return string.Join("\n", updates);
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

    void AddButton(string label, UnityAction action)
    {
        vnUI.AddChoice(label, action);
    }
}
