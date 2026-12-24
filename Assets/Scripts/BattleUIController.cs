using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Manages the battle UI menu system using the modular combat UI assets:
/// MainMenu (ACT | ITEMS | REST with individual hover sprites),
/// ACT Submenu (ATTACK / SPECIAL with selected sprites),
/// ITEMS Submenu (ItemBox scrollable selector),
/// REST Submenu (REST / restClicked sprites),
/// and TopBar controls (Bossbar, 1X/2X icons, Pause icon).
/// The pause icon, Esc and P open the game's shared pause screen (SharedGameHUD, the same one as on the
/// map and in events); this class only stops the fight's time while it's open (17 Dec).
/// </summary>
public enum MenuState { MAIN, ACT, ITEMS, REST }

public class BattleUIController : MonoBehaviour, SharedGameHUD.IFightPause
{
    [Header("Menu State")]
    public MenuState currentMenuState = MenuState.MAIN;

    [Header("--- MAIN MENU ---")]
    public GameObject mainMenuPanel;
    public Button btnAct;
    public Image btnActImage;
    public Sprite actNormalSprite;
    public Sprite actHoverSprite;

    public Button btnItems;
    public Image btnItemsImage;
    public Sprite itemsNormalSprite;
    public Sprite itemsHoverSprite;

    public Button btnRest;
    public Image btnRestImage;
    public Sprite restMainNormalSprite;
    public Sprite restMainHoverSprite;

    [Header("--- ACT SUBMENU ---")]
    public GameObject actSubMenuPanel;
    public Button btnAttack;
    public Image btnAttackImage;
    public Sprite attackNormalSprite;
    public Sprite attackSelectedSprite;

    public Button btnSpecial;
    public Image btnSpecialImage;
    public Sprite specialNormalSprite;
    public Sprite specialSelectedSprite;

    public Button btnActBack;
    public TextMeshProUGUI actLabel;

    [Header("--- ITEMS SUBMENU ---")]
    public GameObject itemsSubMenuPanel;
    public Button btnItemsBack;
    public TextMeshProUGUI itemsLabel;
    public List<Button> itemSlotButtons = new List<Button>();
    public List<Image> itemSlotIconImages = new List<Image>();
    public Button btnItemPrev;
    public Button btnItemNext;
    public TextMeshProUGUI itemNameText;

    [Header("--- REST SUBMENU ---")]
    public GameObject restSubMenuPanel;
    public Button btnRestConfirm;
    public Image btnRestConfirmImage;
    public Sprite restConfirmNormalSprite;
    public Sprite restConfirmHoverSprite;
    public Button btnRestBack;
    public TextMeshProUGUI restAreYouSureText;

    [Header("--- BACK BUTTON HOVER ---")]
    public Sprite backNormalSprite;
    public Sprite backHoverSprite;

    [Header("--- TOP BAR ---")]
    public TextMeshProUGUI bossNameText;
    public TextMeshProUGUI bossHpText;
    public Slider bossHpSlider;

    [Header("--- TOP RIGHT CONTROLS ---")]
    public Button btnTimeScale;
    public Image timeScaleImage;
    public Sprite timeScale1xSprite;
    public Sprite timeScale2xSprite;
    public Sprite timeScale1xHoverSprite;
    public Sprite timeScale2xHoverSprite;
    public Button btnPause;
    public Sprite pauseNormalSprite;
    public Sprite pauseHoverSprite;
    public TextMeshProUGUI timeScaleText;
    public TextMeshProUGUI timeLabelText;
    public TextMeshProUGUI pauseLabelText;

    [Header("--- PARTY CARDS (Click Select) ---")]
    public List<Button> partyCardButtons = new List<Button>();

    [Header("--- RESULT SCREENS (WIN / LOSE) ---")]
    public GameObject winScreenPanel;
    public TextMeshProUGUI winSubtitleText;
    public Button btnNextStage;
    public Button btnWinBackToMenu;

