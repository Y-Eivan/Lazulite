using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class VNDialogueUI : MonoBehaviour
{
    public Button dialogueClickArea;
    public TMP_Text dialogueText;
    public Typewriter typewriter;
    public TMP_Text speakerText;
    public GameObject choicePanel;
    public RectTransform choiceList;
    public Button choiceTemplate;
    public event System.Action<string, string> DialogueLineShown;

    void Awake()
    {
        choiceTemplate.gameObject.SetActive(false);
    }

    public void ShowDialogue(string text, UnityAction next)
    {
        choicePanel.SetActive(false);
        ClearChoices();
        RefreshSpeakerTag();
        typewriter.ShowLine(text);
        dialogueClickArea.onClick.RemoveAllListeners();
        dialogueClickArea.onClick.AddListener(next);
        dialogueClickArea.interactable = true;
        DialogueLineShown?.Invoke(speakerText != null ? speakerText.text : "", text);
    }

    public void BeginChoices(string prompt)
    {
        dialogueClickArea.interactable = false;
        ClearChoices();
        RefreshSpeakerTag();
        typewriter.ShowInstant(prompt);
        choicePanel.SetActive(true);
    }

    // An empty speaker name (narration) hides the name tag instead of showing an empty one.
    void RefreshSpeakerTag()
    {
        if (speakerText == null) return;
        Transform tag = speakerText.transform.parent;
        if (tag != null && tag.name == "SpeakerTag")
            tag.gameObject.SetActive(!string.IsNullOrWhiteSpace(speakerText.text));
    }

    // Returns the button, e.g. to grey it out (interactable = false) when the player can't afford it.
    public Button AddChoice(string label, UnityAction action)
    {
        Button button = Instantiate(choiceTemplate, choiceList);
        button.gameObject.SetActive(true);
        button.GetComponentInChildren<TMP_Text>(true).text = label;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
        return button;
    }

    void ClearChoices()
    {
        foreach (Transform child in choiceList)
        {
            if (child == choiceTemplate.transform) continue;
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }
}

