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
    [Header("Top bar (Hide, Log | Skip, Auto)")]
    [SerializeField] GameObject topBar;
    [SerializeField] Button autoButton;
    [SerializeField] Button skipButton;
    [Tooltip("Shown under the Auto button while Auto is on.")]
    [SerializeField] GameObject autoActiveMark;
    [Tooltip("Shown under the Skip button while Skip is on.")]
    [SerializeField] GameObject skipActiveMark;
    [SerializeField] GameObject hiddenRestoreLayer;
    [SerializeField] TMP_Text hideHintText;
    [Min(0f)] [SerializeField] float hintHoldSeconds = 2f;
    [Min(0.1f)] [SerializeField] float hintFadeSeconds = 1f;

    [Header("Pause screen (P / Esc / gamepad Start)")]
    [SerializeField] GameObject pauseLayer;
    [SerializeField] GameObject[] partySlots;
    [SerializeField] TMP_Text[] partyNames;
    [SerializeField] TMP_Text partyEmptyText;
    [Tooltip("The card image in each party slot; its art is picked per hero from Hero Cards.")]
    [SerializeField] Image[] partyCards;
    [SerializeField] HeroCardArt[] heroCards;
    [SerializeField] TMP_Text goldText;
    [Tooltip("Full-screen Team and Backpack pages; without them the buttons open text panels.")]
    [SerializeField] PauseTeamScreen teamScreen;
    [SerializeField] PauseBagScreen bagScreen;

    [Header("Panels")]
    [SerializeField] GameObject modal;
    [SerializeField] TMP_Text modalTitle;
    [SerializeField] TMP_Text modalBody;
    [SerializeField] RectTransform scrollViewport;
    [SerializeField] RectTransform scrollArea;
    [SerializeField] Scrollbar scrollbar;
    [Tooltip("White strip behind the panel; its two words change per panel (e.g. DIALOGUE / LOG).")]
    [SerializeField] GameObject band;
    [SerializeField] TMP_Text bandLeftText;
    [SerializeField] TMP_Text bandRightText;
    [SerializeField] TMP_Text watermarkText;
    [SerializeField] GameObject confirmReturnButton;
    [Tooltip("Full-screen Settings page (Prefabs/SettingsPage.prefab).")]
    [SerializeField] SettingsPageUI settingsPage;
    [SerializeField] LoadingScreenUI loadingScreenPrefab;

    [Header("Dialogue pacing")]
    [Min(0.1f)] [SerializeField] float autoDelay = 1.2f;
    [Min(0.05f)] [SerializeField] float skipDelay = 0.12f;

    // Words on the white strip and the faint watermark, per panel.
    readonly struct PanelWords
    {
        public readonly string left, right, watermark;
        public PanelWords(string left, string right, string watermark)
        { this.left = left; this.right = right; this.watermark = watermark; }
    }
    [System.Serializable]
    struct HeroCardArt
    {
        public string heroId;
        public Sprite card;
    }

    static readonly PanelWords LogWords = new PanelWords("DIALOGUE", "LOG", "LOGS");
    static readonly PanelWords PartyBagWords = new PanelWords("PARTY", "BAG", "PARTY");
    static readonly PanelWords BagWords = new PanelWords("BACK", "PACK", "ITEMS");
    static readonly PanelWords TeamWords = new PanelWords("THE", "TEAM", "TEAM");
    static readonly PanelWords MapWords = new PanelWords("CITY", "MAP", "MAP");
    static readonly PanelWords ReturnWords = new PanelWords("RETURN", "TITLE", "EXIT");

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
    float hiddenSeconds;
    Color hintColor;
    Coroutine restoreRoutine;
    float dialogueAlpha;
    float choicesAlpha;
    bool dialogueInteractable, dialogueRaycasts, choicesInteractable, choicesRaycasts;

    bool Paused => pauseLayer != null && pauseLayer.activeSelf;
    bool PanelOpen => modal.activeSelf;
    bool SettingsOpen => settingsPage != null && settingsPage.IsOpen;
    bool TeamOpen => teamScreen != null && teamScreen.IsOpen;
    bool BagOpen => bagScreen != null && bagScreen.IsOpen;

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
        // No dialogue in this scene (the map): keep the pause menu, hide the Hide/Log/Auto/Skip bar.
        if (vnUI == null && hub == null && topBar != null) topBar.SetActive(false);
        if (advance != null) dialoguePanel = advance.gameObject;
        if (dialoguePanel != null) dialogueGroup = GetGroup(dialoguePanel);
        if (choices != null) choicesGroup = GetGroup(choices);

        // Draw the HUD (pause, panels, settings) above the scene's dialogue and choices, and make the
        // pause screen catch every click so nothing underneath can be pressed while paused.
        transform.SetAsLastSibling();
        if (pauseLayer != null)
        {
            Image blocker = pauseLayer.GetComponent<Image>();
            if (blocker == null)
            {
                blocker = pauseLayer.AddComponent<Image>();
                blocker.color = Color.clear;
            }
            blocker.raycastTarget = true;
        }

        if (pauseLayer != null) pauseLayer.SetActive(false);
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
        scroll.scrollSensitivity = 30f;
        if (scrollbar != null)
        {
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }
        modalBody.richText = false;
        if (settingsPage != null) settingsPage.gameObject.SetActive(false);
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
            else if (SettingsOpen) settingsPage.Back();
            else if (PanelOpen) ClosePanel();
            else if (TeamOpen) teamScreen.Back();
            else if (BagOpen) bagScreen.Back();
            else TogglePause();
        }
        else if (PressedPause() && !hidden && !restoring)
        {
            if (SettingsOpen) settingsPage.Close();
            if (PanelOpen) ClosePanel();
            TogglePause();
        }

        bool blocked = hidden || restoring || PanelOpen || Paused || SettingsOpen;
        autoButton.interactable = !blocked && (CanAdvance || playback.AutoEnabled);
        skipButton.interactable = !blocked && (CanAdvance || playback.SkipEnabled);
        VNPlaybackAction action = playback.Tick(CanAdvance, AtChoices, blocked,
            writer != null && writer.IsTyping, Time.unscaledDeltaTime, autoDelay, skipDelay);
        if (autoActiveMark != null) autoActiveMark.SetActive(playback.AutoEnabled);
        if (skipActiveMark != null) skipActiveMark.SetActive(playback.SkipEnabled);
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

    static bool PressedPause()
    {
#if ENABLE_INPUT_SYSTEM
        return (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.P);
#else
        return false;
#endif
    }

    // ---- Top bar ----

    public void ToggleAuto() { playback.ToggleAuto(CanAdvance); }
    public void ToggleSkip() { playback.ToggleSkip(CanAdvance); }

    // ---- Pause screen ----

    public void TogglePause() { if (Paused) ClosePause(); else OpenPause(); }

    public void OpenPause()
    {
        if (pauseLayer == null || hidden || Paused || (Fight != null && !Fight.CanPause)) return;
        RefreshPartySlots();
        if (goldText != null) goldText.text = GameSession.GetOrCreate().gold.ToString();
        HidePages();
        pauseLayer.SetActive(true);
        playback.ResetWait();
        Fight?.OnPauseChanged(true);
    }

    public void ClosePause()
    {
        if (pauseLayer == null) return;
        bool wasPaused = Paused;
        if (SettingsOpen) settingsPage.Close();
        if (PanelOpen) ClosePanel();
        HidePages();
        pauseLayer.SetActive(false);
        playback.ResetWait();
        if (wasPaused) Fight?.OnPauseChanged(false);
    }

    void RefreshPartySlots()
    {
        if (partySlots == null) return;
        // The slots show who fights next (up to 3), with their HP (blue bar) and SP (red bar).
        List<HeroState> lineup = Fight?.LiveLineup() ?? GameSession.GetOrCreate().BattleLineup();
        for (int i = 0; i < partySlots.Length; i++)
        {
            HeroState hero = i < lineup.Count ? lineup[i] : null;
            if (partySlots[i] != null) partySlots[i].SetActive(hero != null);
            if (hero == null || partySlots[i] == null) continue;

            if (partyNames != null && i < partyNames.Length && partyNames[i] != null)
                partyNames[i].text = GameData.HeroName(hero.id).ToUpperInvariant();
            Sprite card = CardArt(hero.id);
            if (card != null && partyCards != null && i < partyCards.Length && partyCards[i] != null)
                partyCards[i].sprite = card;
            SetBarFill(partySlots[i].transform, "HpBar/Fill", hero.maxHp > 0 ? (float)hero.hp / hero.maxHp : 0f);
            SetBarFill(partySlots[i].transform, "SecondBar/Fill", hero.maxSp > 0 ? (float)hero.sp / hero.maxSp : 0f);
        }
        if (partyEmptyText != null) partyEmptyText.gameObject.SetActive(false); // no "No party members yet" text
    }

    Sprite CardArt(string heroId)
    {
        if (heroCards != null)
            foreach (HeroCardArt art in heroCards)
                if (art.heroId == heroId) return art.card;
        return null;
    }

    // Shrinks a bar's fill from the right to show how full it is.
    static void SetBarFill(Transform slot, string path, float fraction)
    {
        var fill = slot.Find(path) as RectTransform;
        if (fill == null) return;
        fraction = Mathf.Clamp01(fraction);
        fill.gameObject.SetActive(fraction > 0f);
        var image = fill.GetComponent<Image>();
        if (image != null && image.type == Image.Type.Filled) image.fillAmount = fraction; // art bars: crop the sprite
        else fill.anchorMax = new Vector2(fraction, fill.anchorMax.y);
    }

    void HidePages()
    {
        if (teamScreen != null) teamScreen.Hide();
        if (bagScreen != null) bagScreen.Hide();
    }

    // The pause screen's three big buttons. Backpack and Team open their own pages
    // (text panels if a scene's HUD doesn't have them yet).
    public void OpenBag()
    {
        if (bagScreen != null)
        {
            bagScreen.Open(null);
            return;
        }
        GameSession session = GameSession.GetOrCreate();
        string text = "Gold: " + session.gold + "\n\n" + ListOwned(session.itemIds, "Your bag is empty.");
        OpenPanel("Backpack", text, BagWords);
    }

    public void OpenParty()
    {
        if (teamScreen != null)
        {
            teamScreen.Open(RefreshPartySlots); // the pause cards follow the new order
            return;
        }
        GameSession session = GameSession.GetOrCreate();
        var text = new StringBuilder();
        foreach (HeroState hero in session.party)
            text.AppendLine($"{GameData.HeroName(hero.id)}   HP {hero.hp}/{hero.maxHp}   SP {hero.sp}/{hero.maxSp}");
        if (session.party.Count == 0) text.AppendLine("No party members yet.");
        if (session.buffs.Count > 0)
        {
            text.Append("\nActive bonuses\n");
            foreach (RunBuff buff in session.buffs) text.AppendLine(buff.Describe());
        }
        OpenPanel("Team", text.ToString(), TeamWords);
    }

    // On the map, closes the pause screen to show it; during a stop, the map can't be opened.
    public void OpenMap()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameSession.MapScene) ClosePause();
        else OpenPanel("Map", "The map opens again when this stop is finished.", MapWords);
    }

    public void OpenPartyBag()
    {
        GameSession session = GameSession.GetOrCreate();
        var text = new StringBuilder("Party\n");
        foreach (HeroState hero in session.party)
            text.AppendLine($"{GameData.HeroName(hero.id)}   HP {hero.hp}/{hero.maxHp}   SP {hero.sp}/{hero.maxSp}");
        if (session.party.Count == 0) text.AppendLine("No party members yet.");

        if (session.buffs.Count > 0)
        {
            text.Append("\nActive bonuses\n");
            foreach (RunBuff buff in session.buffs) text.AppendLine(buff.Describe());
        }

        text.Append("\nBag\nGold: ").Append(session.gold).Append('\n').Append(ListOwned(session.itemIds, "Your bag is empty."));
        OpenPanel("Party / Bag", text.ToString(), PartyBagWords);
    }

    static string ListOwned(List<string> ids, string empty)
    {
        if (ids == null || ids.Count == 0) return empty + "\n";
        var counts = new Dictionary<string, int>();
        foreach (string id in ids)
        {
            if (string.IsNullOrWhiteSpace(id)) continue;
            counts[id] = counts.TryGetValue(id, out int count) ? count + 1 : 1;
        }
        var text = new StringBuilder();
        foreach (var entry in counts)
            text.AppendLine(GameData.ItemName(entry.Key) + (entry.Value > 1 ? " x" + entry.Value : ""));
        return text.Length == 0 ? empty + "\n" : text.ToString();
    }

    // ---- Shared panel (Log, Party/Bag, Settings, confirmations) ----

    public void OpenLogs() { OpenPanel("Dialogue Log", VNDialogueHistory.ReadStyled(), LogWords, bottom: true, richText: true); }

    void OpenPanel(string title, string body, PanelWords? words = null, bool bottom = false, bool richText = false)
    {
        modal.SetActive(true);
        scrollArea.gameObject.SetActive(true);
        confirmReturnButton.SetActive(false);
        ApplyWords(title, words);
        modalBody.richText = richText;
        modalBody.text = body;
        Canvas.ForceUpdateCanvases();
        modalBody.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(scrollViewport.rect.height, modalBody.preferredHeight + 32f));
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = bottom ? 0f : 1f;
        playback.ResetWait();
    }

    void ApplyWords(string title, PanelWords? words)
    {
        bool hasWords = words.HasValue && band != null;
        // The strip already names the panel, so the plain title is only used without it.
        modalTitle.gameObject.SetActive(!hasWords);
        modalTitle.text = title;
        if (band != null) band.SetActive(hasWords);
        if (watermarkText != null) watermarkText.gameObject.SetActive(hasWords);
        if (!hasWords) return;
        if (bandLeftText != null) bandLeftText.text = words.Value.left;
        if (bandRightText != null) bandRightText.text = words.Value.right;
        if (watermarkText != null) watermarkText.text = words.Value.watermark;
    }

    public void ClosePanel() { modal.SetActive(false); playback.ResetWait(); }

    // ---- Hide UI ----

    public void HideUI()
    {
        if (hidden) return;
        if (restoreRoutine != null) StopCoroutine(restoreRoutine);
        restoreRoutine = null;
        restoring = false;
        if (SettingsOpen) settingsPage.Close();
        ClosePanel();
        if (Paused) ClosePause();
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
        topBar.SetActive(vnUI != null || hub != null);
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

    // ---- Settings (full-screen page) ----

    public void OpenSettings()
    {
        if (settingsPage == null) return;
        ClosePanel();
        settingsPage.Open();
        playback.ResetWait();
    }

    // ---- Return to main menu ----

    public void AskReturnToMenu()
    {
        // The game saves itself after each finished stage and each won fight (GameSession).
        string warning = SaveSystem.HasSave
            ? "Progress since the last finished stage will be lost."
            : "This run hasn't been saved yet: it saves after the first finished stage.";
        OpenPanel("Return to Main Menu?", warning + "\n\nReturn to the main menu?", ReturnWords);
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
        if (vnUI != null) vnUI.DialogueLineShown -= OnLineShown;
        if (hub != null) hub.DialogueLineShown -= OnLineShown;
    }

    // ---- Fights ----

    // The battle uses this same pause screen. While a fight runs, BattleUIController sets Fight so the pause
    // fits a fight: time stops, there's no pause over the win/lose screens, and the party cards and the
    // Team/Backpack pages show the fight's HP, SP and bag right now instead of the run's from before the fight.
    public interface IFightPause
    {
        bool CanPause { get; }                // false while the win or lose screen is up
        void OnPauseChanged(bool paused);     // stops the fight's time, and restarts it at its speed (1x/2x)
        List<HeroState> LiveLineup();         // the fighting heroes in slot order (null: use the run's)
        List<string> LiveItemIds();           // the fight's bag (null: use the run's)
    }

    public IFightPause Fight { get; set; }
}