    public GameObject loseScreenPanel;
    public TextMeshProUGUI loseSubtitleText;
    public Button btnRestart;
    public Button btnLoseBackToMenu;

    [Header("References")]
    public BattleManager battleManager;

    private float currentTimeScale = 1f;
    private bool isTimeScaleHovered = false;
    private Image pauseButtonImage;
    private bool isPaused = false;
    private SharedGameHUD pauseHud;
    private bool menuEnabled = true;

    private readonly List<Item> currentItems = new List<Item>();
    private int selectedItemIndex = 0;

    private struct BackHoverEntry
    {
        public RectTransform rect;
        public Image image;
        public Vector2 restPos;
        public bool hovered;
    }
    private readonly List<BackHoverEntry> backButtons = new List<BackHoverEntry>();

    void Awake()
    {
        if (battleManager == null)
            battleManager = FindFirstObjectByType<BattleManager>();
    }

    void Start()
    {
        // The shared pause screen (Lazulite > Use Shared Pause in Battle puts it in this scene).
        pauseHud = FindFirstObjectByType<SharedGameHUD>(FindObjectsInactive.Include);
        if (pauseHud != null) pauseHud.Fight = this;
        else Debug.LogWarning("BattleScene has no SharedGameHUD, so the fight can't be paused. Run Lazulite > Use Shared Pause in Battle.");

        SetupButtonListeners();
        UpdateTimeScaleVisual();
        HideResultScreens();
        ShowMainMenu();
    }

    void OnDestroy()
    {
        if (pauseHud != null && ReferenceEquals(pauseHud.Fight, this)) pauseHud.Fight = null;
        // Leaving while paused (Exit on the pause screen): the next scene runs at normal speed.
        Time.timeScale = 1f;
    }

