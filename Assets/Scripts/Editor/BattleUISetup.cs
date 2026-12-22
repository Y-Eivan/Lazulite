#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Editor utility to auto-apply the Combat & TopBarIcons UI, Party HUD sliders,
/// 4 playable party character Animators, and 3 Boss Animators to BattleScene (formerly BattleScene_Work).
/// Auto-runs once on Unity compile/load whenever SETUP_VERSION bumps so you do not
/// have to click Lazulite > Setup Battle UI manually.
/// </summary>
[InitializeOnLoad]
public class BattleUISetup : EditorWindow
{
    private const int SETUP_VERSION = 17;
    private const string TARGET_SCENE_NAME = "BattleScene"; // was BattleScene_Work; renamed when it replaced the placeholder battle (10 Dec)
    private const string UI_COMBAT_DIR = "Assets/Scenes/Assets/UI/Combat";
    private const string BACKGROUND_DIR = "Assets/Background";
    private const string ITEMS_ICONS_DIR = "Assets/Scenes/Assets/UI/Combat/Items";
    private const string VFX_COMIC_DIR = "Assets/Scenes/Assets/UI/Combat/VFX";
    private const string AUDIO_SFX_DIR = "Assets/Audio/SFX";
    private const string BOSSES_DIR = "Assets/Scenes/Assets/Sprites/CharacterEnemy/Bosses";
    private const string BOSS_ANIM_FRAMES_DIR = "Assets/Scenes/Assets/Sprites/CharacterEnemy/Bosses/Animations";
    private const string BOSS_ANIMATORS_DIR = "Assets/Scenes/Assets/Sprites/CharacterEnemy/Bosses/Animators";
    private const string ENEMIES_DIR = "Assets/Scenes/Assets/Sprites/CharacterEnemy/Enemies";
    private const string ENEMY_ANIM_FRAMES_DIR = "Assets/Scenes/Assets/Sprites/CharacterEnemy/Enemies/Animations";
    private const string ENEMY_ANIMATORS_DIR = "Assets/Scenes/Assets/Sprites/CharacterEnemy/Enemies/Animators";
    private const string BATTLE_SCENE_PATH = "Assets/Scenes/BattleScene.unity";
    private const string FRIENDLY_DIR = "Assets/Scenes/Assets/Sprites/CharacterFriendly";
    private const string FRIENDLY_ANIM_FRAMES_DIR = "Assets/Scenes/Assets/Sprites/CharacterFriendly/Animations";
    private const string FRIENDLY_ANIMATORS_DIR = "Assets/Scenes/Assets/Sprites/CharacterFriendly/Animators";
    private const string FONT_PATH = "Assets/Fonts/Novecento Bold SDF.asset";

    static string PrefKey => $"Lazulite_BattleUISetup_V_{Application.dataPath.GetHashCode()}";

    static BattleUISetup()
    {
        EditorApplication.delayCall += TryAutoApplyOnCurrentScene;
        EditorSceneManager.sceneOpened += OnSceneOpened;
    }

