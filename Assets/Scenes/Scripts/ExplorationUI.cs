using TMPro;
using UnityEngine;
using UnityEngine.UI;

using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class ExplorationUI : MonoBehaviour
{
    public GameObject dialoguePanel;
    public GameObject choicePanel;
    public Button dialogueClickArea;
    public TMP_Text dialogueText;
    public Typewriter typewriter;
    [SerializeField] TextAsset encountersJson;

    public GameObject portrait;
    public Button[] choiceButtons = new Button[3];

    [TextArea(2, 4)]
    public string[] lines = {
        "The path ahead is quiet.",
        "Where should we go next?"
    };

    int lineIndex = 0;
    string[] currentLines;
    public event System.Action<string, string> DialogueLineShown;

    void ShowCurrentLine()
    {
        typewriter.ShowLine(currentLines[lineIndex]);
        DialogueLineShown?.Invoke("Narrator", currentLines[lineIndex]);
    }

    void Start()
    {
        GameSession session = GameSession.GetOrCreate();
        currentLines = session.HasPendingReward
            ? new[] { "Your battle rewards are waiting. Choose your reward to continue." }
            : session.IsBossStage
                ? new[] { $"You have reached the boss of chapter {session.chapter}." }
                : lines;
        dialoguePanel.SetActive(true);
        choicePanel.SetActive(false);

        if (currentLines.Length > 0)
        {
            ShowCurrentLine();
        }
        else
        {
            ShowChoices();
        }

        dialogueClickArea.onClick.AddListener(NextLine);
    }

    void NextLine()
    {
        lineIndex = lineIndex + 1;

        if (lineIndex < currentLines.Length)
        {
            ShowCurrentLine();
        }
        else
        {
            ShowChoices();
        }
    }

    void ShowChoices()
    {
        typewriter.ShowInstant(dialogueText.text);

        GameSession session = GameSession.GetOrCreate();
        // Explore has extra weight, but each displayed option is unique.
        List<string> available = session.HasPendingReward ? new() { "Loot" }
            : session.IsBossStage ? new() { "Boss" }
            : new() { "Fight", "Explore", "Explore", "Rest", "Loot" };

        int numberOfChoices = session.HasPendingReward || session.IsBossStage ? 1 : Random.Range(2, 4);

        string exploreLabel = "Explore";
        if (EncounterCatalog.TryLoad(encountersJson, out EncounterData[] encounters, out string error))
        {
            HashSet<string> shown = new();
            List<string> types = new();
            foreach (EncounterData encounter in encounters)
            {
                if (types.Count == 3) break;
                if (shown.Add(encounter.type)) types.Add(encounter.type);
            }
            exploreLabel += "\nPossible: " + string.Join(", ", types);
        }
        else Debug.LogError(error);
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            choiceButtons[i].onClick.RemoveAllListeners();
            if (i >= numberOfChoices)
            {
                choiceButtons[i].gameObject.SetActive(false);
                continue;
            }

            choiceButtons[i].gameObject.SetActive(true);

            int randomIndex = Random.Range(0, available.Count);
            string pickedChoice = available[randomIndex];
            available.RemoveAll(option => option == pickedChoice);

            choiceButtons[i].GetComponentInChildren<TMP_Text>().text =
                pickedChoice == "Explore" ? exploreLabel
                : pickedChoice == "Boss" ? $"Boss\nChapter {session.chapter}"
                : session.HasPendingReward ? "Claim rewards" : pickedChoice;

            choiceButtons[i].onClick.AddListener(() => SelectChoice(pickedChoice));
        }

        if (portrait != null) portrait.SetActive(false);
        dialogueClickArea.interactable = false;
        choicePanel.SetActive(true);
    }

    void SelectChoice(string choice)
    {
        string sceneName = choice switch
        {
            "Explore" => "ExploreScene",
            "Fight" => "BattleScene",
            "Rest" => "RestScene",
            "Loot" => "LootScene",
            "Boss" => "BossScene",
            _ => null
        };
        if (sceneName == null || !Application.CanStreamedLevelBeLoaded(sceneName)) return;
        if (GameSession.GetOrCreate().BeginStage(sceneName)) SceneManager.LoadScene(sceneName);
    }
}
