using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SharedGameHUD : MonoBehaviour
{
    [Header("Bar and dropdown")]
    [SerializeField] GameObject topBar;
    [SerializeField] GameObject dropdown;
    [SerializeField] Button autoButton;
    [SerializeField] Button skipButton;
    [SerializeField] TMP_Text autoLabel;
    [SerializeField] TMP_Text skipLabel;
    [SerializeField] GameObject hiddenRestoreLayer;
    [SerializeField] TMP_Text hideHintText;
    [Min(0f)] [SerializeField] float hintHoldSeconds = 2f;
    [Min(0.1f)] [SerializeField] float hintFadeSeconds = 1f;

    [Header("Panels")]
    [SerializeField] GameObject modal;
    [SerializeField] TMP_Text modalTitle;
    [SerializeField] TMP_Text modalBody;
    [SerializeField] RectTransform scrollViewport;
    [SerializeField] RectTransform scrollArea;
    [SerializeField] GameObject settingsActions;
    [SerializeField] Slider volumeSlider;
    [SerializeField] Slider textSpeedSlider;
    [SerializeField] TMP_Text volumeValueLabel;
    [SerializeField] TMP_Text textSpeedValueLabel;
    [SerializeField] GameObject confirmReturnButton;
    [SerializeField] LoadingScreenUI loadingScreenPrefab;

    [Header("Dialogue pacing")]
    [Min(0.1f)] [SerializeField] float autoDelay = 1.2f;
    [Min(0.05f)] [SerializeField] float skipDelay = 0.12f;

    VNDialogueUI vnUI;
    ExplorationUI hub;
    Typewriter writer;
    Button advance;
    GameObject dialoguePanel;
    GameObject choices;
    CanvasGroup dialogueGroup;
    CanvasGroup choicesGroup;
    ScrollRect scroll;
    readonly VNPlaybackPacing playback = new VNPlaybackPacing();
    bool hidden;
    bool restoring;
    bool settingsDirty;
    float hiddenSeconds;
    Color hintColor;
    Coroutine restoreRoutine;
    float dialogueAlpha;
    float choicesAlpha;
    bool dialogueInteractable, dialogueRaycasts, choicesInteractable, choicesRaycasts;

    void Awake()
    {
        vnUI = GetComponentInParent<VNDialogueUI>();
        if (vnUI != null)
        {
            writer = vnUI.typewriter;
            advance = vnUI.dialogueClickArea;
            choices = vnUI.choicePanel;
            vnUI.DialogueLineShown += OnLineShown;
        }
        else
        {
            hub = FindFirstObjectByType<ExplorationUI>();
            if (hub != null)
            {
                writer = hub.typewriter;
                advance = hub.dialogueClickArea;
                choices = hub.choicePanel;
                hub.DialogueLineShown += OnLineShown;
            }
        }
        if (advance != null) dialoguePanel = advance.gameObject;
        if (dialoguePanel != null) dialogueGroup = GetGroup(dialoguePanel);
        if (choices != null) choicesGroup = GetGroup(choices);

        dropdown.SetActive(false);
        modal.SetActive(false);
        hiddenRestoreLayer.SetActive(false);
        hintColor = hideHintText.color;
        if (scrollViewport.GetComponent<RectMask2D>() == null)
            scrollViewport.gameObject.AddComponent<RectMask2D>();
        scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = scrollViewport;
        scroll.content = modalBody.rectTransform;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        modalBody.richText = false;
        float volume = Mathf.Clamp01(PlayerPrefs.GetFloat("Lazulite.Volume", 1f));
        AudioListener.volume = volume;
        if (writer != null)
            writer.cps = Mathf.Clamp(PlayerPrefs.GetFloat("Lazulite.TextSpeed", writer.cps), 5f, 120f);
        volumeSlider.SetValueWithoutNotify(volume);
        textSpeedSlider.SetValueWithoutNotify(writer != null ? writer.cps : 40f);
        volumeSlider.onValueChanged.AddListener(SetVolume);
        textSpeedSlider.onValueChanged.AddListener(SetTextSpeed);
        UpdateSettingsLabels();
    }

    static CanvasGroup GetGroup(GameObject target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        return group != null ? group : target.AddComponent<CanvasGroup>();
    }

    void OnLineShown(string speaker, string line)
    {
        VNDialogueHistory.Add(speaker, line);
        playback.ResetWait();
    }

    bool AtChoices => choices != null && choices.activeInHierarchy;
    bool CanAdvance => advance != null && advance.gameObject.activeInHierarchy &&
        advance.IsInteractable() && !AtChoices;

    void Update()
    {
        if (hidden)
        {
            hiddenSeconds += Time.unscaledDeltaTime;
            Color color = hintColor;
            color.a *= 1f - Mathf.Clamp01((hiddenSeconds - hintHoldSeconds) / Mathf.Max(0.1f, hintFadeSeconds));
            hideHintText.color = color;
        }
        if (PressedBack())
        {
            if (hidden) ShowUI();
            else if (modal.activeSelf) ClosePanel();
            else ToggleMenu();
        }
        bool available = CanAdvance && !hidden && !modal.activeSelf;
        autoButton.interactable = !hidden && !modal.activeSelf && (CanAdvance || playback.AutoEnabled);
        skipButton.interactable = available;
        VNPlaybackAction action = playback.Tick(CanAdvance, AtChoices,
            hidden || restoring || modal.activeSelf || dropdown.activeSelf,
            writer != null && writer.IsTyping, Time.unscaledDeltaTime, autoDelay, skipDelay);
        autoLabel.text = playback.AutoEnabled ? "Auto: ON" : "Auto: OFF";
        skipLabel.text = playback.SkipEnabled ? "Skip: ON" : "Skip";
        if (action == VNPlaybackAction.FinishTyping && writer != null) writer.FinishTyping();
        else if (action == VNPlaybackAction.Advance) advance.onClick.Invoke();
    }

    static bool PressedBack()
    {
#if ENABLE_INPUT_SYSTEM
        return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }

    public void ToggleMenu() { dropdown.SetActive(!dropdown.activeSelf); playback.ResetWait(); }
    public void CloseMenu() { dropdown.SetActive(false); playback.ResetWait(); }
    public void ToggleAuto()
    {
        playback.ToggleAuto(CanAdvance);
        CloseMenu();
    }
    public void ToggleSkip()
    {
        playback.ToggleSkip(CanAdvance);
        CloseMenu();
    }

    public void OpenParty()
    {
        GameSession session = GameSession.GetOrCreate();
        OpenPanel("Party", ListOwned(session.characterIds, "No party members yet."));
    }
    public void OpenBag()
    {
        GameSession session = GameSession.GetOrCreate();
        OpenPanel("Bag", "Gold: " + session.gold + "\n\n" + ListOwned(session.itemIds, "Your bag is empty."));
    }
    static string ListOwned(List<string> ids, string empty)
    {
        if (ids == null || ids.Count == 0) return empty;
        var counts = new Dictionary<string, int>();
        foreach (string id in ids)
        {
            if (string.IsNullOrWhiteSpace(id)) continue;
            counts[id] = counts.TryGetValue(id, out int count) ? count + 1 : 1;
        }
        var text = new StringBuilder();
        foreach (var entry in counts)
            text.AppendLine(entry.Key + (entry.Value > 1 ? " x" + entry.Value : ""));
        return text.Length == 0 ? empty : text.ToString();
    }
    public void OpenLogs() { OpenPanel("Dialogue Log", VNDialogueHistory.ReadStyled(), bottom: true, richText: true); }

    void OpenPanel(string title, string body, bool bottom = false, bool richText = false)
    {
        SaveSettingsIfNeeded();
        CloseMenu();
        modal.SetActive(true);
        settingsActions.SetActive(false);
        scrollArea.gameObject.SetActive(true);
        confirmReturnButton.SetActive(false);
        modalTitle.text = title;
        modalBody.richText = richText;
        modalBody.text = body;
        Canvas.ForceUpdateCanvases();
        modalBody.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(scrollViewport.rect.height, modalBody.preferredHeight + 32f));
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = bottom ? 0f : 1f;
        playback.ResetWait();
    }
    public void ClosePanel() { SaveSettingsIfNeeded(); modal.SetActive(false); playback.ResetWait(); }

    public void HideUI()
    {
        if (hidden) return;
        if (restoreRoutine != null) StopCoroutine(restoreRoutine);
        restoreRoutine = null;
        restoring = false;
        CloseMenu();
        ClosePanel();
        hidden = true;
        hiddenSeconds = 0f;
        hideHintText.color = hintColor;
        if (dialogueGroup != null)
        {
            dialogueAlpha = dialogueGroup.alpha;
            dialogueInteractable = dialogueGroup.interactable;
            dialogueRaycasts = dialogueGroup.blocksRaycasts;
            dialogueGroup.alpha = 0f;
            dialogueGroup.interactable = false;
            dialogueGroup.blocksRaycasts = false;
        }
        if (choicesGroup != null)
        {
            choicesAlpha = choicesGroup.alpha;
            choicesInteractable = choicesGroup.interactable;
            choicesRaycasts = choicesGroup.blocksRaycasts;
            choicesGroup.alpha = 0f;
            choicesGroup.interactable = false;
            choicesGroup.blocksRaycasts = false;
        }
        topBar.SetActive(false);
        hiddenRestoreLayer.SetActive(true);
    }
    public void ShowUI()
    {
        if (!hidden) return;
        hidden = false;
        if (dialogueGroup != null)
        {
            dialogueGroup.alpha = dialogueAlpha;
            dialogueGroup.interactable = dialogueInteractable;
            dialogueGroup.blocksRaycasts = dialogueRaycasts;
        }
        if (choicesGroup != null)
        {
            choicesGroup.alpha = choicesAlpha;
            choicesGroup.interactable = choicesInteractable;
            choicesGroup.blocksRaycasts = choicesRaycasts;
        }
        topBar.SetActive(true);
        Color transparentHint = hintColor;
        transparentHint.a = 0f;
        hideHintText.color = transparentHint;
        // Leave the invisible input catcher in place until the restoring press
        // is released and its input frame has finished. It cannot click through.
        restoring = true;
        restoreRoutine = StartCoroutine(FinishRestoring());
        playback.ResetWait();
    }

    System.Collections.IEnumerator FinishRestoring()
    {
        while (PointerHeld()) yield return null;
        yield return null;
        hiddenRestoreLayer.SetActive(false);
        restoring = false;
        restoreRoutine = null;
    }

    static bool PointerHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
            (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(0) || Input.touchCount > 0;
#else
        return false;
#endif
    }

    public void OpenSettings()
    {
        OpenPanel("Settings", "");
        scrollArea.gameObject.SetActive(false);
        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        textSpeedSlider.SetValueWithoutNotify(writer != null ? writer.cps : 40f);
        UpdateSettingsLabels();
        settingsActions.SetActive(true);
    }
    void UpdateSettingsLabels()
    {
        volumeValueLabel.text = Mathf.RoundToInt(volumeSlider.value * 100f) + "%";
        textSpeedValueLabel.text = Mathf.RoundToInt(textSpeedSlider.value) + " chars/sec";
    }
    void SetVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("Lazulite.Volume", AudioListener.volume);
        settingsDirty = true;
        UpdateSettingsLabels();
    }
    void SetTextSpeed(float value)
    {
        if (writer == null) return;
        writer.cps = Mathf.Clamp(Mathf.Round(value), 5f, 120f);
        PlayerPrefs.SetFloat("Lazulite.TextSpeed", writer.cps);
        settingsDirty = true;
        UpdateSettingsLabels();
    }
    void SaveSettingsIfNeeded()
    {
        if (!settingsDirty) return;
        PlayerPrefs.Save();
        settingsDirty = false;
    }
    public void AskReturnToMenu()
    {
        OpenPanel("Return to Main Menu?", "This run has not been saved.\n\nReturn to the main menu?");
        confirmReturnButton.SetActive(true);
    }
    public void ReturnToMenu()
    {
        playback.Stop();
        ClosePanel();
        if (!LoadingScreenUI.TryLoadScene(loadingScreenPrefab, "MainMenuScene", onFailure: ReturnFailed))
            ReturnFailed("The main menu could not be opened.");
    }
    void ReturnFailed(string message)
    {
        if (this != null) OpenPanel("Unable to Return", message);
    }
    void OnDestroy()
    {
        SaveSettingsIfNeeded();
        if (vnUI != null) vnUI.DialogueLineShown -= OnLineShown;
        if (hub != null) hub.DialogueLineShown -= OnLineShown;
    }
}