    void SetupButtonListeners()
    {
        // Main menu buttons + per-button hover sprites (non-overlapping: keep full rect clickable
        // since Hovered/*.png sprites have cut-out transparent centers inside the letters)
        if (btnAct != null)
        {
            btnAct.onClick.AddListener(OnActPressed);
            AttachHover(btnAct.gameObject,
                () => SetSprite(btnActImage, actHoverSprite),
                () => SetSprite(btnActImage, actNormalSprite),
                useAlphaHitTest: false);
        }
        if (btnItems != null)
        {
            btnItems.onClick.AddListener(OnItemsPressed);
            AttachHover(btnItems.gameObject,
                () => SetSprite(btnItemsImage, itemsHoverSprite),
                () => SetSprite(btnItemsImage, itemsNormalSprite),
                useAlphaHitTest: false);
        }
        if (btnRest != null)
        {
            btnRest.onClick.AddListener(OnRestPressed);
            AttachHover(btnRest.gameObject,
                () => SetSprite(btnRestImage, restMainHoverSprite),
                () => SetSprite(btnRestImage, restMainNormalSprite),
                useAlphaHitTest: false);
        }

        // ACT submenu buttons + per-button hover sprites (overlapping slanted polygons: use alpha hit test)
        if (btnAttack != null)
        {
            btnAttack.onClick.AddListener(OnAttackPressed);
            AttachHover(btnAttack.gameObject,
                () => SetSprite(btnAttackImage, attackSelectedSprite),
                () => SetSprite(btnAttackImage, attackNormalSprite),
                useAlphaHitTest: true);
        }
        if (btnSpecial != null)
        {
            btnSpecial.onClick.AddListener(OnSpecialPressed);
            AttachHover(btnSpecial.gameObject,
                () => SetSprite(btnSpecialImage, specialSelectedSprite),
                () => SetSprite(btnSpecialImage, specialNormalSprite),
                useAlphaHitTest: true);
        }
        if (btnActBack != null)
        {
            btnActBack.onClick.AddListener(OnBackToMain);
            AttachBackHover(btnActBack);
        }

        // ITEMS submenu buttons
        if (btnItemsBack != null)
        {
            btnItemsBack.onClick.AddListener(OnBackToMain);
            AttachBackHover(btnItemsBack);
        }
        if (btnItemPrev != null) btnItemPrev.onClick.AddListener(() => CycleItem(-1));
        if (btnItemNext != null) btnItemNext.onClick.AddListener(() => CycleItem(1));

        for (int i = 0; i < itemSlotButtons.Count; i++)
        {
            int slotIndex = i;
            if (itemSlotButtons[i] != null)
            {
                itemSlotButtons[i].onClick.AddListener(() => OnItemSlotClicked(slotIndex));
            }
        }

        // REST submenu buttons + hover sprite (full rect clickable since restClicked.png has cut-out letters)
        if (btnRestConfirm != null)
        {
            btnRestConfirm.onClick.AddListener(OnRestConfirmed);
            AttachHover(btnRestConfirm.gameObject,
                () => SetSprite(btnRestConfirmImage, restConfirmHoverSprite),
                () => SetSprite(btnRestConfirmImage, restConfirmNormalSprite),
                useAlphaHitTest: false);
        }
        if (btnRestBack != null)
        {
            btnRestBack.onClick.AddListener(OnBackToMain);
            AttachBackHover(btnRestBack);
        }

        // Top right controls
        if (btnTimeScale != null)
        {
            btnTimeScale.onClick.AddListener(ToggleTimeScale);
            AttachHover(btnTimeScale.gameObject,
                () => { isTimeScaleHovered = true; UpdateTimeScaleVisual(); },
                () => { isTimeScaleHovered = false; UpdateTimeScaleVisual(); },
                useAlphaHitTest: false);
        }
        if (btnPause != null)
        {
            btnPause.onClick.AddListener(OpenPauseScreen);
            pauseButtonImage = btnPause.GetComponent<Image>();
            if (pauseButtonImage != null && pauseNormalSprite == null)
                pauseNormalSprite = pauseButtonImage.sprite;
            AttachHover(btnPause.gameObject,
                () => SetSprite(pauseButtonImage, pauseHoverSprite),
                () => SetSprite(pauseButtonImage, pauseNormalSprite),
                useAlphaHitTest: false);
        }

        // Party HUD card click selection
        for (int i = 0; i < partyCardButtons.Count; i++)
        {
            int memberIndex = i;
            if (partyCardButtons[i] != null)
            {
                partyCardButtons[i].onClick.AddListener(() =>
                {
                    if (battleManager != null)
                        battleManager.SelectPartyMember(memberIndex);
                });
            }
        }

        // Win / Lose screen buttons
        if (btnNextStage != null) btnNextStage.onClick.AddListener(OnNextStageClicked);
        if (btnRestart != null) btnRestart.onClick.AddListener(OnRestartClicked);
        if (btnWinBackToMenu != null) btnWinBackToMenu.onClick.AddListener(OnBackToMenuClicked);
        if (btnLoseBackToMenu != null) btnLoseBackToMenu.onClick.AddListener(OnBackToMenuClicked);
    }

    void AttachHover(GameObject target, System.Action onEnter, System.Action onExit, bool useAlphaHitTest = false)
    {
        Image img = target.GetComponent<Image>();
        if (img != null)
        {
            if (useAlphaHitTest && img.sprite != null && img.sprite.texture != null && img.sprite.texture.isReadable)
                img.alphaHitTestMinimumThreshold = 0.1f;
            else
                img.alphaHitTestMinimumThreshold = 0f;
        }

        var notifier = target.GetComponent<UIHoverNotifier>();
        if (notifier == null)
            notifier = target.AddComponent<UIHoverNotifier>();

        notifier.onEnter = onEnter;
        notifier.onExit = onExit;
    }