    static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        TryAutoApplyOnCurrentScene();
    }

    static void TryAutoApplyOnCurrentScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorPrefs.GetInt(PrefKey, 0) >= SETUP_VERSION) return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || activeScene.name != TARGET_SCENE_NAME) return;

        EditorPrefs.SetInt(PrefKey, SETUP_VERSION);
        SetupUI();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log($"[Lazulite] Auto-applied BattleScene setup (v{SETUP_VERSION}) and saved scene.");
    }

    [MenuItem("Lazulite/Build Boss Animations")]
    static void BuildBossAnimationsMenu()
    {
        ImportFolderAsSprites(BOSS_ANIM_FRAMES_DIR, FilterMode.Point, 64f, false);
        AssetDatabase.Refresh();
        BuildAllBossAnimators();
        Debug.Log("All 3 Boss AnimatorControllers and AnimationClips built!");
    }

    // Regular enemies (Loader Bot, Lazer Drone, Tzer Crab, Toxic Slime): builds their animators and adds
    // their art presets to the enemy in BattleScene, leaving the boss presets and the rest of the scene alone.
    [MenuItem("Lazulite/Build Enemy Animations")]
    static void BuildEnemyAnimationsMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.Refresh();
        ImportFolderAsSprites(ENEMY_ANIM_FRAMES_DIR, FilterMode.Point, 64f, false);
        AssetDatabase.Refresh();
        var controllers = BuildAllEnemyAnimators();

        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        Scene scene = EditorSceneManager.OpenScene(BATTLE_SCENE_PATH, OpenSceneMode.Single);
        BossAnimator bossAnim = Object.FindFirstObjectByType<BossAnimator>(FindObjectsInactive.Include);
        string result;
        if (bossAnim == null)
        {
            result = "BattleScene has no BossAnimator. The animators were built, but no presets were added.";
        }
        else
        {
            var presets = new List<BossAnimator.BossPreset>();
            if (bossAnim.presets != null)
                foreach (var preset in bossAnim.presets)
                    if (preset != null && BossAnimator.IsBoss(preset.bossType)) presets.Add(preset);
            presets.AddRange(EnemyPresets(controllers));
            bossAnim.presets = presets.ToArray();
            EditorUtility.SetDirty(bossAnim);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            result = $"Built {controllers.Count} enemy animators and saved their presets in BattleScene.";
        }
        if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
        Debug.Log("[Lazulite] " + result);
        LazuliteAutoBuild.Dialog("Enemy animations", result, "OK");
    }

    [MenuItem("Lazulite/Build Party Character Animations")]
    static void BuildPartyAnimationsMenu()
    {
        ImportFolderAsSprites(FRIENDLY_ANIM_FRAMES_DIR, FilterMode.Point, 64f, false);
        AssetDatabase.Refresh();
        BuildAllPartyAnimators();
        Debug.Log("All 4 Party Character AnimatorControllers and AnimationClips built!");
    }

    [MenuItem("Lazulite/Setup Battle UI")]
    static void SetupUI()
    {
        // 0. Discover & ensure all newly added textures are imported as Sprites
        AssetDatabase.Refresh();
        ImportFolderAsSprites(UI_COMBAT_DIR, FilterMode.Bilinear, 100f, true);
        ImportFolderAsSprites(BACKGROUND_DIR, FilterMode.Bilinear, 100f, false);
        ImportFolderAsSprites(BOSSES_DIR, FilterMode.Point, 64f, false);
        ImportFolderAsSprites(ENEMY_ANIM_FRAMES_DIR, FilterMode.Point, 64f, false);
        ImportFolderAsSprites(FRIENDLY_DIR, FilterMode.Point, 64f, false);
        AssetDatabase.Refresh();

        // Build all 3 Boss AnimatorControllers, the regular enemies' and all 4 Party Character AnimatorControllers
        var bossControllers = BuildAllBossAnimators();
        foreach (var pair in BuildAllEnemyAnimators())
            bossControllers[pair.Key] = pair.Value;
        var partyControllers = BuildAllPartyAnimators();

        // Load UI sprites from combat.zip & TopBarIcons.zip
        Sprite bossBarSprite = LoadSprite($"{UI_COMBAT_DIR}/Bossbar.png");
        Sprite selectedSprite = LoadSprite($"{UI_COMBAT_DIR}/selected.png");
        Sprite downedSprite = LoadSprite($"{UI_COMBAT_DIR}/Downedline.png");

        Sprite mainTemplate = LoadSprite($"{UI_COMBAT_DIR}/Buttons/mainButtons/Template.png");
        Sprite mainAct = LoadSprite($"{UI_COMBAT_DIR}/Buttons/mainButtons/act.png");
        Sprite mainActHover = LoadSprite($"{UI_COMBAT_DIR}/Buttons/mainButtons/Hovered/act.png");
        Sprite mainItems = LoadSprite($"{UI_COMBAT_DIR}/Buttons/mainButtons/items.png");
        Sprite mainItemsHover = LoadSprite($"{UI_COMBAT_DIR}/Buttons/mainButtons/Hovered/items.png");
        Sprite mainRest = LoadSprite($"{UI_COMBAT_DIR}/Buttons/mainButtons/rest.png");
        Sprite mainRestHover = LoadSprite($"{UI_COMBAT_DIR}/Buttons/mainButtons/Hovered/rest.png");

        Sprite actTemplate = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ActButtons/Template.png");
        Sprite actAttack = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ActButtons/attack.png");
        Sprite actAttackSel = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ActButtons/attackSelected.png");
        Sprite actSpecial = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ActButtons/special.png");
        Sprite actSpecialSel = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ActButtons/specialSelected.png");

        Sprite itemsTemplate = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ItemsButtons/Template.png");
        Sprite itemsBoxSprite = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ItemsButtons/itemBox.png");
        Sprite itemArrowLeft = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ItemsButtons/Scrollable/Polygon 6.png");
        Sprite itemArrowRight = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ItemsButtons/Scrollable/Polygon 5.png");
        Sprite itemSlotLeft = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ItemsButtons/Scrollable/Rectangle 38.png");
        Sprite itemSlotCenter = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ItemsButtons/Scrollable/Group 52.png");
        Sprite itemSlotRight = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ItemsButtons/Scrollable/Rectangle 40.png");
        Sprite itemSelectPointer = LoadSprite($"{UI_COMBAT_DIR}/Buttons/ItemsButtons/Scrollable/select.png");

        Sprite restTemplate = LoadSprite($"{UI_COMBAT_DIR}/Buttons/RestButtons/Template.png");
        Sprite restNormal = LoadSprite($"{UI_COMBAT_DIR}/Buttons/RestButtons/rest.png");
        Sprite restClicked = LoadSprite($"{UI_COMBAT_DIR}/Buttons/RestButtons/restClicked.png");

        Sprite teamBgSprite = LoadSprite($"{UI_COMBAT_DIR}/Team/teamBG.png");
        Sprite teamPortraitDefault = LoadSprite($"{UI_COMBAT_DIR}/Team/Portrait_Default.png");
        Sprite teamStatusBar = LoadSprite($"{UI_COMBAT_DIR}/Team/statusbar.png");
        Sprite teamBgStatus = LoadSprite($"{UI_COMBAT_DIR}/Team/bgStatus.png");
        Sprite teamHpFrame = LoadSprite($"{UI_COMBAT_DIR}/Team/hp.png");
        Sprite teamMnFrame = LoadSprite($"{UI_COMBAT_DIR}/Team/mn.png");
        Sprite teamNameUnderline = LoadSprite($"{UI_COMBAT_DIR}/Team/nameUnderline.png");
        Sprite teamChaSample = LoadSprite($"{UI_COMBAT_DIR}/Team/Cha.png");
        Sprite teamDeadCross = LoadSprite($"{UI_COMBAT_DIR}/Team/X_Dead.png");

        var partyPortraits = new Dictionary<PartyCharacterType, Sprite>
        {
            [PartyCharacterType.ShadowReaper] = LoadSprite($"{UI_COMBAT_DIR}/Team/Portrait_Raven.png"),
            [PartyCharacterType.SilverStriker] = LoadSprite($"{UI_COMBAT_DIR}/Team/Portrait_Yves.png"),
            [PartyCharacterType.CatRogue] = LoadSprite($"{UI_COMBAT_DIR}/Team/Portrait_Nero.png"),
            [PartyCharacterType.CrimsonMage] = LoadSprite($"{UI_COMBAT_DIR}/Team/Portrait_Lumi.png")
        };

        Sprite icon1x = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/1x.png");
        Sprite icon2x = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/2x.png");
        Sprite iconPause = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/pause.png");

        Sprite itemHealthIcon = LoadSprite($"{ITEMS_ICONS_DIR}/Item_HealthPotion.png");
        Sprite itemSpIcon = LoadSprite($"{ITEMS_ICONS_DIR}/Item_SpElixir.png");
        Sprite itemAtkIcon = LoadSprite($"{ITEMS_ICONS_DIR}/Item_AtkBooster.png");

        Sprite bgCitySprite = LoadSprite($"{BACKGROUND_DIR}/BG_CityOverpass.jpeg");
        Sprite bgBioLabSprite = LoadSprite($"{BACKGROUND_DIR}/BG_BioLab.png");
        Sprite bgWastelandSprite = LoadSprite($"{BACKGROUND_DIR}/BG_WastelandJunkyard.png");

        Sprite comicBurstHit = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Hit.png");
        Sprite comicBurstCrit = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Crit.png");
        Sprite comicBurstSpecial = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Special.png");
        Sprite comicBurstHeal = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Heal.png");
        Sprite comicBurstDowned = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Downed.png");

        TMP_FontAsset novecentoFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);

        // Find Canvas
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("No Canvas found in scene! Please create a Canvas first.");
            return;
        }

        GameObject canvasObj = canvas.gameObject;

        // Find or create BattleUIController
        BattleUIController uiCtrl = FindFirstObjectByType<BattleUIController>();
        if (uiCtrl == null)
        {
            uiCtrl = canvasObj.AddComponent<BattleUIController>();
        }

        // Disable legacy overlapping UI elements if they still exist in the scene
        string[] legacyNames = { "Btn_ATK", "Btn_HEAL", "Btn_SKILL", "Btn_ITEMS", "ItemMenuPanel", "ItemDescPanel", "BossHP_Slider" };
        foreach (string legacyName in legacyNames)
        {
            Transform legacy = canvasObj.transform.Find(legacyName);
            if (legacy != null)
            {
                Undo.RecordObject(legacy.gameObject, "Disable Legacy UI");
                legacy.gameObject.SetActive(false);
            }
        }

        // ============================================================
        // 1. TOP BAR - Bossbar.png + larger TopBarIcons (1x/2x, pause)
        // ============================================================
        GameObject topBar = CreateOrFind(canvasObj, "TopBar");
        SetupRect(topBar, canvasObj,
            anchorMin: new Vector2(0, 1),
            anchorMax: new Vector2(1, 1),
            pivot: new Vector2(0.5f, 1),
            anchoredPos: new Vector2(0, -6),
            sizeDelta: new Vector2(0, 124));

        // Boss Name Panel - using Bossbar.png
        GameObject bossPanel = CreateOrFind(topBar, "BossNamePanel");
        Image bossPanelBg = GetOrAdd<Image>(bossPanel);
        bossPanelBg.sprite = bossBarSprite;
        bossPanelBg.color = bossBarSprite != null ? Color.white : new Color(0.09f, 0.1f, 0.13f, 0.92f);
        bossPanelBg.preserveAspect = true;
        SetupRect(bossPanel, topBar,
            anchorMin: new Vector2(0.19f, 0.14f),
            anchorMax: new Vector2(0.76f, 0.96f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        SetAspectFitter(bossPanel, 1874f / 168f);
        // Width from the anchors above, height from the art. (FitInParent ignored the anchors and stretched the bar
        // across the whole top strip, under the 1X and pause buttons.)
        bossPanel.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;

        GameObject bossNameObj = CreateOrFind(bossPanel, "BossNameText");
        TextMeshProUGUI bossNameTMP = GetOrAdd<TextMeshProUGUI>(bossNameObj);
        bossNameTMP.text = "EXPERIMENT 819";
        bossNameTMP.fontSize = 32;
        bossNameTMP.fontStyle = FontStyles.Bold;
        bossNameTMP.alignment = TextAlignmentOptions.Center;
        bossNameTMP.color = Color.white;
        if (novecentoFont != null) bossNameTMP.font = novecentoFont;
        SetupRect(bossNameObj, bossPanel,
            anchorMin: new Vector2(0.06f, 0.36f),
            anchorMax: new Vector2(0.82f, 0.94f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject bossHpTextObj = CreateOrFind(bossPanel, "BossHPText");
        TextMeshProUGUI bossHpTMP = GetOrAdd<TextMeshProUGUI>(bossHpTextObj);
        bossHpTMP.text = "100/100";
        bossHpTMP.fontSize = 19;
        bossHpTMP.alignment = TextAlignmentOptions.Right;
        bossHpTMP.color = Color.white;
        if (novecentoFont != null) bossHpTMP.font = novecentoFont;
        SetupRect(bossHpTextObj, bossPanel,
            anchorMin: new Vector2(0.74f, 0.36f),
            anchorMax: new Vector2(0.96f, 0.92f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject bossSliderObj = CreateOrFind(bossPanel, "BossHPSlider");
        Slider bossSlider = GetOrAdd<Slider>(bossSliderObj);
        Image bossSliderBg = GetOrAdd<Image>(bossSliderObj);
        bossSliderBg.sprite = null;
        bossSliderBg.type = Image.Type.Simple;
        bossSliderBg.color = new Color(0.85f, 0.85f, 0.88f, 1f);
        bossSliderBg.raycastTarget = false;
        SetupRect(bossSliderObj, bossPanel,
            anchorMin: new Vector2(0.04f, 0.19f),
            anchorMax: new Vector2(0.96f, 0.33f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject bossFillArea = CreateOrFind(bossSliderObj, "Fill Area");
        SetupRect(bossFillArea, bossSliderObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject bossFill = CreateOrFind(bossFillArea, "Fill");
        Image bossFillImg = GetOrAdd<Image>(bossFill);
        bossFillImg.sprite = null;
        bossFillImg.type = Image.Type.Simple; // CRITICAL: Filled type with null sprite ignores fillAmount!
        bossFillImg.color = new Color(0.78f, 0.16f, 0.18f, 1f);
        bossFillImg.raycastTarget = false;
        SetupRect(bossFill, bossFillArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        bossSlider.interactable = false;
        bossSlider.transition = Selectable.Transition.None;
        bossSlider.fillRect = bossFill.GetComponent<RectTransform>();
        bossSlider.handleRect = null;
        bossSlider.direction = Slider.Direction.LeftToRight;
        bossSlider.minValue = 0f;
        bossSlider.maxValue = 100f;
        bossSlider.value = 100f;

        // Time Controls (top-right using larger TopBarIcons)
        GameObject timeCtrl = CreateOrFind(topBar, "TimeControls");
        SetupRect(timeCtrl, topBar,
            anchorMin: new Vector2(0.80f, 0),
            anchorMax: new Vector2(0.985f, 1),
            pivot: new Vector2(1, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject btn2X = CreateSpriteButton(timeCtrl, "Btn_2X",
            new Vector2(0.01f, 0f), new Vector2(0.47f, 1.0f),
            icon1x != null ? icon1x : icon2x, "1X", novecentoFont);

        GameObject btnPauseObj = CreateSpriteButton(timeCtrl, "Btn_Pause",
            new Vector2(0.51f, 0f), new Vector2(0.99f, 1.0f),
            iconPause, "||", novecentoFont);

        GameObject timeLabelObj = CreateOrFind(timeCtrl, "TimeLabel");
        TextMeshProUGUI timeLabelTMP = GetOrAdd<TextMeshProUGUI>(timeLabelObj);
        timeLabelTMP.text = "TIME";
        timeLabelTMP.fontSize = 17;
        timeLabelTMP.fontStyle = FontStyles.Bold;
        timeLabelTMP.alignment = TextAlignmentOptions.Center;
        timeLabelTMP.color = Color.white;
        if (novecentoFont != null) timeLabelTMP.font = novecentoFont;
        SetupRect(timeLabelObj, timeCtrl,
            anchorMin: new Vector2(0.0f, 0.0f),
            anchorMax: new Vector2(0.48f, 0.22f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject pauseLabelObj = CreateOrFind(timeCtrl, "PauseLabel");
        TextMeshProUGUI pauseLabelTMP = GetOrAdd<TextMeshProUGUI>(pauseLabelObj);
        pauseLabelTMP.text = "PAUSE";
        pauseLabelTMP.fontSize = 17;
        pauseLabelTMP.fontStyle = FontStyles.Bold;
        pauseLabelTMP.alignment = TextAlignmentOptions.Center;
        pauseLabelTMP.color = Color.white;
        if (novecentoFont != null) pauseLabelTMP.font = novecentoFont;
        SetupRect(pauseLabelObj, timeCtrl,
            anchorMin: new Vector2(0.50f, 0.0f),
            anchorMax: new Vector2(0.98f, 0.22f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        // The 1x/2x and pause art already has TIME / PAUSE written under it, so these labels stay hidden.
        timeLabelObj.SetActive(false);
        pauseLabelObj.SetActive(false);

        // ============================================================
        // 2. BATTLE MENU ROOT - Modular Combat UI Assets
        // ============================================================
        GameObject menuRoot = CreateOrFind(canvasObj, "BattleMenuRoot");
        SetupRect(menuRoot, canvasObj,
            anchorMin: new Vector2(0.20f, 0.02f),
            anchorMax: new Vector2(0.80f, 0.24f),
            pivot: new Vector2(0.5f, 0),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        // --- MAIN MENU PANEL (mainButtons/Template.png + act/items/rest sprites) ---
        GameObject mainMenu = CreateOrFind(menuRoot, "MainMenuPanel");
        Image mainMenuBg = GetOrAdd<Image>(mainMenu);
        mainMenuBg.sprite = mainTemplate;
        mainMenuBg.color = Color.white;
        mainMenuBg.preserveAspect = true;
        SetupRect(mainMenu, menuRoot,
            anchorMin: new Vector2(0.05f, 0.04f),
            anchorMax: new Vector2(0.95f, 0.78f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        SetAspectFitter(mainMenu, 1716f / 304f);

        GameObject actBtnObj = CreateSpriteButton(mainMenu, "Btn_ACT_Main",
            new Vector2(0.16f, 0.30f), new Vector2(0.35f, 0.62f),
            mainAct, "ACT", novecentoFont);
        GameObject itemsBtnObj = CreateSpriteButton(mainMenu, "Btn_ITEMS_Main",
            new Vector2(0.38f, 0.36f), new Vector2(0.64f, 0.70f),
            mainItems, "ITEMS", novecentoFont);
        GameObject restBtnObj = CreateSpriteButton(mainMenu, "Btn_REST_Main",
            new Vector2(0.66f, 0.28f), new Vector2(0.88f, 0.60f),
            mainRest, "REST", novecentoFont);

        // --- ACT SUBMENU (ActButtons/Template.png + attack/special sprites) ---
        GameObject actSubMenu = CreateOrFind(menuRoot, "ActSubMenu");
        Image actSubBg = GetOrAdd<Image>(actSubMenu);
        actSubBg.sprite = actTemplate;
        actSubBg.color = Color.white;
        actSubBg.preserveAspect = true;
        SetupRect(actSubMenu, menuRoot,
            anchorMin: new Vector2(0.05f, 0.0f),
            anchorMax: new Vector2(0.95f, 0.84f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        SetAspectFitter(actSubMenu, 1716f / 367f);
        actSubMenu.SetActive(false);

        GameObject actBackObj = CreateTextBackButton(actSubMenu, "Btn_ACT_Back",
            new Vector2(0.02f, -0.02f), new Vector2(0.20f, 0.18f), novecentoFont, actTemplate == null);

        // attack.png (754x713) & special.png (940x714) overlay directly onto right side of ActButtons/Template.png
        GameObject atkBtnObj = CreateSpriteButton(actSubMenu, "Btn_ATTACK",
            new Vector2(0.46f, -0.12f), new Vector2(0.98f, 1.42f),
            actAttack, "ATTACK", novecentoFont, useAlphaHitTest: true);
        GameObject specBtnObj = CreateSpriteButton(actSubMenu, "Btn_SPECIAL",
            new Vector2(0.43f, -0.40f), new Vector2(1.03f, 1.04f),
            actSpecial, "SPECIAL", novecentoFont, useAlphaHitTest: true);

        Transform oldActLabel = actSubMenu.transform.Find("ActLabel");
        if (oldActLabel != null) oldActLabel.gameObject.SetActive(false);

        // --- ITEMS SUBMENU (ItemsButtons/Template.png + itemBox.png + Scrollable parts) ---
        GameObject itemsSubMenu = CreateOrFind(menuRoot, "ItemsSubMenu");
        Image itemsContainerImg = itemsSubMenu.GetComponent<Image>();
        if (itemsContainerImg != null)
            itemsContainerImg.color = new Color(0, 0, 0, 0);
        RemoveAspectFitter(itemsSubMenu);
        SetupRect(itemsSubMenu, menuRoot,
            anchorMin: new Vector2(-0.04f, 0.0f),
            anchorMax: new Vector2(1.18f, 0.92f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        itemsSubMenu.SetActive(false);

        GameObject itemsBannerObj = CreateOrFind(itemsSubMenu, "ItemsBanner");
        Image itemsBannerImg = GetOrAdd<Image>(itemsBannerObj);
        itemsBannerImg.sprite = itemsTemplate;
        itemsBannerImg.color = Color.white;
        itemsBannerImg.preserveAspect = true;
        SetupRect(itemsBannerObj, itemsSubMenu,
            anchorMin: new Vector2(0.08f, 0.02f),
            anchorMax: new Vector2(0.72f, 0.80f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        SetAspectFitter(itemsBannerObj, 1716f / 367f);

        GameObject itemsBackObj = CreateTextBackButton(itemsBannerObj, "Btn_ITEMS_Back",
            new Vector2(0.02f, -0.02f), new Vector2(0.22f, 0.18f), novecentoFont, itemsTemplate == null);

        foreach (string oldChild in new[] { "ItemsLabel", "ItemSlot_1", "ItemSlot_2", "ItemSlot_3", "ItemNameLabel", "Btn_ITEMS_Back" })
        {
            Transform oldT = itemsSubMenu.transform.Find(oldChild);
            if (oldT != null && oldT.parent == itemsSubMenu.transform)
                oldT.gameObject.SetActive(false);
        }

        // Right itemBox diamond popup (744x260) + Scrollable pieces
        GameObject itemsPopupObj = CreateOrFind(itemsSubMenu, "ItemsSelectorPopup");
        Image itemsPopupImg = GetOrAdd<Image>(itemsPopupObj);
        itemsPopupImg.sprite = itemsBoxSprite;
        itemsPopupImg.color = Color.white;
        itemsPopupImg.preserveAspect = true;
        SetupRect(itemsPopupObj, itemsSubMenu,
            anchorMin: new Vector2(0.72f, 0.04f),
            anchorMax: new Vector2(1.02f, 0.78f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        SetAspectFitter(itemsPopupObj, 744f / 260f);

        GameObject selectArrowObj = CreateOrFind(itemsPopupObj, "SelectArrow");
        Image selectArrowImg = GetOrAdd<Image>(selectArrowObj);
        selectArrowImg.sprite = itemSelectPointer;
        selectArrowImg.color = Color.white;
        selectArrowImg.preserveAspect = true;
        selectArrowImg.raycastTarget = false;
        SetupRect(selectArrowObj, itemsPopupObj,
            anchorMin: new Vector2(0.50f, 0.86f),
            anchorMax: new Vector2(0.60f, 1.08f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject prevItemBtn = CreateSpriteButton(itemsPopupObj, "Btn_ItemPrev",
            new Vector2(0.18f, 0.36f), new Vector2(0.25f, 0.64f),
            itemArrowLeft, "<", novecentoFont);
        GameObject slot1Btn = CreateSpriteButton(itemsPopupObj, "ItemSlot_1",
            new Vector2(0.28f, 0.30f), new Vector2(0.41f, 0.70f),
            itemSlotLeft, "", novecentoFont);
        GameObject slot2Btn = CreateSpriteButton(itemsPopupObj, "ItemSlot_2",
            new Vector2(0.44f, 0.18f), new Vector2(0.66f, 0.82f),
            itemSlotCenter, "", novecentoFont);
        GameObject slot3Btn = CreateSpriteButton(itemsPopupObj, "ItemSlot_3",
            new Vector2(0.69f, 0.30f), new Vector2(0.82f, 0.70f),
            itemSlotRight, "", novecentoFont);
        GameObject nextItemBtn = CreateSpriteButton(itemsPopupObj, "Btn_ItemNext",
            new Vector2(0.85f, 0.36f), new Vector2(0.92f, 0.64f),
            itemArrowRight, ">", novecentoFont);

        Image slot1Icon = CreateSlotIconImage(slot1Btn, itemAtkIcon, new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f), 0.72f);
        Image slot2Icon = CreateSlotIconImage(slot2Btn, itemHealthIcon, new Vector2(0.18f, 0.18f), new Vector2(0.90f, 0.90f), 1.0f);
        Image slot3Icon = CreateSlotIconImage(slot3Btn, itemSpIcon, new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f), 0.72f);

        GameObject nameLabel = CreateOrFind(itemsPopupObj, "ItemNameLabel");
        TextMeshProUGUI nameLabelTMP = GetOrAdd<TextMeshProUGUI>(nameLabel);
        nameLabelTMP.text = "NAME";
        nameLabelTMP.fontSize = 16;
        nameLabelTMP.fontStyle = FontStyles.Bold;
        nameLabelTMP.alignment = TextAlignmentOptions.Center;
        nameLabelTMP.color = Color.white;
        if (novecentoFont != null) nameLabelTMP.font = novecentoFont;
        SetupRect(nameLabel, itemsPopupObj,
            anchorMin: new Vector2(0.14f, -0.22f),
            anchorMax: new Vector2(0.94f, 0.10f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        // --- REST SUBMENU (RestButtons/Template.png + rest.png / restClicked.png) ---
        GameObject restSubMenu = CreateOrFind(menuRoot, "RestSubMenu");
        Image restSubBg = GetOrAdd<Image>(restSubMenu);
        restSubBg.sprite = restTemplate;
        restSubBg.color = Color.white;
        restSubBg.preserveAspect = true;
        SetupRect(restSubMenu, menuRoot,
            anchorMin: new Vector2(0.05f, 0.0f),
            anchorMax: new Vector2(0.95f, 0.84f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        SetAspectFitter(restSubMenu, 1716f / 367f);
        restSubMenu.SetActive(false);

        GameObject restBackObj = CreateTextBackButton(restSubMenu, "Btn_REST_Back",
            new Vector2(0.02f, -0.02f), new Vector2(0.20f, 0.18f), novecentoFont, restTemplate == null);

        GameObject restConfirmObj = CreateSpriteButton(restSubMenu, "Btn_REST_Confirm",
            new Vector2(0.54f, 0.30f), new Vector2(0.86f, 0.72f),
            restNormal, "REST", novecentoFont);

        Transform oldAreYouSure = restSubMenu.transform.Find("AreYouSureText");
        if (oldAreYouSure != null) oldAreYouSure.gameObject.SetActive(false);

        // ============================================================
        // 3. WIRE UP BattleUIController REFERENCES + PARTY HUD
        // ============================================================
        uiCtrl.mainMenuPanel = mainMenu;
        uiCtrl.btnAct = actBtnObj.GetComponent<Button>();
        uiCtrl.btnActImage = actBtnObj.GetComponent<Image>();
        uiCtrl.actNormalSprite = mainAct;
        uiCtrl.actHoverSprite = mainActHover;

        uiCtrl.btnItems = itemsBtnObj.GetComponent<Button>();
        uiCtrl.btnItemsImage = itemsBtnObj.GetComponent<Image>();
        uiCtrl.itemsNormalSprite = mainItems;
        uiCtrl.itemsHoverSprite = mainItemsHover;

        uiCtrl.btnRest = restBtnObj.GetComponent<Button>();
        uiCtrl.btnRestImage = restBtnObj.GetComponent<Image>();
        uiCtrl.restMainNormalSprite = mainRest;
        uiCtrl.restMainHoverSprite = mainRestHover;

        uiCtrl.actSubMenuPanel = actSubMenu;
        uiCtrl.btnAttack = atkBtnObj.GetComponent<Button>();
        uiCtrl.btnAttackImage = atkBtnObj.GetComponent<Image>();
        uiCtrl.attackNormalSprite = actAttack;
        uiCtrl.attackSelectedSprite = actAttackSel;

        uiCtrl.btnSpecial = specBtnObj.GetComponent<Button>();
        uiCtrl.btnSpecialImage = specBtnObj.GetComponent<Image>();
        uiCtrl.specialNormalSprite = actSpecial;
        uiCtrl.specialSelectedSprite = actSpecialSel;

        uiCtrl.btnActBack = actBackObj.GetComponent<Button>();

        uiCtrl.itemsSubMenuPanel = itemsSubMenu;
        uiCtrl.btnItemsBack = itemsBackObj.GetComponent<Button>();
        uiCtrl.btnItemPrev = prevItemBtn.GetComponent<Button>();
        uiCtrl.btnItemNext = nextItemBtn.GetComponent<Button>();
        uiCtrl.itemSlotButtons = new List<Button>
        {
            slot1Btn.GetComponent<Button>(),
            slot2Btn.GetComponent<Button>(),
            slot3Btn.GetComponent<Button>()
        };
        uiCtrl.itemSlotIconImages = new List<Image>
        {
            slot1Icon,
            slot2Icon,
            slot3Icon
        };
        uiCtrl.itemNameText = nameLabelTMP;

        uiCtrl.restSubMenuPanel = restSubMenu;
        uiCtrl.btnRestConfirm = restConfirmObj.GetComponent<Button>();
        uiCtrl.btnRestConfirmImage = restConfirmObj.GetComponent<Image>();
        uiCtrl.restConfirmNormalSprite = restNormal;
        uiCtrl.restConfirmHoverSprite = restClicked;
        uiCtrl.btnRestBack = restBackObj.GetComponent<Button>();

        uiCtrl.bossNameText = bossNameTMP;
        uiCtrl.bossHpText = bossHpTMP;
        uiCtrl.bossHpSlider = bossSlider;

        uiCtrl.btnTimeScale = btn2X.GetComponent<Button>();
        uiCtrl.timeScaleImage = btn2X.GetComponent<Image>();
        uiCtrl.timeScale1xSprite = icon1x;
        uiCtrl.timeScale2xSprite = icon2x;
        uiCtrl.btnPause = btnPauseObj.GetComponent<Button>();
        uiCtrl.timeScaleText = btn2X.GetComponentInChildren<TextMeshProUGUI>(true);
        uiCtrl.timeLabelText = timeLabelTMP;
        uiCtrl.pauseLabelText = pauseLabelTMP;

        // Upgrade PartyHUD with Team assets (teamBG, bgStatus, hp, mn, nameUnderline, X_Dead),
        // reset PartyHUD tilt to 0 so pre-tilted Team sprites align cleanly, make HP/SP bars longer & bigger,
        // and sync per-character portrait icons & names dynamically.
        uiCtrl.partyCardButtons = new List<Button>();
        GameObject[] deadOverlays = new GameObject[3];
        Slider[] cardHpSliders = new Slider[3];
        Slider[] cardSpSliders = new Slider[3];
        TextMeshProUGUI[] cardHpTexts = new TextMeshProUGUI[3];
        TextMeshProUGUI[] cardSpTexts = new TextMeshProUGUI[3];
        Image[] cardPortraits = new Image[3];
        TextMeshProUGUI[] cardNameTexts = new TextMeshProUGUI[3];

        Transform partyHud = canvasObj.transform.Find("PartyHUD");
        if (partyHud != null)
        {
            RectTransform hudRt = partyHud.GetComponent<RectTransform>();
            if (hudRt != null)
            {
                hudRt.anchorMin = new Vector2(0f, 0.5f);
                hudRt.anchorMax = new Vector2(0f, 0.5f);
                hudRt.pivot = new Vector2(0f, 0.5f);
                hudRt.anchoredPosition = new Vector2(20f, 16f);
                hudRt.sizeDelta = new Vector2(480f, 740f);
                hudRt.localEulerAngles = Vector3.zero;
            }

            GameObject teamBgObj = CreateOrFind(partyHud.gameObject, "TeamBG");
            Image teamBgImg = GetOrAdd<Image>(teamBgObj);
            teamBgImg.sprite = teamBgSprite;
            teamBgImg.color = Color.white;
            teamBgImg.preserveAspect = true;
            teamBgImg.raycastTarget = false;
            teamBgObj.transform.SetAsFirstSibling();
            RectTransform teamBgRt = SetupRect(teamBgObj, partyHud.gameObject,
                anchorMin: new Vector2(0.0f, 0.01f),
                anchorMax: new Vector2(0.43f, 0.99f),
                pivot: new Vector2(0.5f, 0.5f),
                anchoredPos: new Vector2(6f, 0f),
                sizeDelta: Vector2.zero);
            teamBgRt.localEulerAngles = Vector3.zero;

            string[] cardNames = { "Card_Ally1", "Card_Ally2", "Card_Ally3" };
            float[] cardYPositions = { 190f, 0f, -190f };

            for (int i = 0; i < cardNames.Length; i++)
            {
                Transform cardT = partyHud.Find(cardNames[i]);
                if (cardT == null) continue;

                RectTransform cardRt = cardT.GetComponent<RectTransform>();
                if (cardRt != null)
                {
                    cardRt.anchorMin = new Vector2(0.5f, 0.5f);
                    cardRt.anchorMax = new Vector2(0.5f, 0.5f);
                    cardRt.pivot = new Vector2(0.5f, 0.5f);
                    cardRt.anchoredPosition = new Vector2(16f, cardYPositions[i]);
                    cardRt.sizeDelta = new Vector2(440f, 185f);
                    cardRt.localEulerAngles = Vector3.zero;
                }

                Image cardImg = cardT.GetComponent<Image>();
                if (cardImg == null)
                {
                    cardImg = cardT.gameObject.AddComponent<Image>();
                    cardImg.color = new Color(1f, 1f, 1f, 0f);
                }
                cardImg.raycastTarget = true;
                Button cardBtn = GetOrAdd<Button>(cardT.gameObject);
                cardBtn.targetGraphic = cardImg;
                cardBtn.transition = Selectable.Transition.None;
                uiCtrl.partyCardButtons.Add(cardBtn);

                // Angled character portrait (dynamically updated by PartyCharacterAnimator)
                Transform portraitT = cardT.Find("Portrait");
                if (portraitT != null)
                {
                    Image pImg = portraitT.GetComponent<Image>();
                    Sprite desiredPortrait = teamPortraitDefault != null ? teamPortraitDefault : teamChaSample;
                    if (pImg != null && desiredPortrait != null && (pImg.sprite == null || pImg.sprite.name == "Cha"))
                    {
                        pImg.sprite = desiredPortrait;
                    }
                    if (pImg != null)
                    {
                        pImg.preserveAspect = true;
                        pImg.raycastTarget = false;
                        cardPortraits[i] = pImg;
                    }
                    RectTransform prt = portraitT.GetComponent<RectTransform>();
                    if (prt != null)
                    {
                        prt.anchorMin = new Vector2(0.5f, 0.5f);
                        prt.anchorMax = new Vector2(0.5f, 0.5f);
                        prt.pivot = new Vector2(0.5f, 0.5f);
                        prt.anchoredPosition = new Vector2(-86f, 20f);
                        prt.sizeDelta = new Vector2(176f, 124f);
                        prt.localEulerAngles = Vector3.zero;
                    }
                }

                // Character name + Team/nameUnderline.png
                GameObject nameObj = CreateOrFind(cardT.gameObject, "NameText");
                TextMeshProUGUI nameTMP = GetOrAdd<TextMeshProUGUI>(nameObj);
                nameTMP.text = "ALLY";
                nameTMP.fontSize = 19;
                nameTMP.fontStyle = FontStyles.Bold;
                nameTMP.alignment = TextAlignmentOptions.Left;
                nameTMP.color = Color.white;
                nameTMP.raycastTarget = false;
                if (novecentoFont != null) nameTMP.font = novecentoFont;
                RectTransform nameRt = SetupRect(nameObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(88f, 39f),
                    sizeDelta: new Vector2(150f, 26f));
                nameRt.localEulerAngles = new Vector3(0f, 0f, 8.0f);
                cardNameTexts[i] = nameTMP;

                GameObject underlineObj = CreateOrFind(cardT.gameObject, "NameUnderline");
                Image underlineImg = GetOrAdd<Image>(underlineObj);
                underlineImg.sprite = teamNameUnderline;
                underlineImg.color = teamNameUnderline != null ? Color.white : new Color(1f, 1f, 1f, 0.9f);
                underlineImg.preserveAspect = true;
                underlineImg.raycastTarget = false;
                RectTransform ulRt = SetupRect(underlineObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(76f, 24f),
                    sizeDelta: new Vector2(130f, 23f));
                ulRt.localEulerAngles = Vector3.zero;

                // Tilted StatusBar backing (Team/bgStatus.png at uniform 0.90x scale matching statusbarExample.png)
                GameObject sbBgObj = CreateOrFind(cardT.gameObject, "StatusBarBG");
                Image sbBgImg = GetOrAdd<Image>(sbBgObj);
                Sprite statusBgSprite = teamBgStatus != null ? teamBgStatus : teamStatusBar;
                sbBgImg.sprite = statusBgSprite;
                sbBgImg.color = statusBgSprite != null ? Color.white : new Color(0.12f, 0.12f, 0.15f, 0.92f);
                sbBgImg.preserveAspect = true;
                sbBgImg.raycastTarget = false;
                RectTransform sbBgRt = SetupRect(sbBgObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(68f, -34f),
                    sizeDelta: new Vector2(233f, 82f));
                sbBgRt.localEulerAngles = Vector3.zero;
                sbBgObj.transform.SetAsLastSibling();

                // TOP BAR: Longer, bigger HP Slider (bright red, on top of SP bar)
                Transform hpSliderT = cardT.Find("HP_Slider");
                if (hpSliderT != null)
                {
                    Slider hpSlider = ConfigureCardSlider(
                        hpSliderT.gameObject,
                        new Vector2(67.1f, -24.5f),
                        new Vector2(282f, 11.5f),
                        7.93f,
                        new Color(0.93f, 0.16f, 0.20f, 1f));
                    hpSliderT.SetAsLastSibling();
                    cardHpSliders[i] = hpSlider;
                }

                // Crisp pill border overlay for HP (Team/hp.png at 0.90x scale, pre-tilted)
                GameObject hpFrameObj = CreateOrFind(cardT.gameObject, "HP_Frame");
                Image hpFrameImg = GetOrAdd<Image>(hpFrameObj);
                hpFrameImg.sprite = teamHpFrame;
                hpFrameImg.color = teamHpFrame != null ? Color.white : new Color(1f, 1f, 1f, 0f);
                hpFrameImg.preserveAspect = true;
                hpFrameImg.raycastTarget = false;
                RectTransform hpFrameRt = SetupRect(hpFrameObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(67.1f, -24.5f),
                    sizeDelta: new Vector2(297f, 58.5f));
                hpFrameRt.localEulerAngles = Vector3.zero;
                hpFrameObj.transform.SetAsLastSibling();

                // BOTTOM BAR: SP/MN Slider (bright blue, below HP bar)
                Transform spSliderT = cardT.Find("SP_Slider");
                if (spSliderT != null)
                {
                    Slider spSlider = ConfigureCardSlider(
                        spSliderT.gameObject,
                        new Vector2(19.0f, -51.5f),
                        new Vector2(186f, 10.5f),
                        7.85f,
                        new Color(0.12f, 0.66f, 1f, 1f));
                    spSliderT.SetAsLastSibling();
                    cardSpSliders[i] = spSlider;
                }

                // Crisp pill border overlay for SP/MN (Team/mn.png at 0.90x scale, pre-tilted)
                GameObject spFrameObj = CreateOrFind(cardT.gameObject, "SP_Frame");
                Image spFrameImg = GetOrAdd<Image>(spFrameObj);
                spFrameImg.sprite = teamMnFrame;
                spFrameImg.color = teamMnFrame != null ? Color.white : new Color(1f, 1f, 1f, 0f);
                spFrameImg.preserveAspect = true;
                spFrameImg.raycastTarget = false;
                RectTransform spFrameRt = SetupRect(spFrameObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(19.0f, -51.5f),
                    sizeDelta: new Vector2(199f, 44f));
                spFrameRt.localEulerAngles = Vector3.zero;
                spFrameObj.transform.SetAsLastSibling();

                // Dynamic HP remaining text (top, e.g. "100/100") aligned to left tip of HP bar
                GameObject hpTextObj = CreateOrFind(cardT.gameObject, "HP_Text");
                TextMeshProUGUI hpTMP = GetOrAdd<TextMeshProUGUI>(hpTextObj);
                hpTMP.text = "100/100";
                hpTMP.fontSize = 16;
                hpTMP.fontStyle = FontStyles.Bold;
                hpTMP.alignment = TextAlignmentOptions.Right;
                hpTMP.color = Color.white;
                hpTMP.raycastTarget = false;
                if (novecentoFont != null) hpTMP.font = novecentoFont;
                RectTransform hpTxtRt = SetupRect(hpTextObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(-122f, -44f),
                    sizeDelta: new Vector2(84f, 22f));
                hpTxtRt.localEulerAngles = Vector3.zero;
                hpTextObj.transform.SetAsLastSibling();
                cardHpTexts[i] = hpTMP;

                // Dynamic SP remaining text (bottom, e.g. "50/50") aligned to left tip of SP bar
                GameObject spTextObj = CreateOrFind(cardT.gameObject, "SP_Text");
                TextMeshProUGUI spTMP = GetOrAdd<TextMeshProUGUI>(spTextObj);
                spTMP.text = "50/50";
                spTMP.fontSize = 15;
                spTMP.fontStyle = FontStyles.Bold;
                spTMP.alignment = TextAlignmentOptions.Right;
                spTMP.color = new Color(0.75f, 0.92f, 1f, 1f);
                spTMP.raycastTarget = false;
                if (novecentoFont != null) spTMP.font = novecentoFont;
                RectTransform spTxtRt = SetupRect(spTextObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(-122f, -64f),
                    sizeDelta: new Vector2(84f, 22f));
                spTxtRt.localEulerAngles = Vector3.zero;
                spTextObj.transform.SetAsLastSibling();
                cardSpTexts[i] = spTMP;

                // DeadCross (Team/X_Dead.png) overlay over portrait
                GameObject deadCrossObj = CreateOrFind(cardT.gameObject, "DeadCross");
                Image deadCrossImg = GetOrAdd<Image>(deadCrossObj);
                deadCrossImg.sprite = teamDeadCross;
                deadCrossImg.color = Color.white;
                deadCrossImg.preserveAspect = true;
                deadCrossImg.raycastTarget = false;
                RectTransform dcRt = SetupRect(deadCrossObj, cardT.gameObject,
                    anchorMin: new Vector2(0.06f, 0.22f),
                    anchorMax: new Vector2(0.52f, 0.94f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: Vector2.zero,
                    sizeDelta: Vector2.zero);
                dcRt.localEulerAngles = Vector3.zero;
                deadCrossObj.transform.SetAsLastSibling();
                deadCrossObj.SetActive(false);
                deadOverlays[i] = deadCrossObj;
            }
        }

        // ============================================================
        // 4. PARTY INDICATORS, ANIMATORS + COLLIDERS, AND BOSS ANIMATOR SETUP
        // ============================================================
        PartyCharacterType[] defaultPartyTypes =
        {
            PartyCharacterType.ShadowReaper,   // Raven
            PartyCharacterType.SilverStriker,  // Yves
            PartyCharacterType.CrimsonMage     // Lumi
        };

        // Staggered battle formation matching the reference combat layout (clear of the longer Team HUD bars)
        Vector3[] partyFormationPositions =
        {
            new Vector3(-3.6f, -0.10f, 0f),
            new Vector3(-1.4f,  0.55f, 0f),
            new Vector3(-2.4f, -1.55f, 0f)
        };

        // ============================================================
        // 4B. BATTLE BACKGROUND, AUDIO SFX & COMIC VFX SETUP
        // ============================================================
        BattleBackgroundController bgCtrl = ConfigureBattleBackground(bgCitySprite, bgBioLabSprite, bgWastelandSprite);

        GameObject comicLayerObj = CreateOrFind(canvasObj, "ComicPopupLayer");
        RectTransform comicLayerRt = SetupRect(comicLayerObj, canvasObj,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        comicLayerObj.transform.SetAsLastSibling();

        BattleManager bm = FindFirstObjectByType<BattleManager>();
        if (bm != null)
        {
            uiCtrl.battleManager = bm;
            bm.uiController = uiCtrl;
            bm.bossHpSlider = bossSlider;
            bm.backgroundController = bgCtrl;

            BattleSFXController sfxCtrl = ConfigureBattleSFX(bm.gameObject);
            BattleComicVFX comicVfx = ConfigureBattleComicVFX(
                bm.gameObject, canvas, comicLayerRt, novecentoFont,
                comicBurstHit, comicBurstCrit, comicBurstSpecial, comicBurstHeal, comicBurstDowned);
            bm.sfxController = sfxCtrl;
            bm.comicVfx = comicVfx;

            if (bm.healthPotion != null && itemHealthIcon != null) bm.healthPotion.icon = itemHealthIcon;
            if (bm.spElixir != null && itemSpIcon != null) bm.spElixir.icon = itemSpIcon;
            if (bm.atkBooster != null && itemAtkIcon != null) bm.atkBooster.icon = itemAtkIcon;

            if (bm.partyMembers != null)
            {
                for (int i = 0; i < bm.partyMembers.Count; i++)
                {
                    if (bm.partyMembers[i] != null)
                    {
                        PartyCharacterType defaultType = defaultPartyTypes[i % defaultPartyTypes.Length];
                        ConfigurePartyMember(
                            bm.partyMembers[i].gameObject,
                            selectedSprite,
                            downedSprite,
                            i < deadOverlays.Length ? deadOverlays[i] : null,
                            i < cardHpSliders.Length ? cardHpSliders[i] : null,
                            i < cardSpSliders.Length ? cardSpSliders[i] : null,
                            i < cardHpTexts.Length ? cardHpTexts[i] : null,
                            i < cardSpTexts.Length ? cardSpTexts[i] : null,
                            i < cardPortraits.Length ? cardPortraits[i] : null,
                            i < cardNameTexts.Length ? cardNameTexts[i] : null,
                            partyControllers,
                            partyPortraits,
                            defaultType,
                            partyFormationPositions[i % partyFormationPositions.Length]);
                    }
                }
            }

            if (bm.bossUnit != null)
            {
                ConfigureBoss(bm.bossUnit.gameObject, bossControllers, bossNameTMP);
                bm.bossAnimator = bm.bossUnit.GetComponent<BossAnimator>();
                if (bgCtrl != null && bm.bossAnimator != null)
                    bgCtrl.ApplyForBoss(bm.bossAnimator.activeBoss);
            }

            EditorUtility.SetDirty(bm);
        }

        string[] allyNames = { "Ally_1", "Ally_2", "Ally_3" };
        for (int i = 0; i < allyNames.Length; i++)
        {
            GameObject allyObj = GameObject.Find(allyNames[i]);
            if (allyObj != null)
            {
                ConfigurePartyMember(
                    allyObj,
                    selectedSprite,
                    downedSprite,
                    deadOverlays[i],
                    cardHpSliders[i],
                    cardSpSliders[i],
                    cardHpTexts[i],
                    cardSpTexts[i],
                    cardPortraits[i],
                    cardNameTexts[i],
                    partyControllers,
                    partyPortraits,
                    defaultPartyTypes[i],
                    partyFormationPositions[i]);
            }
        }

        // ============================================================
        // 5. WIN / LOSE SCREENS
        // The pause screen is the game's shared one now (SharedGameHUD, put in the scene by
        // Lazulite > Use Shared Pause in Battle, 17 Dec), so the old battle pause is removed if it's still here.
        // ============================================================
        Transform oldPause = canvasObj.transform.Find("PauseScreenPanel");
        if (oldPause != null) Object.DestroyImmediate(oldPause.gameObject);

        BuildResultScreen(
            canvasObj,
            "WinScreenPanel",
            "VICTORY",
            "BOSS DEFEATED!",
            new Color(0.04f, 0.53f, 0.94f, 1f),
            "Btn_NextStage", "NEXT STAGE",
            "Btn_WinBackToMenu", "BACK TO MENU",
            novecentoFont,
            out GameObject winPanel,
            out TextMeshProUGUI winSubTmp,
            out Button nextStageBtn,
            out Button winMenuBtn);

        BuildResultScreen(
            canvasObj,
            "LoseScreenPanel",
            "DEFEAT",
            "ALL PARTY MEMBERS DOWNED",
            new Color(0.85f, 0.17f, 0.22f, 1f),
            "Btn_Restart", "RESTART",
            "Btn_LoseBackToMenu", "BACK TO MENU",
            novecentoFont,
            out GameObject losePanel,
            out TextMeshProUGUI loseSubTmp,
            out Button restartBtn,
            out Button loseMenuBtn);

        uiCtrl.winScreenPanel = winPanel;
        uiCtrl.winSubtitleText = winSubTmp;
        uiCtrl.btnNextStage = nextStageBtn;
        uiCtrl.btnWinBackToMenu = winMenuBtn;

        uiCtrl.loseScreenPanel = losePanel;
        uiCtrl.loseSubtitleText = loseSubTmp;
        uiCtrl.btnRestart = restartBtn;
        uiCtrl.btnLoseBackToMenu = loseMenuBtn;

        EditorPrefs.SetInt(PrefKey, SETUP_VERSION);
        EditorUtility.SetDirty(uiCtrl);
        EditorUtility.SetDirty(canvasObj);
        Debug.Log("Battle UI, Party HUD (longer HP/SP bars & dynamic portraits), Boss placement and Win/Lose Screens updated!");
    }

    static void BuildResultScreen(
        GameObject canvasObj,
        string panelName,
        string titleText,
        string subtitleDefault,
        Color accentColor,
        string primaryBtnName, string primaryBtnLabel,
        string secondaryBtnName, string secondaryBtnLabel,
        TMP_FontAsset font,
        out GameObject panelObj,
        out TextMeshProUGUI subtitleTMP,
        out Button primaryButton,
        out Button secondaryButton)
    {
        panelObj = CreateOrFind(canvasObj, panelName);
        Image backdropImg = GetOrAdd<Image>(panelObj);
        backdropImg.sprite = null;
        backdropImg.color = new Color(0.03f, 0.05f, 0.09f, 0.80f);
        backdropImg.raycastTarget = true;
        SetupRect(panelObj, canvasObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        panelObj.transform.SetAsLastSibling();

        GameObject cardObj = CreateOrFind(panelObj, "Card");
        Image cardImg = GetOrAdd<Image>(cardObj);
        cardImg.sprite = null;
        cardImg.color = new Color(0.08f, 0.10f, 0.15f, 0.96f);
        SetupRect(cardObj, panelObj,
            anchorMin: new Vector2(0.28f, 0.28f),
            anchorMax: new Vector2(0.72f, 0.72f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject accentBar = CreateOrFind(cardObj, "AccentBar");
        Image accentImg = GetOrAdd<Image>(accentBar);
        accentImg.color = accentColor;
        accentImg.raycastTarget = false;
        SetupRect(accentBar, cardObj,
            anchorMin: new Vector2(0f, 0.92f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(0.5f, 1f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject titleObj = CreateOrFind(cardObj, "TitleText");
        TextMeshProUGUI titleTMP = GetOrAdd<TextMeshProUGUI>(titleObj);
        titleTMP.text = titleText;
        titleTMP.fontSize = 50;
        titleTMP.fontStyle = FontStyles.Bold | FontStyles.Italic;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color = Color.white;
        titleTMP.raycastTarget = false;
        if (font != null) titleTMP.font = font;
        SetupRect(titleObj, cardObj,
            anchorMin: new Vector2(0.06f, 0.56f),
            anchorMax: new Vector2(0.94f, 0.88f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject subObj = CreateOrFind(cardObj, "SubtitleText");
        subtitleTMP = GetOrAdd<TextMeshProUGUI>(subObj);
        subtitleTMP.text = subtitleDefault;
        subtitleTMP.fontSize = 18;
        subtitleTMP.fontStyle = FontStyles.Bold;
        subtitleTMP.alignment = TextAlignmentOptions.Center;
        subtitleTMP.color = new Color(0.78f, 0.86f, 0.96f, 1f);
        subtitleTMP.raycastTarget = false;
        if (font != null) subtitleTMP.font = font;
        SetupRect(subObj, cardObj,
            anchorMin: new Vector2(0.06f, 0.40f),
            anchorMax: new Vector2(0.94f, 0.56f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject pBtnObj = CreateStyledActionButton(cardObj, primaryBtnName, primaryBtnLabel,
            new Vector2(0.08f, 0.12f), new Vector2(0.47f, 0.34f),
            new Color(0.04f, 0.53f, 0.94f, 1f), font);

        GameObject sBtnObj = CreateStyledActionButton(cardObj, secondaryBtnName, secondaryBtnLabel,
            new Vector2(0.53f, 0.12f), new Vector2(0.92f, 0.34f),
            new Color(0.18f, 0.22f, 0.30f, 1f), font);

        primaryButton = pBtnObj.GetComponent<Button>();
        secondaryButton = sBtnObj.GetComponent<Button>();

        panelObj.SetActive(false);
    }

    static GameObject CreateStyledActionButton(GameObject parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Color bgColor, TMP_FontAsset font)
    {
        GameObject btnObj = CreateOrFind(parent, name);
        Image img = GetOrAdd<Image>(btnObj);
        img.sprite = null;
        img.color = bgColor;
        img.raycastTarget = true;

        Button btn = GetOrAdd<Button>(btnObj);
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        btn.colors = cb;

        SetupRect(btnObj, parent, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject textObj = CreateOrFind(btnObj, "Text");
        textObj.SetActive(true);
        TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(textObj);
        tmp.text = label;
        tmp.fontSize = 20;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        SetupRect(textObj, btnObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        return btnObj;
    }

    // ============================================================
    // PARTY CHARACTER ANIMATION BUILDER (ALL 4 PLAYABLE CHARACTERS)
    // ============================================================

    static Dictionary<PartyCharacterType, RuntimeAnimatorController> BuildAllPartyAnimators()
    {
        if (!AssetDatabase.IsValidFolder(FRIENDLY_ANIMATORS_DIR))
        {
            AssetDatabase.CreateFolder(FRIENDLY_DIR, "Animators");
        }

        var result = new Dictionary<PartyCharacterType, RuntimeAnimatorController>();

        result[PartyCharacterType.ShadowReaper] = BuildPartyCharacterController(
            "ShadowReaper", 4, 7, 7, 7, 3, 6);
        result[PartyCharacterType.SilverStriker] = BuildPartyCharacterController(
            "SilverStriker", 4, 7, 7, 6, 2, 5);
        result[PartyCharacterType.CatRogue] = BuildPartyCharacterController(
            "CatRogue", 4, 7, 7, 6, 2, 4);
        result[PartyCharacterType.CrimsonMage] = BuildPartyCharacterController(
            "CrimsonMage", 4, 7, 7, 5, 2, 6);

        AssetDatabase.SaveAssets();
        return result;
    }

    static RuntimeAnimatorController BuildPartyCharacterController(
        string charKey, int idleCount, int walkCount, int atkCount, int specCount, int hurtCount, int downedCount)
    {
        string ctrlPath = $"{FRIENDLY_ANIMATORS_DIR}/{charKey}.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            AssetDatabase.DeleteAsset(ctrlPath);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Special", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("IsDowned", AnimatorControllerParameterType.Bool);

        Sprite[] idleFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Idle", idleCount);
        Sprite[] walkFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Walk", walkCount);
        Sprite[] atkFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Attack", atkCount);
        Sprite[] specFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Special", specCount);
        Sprite[] hurtFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Hurt", hurtCount);
        Sprite[] downedFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Downed", downedCount);

        if (walkFrames.Length > 0)
            CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Walk.anim", walkFrames, 9f, true);

        AnimationClip idleClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Idle.anim", idleFrames, 6f, true);
        AnimationClip atkClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Attack.anim", atkFrames, 12f, false);
        AnimationClip specClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Special.anim", specFrames, 11f, false);
        AnimationClip hurtClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Hurt.anim", hurtFrames, 8f, false);
        AnimationClip downedClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Downed.anim", downedFrames, 8f, false);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState atkState = sm.AddState("Attack");
        atkState.motion = atkClip;
        var anyToAtk = sm.AddAnyStateTransition(atkState);
        anyToAtk.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        anyToAtk.hasExitTime = false;
        anyToAtk.duration = 0f;
        anyToAtk.canTransitionToSelf = false;
        var atkToIdle = atkState.AddTransition(idleState);
        atkToIdle.hasExitTime = true;
        atkToIdle.exitTime = 1f;
        atkToIdle.duration = 0f;

        AnimatorState specState = sm.AddState("Special");
        specState.motion = specClip;
        var anyToSpec = sm.AddAnyStateTransition(specState);
        anyToSpec.AddCondition(AnimatorConditionMode.If, 0, "Special");
        anyToSpec.hasExitTime = false;
        anyToSpec.duration = 0f;
        anyToSpec.canTransitionToSelf = false;
        var specToIdle = specState.AddTransition(idleState);
        specToIdle.hasExitTime = true;
        specToIdle.exitTime = 1f;
        specToIdle.duration = 0f;

        AnimatorState hurtState = sm.AddState("Hurt");
        hurtState.motion = hurtClip;
        var anyToHurt = sm.AddAnyStateTransition(hurtState);
        anyToHurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
        anyToHurt.hasExitTime = false;
        anyToHurt.duration = 0f;
        anyToHurt.canTransitionToSelf = false;
        var hurtToIdle = hurtState.AddTransition(idleState);
        hurtToIdle.hasExitTime = true;
        hurtToIdle.exitTime = 1f;
        hurtToIdle.duration = 0f;

        AnimatorState downedState = sm.AddState("Downed");
        downedState.motion = downedClip;
        var anyToDown = sm.AddAnyStateTransition(downedState);
        anyToDown.AddCondition(AnimatorConditionMode.If, 0, "IsDowned");
        anyToDown.hasExitTime = false;
        anyToDown.duration = 0f;
        anyToDown.canTransitionToSelf = false;
        var downToIdle = downedState.AddTransition(idleState);
        downToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDowned");
        downToIdle.hasExitTime = false;
        downToIdle.duration = 0f;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    // ============================================================
    // BOSS ANIMATION BUILDER (ALL 3 BOSSES)
    // ============================================================

    static Dictionary<BossType, RuntimeAnimatorController> BuildAllBossAnimators()
    {
        if (!AssetDatabase.IsValidFolder(BOSS_ANIMATORS_DIR))
        {
            AssetDatabase.CreateFolder(BOSSES_DIR, "Animators");
        }

        var result = new Dictionary<BossType, RuntimeAnimatorController>();

        // 1. EXPERIMENT 819
        Sprite[] expIdle = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/Experiment819/Idle", 3);
        Sprite[] expIdlePingPong = expIdle.Length == 3 ? new[] { expIdle[0], expIdle[1], expIdle[2], expIdle[1] } : expIdle;
        Sprite[] expAtk = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/Experiment819/AttackLaser", 5);
        Sprite[] expHurt = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/Experiment819/Hurt", 3);
        Sprite[] expDie = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/Experiment819/Die", 4);
        Sprite[] expWalk = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/Experiment819/Walk", 7);
        // Attack timing (10 Dec, lecturer feedback "clunky"): hold the wind-up frame, then hold the beam.
        // The AttackLaser PNGs were also re-padded so the feet stay where Idle's are (no more jump back).
        Sprite[] expAtkTimed = expAtk.Length == 5
            ? new[] { expAtk[0], expAtk[0], expAtk[1], expAtk[2], expAtk[3], expAtk[4], expAtk[4], expAtk[4] }
            : expAtk;

        if (expWalk.Length > 0)
            CreateSpriteAnimClip($"{BOSS_ANIMATORS_DIR}/Experiment819_Walk.anim", expWalk, 8f, true);

        result[BossType.Experiment819] = BuildBossController(
            "Experiment819",
            expIdlePingPong, 6f,
            expAtkTimed, 10f,
            expHurt, 10f,
            expDie, 8f);

        // 2. SLUDGE CORE
        Sprite[] scIdle = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/SludgeCore/Idle", 5);
        Sprite[] scGun = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/SludgeCore/AttackGun", 4);
        Sprite[] scSlam = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/SludgeCore/AttackSlam", 3);
        Sprite[] scSummon = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/SludgeCore/AttackSummon", 3);
        Sprite[] scHurt = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/SludgeCore/Hurt", 4);
        Sprite[] scDie = LoadSequence($"{BOSS_ANIM_FRAMES_DIR}/SludgeCore/Die", 4);

        if (scSlam.Length > 0)
            CreateSpriteAnimClip($"{BOSS_ANIMATORS_DIR}/SludgeCore_AttackSlam.anim", scSlam, 7f, false);
        if (scSummon.Length > 0)
            CreateSpriteAnimClip($"{BOSS_ANIMATORS_DIR}/SludgeCore_AttackSummon.anim", scSummon, 7f, false);

        result[BossType.SludgeCore] = BuildBossController(
            "SludgeCore",
            scIdle, 7f,
            scGun, 8f,
            scHurt, 10f,
            scDie, 8f);

        // 3. W.ASTES UNIT (JUNKYARD CLEANER)
        Sprite waIdle = LoadSprite($"{BOSS_ANIM_FRAMES_DIR}/WastesUnit/Idle_0.png");
        Sprite waWalk = LoadSprite($"{BOSS_ANIM_FRAMES_DIR}/WastesUnit/Walk_0.png");
        Sprite waAtk1 = LoadSprite($"{BOSS_ANIM_FRAMES_DIR}/WastesUnit/Attack1_0.png");
        Sprite waAtk2 = LoadSprite($"{BOSS_ANIM_FRAMES_DIR}/WastesUnit/Attack2_0.png");
        Sprite waHurt = LoadSprite($"{BOSS_ANIM_FRAMES_DIR}/WastesUnit/Hurt_0.png");
        Sprite waDie = LoadSprite($"{BOSS_ANIM_FRAMES_DIR}/WastesUnit/Defeat_0.png");

        Sprite[] waIdleSeq = (waIdle != null && waWalk != null) ? new[] { waIdle, waWalk } : (waIdle != null ? new[] { waIdle } : new Sprite[0]);
        Sprite[] waAtkSeq = (waAtk1 != null && waAtk2 != null) ? new[] { waAtk1, waAtk2, waAtk1 } : (waAtk1 != null ? new[] { waAtk1 } : new Sprite[0]);
        Sprite[] waHurtSeq = waHurt != null ? new[] { waHurt } : new Sprite[0];
        Sprite[] waDieSeq = waDie != null ? new[] { waDie } : new Sprite[0];

        if (waAtk2 != null)
            CreateSpriteAnimClip($"{BOSS_ANIMATORS_DIR}/WastesUnit_Attack2.anim", new[] { waAtk2 }, 4f, false);

        result[BossType.WastesUnit] = BuildBossController(
            "WastesUnit",
            waIdleSeq, 3f,
            waAtkSeq, 5f,
            waHurtSeq, 6f,
            waDieSeq, 4f);

        AssetDatabase.SaveAssets();
        return result;
    }

    static RuntimeAnimatorController BuildBossController(
        string bossKey,
        Sprite[] idleFrames, float idleFps,
        Sprite[] atkFrames, float atkFps,
        Sprite[] hurtFrames, float hurtFps,
        Sprite[] dieFrames, float dieFps,
        string animatorsDir = BOSS_ANIMATORS_DIR)
    {
        string ctrlPath = $"{animatorsDir}/{bossKey}.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            AssetDatabase.DeleteAsset(ctrlPath);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimationClip idleClip = CreateSpriteAnimClip($"{animatorsDir}/{bossKey}_Idle.anim", idleFrames, idleFps, true);
        AnimationClip atkClip = CreateSpriteAnimClip($"{animatorsDir}/{bossKey}_Attack.anim", atkFrames, atkFps, false);
        AnimationClip hurtClip = CreateSpriteAnimClip($"{animatorsDir}/{bossKey}_Hurt.anim", hurtFrames, hurtFps, false);
        AnimationClip dieClip = CreateSpriteAnimClip($"{animatorsDir}/{bossKey}_Die.anim", dieFrames, dieFps, false);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState atkState = sm.AddState("Attack");
        atkState.motion = atkClip;
        var anyToAtk = sm.AddAnyStateTransition(atkState);
        anyToAtk.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        anyToAtk.hasExitTime = false;
        anyToAtk.duration = 0f;
        anyToAtk.canTransitionToSelf = false;
        var atkToIdle = atkState.AddTransition(idleState);
        atkToIdle.hasExitTime = true;
        atkToIdle.exitTime = 1f;
        atkToIdle.duration = 0f;

        AnimatorState hurtState = sm.AddState("Hurt");
        hurtState.motion = hurtClip;
        var anyToHurt = sm.AddAnyStateTransition(hurtState);
        anyToHurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
        anyToHurt.hasExitTime = false;
        anyToHurt.duration = 0f;
        anyToHurt.canTransitionToSelf = false;
        var hurtToIdle = hurtState.AddTransition(idleState);
        hurtToIdle.hasExitTime = true;
        hurtToIdle.exitTime = 1f;
        hurtToIdle.duration = 0f;

        AnimatorState dieState = sm.AddState("Die");
        dieState.motion = dieClip;
        var anyToDie = sm.AddAnyStateTransition(dieState);
        anyToDie.AddCondition(AnimatorConditionMode.If, 0, "Die");
        anyToDie.hasExitTime = false;
        anyToDie.duration = 0f;
        anyToDie.canTransitionToSelf = false;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    // ============================================================
    // REGULAR ENEMY ANIMATIONS (LOADER BOT, LAZER DRONE, TZER CRAB, TOXIC SLIME)
    // ============================================================

    // Frames are Enemies/Animations/<BossType>/<Clip>_<n>.png, cut from the art team's sheets (Enemies/Sprites)
    // by Tools/cut_enemy_sheets.py: one canvas size per enemy, feet on the same row, all facing left at the party.
    // Each clip lists which frames play in order (repeats hold a frame); null plays them all once.
    class EnemyArt
    {
        public BossType type;
        public string displayName;
        public float scale;
        public int[] idle; public float idleFps;
        public int[] attack; public float attackFps; // the hit lands 0.5 s after the attack starts
        public int[] hurt; public float hurtFps;
        public int[] die; public float dieFps;
    }

    static readonly EnemyArt[] EnemyArts =
    {
        new EnemyArt { type = BossType.LoaderBot, displayName = "LOADER BOT", scale = 1.6f,
            idle = new[] { 0, 1, 2, 3, 2, 1 }, idleFps = 6f,
            attack = new[] { 0, 1, 2, 3, 4, 4, 5, 5 }, attackFps = 10f,
            hurt = new[] { 0, 1, 1 }, hurtFps = 8f,
            die = null, dieFps = 8f },
        new EnemyArt { type = BossType.LazerDrone, displayName = "LAZER DRONE", scale = 1.35f,
            idle = null, idleFps = 8f,
            attack = new[] { 0, 1, 2, 3, 4, 5, 6, 6 }, attackFps = 10f,
            hurt = new[] { 0, 1, 1 }, hurtFps = 8f,
            die = null, dieFps = 8f },
        new EnemyArt { type = BossType.TzerCrab, displayName = "TZER CRAB", scale = 1.25f,
            idle = null, idleFps = 7f,
            attack = new[] { 0, 1, 2, 3, 4, 4, 5, 5 }, attackFps = 10f,
            hurt = new[] { 0, 1, 1 }, hurtFps = 8f,
            die = null, dieFps = 6f },
        new EnemyArt { type = BossType.ToxicSlime, displayName = "TOXIC SLIME", scale = 1.5f,
            idle = new[] { 0, 1, 0, 2 }, idleFps = 4f,
            attack = new[] { 0, 1, 1, 2, 2, 2, 3, 3 }, attackFps = 10f,
            hurt = new[] { 0, 0, 0 }, hurtFps = 8f,
            die = null, dieFps = 6f },
    };

    static Dictionary<BossType, RuntimeAnimatorController> BuildAllEnemyAnimators()
    {
        if (!AssetDatabase.IsValidFolder(ENEMY_ANIMATORS_DIR))
            AssetDatabase.CreateFolder(ENEMIES_DIR, "Animators");

        var result = new Dictionary<BossType, RuntimeAnimatorController>();
        foreach (EnemyArt art in EnemyArts)
        {
            string folder = $"{ENEMY_ANIM_FRAMES_DIR}/{art.type}";
            Sprite[] idle = PickFrames(LoadAllFrames($"{folder}/Idle"), art.idle);
            if (idle.Length == 0)
            {
                Debug.LogWarning($"[Lazulite] No frames in {folder}; {art.type} keeps the scene's enemy art.");
                continue;
            }
            result[art.type] = BuildBossController(
                art.type.ToString(),
                idle, art.idleFps,
                PickFrames(LoadAllFrames($"{folder}/Attack"), art.attack), art.attackFps,
                PickFrames(LoadAllFrames($"{folder}/Hurt"), art.hurt), art.hurtFps,
                PickFrames(LoadAllFrames($"{folder}/Die"), art.die), art.dieFps,
                ENEMY_ANIMATORS_DIR);
        }
        AssetDatabase.SaveAssets();
        return result;
    }

    static List<BossAnimator.BossPreset> EnemyPresets(Dictionary<BossType, RuntimeAnimatorController> controllers)
    {
        var presets = new List<BossAnimator.BossPreset>();
        foreach (EnemyArt art in EnemyArts)
        {
            if (!controllers.TryGetValue(art.type, out var controller)) continue;
            presets.Add(new BossAnimator.BossPreset
            {
                bossType = art.type,
                displayName = art.displayName,
                previewSprite = LoadSprite($"{ENEMY_ANIM_FRAMES_DIR}/{art.type}/Idle_0.png"),
                controller = controller,
                flipX = false,
                scale = new Vector3(art.scale, art.scale, 1f)
            });
        }
        return presets;
    }

    // <prefix>_0.png, <prefix>_1.png ... up to the first missing number.
    static Sprite[] LoadAllFrames(string prefixPath)
    {
        var list = new List<Sprite>();
        for (int i = 0; ; i++)
        {
            Sprite sp = LoadSprite($"{prefixPath}_{i}.png");
            if (sp == null) break;
            list.Add(sp);
        }
        return list.ToArray();
    }

    static Sprite[] PickFrames(Sprite[] frames, int[] order)
    {
        if (order == null || frames.Length == 0) return frames;
        var list = new List<Sprite>();
        foreach (int i in order)
            if (i >= 0 && i < frames.Length) list.Add(frames[i]);
        return list.ToArray();
    }

    static AnimationClip CreateSpriteAnimClip(string assetPath, Sprite[] frames, float fps, bool loop)
    {
        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        if (existing != null)
            AssetDatabase.DeleteAsset(assetPath);

        AnimationClip clip = new AnimationClip { frameRate = fps };

        if (frames != null && frames.Length > 0)
        {
            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = frames[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
        }

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, assetPath);
        return clip;
    }

    static Sprite[] LoadSequence(string prefixPath, int count)
    {
        var list = new List<Sprite>();
        for (int i = 0; i < count; i++)
        {
            Sprite sp = LoadSprite($"{prefixPath}_{i}.png");
            if (sp != null) list.Add(sp);
        }
        return list.ToArray();
    }

    static void ConfigureBoss(GameObject bossObj, Dictionary<BossType, RuntimeAnimatorController> controllers, TextMeshProUGUI bossNameTMP)
    {
        SpriteRenderer bossSr = GetOrAdd<SpriteRenderer>(bossObj);
        Sprite expIdle = LoadSprite($"{BOSS_ANIM_FRAMES_DIR}/Experiment819/Idle_0.png");
        Sprite scIdle = LoadSprite($"{BOSS_ANIM_FRAMES_DIR}/SludgeCore/Idle_0.png");
        Sprite waIdle = LoadSprite($"{BOSS_ANIM_FRAMES_DIR}/WastesUnit/Idle_0.png");

        if (expIdle != null && (bossSr.sprite == null || bossSr.sprite.name == "Square"))
        {
            bossSr.sprite = expIdle;
        }
        bossSr.flipX = false;

        GetOrAdd<Animator>(bossObj);
        BossAnimator bossAnim = GetOrAdd<BossAnimator>(bossObj);

        controllers.TryGetValue(BossType.Experiment819, out var expCtrl);
        controllers.TryGetValue(BossType.SludgeCore, out var scCtrl);
        controllers.TryGetValue(BossType.WastesUnit, out var waCtrl);

        // Position boss prominently on the right side (matching the combat reference image)
        bossObj.transform.localPosition = new Vector3(4.8f, 0.25f, 0f);

        bossAnim.presets = new[]
        {
            new BossAnimator.BossPreset
            {
                bossType = BossType.Experiment819,
                displayName = "EXPERIMENT 819",
                previewSprite = expIdle,
                controller = expCtrl,
                flipX = false,
                scale = new Vector3(2.8f, 2.8f, 1f)
            },
            new BossAnimator.BossPreset
            {
                bossType = BossType.SludgeCore,
                displayName = "SLUDGE CORE",
                previewSprite = scIdle,
                controller = scCtrl,
                flipX = false,
                scale = new Vector3(2.0f, 2.0f, 1f)
            },
            new BossAnimator.BossPreset
            {
                bossType = BossType.WastesUnit,
                displayName = "W.ASTES UNIT",
                previewSprite = waIdle,
                controller = waCtrl,
                flipX = false,
                scale = new Vector3(2.1f, 2.1f, 1f)
            }
        };
        var withEnemies = new List<BossAnimator.BossPreset>(bossAnim.presets);
        withEnemies.AddRange(EnemyPresets(controllers)); // regular enemies, when their animators were built
        bossAnim.presets = withEnemies.ToArray();

        bossAnim.ApplyBossPreset(bossAnim.activeBoss);

        Unit bossUnit = bossObj.GetComponent<Unit>();
        if (bossUnit != null && bossNameTMP != null && !string.IsNullOrEmpty(bossUnit.unitName))
            bossNameTMP.text = bossUnit.unitName;

        EditorUtility.SetDirty(bossObj);
    }

    // ============================================================
    // ASSET IMPORT & PARTY UNIT HELPERS
    // ============================================================

    static void ImportFolderAsSprites(string folderAssetPath, FilterMode filterMode, float pixelsPerUnit, bool readable)
    {
        if (!AssetDatabase.IsValidFolder(folderAssetPath))
            return;

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderAssetPath });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool needsReimport = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || !importer.alphaIsTransparency
                || importer.filterMode != filterMode
                || importer.isReadable != readable
                || Mathf.Abs(importer.spritePixelsPerUnit - pixelsPerUnit) > 0.01f;

            if (needsReimport)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.alphaIsTransparency = true;
                importer.isReadable = readable;
                importer.mipmapEnabled = false;
                importer.filterMode = filterMode;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }
    }

    static Sprite LoadSprite(string assetPath)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    static Slider ConfigureCardSlider(GameObject sliderObj, Vector2 anchoredPos, Vector2 sizeDelta, float zAngle, Color fillColor)
    {
        sliderObj.SetActive(true);
        RectTransform rt = sliderObj.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            rt.localEulerAngles = new Vector3(0f, 0f, zAngle);
        }

        Slider slider = GetOrAdd<Slider>(sliderObj);
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.direction = Slider.Direction.LeftToRight;
        slider.handleRect = null;

        Transform bgT = sliderObj.transform.Find("Background");
        if (bgT != null)
        {
            RectTransform bgRt = bgT.GetComponent<RectTransform>();
            if (bgRt != null) { bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero; }
            Image bgImg = bgT.GetComponent<Image>();
            if (bgImg != null) { bgImg.color = new Color(0.15f, 0.16f, 0.2f, 0.9f); bgImg.raycastTarget = false; }
        }

        Transform fillAreaT = sliderObj.transform.Find("Fill Area");
        if (fillAreaT != null)
        {
            RectTransform faRt = fillAreaT.GetComponent<RectTransform>();
            if (faRt != null) { faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one; faRt.offsetMin = Vector2.zero; faRt.offsetMax = Vector2.zero; }

            Transform fillT = fillAreaT.Find("Fill");
            if (fillT != null)
            {
                RectTransform fRt = fillT.GetComponent<RectTransform>();
                if (fRt != null) { fRt.sizeDelta = Vector2.zero; }
                Image fImg = fillT.GetComponent<Image>();
                if (fImg != null) { fImg.type = Image.Type.Simple; fImg.color = fillColor; fImg.raycastTarget = false; }
                slider.fillRect = fRt;
            }
        }

        Transform handleAreaT = sliderObj.transform.Find("Handle Slide Area");
        if (handleAreaT != null)
            handleAreaT.gameObject.SetActive(false);

        EditorUtility.SetDirty(sliderObj);
        return slider;
    }

    static void ConfigurePartyMember(
        GameObject unitObj,
        Sprite selectedSprite,
        Sprite downedSprite,
        GameObject deadCrossOverlay,
        Slider hpSlider,
        Slider spSlider,
        TextMeshProUGUI hpText,
        TextMeshProUGUI spText,
        Image hudPortraitImage,
        TextMeshProUGUI hudNameText,
        Dictionary<PartyCharacterType, RuntimeAnimatorController> partyControllers,
        Dictionary<PartyCharacterType, Sprite> partyPortraits,
        PartyCharacterType defaultCharacterType,
        Vector3 formationPos)
    {
        unitObj.transform.localPosition = formationPos;

        BoxCollider2D col = unitObj.GetComponent<BoxCollider2D>();
        if (col == null)
        {
            col = unitObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.4f, 2.0f);
        }

        // Attach Animator + PartyCharacterAnimator with all 4 selectable presets + HUD portrait icons
        GetOrAdd<Animator>(unitObj);
        bool isNewCharAnim = unitObj.GetComponent<PartyCharacterAnimator>() == null;
        PartyCharacterAnimator charAnim = GetOrAdd<PartyCharacterAnimator>(unitObj);

        partyControllers.TryGetValue(PartyCharacterType.ShadowReaper, out var srCtrl);
        partyControllers.TryGetValue(PartyCharacterType.SilverStriker, out var ssCtrl);
        partyControllers.TryGetValue(PartyCharacterType.CatRogue, out var crCtrl);
        partyControllers.TryGetValue(PartyCharacterType.CrimsonMage, out var cmCtrl);

        Sprite ravenPortrait = null, yvesPortrait = null, neroPortrait = null, lumiPortrait = null;
        if (partyPortraits != null)
        {
            partyPortraits.TryGetValue(PartyCharacterType.ShadowReaper, out ravenPortrait);
            partyPortraits.TryGetValue(PartyCharacterType.SilverStriker, out yvesPortrait);
            partyPortraits.TryGetValue(PartyCharacterType.CatRogue, out neroPortrait);
            partyPortraits.TryGetValue(PartyCharacterType.CrimsonMage, out lumiPortrait);
        }

        charAnim.presets = new[]
        {
            new PartyCharacterAnimator.CharacterPreset
            {
                characterType = PartyCharacterType.ShadowReaper,
                displayName = "Raven",
                previewSprite = LoadSprite($"{FRIENDLY_ANIM_FRAMES_DIR}/ShadowReaper/Idle_0.png"),
                portraitIcon = ravenPortrait,
                controller = srCtrl,
                flipX = false,
                scale = new Vector3(1.5f, 1.5f, 1f)
            },
            new PartyCharacterAnimator.CharacterPreset
            {
                characterType = PartyCharacterType.SilverStriker,
                displayName = "Yves",
                previewSprite = LoadSprite($"{FRIENDLY_ANIM_FRAMES_DIR}/SilverStriker/Idle_0.png"),
                portraitIcon = yvesPortrait,
                controller = ssCtrl,
                flipX = false,
                scale = new Vector3(1.5f, 1.5f, 1f)
            },
            new PartyCharacterAnimator.CharacterPreset
            {
                characterType = PartyCharacterType.CatRogue,
                displayName = "Nero",
                previewSprite = LoadSprite($"{FRIENDLY_ANIM_FRAMES_DIR}/CatRogue/Idle_0.png"),
                portraitIcon = neroPortrait,
                controller = crCtrl,
                flipX = false,
                scale = new Vector3(1.5f, 1.5f, 1f)
            },
            new PartyCharacterAnimator.CharacterPreset
            {
                characterType = PartyCharacterType.CrimsonMage,
                displayName = "Lumi",
                previewSprite = LoadSprite($"{FRIENDLY_ANIM_FRAMES_DIR}/CrimsonMage/Idle_0.png"),
                portraitIcon = lumiPortrait,
                controller = cmCtrl,
                flipX = false,
                scale = new Vector3(1.5f, 1.5f, 1f)
            }
        };

        if (hudPortraitImage != null)
            charAnim.hudPortraitImage = hudPortraitImage;
        if (hudNameText != null)
            charAnim.hudNameText = hudNameText;

        if (isNewCharAnim)
            charAnim.activeCharacter = defaultCharacterType;

        charAnim.ApplyCharacterPreset(charAnim.activeCharacter);
        EditorUtility.SetDirty(charAnim);
        if (hudPortraitImage != null) EditorUtility.SetDirty(hudPortraitImage);
        if (hudNameText != null) EditorUtility.SetDirty(hudNameText);

        SpriteRenderer unitSr = unitObj.GetComponent<SpriteRenderer>();
        int sortingLayerId = unitSr != null ? unitSr.sortingLayerID : 0;
        int baseOrder = unitSr != null ? unitSr.sortingOrder : 0;

        GameObject selObj = CreateOrFindWorldChild(unitObj, "SelectedIndicator");
        SpriteRenderer selSr = GetOrAdd<SpriteRenderer>(selObj);
        if (selectedSprite != null) selSr.sprite = selectedSprite;
        selSr.sortingLayerID = sortingLayerId;
        selSr.sortingOrder = baseOrder + 5;
        selObj.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        selObj.transform.localScale = new Vector3(0.4f, 0.4f, 1f);
        selObj.SetActive(false);

        GameObject downObj = CreateOrFindWorldChild(unitObj, "DownedIndicator");
        SpriteRenderer downSr = GetOrAdd<SpriteRenderer>(downObj);
        if (downedSprite != null) downSr.sprite = downedSprite;
        downSr.sortingLayerID = sortingLayerId;
        downSr.sortingOrder = baseOrder + 6;
        downObj.transform.localPosition = new Vector3(0f, -0.35f, 0f);
        downObj.transform.localScale = new Vector3(0.25f, 0.25f, 1f);
        downObj.SetActive(false);

        UnitVisuals visuals = unitObj.GetComponent<UnitVisuals>();
        if (visuals != null)
        {
            SerializedObject so = new SerializedObject(visuals);
            so.FindProperty("selectionIndicator").objectReferenceValue = selObj;
            so.FindProperty("downedIndicator").objectReferenceValue = downObj;
            if (deadCrossOverlay != null)
                so.FindProperty("deadCrossOverlay").objectReferenceValue = deadCrossOverlay;
            if (hpSlider != null)
                so.FindProperty("hpSlider").objectReferenceValue = hpSlider;
            if (spSlider != null)
                so.FindProperty("spSlider").objectReferenceValue = spSlider;
            if (hpText != null)
                so.FindProperty("hpText").objectReferenceValue = hpText;
            if (spText != null)
                so.FindProperty("spText").objectReferenceValue = spText;
            so.ApplyModifiedPropertiesWithoutUndo();
            visuals.UpdateVisuals();
            EditorUtility.SetDirty(visuals);
        }

        EditorUtility.SetDirty(unitObj);
    }

    static GameObject CreateOrFindWorldChild(GameObject parent, string name)
    {
        Transform existing = parent.transform.Find(name);
        if (existing != null) return existing.gameObject;

        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);
        return obj;
    }

    static BattleBackgroundController ConfigureBattleBackground(Sprite citySprite, Sprite bioLabSprite, Sprite wastelandSprite)
    {
        GameObject worldSpace = GameObject.Find("WorldSpace");
        GameObject bgObj = null;

        if (worldSpace != null)
        {
            Transform existing = worldSpace.transform.Find("BattleBackground");
            if (existing != null) bgObj = existing.gameObject;
        }
        if (bgObj == null)
            bgObj = GameObject.Find("BattleBackground");

        if (bgObj == null)
        {
            bgObj = new GameObject("BattleBackground");
            if (worldSpace != null)
                bgObj.transform.SetParent(worldSpace.transform, false);
        }

        bgObj.transform.SetAsFirstSibling();
        bgObj.transform.localPosition = new Vector3(0f, 0f, 5f);
        bgObj.transform.localRotation = Quaternion.identity;

        SpriteRenderer sr = GetOrAdd<SpriteRenderer>(bgObj);
        sr.color = Color.white;
        sr.sortingOrder = -100;

        BattleBackgroundController bgCtrl = GetOrAdd<BattleBackgroundController>(bgObj);
        bgCtrl.presets = new[]
        {
            new BattleBackgroundController.BackgroundPreset
            {
                backgroundType = BattleBackgroundType.CityOverpass,
                sprite = citySprite
            },
            new BattleBackgroundController.BackgroundPreset
            {
                backgroundType = BattleBackgroundType.BioLab,
                sprite = bioLabSprite
            },
            new BattleBackgroundController.BackgroundPreset
            {
                backgroundType = BattleBackgroundType.WastelandJunkyard,
                sprite = wastelandSprite
            }
        };

        bgCtrl.ApplyBackground(bgCtrl.activeBackground);
        EditorUtility.SetDirty(bgObj);
        EditorUtility.SetDirty(bgCtrl);
        return bgCtrl;
    }

    static Image CreateSlotIconImage(GameObject slotButtonObj, Sprite defaultIcon, Vector2 anchorMin, Vector2 anchorMax, float alpha)
    {
        GameObject iconObj = CreateOrFind(slotButtonObj, "Icon");
        Image iconImg = GetOrAdd<Image>(iconObj);
        iconImg.sprite = defaultIcon;
        iconImg.color = new Color(1f, 1f, 1f, alpha);
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconImg.enabled = defaultIcon != null;
        SetupRect(iconObj, slotButtonObj,
            anchorMin: anchorMin,
            anchorMax: anchorMax,
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        iconObj.transform.SetAsLastSibling();
        return iconImg;
    }

    static BattleSFXController ConfigureBattleSFX(GameObject hostObj)
    {
        AudioSource src = GetOrAdd<AudioSource>(hostObj);
        src.playOnAwake = false;
        src.spatialBlend = 0f;

        BattleSFXController sfx = GetOrAdd<BattleSFXController>(hostObj);
        sfx.attackSlashClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_AttackSlash.wav");
        sfx.specialBurstClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_SpecialBurst.wav");
        sfx.criticalHitClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_CriticalHit.wav");
        sfx.bossAttackClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_BossAttack.wav");
        sfx.hitHurtClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_HitHurt.wav");
        sfx.healClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_Heal.wav");
        sfx.buffClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_Buff.wav");
        sfx.downedClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_Downed.wav");
        sfx.victoryClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_Victory.wav");
        sfx.defeatClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_Defeat.wav");

        sfx.uiSelectCharClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_UI_SelectChar.wav");
        sfx.uiConfirmClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_UI_Confirm.wav");
        sfx.uiBackClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_UI_Back.wav");
        sfx.uiMoveClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_SFX_DIR}/SFX_UI_Move.wav");

        EditorUtility.SetDirty(sfx);
        return sfx;
    }

    static BattleComicVFX ConfigureBattleComicVFX(
        GameObject hostObj,
        Canvas canvas,
        RectTransform popupLayer,
        TMP_FontAsset font,
        Sprite burstHit,
        Sprite burstCrit,
        Sprite burstSpecial,
        Sprite burstHeal,
        Sprite burstDowned)
    {
        BattleComicVFX vfx = GetOrAdd<BattleComicVFX>(hostObj);
        vfx.usePersonaTextOnlyStyle = true;
        vfx.targetCanvas = canvas;
        vfx.popupLayer = popupLayer;
        vfx.comicFont = font;
        vfx.burstHitSprite = burstHit;
        vfx.burstCritSprite = burstCrit;
        vfx.burstSpecialSprite = burstSpecial;
        vfx.burstHealSprite = burstHeal;
        vfx.burstDownedSprite = burstDowned;

        EditorUtility.SetDirty(vfx);
        return vfx;
    }

    // ============================================================
    // UI RECT & BUTTON HELPERS
    // ============================================================

    static GameObject CreateOrFind(GameObject parent, string name)
    {
        Transform existing = parent.transform.Find(name);
        if (existing != null)
            return existing.gameObject;

        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);

        if (parent.GetComponent<RectTransform>() != null && obj.GetComponent<RectTransform>() == null)
            obj.AddComponent<RectTransform>();

        return obj;
    }

    static RectTransform SetupRect(GameObject obj, GameObject parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, Vector2 sizeDelta)
    {
        RectTransform rt = obj.GetComponent<RectTransform>();
        if (rt == null) rt = obj.AddComponent<RectTransform>();

        rt.SetParent(parent.transform, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        return rt;
    }

    static void SetAspectFitter(GameObject obj, float ratio)
    {
        AspectRatioFitter fitter = GetOrAdd<AspectRatioFitter>(obj);
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = ratio;
    }

    static void RemoveAspectFitter(GameObject obj)
    {
        AspectRatioFitter fitter = obj.GetComponent<AspectRatioFitter>();
        if (fitter != null)
            Object.DestroyImmediate(fitter);
    }

    static GameObject CreateSpriteButton(GameObject parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Sprite sprite, string fallbackText, TMP_FontAsset font,
        bool useAlphaHitTest = false)
    {
        GameObject btnObj = CreateOrFind(parent, name);
        Image img = GetOrAdd<Image>(btnObj);
        img.sprite = sprite;
        img.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
        img.preserveAspect = true;
        img.raycastTarget = true;
        if (useAlphaHitTest && sprite != null && sprite.texture != null && sprite.texture.isReadable)
            img.alphaHitTestMinimumThreshold = 0.1f;
        else
            img.alphaHitTestMinimumThreshold = 0f;

        Button btn = GetOrAdd<Button>(btnObj);
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;

        SetupRect(btnObj, parent,
            anchorMin: anchorMin,
            anchorMax: anchorMax,
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        Transform existingText = btnObj.transform.Find("Text");
        if (sprite != null)
        {
            if (existingText != null)
                existingText.gameObject.SetActive(false);
        }
        else if (!string.IsNullOrEmpty(fallbackText))
        {
            GameObject textObj = CreateOrFind(btnObj, "Text");
            textObj.SetActive(true);
            TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(textObj);
            tmp.text = fallbackText;
            tmp.fontSize = 22;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            if (font != null) tmp.font = font;
            SetupRect(textObj, btnObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        return btnObj;
    }

    static GameObject CreateTextBackButton(GameObject parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, TMP_FontAsset font, bool showText)
    {
        GameObject btnObj = CreateOrFind(parent, name);
        Image img = GetOrAdd<Image>(btnObj);
        img.sprite = null;
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;

        Button btn = GetOrAdd<Button>(btnObj);
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;

        SetupRect(btnObj, parent,
            anchorMin: anchorMin,
            anchorMax: anchorMax,
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        Transform existingText = btnObj.transform.Find("Text");
        if (!showText)
        {
            if (existingText != null)
                existingText.gameObject.SetActive(false);
        }
        else
        {
            GameObject textObj = CreateOrFind(btnObj, "Text");
            textObj.SetActive(true);
            TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(textObj);
            tmp.text = "< BACK";
            tmp.fontSize = 18;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.color = Color.white;
            if (font != null) tmp.font = font;
            SetupRect(textObj, btnObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        return btnObj;
    }

    static T GetOrAdd<T>(GameObject obj) where T : Component
    {
        T comp = obj.GetComponent<T>();
        if (comp == null) comp = obj.AddComponent<T>();
        return comp;
    }
}
#endif
