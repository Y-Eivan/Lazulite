using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class RestController : MonoBehaviour
{
    [SerializeField] GameObject vnCanvas;
    [SerializeField] TextAsset restJson;
    VNDialogueUI vnUI;
    [SerializeField] LoadingScreenUI loadingScreenPrefab;

    RestContent content;
    RestChoice selectedChoice;
    string summary;
    int lineIndex;

    void Start()
    {
        if (!GameSession.GetOrCreate().BeginStage("RestScene"))
        {
            SceneManager.LoadScene(GameSession.MapScene);
            return;
        }
        if (vnCanvas == null)
        {
            Debug.LogError("RestScene needs a VN canvas reference.");
            return;
        }

        vnUI = vnCanvas.GetComponent<VNDialogueUI>();
        if (vnUI == null)
        {
            Debug.LogError("RestScene's VN canvas needs VNDialogueUI.");
            return;
        }

        vnUI.speakerText.text = "Rest";

        if (!TryLoadContent())
        {
            ShowDialogue("Rest data is missing or incomplete. Click to return.", GoBack);
            return;
        }

        lineIndex = 0;
        ShowIntroLine();
    }

    bool TryLoadContent()
    {
        if (restJson == null) return false;
        try { content = JsonUtility.FromJson<RestContent>(restJson.text); }
        catch (ArgumentException error)
        {
            Debug.LogError("Rest data could not be read: " + error.Message);
            return false;
        }

        if (content == null || content.introLines == null || content.introLines.Length == 0 ||
            content.choices == null || content.choices.Length == 0)
            return false;

        foreach (RestChoice choice in content.choices)
        {
            if (choice == null || string.IsNullOrWhiteSpace(choice.label) ||
                choice.resultLines == null || choice.resultLines.Length == 0)
                return false;
        }
        return true;
    }

    void ShowIntroLine()
    {
        ShowDialogue(content.introLines[lineIndex], () =>
        {
            lineIndex++;
            if (lineIndex < content.introLines.Length) ShowIntroLine();
            else ShowChoices();
        });
    }

    void ShowChoices()
    {
        vnUI.BeginChoices("How will you rest?");
        int gold = GameSession.GetOrCreate().gold;
        foreach (RestChoice choice in content.choices)
        {
            RestChoice selected = choice;
            UnityEngine.UI.Button button = AddButton(selected.label, () => SelectChoice(selected));
            if (button != null && selected.costGold > gold) button.interactable = false; // can't afford it
        }
    }

    void SelectChoice(RestChoice choice)
    {
        if (selectedChoice != null) return;
        selectedChoice = choice;
        summary = ApplyRecovery(choice);
        lineIndex = 0;
        vnUI.speakerText.text = ""; // narration: no name tag (it used to repeat the choice's label)
        ShowResultLine();
    }

    // recoveryType: PERCENT_MAX_HP (recoveryValue 0.3 = 30% of max HP), FLAT_HP (that much HP), or NONE.
    // spRecovery: part of max SP refilled, 0.5 = 50% (SP doesn't refill during fights, so Rest is where it comes back).
    static string ApplyRecovery(RestChoice choice)
    {
        GameSession session = GameSession.GetOrCreate();
        var lines = new System.Collections.Generic.List<string>();
        if (choice.costGold > 0)
        {
            int cost = Math.Min(choice.costGold, session.gold);
            session.gold -= cost;
            lines.Add($"Gold -{cost}");
        }
        if (choice.recoveryType == "PERCENT_MAX_HP" && choice.recoveryValue > 0f)
        {
            session.HealPartyPercent(choice.recoveryValue * 100f);
            lines.Add($"Party healed {choice.recoveryValue * 100f:0}% HP");
        }
        else if (choice.recoveryType == "FLAT_HP" && choice.recoveryValue > 0f)
        {
            session.ChangePartyHp(Mathf.RoundToInt(choice.recoveryValue));
            lines.Add($"Party HP +{choice.recoveryValue:0}");
        }
        if (choice.spRecovery > 0f)
        {
            session.RestorePartySpPercent(choice.spRecovery * 100f);
            lines.Add(choice.spRecovery >= 1f ? "Party SP fully restored" : $"Party SP +{choice.spRecovery * 100f:0}%");
        }
        return string.Join("\n", lines);
    }

    void ShowResultLine()
    {
        bool lastLine = lineIndex == selectedChoice.resultLines.Length - 1;
        string line = selectedChoice.resultLines[lineIndex];
        if (lastLine && !string.IsNullOrEmpty(summary)) line += "\n\n" + summary;
        ShowDialogue(line, () =>
        {
            if (lastLine) GoBack();
            else
            {
                lineIndex++;
                ShowResultLine();
            }
        });
    }

    void ShowDialogue(string text, UnityAction next)
    {
        vnUI.ShowDialogue(text, next);
    }

    UnityEngine.UI.Button AddButton(string label, UnityAction action)
    {
        return vnUI.AddChoice(label, action);
    }

    void GoBack()
    {
        GameSession session = GameSession.GetOrCreate();
        // Any choice, including leaving without resting, uses up the node so the map moves on.
        // Only a data error (no choice made) cancels it.
        if (selectedChoice != null) session.CompleteStage("RestScene");
        else session.CancelStage("RestScene");
        LoadingScreenUI.LoadScene(loadingScreenPrefab, GameSession.MapScene);
    }

    [Serializable]
    class RestContent
    {
        public string[] introLines;
        public RestChoice[] choices;
    }

    [Serializable]
    class RestChoice
    {
        public string id;
        public string label;
        public string recoveryType;
        public float recoveryValue;
        public float spRecovery;     // part of max SP refilled: 0.5 = 50%, 1 = full
        public int costGold;
        public string[] resultLines;
    }
}