    void AttachBackHover(Button btn)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        RectTransform rt = btn.GetComponent<RectTransform>();
        if (img != null && backNormalSprite != null)
        {
            img.sprite = backNormalSprite;
            img.color = Color.white;
            img.preserveAspect = true;
        }
        int idx = backButtons.Count;
        backButtons.Add(new BackHoverEntry
        {
            rect = rt,
            image = img,
            restPos = rt != null ? rt.anchoredPosition : Vector2.zero,
            hovered = false
        });
        AttachHover(btn.gameObject,
            () => SetBackHovered(idx, true),
            () => SetBackHovered(idx, false),
            useAlphaHitTest: false);
    }

    void SetBackHovered(int idx, bool hovered)
    {
        if (idx < 0 || idx >= backButtons.Count) return;
        BackHoverEntry entry = backButtons[idx];
        bool changed = entry.hovered != hovered;
        entry.hovered = hovered;
        backButtons[idx] = entry;
        SetSprite(entry.image, hovered ? backHoverSprite : backNormalSprite);
        if (hovered && changed) PlayMoveSFX();
    }

    void ResetAllBackButtons()
    {
        for (int i = 0; i < backButtons.Count; i++)
        {
            BackHoverEntry entry = backButtons[i];
            entry.hovered = false;
            backButtons[i] = entry;
            SetSprite(entry.image, backNormalSprite);
            if (entry.rect != null)
            {
                entry.rect.localScale = Vector3.one;
                entry.rect.anchoredPosition = entry.restPos;
            }
        }
    }

    void Update()
    {
        if (backButtons.Count == 0) return;
        float t = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        for (int i = 0; i < backButtons.Count; i++)
        {
            BackHoverEntry entry = backButtons[i];
            if (entry.rect == null || !entry.rect.gameObject.activeInHierarchy) continue;
            Vector3 targetScale = entry.hovered ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;
            Vector2 targetPos = entry.hovered ? entry.restPos + new Vector2(-5f, 0f) : entry.restPos;
            entry.rect.localScale = Vector3.Lerp(entry.rect.localScale, targetScale, t);
            entry.rect.anchoredPosition = Vector2.Lerp(entry.rect.anchoredPosition, targetPos, t);
        }
    }

    void SetSprite(Image targetImage, Sprite sprite)
    {
        if (targetImage != null && sprite != null)
            targetImage.sprite = sprite;
    }

    // ========== MENU STATE TRANSITIONS ==========

    public void ShowMainMenu()
    {
        currentMenuState = MenuState.MAIN;
        SetSprite(btnActImage, actNormalSprite);
        SetSprite(btnItemsImage, itemsNormalSprite);
        SetSprite(btnRestImage, restMainNormalSprite);
        ResetAllBackButtons();

        SetPanelActive(mainMenuPanel, true);
        SetPanelActive(actSubMenuPanel, false);
        SetPanelActive(itemsSubMenuPanel, false);
        SetPanelActive(restSubMenuPanel, false);
    }

    void OnActPressed()
    {
        PlayConfirmSFX();
        currentMenuState = MenuState.ACT;
        SetSprite(btnAttackImage, attackNormalSprite);
        SetSprite(btnSpecialImage, specialNormalSprite);
        ResetAllBackButtons();

        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(actSubMenuPanel, true);
        SetPanelActive(itemsSubMenuPanel, false);
        SetPanelActive(restSubMenuPanel, false);
    }

    void OnItemsPressed()
    {
        PlayConfirmSFX();
        currentMenuState = MenuState.ITEMS;
        ResetAllBackButtons();
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(actSubMenuPanel, false);
        SetPanelActive(itemsSubMenuPanel, true);
        SetPanelActive(restSubMenuPanel, false);

        RefreshItemList();
    }

    void OnRestPressed()
    {
        PlayConfirmSFX();
        currentMenuState = MenuState.REST;
        SetSprite(btnRestConfirmImage, restConfirmNormalSprite);
        ResetAllBackButtons();

        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(actSubMenuPanel, false);
        SetPanelActive(itemsSubMenuPanel, false);
        SetPanelActive(restSubMenuPanel, true);
    }

    public void OnBackToMain()
    {
        PlayBackSFX();
        if (currentMenuState == MenuState.ITEMS && battleManager != null && battleManager.itemUIController != null)
        {
            battleManager.itemUIController.CloseItemMenu();
        }
        ShowMainMenu();
    }

    // ========== ITEMS CAROUSEL ==========

    void RefreshItemList()
    {
        currentItems.Clear();
        if (battleManager != null)
            currentItems.AddRange(battleManager.BagItems); // the run's bag (items.json)

        if (selectedItemIndex >= currentItems.Count)
            selectedItemIndex = 0;

        UpdateItemUI();

        if (battleManager != null && battleManager.itemUIController != null)
        {
            battleManager.itemUIController.OpenItemMenu(currentItems);
        }
    }

    void CycleItem(int delta)
    {
        if (currentItems.Count == 0) return;
        selectedItemIndex = (selectedItemIndex + delta + currentItems.Count) % currentItems.Count;
        PlayMoveSFX();
        UpdateItemUI();
    }

    void OnItemSlotClicked(int slotIndex)
    {
        if (currentItems.Count == 0) return;

        // Center slot (1) uses the currently selected item; left (0) & right (2) cycle the carousel
        if (slotIndex == 1)
        {
            UseCurrentItem();
            return;
        }

        CycleItem(slotIndex == 0 ? -1 : 1);
    }

    void UseCurrentItem()
    {
        if (battleManager == null || currentItems.Count == 0) return;
        Item item = currentItems[selectedItemIndex];
        if (item != null && item.count > 0)
        {
            if (battleManager.itemUIController != null)
                battleManager.itemUIController.CloseItemMenu();
            battleManager.UseSelectedItem(item);
            ShowMainMenu();
        }
        else
        {
            UpdateItemUI();
        }
    }

    static readonly Color LineArtIconColor = new Color32(29, 60, 82, 255); // shop_item_card.png's navy

    void UpdateItemUI()
    {
        if (currentItems.Count == 0)
        {
            if (itemNameText != null) itemNameText.text = "EMPTY";
            if (itemSlotIconImages != null)
            {
                foreach (var img in itemSlotIconImages)
                {
                    if (img != null) img.enabled = false;
                }
            }
            return;
        }

        Item centerItem = currentItems[selectedItemIndex];
        if (itemNameText != null)
            itemNameText.text = $"{centerItem.name.ToUpper()} x{centerItem.count}";

        // Slot 0 = previous item, Slot 1 = selected (center) item, Slot 2 = next item
        int[] offsets = { -1, 0, 1 };
        for (int s = 0; s < itemSlotIconImages.Count && s < offsets.Length; s++)
        {
            Image slotIcon = itemSlotIconImages[s];
            if (slotIcon == null) continue;

            int itemIdx = (selectedItemIndex + offsets[s] + currentItems.Count) % currentItems.Count;
            Item slotItem = currentItems[itemIdx];

            if (slotItem != null && slotItem.icon != null)
            {
                slotIcon.sprite = slotItem.icon;
                slotIcon.enabled = true;
                bool isCenter = (s == 1);
                float alpha = slotItem.count > 0 ? (isCenter ? 1f : 0.72f) : 0.30f;
                // The art team's item icons (Resources/ItemIcons) are white line art made for the dark shop cards,
                // so on these white slots they're drawn in the shop card's navy. The old placeholder icons keep their colours.
                bool whiteLineArt = slotItem.icon == GameData.ItemIcon(slotItem.itemId);
                Color tint = whiteLineArt ? LineArtIconColor : Color.white;
                tint.a = alpha;
                slotIcon.color = tint;
            }
            else
            {
                slotIcon.enabled = false;
            }
        }
    }

    // ========== ACTION HANDLERS ==========

    void OnAttackPressed()
    {
        PlayConfirmSFX();
        if (battleManager != null)
            battleManager.OnAttackButton();
    }

    void OnSpecialPressed()
    {
        PlayConfirmSFX();
        if (battleManager != null)
            battleManager.OnSkillButton();
    }

    void OnRestConfirmed()
    {
        PlayConfirmSFX();
        if (battleManager != null)
            battleManager.OnHealButton();
    }

    void PlayConfirmSFX()
    {
        if (battleManager != null && battleManager.sfxController != null)
            battleManager.sfxController.PlayUIConfirm();
    }

    void PlayBackSFX()
    {
        if (battleManager != null && battleManager.sfxController != null)
            battleManager.sfxController.PlayUIBack();
    }

    void PlayMoveSFX()
    {
        if (battleManager != null && battleManager.sfxController != null)
            battleManager.sfxController.PlayUIMove();
    }

    // ========== TOP BAR ==========

    public void UpdateBossHUD(string bossName, int currentHp, int maxHp)
    {
        if (bossNameText != null)
            bossNameText.text = string.IsNullOrEmpty(bossName) ? "BOSS" : bossName.ToUpper();
        if (bossHpText != null)
            bossHpText.text = $"{currentHp}/{maxHp}";
        if (bossHpSlider != null)
        {
            // Ensure Fill Image uses Simple type when sprite is null so Slider resizes anchorMax.x properly
            if (bossHpSlider.fillRect != null)
            {
                Image fillImg = bossHpSlider.fillRect.GetComponent<Image>();
                if (fillImg != null && fillImg.sprite == null && fillImg.type != Image.Type.Simple)
                    fillImg.type = Image.Type.Simple;
            }
            bossHpSlider.minValue = 0;
            bossHpSlider.maxValue = maxHp;
            bossHpSlider.value = currentHp;
        }
    }

    // ========== TIME CONTROLS ==========

    void ToggleTimeScale()
    {
        PlayMoveSFX();
        currentTimeScale = (currentTimeScale <= 1f) ? 2f : 1f;
        Time.timeScale = isPaused ? 0f : currentTimeScale;
        UpdateTimeScaleVisual();
    }

    void UpdateTimeScaleVisual()
    {
        bool is2x = currentTimeScale >= 2f;
        if (timeScaleImage != null)
        {
            Sprite normal = is2x ? timeScale2xSprite : timeScale1xSprite;
            Sprite hover = is2x ? timeScale2xHoverSprite : timeScale1xHoverSprite;
            Sprite target = (isTimeScaleHovered && hover != null) ? hover : normal;
            if (target != null) timeScaleImage.sprite = target;
        }
        if (timeScaleText != null)
            timeScaleText.text = is2x ? "2X" : "1X";
    }

    // ========== PAUSE (the shared pause screen, SharedGameHUD) ==========

    public bool IsPaused => isPaused;

    void OpenPauseScreen()
    {
        SetSprite(pauseButtonImage, pauseNormalSprite);
        if (pauseHud != null) pauseHud.OpenPause();
    }

    bool SharedGameHUD.IFightPause.CanPause => !ResultScreenOpen
        && (battleManager == null || (battleManager.state != BattleState.WON && battleManager.state != BattleState.LOST));

    bool ResultScreenOpen => (winScreenPanel != null && winScreenPanel.activeSelf)
        || (loseScreenPanel != null && loseScreenPanel.activeSelf);

    void SharedGameHUD.IFightPause.OnPauseChanged(bool paused)
    {
        if (isPaused == paused) return;
        isPaused = paused;
        if (isPaused) PlayConfirmSFX(); else PlayBackSFX();
        Time.timeScale = isPaused ? 0f : currentTimeScale;

        if (pauseLabelText != null)
            pauseLabelText.text = isPaused ? "PLAY" : "PAUSE";
    }

    List<HeroState> SharedGameHUD.IFightPause.LiveLineup() => battleManager != null ? battleManager.LiveLineup() : null;
    List<string> SharedGameHUD.IFightPause.LiveItemIds() => battleManager != null ? battleManager.LiveItemIds() : null;

    // ========== RESULT SCREENS (WIN / LOSE) ==========

    public void ShowWinScreen(string defeatedBossName, bool hasNextStage = true)
    {
        DisableMenu();
        if (pauseHud != null) pauseHud.ClosePause();
        SetPanelActive(loseScreenPanel, false);
        SetPanelActive(winScreenPanel, true);

        if (winSubtitleText != null)
        {
            string bossLabel = string.IsNullOrEmpty(defeatedBossName) ? "BOSS" : defeatedBossName.ToUpper();
            winSubtitleText.text = hasNextStage
                ? $"{bossLabel} DEFEATED!"
                : $"{bossLabel} DEFEATED! ALL STAGES CLEARED!";
        }

        if (btnNextStage != null)
            btnNextStage.gameObject.SetActive(hasNextStage);

        // 10 Dec: no "Back to Menu" after a win; the only way on is Continue. Centre the remaining button.
        if (btnWinBackToMenu != null && hasNextStage)
        {
            btnWinBackToMenu.gameObject.SetActive(false);
            if (btnNextStage != null)
            {
                RectTransform rt = btnNextStage.GetComponent<RectTransform>();
                float width = rt.anchorMax.x - rt.anchorMin.x;
                rt.anchorMin = new Vector2(0.5f - width / 2f, rt.anchorMin.y);
                rt.anchorMax = new Vector2(0.5f + width / 2f, rt.anchorMax.y);
                TextMeshProUGUI label = btnNextStage.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = "CONTINUE";
            }
        }
    }

    public void ShowLoseScreen(string reason = "ALL PARTY MEMBERS DOWNED")
    {
        DisableMenu();
        if (pauseHud != null) pauseHud.ClosePause();
        SetPanelActive(winScreenPanel, false);
        SetPanelActive(loseScreenPanel, true);

        if (loseSubtitleText != null && !string.IsNullOrEmpty(reason))
            loseSubtitleText.text = reason;
    }

    public void HideResultScreens()
    {
        SetPanelActive(winScreenPanel, false);
        SetPanelActive(loseScreenPanel, false);
    }

    void OnNextStageClicked()
    {
        ResetTimeScale();
        HideResultScreens();
        if (battleManager != null)
            battleManager.OnNextStageButton();
    }

    void OnRestartClicked()
    {
        ResetTimeScale();
        HideResultScreens();
        if (battleManager != null)
            battleManager.OnRestartButton();
    }

    void OnBackToMenuClicked()
    {
        ResetTimeScale();
        if (battleManager != null)
            battleManager.OnBackToMenuButton();
    }

    public void ResetTimeScale()
    {
        isPaused = false;
        currentTimeScale = 1f;
        Time.timeScale = 1f;
        UpdateTimeScaleVisual();
        if (pauseLabelText != null)
            pauseLabelText.text = "PAUSE";
    }

    // ========== HELPERS ==========

    void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }

    public void EnableMenu()
    {
        menuEnabled = true;
        SetMenuClickable(true);
        ShowMainMenu();
    }

    public void DisableMenu()
    {
        menuEnabled = false;
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(actSubMenuPanel, false);
        SetPanelActive(itemsSubMenuPanel, false);
        SetPanelActive(restSubMenuPanel, false);
    }

    // After a win ACT / ITEMS / REST stay on screen behind STAGE CLEARED, as in the design, but can't be used.
    public void ShowMenuAfterWin()
    {
        DisableMenu();
        SetMenuClickable(false);
        ShowMainMenu();
    }

    void SetMenuClickable(bool clickable)
    {
        if (mainMenuPanel == null) return;
        var group = mainMenuPanel.GetComponent<CanvasGroup>();
        if (group == null) group = mainMenuPanel.AddComponent<CanvasGroup>();
        group.blocksRaycasts = clickable;
    }

    public bool IsMenuEnabled() => menuEnabled;
}
