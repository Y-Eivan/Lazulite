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
/// 4 playable party character Animators, and 3 Boss Animators to BattleScene_Work.
/// Auto-runs once on Unity compile/load whenever SETUP_VERSION bumps so you do not
/// have to click Lazulite > Setup Battle UI manually.
/// </summary>
[InitializeOnLoad]
public class BattleUISetup : EditorWindow
{
    private const int SETUP_VERSION = 24;
    private const string TARGET_SCENE_NAME = "BattleScene_Work";
    private const string UI_COMBAT_DIR = "Assets/Scenes/Assets/UI/Combat";
    private const string UI_SETTINGS_DIR = "Assets/Scenes/Assets/UI/Settings";
    private const string UI_TEAMPARTY_DIR = "Assets/Scenes/Assets/UI/TeamParty";
    private const string UI_HEROES_DIR = "Assets/Scenes/Assets/UI/Heroes";
    private const string BACKGROUND_DIR = "Assets/Background";
    private const string ITEMS_ICONS_DIR = "Assets/Resources/ItemIcons";
    private const string VFX_COMIC_DIR = "Assets/Scenes/Assets/UI/Combat/VFX";
    private const string AUDIO_SFX_DIR = "Assets/Audio/SFX";
    private const string BOSSES_DIR = "Assets/Scenes/Assets/Sprites/CharacterEnemy/Bosses";
    private const string BOSS_ANIM_FRAMES_DIR = "Assets/Scenes/Assets/Sprites/CharacterEnemy/Bosses/Animations";
    private const string BOSS_ANIMATORS_DIR = "Assets/Scenes/Assets/Sprites/CharacterEnemy/Bosses/Animators";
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
        Debug.Log($"[Lazulite] Auto-applied BattleScene_Work setup (v{SETUP_VERSION}) and saved scene.");
    }

    [MenuItem("Lazulite/Build Boss Animations")]
    static void BuildBossAnimationsMenu()
    {
        ImportFolderAsSprites(BOSS_ANIM_FRAMES_DIR, FilterMode.Point, 64f, false);
        AssetDatabase.Refresh();
        BuildAllBossAnimators();
        Debug.Log("All 3 Boss AnimatorControllers and AnimationClips built!");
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
        ImportFolderAsSprites(UI_SETTINGS_DIR, FilterMode.Bilinear, 100f, false);
        ImportFolderAsSprites(UI_TEAMPARTY_DIR, FilterMode.Bilinear, 100f, false);
        ImportFolderAsSprites(UI_HEROES_DIR, FilterMode.Bilinear, 100f, false);
        ImportFolderAsSprites(ITEMS_ICONS_DIR, FilterMode.Bilinear, 100f, false);
        ImportFolderAsSprites(BACKGROUND_DIR, FilterMode.Bilinear, 100f, false);
        ImportFolderAsSprites(BOSSES_DIR, FilterMode.Point, 64f, false);
        ImportFolderAsSprites(FRIENDLY_DIR, FilterMode.Point, 64f, false);
        AssetDatabase.Refresh();

        // Build all 3 Boss AnimatorControllers and all 4 Party Character AnimatorControllers
        var bossControllers = BuildAllBossAnimators();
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

        Sprite pauseBgSprite = LoadSprite($"{UI_COMBAT_DIR}/PauseScreen/PausedBG.png");
        Sprite pauseCitySprite = LoadSprite($"{UI_COMBAT_DIR}/PauseScreen/upsidedown.png");
        Sprite bigPauseSprite = LoadSprite($"{UI_COMBAT_DIR}/PauseScreen/BIGPAUSE.png");
        Sprite gameOverDiscSprite = LoadSprite($"{UI_COMBAT_DIR}/PauseScreen/GameOver_Disc.png");
        Sprite pauseBackpackBtn = LoadSprite($"{UI_COMBAT_DIR}/PauseScreen/Pause_BackpackBtn.png");
        Sprite pauseMapBtn = LoadSprite($"{UI_COMBAT_DIR}/PauseScreen/Pause_MapBtn.png");
        Sprite pausePartyBtn = LoadSprite($"{UI_COMBAT_DIR}/PauseScreen/Pause_PartyBtn.png");

        Sprite icon1x = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/1x.png");
        Sprite icon2x = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/2x.png");
        Sprite iconPause = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/pause.png");
        Sprite iconResume = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/exitMenu.png");
        Sprite iconRestart = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/Back.png");
        Sprite iconTitleMenu = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/totitleScreen.png");
        Sprite iconSettings = LoadSprite($"{UI_COMBAT_DIR}/TopBarIcons/Settings.png");

        // Official Figma white-outline item icons (tinted dark ink inside the white rounded item slots)
        Sprite itemHealthIcon = LoadSprite($"{ITEMS_ICONS_DIR}/medkit.png");
        Sprite itemSpIcon = LoadSprite($"{ITEMS_ICONS_DIR}/adrenaline_shot.png");
        Sprite itemAtkIcon = LoadSprite($"{ITEMS_ICONS_DIR}/war_potion.png");

        Sprite bgCitySprite = LoadSprite($"{BACKGROUND_DIR}/BG_CityOverpass.png");
        Sprite bgBioLabSprite = LoadSprite($"{BACKGROUND_DIR}/BG_BioLab.png");
        Sprite bgWastelandSprite = LoadSprite($"{BACKGROUND_DIR}/BG_WastelandJunkyard.png");

        Sprite comicBurstHit = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Hit.png");
        Sprite comicBurstCrit = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Crit.png");
        Sprite comicBurstSpecial = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Special.png");
        Sprite comicBurstHeal = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Heal.png");
        Sprite comicBurstDowned = LoadSprite($"{VFX_COMIC_DIR}/ComicBurst_Downed.png");
        Sprite groundShadowSprite = LoadSprite($"{VFX_COMIC_DIR}/GroundShadow.png");

        TMP_FontAsset novecentoFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);

        // Find Canvas
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("No Canvas found in scene! Please create a Canvas first.");
            return;
        }

        GameObject canvasObj = canvas.gameObject;

        // ============================================================
        // 0B. LOCK CAMERA & CANVAS TO EXACT 16:9 (1920x1080 FIGMA RATIO)
        // ============================================================
        Camera mainCam = Camera.main ?? FindFirstObjectByType<Camera>();
        if (mainCam != null)
        {
            mainCam.orthographic = true;
            mainCam.orthographicSize = 5f;
            AspectRatioEnforcer enforcer = GetOrAdd<AspectRatioEnforcer>(mainCam.gameObject);
            enforcer.targetAspect = 16f / 9f;
            enforcer.ApplyAspect();
            EditorUtility.SetDirty(mainCam.gameObject);

            // Clean black letterbox camera behind Main Camera so non-16:9 windows show pure black bars
            GameObject letterboxObj = GameObject.Find("LetterboxCamera");
            if (letterboxObj == null)
            {
                letterboxObj = new GameObject("LetterboxCamera");
            }
            Camera lbCam = GetOrAdd<Camera>(letterboxObj);
            lbCam.depth = -10;
            lbCam.clearFlags = CameraClearFlags.SolidColor;
            lbCam.backgroundColor = Color.black;
            lbCam.cullingMask = 0;
            lbCam.orthographic = true;
            EditorUtility.SetDirty(letterboxObj);

            // ScreenSpaceCamera locks UI strictly to the exact 16:9 camera viewport,
            // and Foreground sorting layer ensures ALL UI & Win/Lose screens always render ABOVE Characters!
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mainCam;
            canvas.planeDistance = 5f;
            canvas.sortingLayerName = "Foreground";
            canvas.sortingOrder = 500;
        }

        CanvasScaler scaler = GetOrAdd<CanvasScaler>(canvasObj);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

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
        // 1. TOP BAR - Pixel-matched to Figma overlay (x:0.268..0.742) & Top-Right 1X/PAUSE
        // ============================================================
        GameObject topBar = CreateOrFind(canvasObj, "TopBar");
        SetupRect(topBar, canvasObj,
            anchorMin: new Vector2(0, 1),
            anchorMax: new Vector2(1, 1),
            pivot: new Vector2(0.5f, 1),
            anchoredPos: new Vector2(0, -12f),
            sizeDelta: new Vector2(0, 102f));

        // Boss Name Panel - Pixel-matched to Figma dark pill bar
        GameObject bossPanel = CreateOrFind(topBar, "BossNamePanel");
        RemoveAspectFitter(bossPanel);
        Image bossPanelBg = GetOrAdd<Image>(bossPanel);
        bossPanelBg.sprite = bossBarSprite;
        bossPanelBg.color = bossBarSprite != null ? Color.white : new Color(0.18f, 0.19f, 0.21f, 0.96f);
        bossPanelBg.preserveAspect = false;
        SetupRect(bossPanel, topBar,
            anchorMin: new Vector2(0.268f, 0.08f),
            anchorMax: new Vector2(0.742f, 0.90f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject bossNameObj = CreateOrFind(bossPanel, "BossNameText");
        TextMeshProUGUI bossNameTMP = GetOrAdd<TextMeshProUGUI>(bossNameObj);
        bossNameTMP.text = "EXPERIMENT 819";
        bossNameTMP.fontSize = 28;
        bossNameTMP.fontStyle = FontStyles.Bold;
        bossNameTMP.alignment = TextAlignmentOptions.Center;
        bossNameTMP.color = Color.white;
        if (novecentoFont != null) bossNameTMP.font = novecentoFont;
        // Signature Figma crisp blue offset shadow on Boss Name
        Shadow bossNameShadow = GetOrAdd<Shadow>(bossNameObj);
        bossNameShadow.effectColor = new Color(0.05f, 0.50f, 0.94f, 1f);
        bossNameShadow.effectDistance = new Vector2(2f, -2f);
        SetupRect(bossNameObj, bossPanel,
            anchorMin: new Vector2(0.06f, 0.34f),
            anchorMax: new Vector2(0.94f, 0.94f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject bossHpTextObj = CreateOrFind(bossPanel, "BossHPText");
        TextMeshProUGUI bossHpTMP = GetOrAdd<TextMeshProUGUI>(bossHpTextObj);
        bossHpTMP.text = "100/100";
        bossHpTMP.fontSize = 15;
        bossHpTMP.fontStyle = FontStyles.Bold;
        bossHpTMP.alignment = TextAlignmentOptions.Right;
        bossHpTMP.color = Color.white;
        if (novecentoFont != null) bossHpTMP.font = novecentoFont;
        SetupRect(bossHpTextObj, bossPanel,
            anchorMin: new Vector2(0.74f, 0.32f),
            anchorMax: new Vector2(0.94f, 0.72f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject bossSliderObj = CreateOrFind(bossPanel, "BossHPSlider");
        Slider bossSlider = GetOrAdd<Slider>(bossSliderObj);
        Image bossSliderBg = GetOrAdd<Image>(bossSliderObj);
        bossSliderBg.sprite = null;
        bossSliderBg.type = Image.Type.Simple;
        bossSliderBg.color = Color.white; // Crisp white Figma track behind red fill
        bossSliderBg.raycastTarget = false;
        SetupRect(bossSliderObj, bossPanel,
            anchorMin: new Vector2(0.055f, 0.14f),
            anchorMax: new Vector2(0.945f, 0.28f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject bossFillArea = CreateOrFind(bossSliderObj, "Fill Area");
        SetupRect(bossFillArea, bossSliderObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, -4f));
        GameObject bossFill = CreateOrFind(bossFillArea, "Fill");
        Image bossFillImg = GetOrAdd<Image>(bossFill);
        bossFillImg.sprite = null;
        bossFillImg.type = Image.Type.Simple; // CRITICAL: Filled type with null sprite ignores fillAmount!
        bossFillImg.color = new Color(0.90f, 0.15f, 0.18f, 1f);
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

        // Time Controls (clean top-right; 1x.png/2x.png/pause.png already include TIME/PAUSE text!)
        GameObject timeCtrl = CreateOrFind(topBar, "TimeControls");
        SetupRect(timeCtrl, topBar,
            anchorMin: new Vector2(0.905f, 0.04f),
            anchorMax: new Vector2(0.988f, 0.96f),
            pivot: new Vector2(1, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject btn2X = CreateSpriteButton(timeCtrl, "Btn_2X",
            new Vector2(0.00f, 0.04f), new Vector2(0.46f, 0.96f),
            icon1x != null ? icon1x : icon2x, "1X", novecentoFont);

        GameObject btnPauseObj = CreateSpriteButton(timeCtrl, "Btn_Pause",
            new Vector2(0.52f, 0.04f), new Vector2(1.00f, 0.96f),
            iconPause, "||", novecentoFont);

        // Hide legacy duplicate TMP labels since 1x.png / 2x.png / pause.png already bake TIME & PAUSE text
        GameObject timeLabelObj = CreateOrFind(timeCtrl, "TimeLabel");
        TextMeshProUGUI timeLabelTMP = GetOrAdd<TextMeshProUGUI>(timeLabelObj);
        timeLabelObj.SetActive(icon1x == null && icon2x == null);

        GameObject pauseLabelObj = CreateOrFind(timeCtrl, "PauseLabel");
        TextMeshProUGUI pauseLabelTMP = GetOrAdd<TextMeshProUGUI>(pauseLabelObj);
        pauseLabelObj.SetActive(iconPause == null);

        // ============================================================
        // 2. BATTLE MENU ROOT - Exact Figma BUTTONSMAIN (1090..2806, 1663..1967 on 3840x2160)
        // ============================================================
        GameObject menuRoot = CreateOrFind(canvasObj, "BattleMenuRoot");
        SetupRect(menuRoot, canvasObj,
            anchorMin: new Vector2(0.2839f, 0.0894f),
            anchorMax: new Vector2(0.7307f, 0.2301f),
            pivot: new Vector2(0.5f, 0f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        // --- MAIN MENU PANEL (full 1716x304 exact Figma ratio with zero shrinkage!) ---
        GameObject mainMenu = CreateOrFind(menuRoot, "MainMenuPanel");
        RemoveAspectFitter(mainMenu);
        Image mainMenuBg = GetOrAdd<Image>(mainMenu);
        mainMenuBg.sprite = mainTemplate;
        mainMenuBg.color = Color.white;
        mainMenuBg.preserveAspect = true;
        SetupRect(mainMenu, menuRoot,
            anchorMin: Vector2.zero,
            anchorMax: Vector2.one,
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject actBtnObj = CreateSpriteButton(mainMenu, "Btn_ACT_Main",
            new Vector2(0.185f, 0.33f), new Vector2(0.378f, 0.62f),
            mainAct, "ACT", novecentoFont);
        GameObject itemsBtnObj = CreateSpriteButton(mainMenu, "Btn_ITEMS_Main",
            new Vector2(0.396f, 0.41f), new Vector2(0.654f, 0.70f),
            mainItems, "ITEMS", novecentoFont);
        GameObject restBtnObj = CreateSpriteButton(mainMenu, "Btn_REST_Main",
            new Vector2(0.674f, 0.30f), new Vector2(0.896f, 0.59f),
            mainRest, "REST", novecentoFont);

        // --- ACT SUBMENU (1716x367: exact same blue bar width, < BACK tab hangs -0.207 below) ---
        GameObject actSubMenu = CreateOrFind(menuRoot, "ActSubMenu");
        RemoveAspectFitter(actSubMenu);
        Image actSubBg = GetOrAdd<Image>(actSubMenu);
        actSubBg.sprite = actTemplate;
        actSubBg.color = Color.white;
        actSubBg.preserveAspect = true;
        SetupRect(actSubMenu, menuRoot,
            anchorMin: new Vector2(0f, -0.207f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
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

        // --- ITEMS SUBMENU (Exact Figma layout: centered ITEMS banner + right itemBox diamond popup) ---
        GameObject itemsSubMenu = CreateOrFind(menuRoot, "ItemsSubMenu");
        Image itemsContainerImg = itemsSubMenu.GetComponent<Image>();
        if (itemsContainerImg != null)
            itemsContainerImg.color = new Color(0, 0, 0, 0);
        RemoveAspectFitter(itemsSubMenu);
        SetupRect(itemsSubMenu, menuRoot,
            anchorMin: new Vector2(0.0f, 0.0f),
            anchorMax: new Vector2(1.0f, 1.0f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        itemsSubMenu.SetActive(false);

        GameObject itemsBannerObj = CreateOrFind(itemsSubMenu, "ItemsBanner");
        RemoveAspectFitter(itemsBannerObj);
        Image itemsBannerImg = GetOrAdd<Image>(itemsBannerObj);
        itemsBannerImg.sprite = itemsTemplate;
        itemsBannerImg.color = Color.white;
        itemsBannerImg.preserveAspect = true;
        SetupRect(itemsBannerObj, itemsSubMenu,
            anchorMin: new Vector2(0f, -0.207f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        GameObject itemsBackObj = CreateTextBackButton(itemsBannerObj, "Btn_ITEMS_Back",
            new Vector2(0.02f, -0.02f), new Vector2(0.22f, 0.18f), novecentoFont, itemsTemplate == null);

        foreach (string oldChild in new[] { "ItemsLabel", "ItemSlot_1", "ItemSlot_2", "ItemSlot_3", "ItemNameLabel", "Btn_ITEMS_Back" })
        {
            Transform oldT = itemsSubMenu.transform.Find(oldChild);
            if (oldT != null && oldT.parent == itemsSubMenu.transform)
                oldT.gameObject.SetActive(false);
        }

        // Right itemBox diamond popup (744x260) sitting cleanly to the right of ITEMS banner
        GameObject itemsPopupObj = CreateOrFind(itemsSubMenu, "ItemsSelectorPopup");
        RemoveAspectFitter(itemsPopupObj);
        Image itemsPopupImg = GetOrAdd<Image>(itemsPopupObj);
        itemsPopupImg.sprite = itemsBoxSprite;
        itemsPopupImg.color = Color.white;
        itemsPopupImg.preserveAspect = true;
        SetupRect(itemsPopupObj, itemsSubMenu,
            anchorMin: new Vector2(1.01f, 0.02f),
            anchorMax: new Vector2(1.45f, 0.88f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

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

        // --- REST SUBMENU (1716x367: exact same blue bar width, < BACK tab hangs -0.207 below) ---
        GameObject restSubMenu = CreateOrFind(menuRoot, "RestSubMenu");
        RemoveAspectFitter(restSubMenu);
        Image restSubBg = GetOrAdd<Image>(restSubMenu);
        restSubBg.sprite = restTemplate;
        restSubBg.color = Color.white;
        restSubBg.preserveAspect = true;
        SetupRect(restSubMenu, menuRoot,
            anchorMin: new Vector2(0f, -0.207f),
            anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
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
        uiCtrl.topBarPanel = topBar;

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
            uiCtrl.partyHudPanel = partyHud.gameObject;
            // Exact pixel-lock Figma temgroup proportions on 1920x1080 overlay
            RectTransform hudRt = partyHud.GetComponent<RectTransform>();
            if (hudRt != null)
            {
                hudRt.anchorMin = new Vector2(0f, 0.5f);
                hudRt.anchorMax = new Vector2(0f, 0.5f);
                hudRt.pivot = new Vector2(0f, 0.5f);
                hudRt.anchoredPosition = new Vector2(20f, 92f);
                hudRt.sizeDelta = new Vector2(356f, 514f);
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
                anchorMax: new Vector2(0.42f, 0.99f),
                pivot: new Vector2(0.5f, 0.5f),
                anchoredPos: new Vector2(10f, 0f),
                sizeDelta: Vector2.zero);
            teamBgRt.localEulerAngles = Vector3.zero;

            string[] cardNames = { "Card_Ally1", "Card_Ally2", "Card_Ally3" };
            float[] cardYPositions = { 136f, 0f, -136f };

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
                    cardRt.anchoredPosition = new Vector2(10f, cardYPositions[i]);
                    cardRt.sizeDelta = new Vector2(340f, 140f);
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
                        prt.anchoredPosition = new Vector2(-68f, 14f);
                        prt.sizeDelta = new Vector2(134f, 94f);
                        prt.localEulerAngles = Vector3.zero;
                    }
                }

                // Character name + Team/nameUnderline.png
                GameObject nameObj = CreateOrFind(cardT.gameObject, "NameText");
                TextMeshProUGUI nameTMP = GetOrAdd<TextMeshProUGUI>(nameObj);
                nameTMP.text = "ALLY";
                nameTMP.fontSize = 15;
                nameTMP.fontStyle = FontStyles.Bold;
                nameTMP.alignment = TextAlignmentOptions.Left;
                nameTMP.color = Color.white;
                nameTMP.raycastTarget = false;
                if (novecentoFont != null) nameTMP.font = novecentoFont;
                RectTransform nameRt = SetupRect(nameObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(64f, 28f),
                    sizeDelta: new Vector2(120f, 22f));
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
                    anchoredPos: new Vector2(54f, 16f),
                    sizeDelta: new Vector2(96f, 17f));
                ulRt.localEulerAngles = Vector3.zero;

                // Tilted StatusBar backing (Team/bgStatus.png at uniform 0.68x Figma scale)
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
                    anchoredPos: new Vector2(46f, -26f),
                    sizeDelta: new Vector2(176f, 62f));
                sbBgRt.localEulerAngles = Vector3.zero;
                sbBgObj.transform.SetAsLastSibling();

                // TOP BAR: HP Slider (bright red, on top of SP bar per user preference)
                Transform hpSliderT = cardT.Find("HP_Slider");
                if (hpSliderT != null)
                {
                    Slider hpSlider = ConfigureCardSlider(
                        hpSliderT.gameObject,
                        new Vector2(46f, -18.5f),
                        new Vector2(212f, 9.0f),
                        7.93f,
                        new Color(0.93f, 0.16f, 0.20f, 1f));
                    hpSliderT.SetAsLastSibling();
                    cardHpSliders[i] = hpSlider;
                }

                // Crisp pill border overlay for HP (Team/hp.png at 0.68x scale)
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
                    anchoredPos: new Vector2(46f, -18.5f),
                    sizeDelta: new Vector2(224f, 44f));
                hpFrameRt.localEulerAngles = Vector3.zero;
                hpFrameObj.transform.SetAsLastSibling();

                // BOTTOM BAR: SP/MN Slider (bright blue, below HP bar)
                Transform spSliderT = cardT.Find("SP_Slider");
                if (spSliderT != null)
                {
                    Slider spSlider = ConfigureCardSlider(
                        spSliderT.gameObject,
                        new Vector2(10f, -38.5f),
                        new Vector2(140f, 8.2f),
                        7.85f,
                        new Color(0.12f, 0.66f, 1f, 1f));
                    spSliderT.SetAsLastSibling();
                    cardSpSliders[i] = spSlider;
                }

                // Crisp pill border overlay for SP/MN (Team/mn.png at 0.68x scale)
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
                    anchoredPos: new Vector2(10f, -38.5f),
                    sizeDelta: new Vector2(150f, 33f));
                spFrameRt.localEulerAngles = Vector3.zero;
                spFrameObj.transform.SetAsLastSibling();

                // Dynamic HP remaining text (top) aligned cleanly left of HP bar with crisp shadow
                GameObject hpTextObj = CreateOrFind(cardT.gameObject, "HP_Text");
                TextMeshProUGUI hpTMP = GetOrAdd<TextMeshProUGUI>(hpTextObj);
                hpTMP.text = "100/100";
                hpTMP.fontSize = 12;
                hpTMP.fontStyle = FontStyles.Bold;
                hpTMP.alignment = TextAlignmentOptions.Right;
                hpTMP.color = Color.white;
                hpTMP.raycastTarget = false;
                if (novecentoFont != null) hpTMP.font = novecentoFont;
                Shadow hpTxtSh = GetOrAdd<Shadow>(hpTextObj);
                hpTxtSh.effectColor = new Color(0f, 0f, 0f, 0.9f);
                hpTxtSh.effectDistance = new Vector2(1.5f, -1.5f);
                RectTransform hpTxtRt = SetupRect(hpTextObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(-106f, -33f),
                    sizeDelta: new Vector2(72f, 18f));
                hpTxtRt.localEulerAngles = Vector3.zero;
                hpTextObj.transform.SetAsLastSibling();
                cardHpTexts[i] = hpTMP;

                // Dynamic SP remaining text (bottom) aligned cleanly left of SP bar with crisp shadow
                GameObject spTextObj = CreateOrFind(cardT.gameObject, "SP_Text");
                TextMeshProUGUI spTMP = GetOrAdd<TextMeshProUGUI>(spTextObj);
                spTMP.text = "50/50";
                spTMP.fontSize = 11;
                spTMP.fontStyle = FontStyles.Bold;
                spTMP.alignment = TextAlignmentOptions.Right;
                spTMP.color = new Color(0.75f, 0.92f, 1f, 1f);
                spTMP.raycastTarget = false;
                if (novecentoFont != null) spTMP.font = novecentoFont;
                Shadow spTxtSh = GetOrAdd<Shadow>(spTextObj);
                spTxtSh.effectColor = new Color(0f, 0f, 0f, 0.9f);
                spTxtSh.effectDistance = new Vector2(1.5f, -1.5f);
                RectTransform spTxtRt = SetupRect(spTextObj, cardT.gameObject,
                    anchorMin: new Vector2(0.5f, 0.5f),
                    anchorMax: new Vector2(0.5f, 0.5f),
                    pivot: new Vector2(0.5f, 0.5f),
                    anchoredPos: new Vector2(-106f, -48f),
                    sizeDelta: new Vector2(72f, 18f));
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

        // Pixel-matched Figma overlay staggered street formation with clean breathing room
        Vector3[] partyFormationPositions =
        {
            new Vector3(-4.58f,  0.28f, 0f),
            new Vector3(-1.60f,  0.68f, 0f),
            new Vector3(-3.05f, -1.04f, 0f)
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
                            partyFormationPositions[i % partyFormationPositions.Length],
                            groundShadowSprite);
                    }
                }
            }

            if (bm.bossUnit != null)
            {
                ConfigureBoss(bm.bossUnit.gameObject, bossControllers, bossNameTMP, groundShadowSprite);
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
                    partyFormationPositions[i],
                    groundShadowSprite);
            }
        }

        // ============================================================
        // 5. OFFICIAL FIGMA PAUSE, TEAM PARTY (+ SELECT), SETTINGS, WIN & LOSE SCREENS
        // ============================================================
        BuildPauseScreen(
            canvasObj,
            pauseBgSprite,
            pauseCitySprite,
            bigPauseSprite,
            pauseBackpackBtn,
            pauseMapBtn,
            pausePartyBtn,
            iconResume,
            iconRestart,
            iconTitleMenu,
            iconSettings,
            novecentoFont,
            out GameObject pausePanel,
            out Button pauseResumeBtn,
            out Button pauseRestartBtn,
            out Button pauseMenuBtn,
            out Button pauseSettingsBtn,
            out Button pausePartyBtnComp);

        BattleTeamPartyUI teamPartyUI = BuildTeamPartyScreen(
            canvasObj,
            bm,
            uiCtrl,
            iconRestart,
            iconResume,
            novecentoFont);

        BattleSettingsUI settingsUI = BuildSettingsScreen(
            canvasObj,
            bm,
            novecentoFont);

        uiCtrl.pauseScreenPanel = pausePanel;
        uiCtrl.btnPauseResume = pauseResumeBtn;
        uiCtrl.btnPauseRestart = pauseRestartBtn;
        uiCtrl.btnPauseBackToMenu = pauseMenuBtn;
        uiCtrl.btnPauseSettings = pauseSettingsBtn;
        uiCtrl.btnPauseParty = pausePartyBtnComp;
        uiCtrl.teamPartyUI = teamPartyUI;
        uiCtrl.settingsUI = settingsUI;

        BuildFigmaWinScreen(
            canvasObj,
            novecentoFont,
            out GameObject winPanel,
            out TextMeshProUGUI winSubTmp,
            out Button nextStageBtn,
            out Button winMenuBtn);

        BuildFigmaLoseScreen(
            canvasObj,
            bgCitySprite,
            gameOverDiscSprite,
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
        Debug.Log("Battle Scene updated to match Figma GAMEUILAZELITE at 16:9 (1920x1080)!");
    }

    static void BuildPauseScreen(
        GameObject canvasObj,
        Sprite pauseBgSprite,
        Sprite pauseCitySprite,
        Sprite bigPauseSprite,
        Sprite backpackBtnSprite,
        Sprite mapBtnSprite,
        Sprite partyBtnSprite,
        Sprite resumeIcon,
        Sprite restartIcon,
        Sprite menuIcon,
        Sprite settingsIcon,
        TMP_FontAsset font,
        out GameObject panelObj,
        out Button resumeButton,
        out Button restartButton,
        out Button backToMenuButton,
        out Button settingsButton,
        out Button partyButton)
    {
        panelObj = CreateOrFind(canvasObj, "PauseScreenPanel");
        Image bgImg = GetOrAdd<Image>(panelObj);
        bgImg.sprite = pauseBgSprite;
        bgImg.color = pauseBgSprite != null ? Color.white : new Color(0.95f, 0.97f, 1f, 0.96f);
        bgImg.preserveAspect = false;
        bgImg.raycastTarget = true;
        SetupRect(panelObj, canvasObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        panelObj.transform.SetAsLastSibling();

        // Exact Figma Paused (2005:61): upside-down blue city centered hanging from top (x:1052..2786, y:-74..1628)
        GameObject cityObj = CreateOrFind(panelObj, "UpsideDownCity");
        Image cityImg = GetOrAdd<Image>(cityObj);
        cityImg.sprite = pauseCitySprite;
        cityImg.color = pauseCitySprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
        cityImg.preserveAspect = true;
        cityImg.raycastTarget = false;
        SetupRect(cityObj, panelObj,
            anchorMin: new Vector2(0.274f, 0.246f),
            anchorMax: new Vector2(0.726f, 1.034f),
            pivot: new Vector2(0.5f, 1f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        // Exact Figma Paused (2005:61): huge tilted "PAUSE" centered over city & diagonal slash (x:946..2849, y:228..1214)
        GameObject bigPauseObj = CreateOrFind(panelObj, "BigPauseTitle");
        Image bigPauseImg = GetOrAdd<Image>(bigPauseObj);
        bigPauseImg.sprite = bigPauseSprite;
        bigPauseImg.color = bigPauseSprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
        bigPauseImg.preserveAspect = true;
        bigPauseImg.raycastTarget = false;
        SetupRect(bigPauseObj, panelObj,
            anchorMin: new Vector2(0.246f, 0.438f),
            anchorMax: new Vector2(0.742f, 0.895f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        // Top-left Figma icons: Main Menu (unhooked) + clickable Settings Gear icon
        GameObject menuObj = CreatePauseIconButton(panelObj, "Btn_PauseBackToMenu", "",
            menuIcon, new Vector2(0.015f, 0.895f), new Vector2(0.055f, 0.980f), font);

        GameObject settingsObj = CreateOrFind(panelObj, "PauseSettingsIcon");
        Image settingsImg = GetOrAdd<Image>(settingsObj);
        settingsImg.sprite = settingsIcon;
        settingsImg.color = settingsIcon != null ? Color.white : new Color(0.05f, 0.45f, 0.88f, 1f);
        settingsImg.preserveAspect = true;
        settingsImg.raycastTarget = true;
        SetupRect(settingsObj, panelObj,
            anchorMin: new Vector2(0.058f, 0.902f),
            anchorMax: new Vector2(0.098f, 0.982f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);
        Button settingsBtn = GetOrAdd<Button>(settingsObj);
        settingsBtn.targetGraphic = settingsImg;
        settingsBtn.transition = Selectable.Transition.ColorTint;
        ColorBlock scb = settingsBtn.colors;
        scb.normalColor = Color.white;
        scb.highlightedColor = new Color(0.78f, 0.90f, 1f, 1f);
        scb.pressedColor = new Color(0.58f, 0.78f, 0.98f, 1f);
        settingsBtn.colors = scb;

        // Top-right Figma controls: Restart + Play/Resume icon
        GameObject restartObj = CreatePauseIconButton(panelObj, "Btn_PauseRestart", "RESTART",
            restartIcon, new Vector2(0.865f, 0.885f), new Vector2(0.925f, 0.985f), font);

        GameObject resumeObj = CreatePauseIconButton(panelObj, "Btn_PauseResume", "RESUME",
            resumeIcon, new Vector2(0.930f, 0.885f), new Vector2(0.990f, 0.985f), font);

        // Right-side Figma tilted blue square icons: Backpack, Map, and clickable 3rd Party button
        CreatePauseDecorativeTile(panelObj, "PauseTile_Backpack", backpackBtnSprite,
            new Vector2(0.815f, 0.600f), new Vector2(0.985f, 0.895f), clickable: false);
        CreatePauseDecorativeTile(panelObj, "PauseTile_Map", mapBtnSprite,
            new Vector2(0.775f, 0.315f), new Vector2(0.955f, 0.625f), clickable: false);
        GameObject partyTileObj = CreatePauseDecorativeTile(panelObj, "PauseTile_Party", partyBtnSprite,
            new Vector2(0.700f, 0.045f), new Vector2(0.895f, 0.385f), clickable: true);

        resumeButton = resumeObj.GetComponent<Button>();
        restartButton = restartObj.GetComponent<Button>();
        backToMenuButton = menuObj.GetComponent<Button>();
        settingsButton = settingsBtn;
        partyButton = partyTileObj.GetComponent<Button>();

        panelObj.SetActive(false);
    }

    static GameObject CreatePauseDecorativeTile(GameObject parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, bool clickable)
    {
        GameObject obj = CreateOrFind(parent, name);
        Image img = GetOrAdd<Image>(obj);
        img.sprite = sprite;
        img.color = sprite != null ? Color.white : new Color(0.04f, 0.54f, 0.96f, 0.9f);
        img.preserveAspect = true;
        img.raycastTarget = clickable;
        SetupRect(obj, parent, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        if (clickable)
        {
            Button btn = GetOrAdd<Button>(obj);
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.84f, 0.94f, 1f, 1f);
            cb.pressedColor = new Color(0.66f, 0.84f, 1f, 1f);
            btn.colors = cb;
        }
        return obj;
    }

    // ============================================================
    // OFFICIAL FIGMA TEAM PARTY + TEAM PARTY SELECT SCREEN
    // ============================================================
    static BattleTeamPartyUI BuildTeamPartyScreen(
        GameObject canvasObj,
        BattleManager bm,
        BattleUIController uiCtrl,
        Sprite backIcon,
        Sprite resumeIcon,
        TMP_FontAsset font)
    {
        Sprite frameArt = LoadSprite($"{UI_TEAMPARTY_DIR}/team_slot_frame.png");
        Sprite sidebarBg = LoadSprite($"{UI_TEAMPARTY_DIR}/team_sidebar_bg.png");
        Sprite[] numberSprites =
        {
            LoadSprite($"{UI_TEAMPARTY_DIR}/team_number_1.png"),
            LoadSprite($"{UI_TEAMPARTY_DIR}/team_number_2.png"),
            LoadSprite($"{UI_TEAMPARTY_DIR}/team_number_3.png")
        };

        var heroEntries = new[]
        {
            new BattleTeamPartyUI.HeroVisualEntry
            {
                characterType = PartyCharacterType.SilverStriker,
                displayName = "YVES",
                tallPortrait = LoadSprite($"{UI_HEROES_DIR}/hero_yves_tall.png"),
                listRowSprite = LoadSprite($"{UI_HEROES_DIR}/hero_yves_list_row.png"),
                facePivot = new Vector2(0.55f, 0.18f)
            },
            new BattleTeamPartyUI.HeroVisualEntry
            {
                characterType = PartyCharacterType.CrimsonMage,
                displayName = "LUMI",
                tallPortrait = LoadSprite($"{UI_HEROES_DIR}/hero_lumi_tall.png"),
                listRowSprite = LoadSprite($"{UI_HEROES_DIR}/hero_lumi_list_row.png"),
                facePivot = new Vector2(0.52f, 0.20f)
            },
            new BattleTeamPartyUI.HeroVisualEntry
            {
                characterType = PartyCharacterType.CatRogue,
                displayName = "NERO",
                tallPortrait = LoadSprite($"{UI_HEROES_DIR}/hero_nero_tall.png"),
                listRowSprite = LoadSprite($"{UI_HEROES_DIR}/hero_nero_list_row.png"),
                facePivot = new Vector2(0.52f, 0.26f)
            },
            new BattleTeamPartyUI.HeroVisualEntry
            {
                characterType = PartyCharacterType.ShadowReaper,
                displayName = "RAVEN",
                tallPortrait = LoadSprite($"{UI_HEROES_DIR}/hero_raven_tall.png"),
                listRowSprite = LoadSprite($"{UI_HEROES_DIR}/hero_raven_list_row.png"),
                facePivot = new Vector2(0.53f, 0.19f)
            }
        };

        GameObject panelObj = CreateOrFind(canvasObj, "TeamPartyPanel");
        // Rebuild children cleanly on version upgrade so layout is guaranteed crisp
        for (int c = panelObj.transform.childCount - 1; c >= 0; c--)
            Object.DestroyImmediate(panelObj.transform.GetChild(c).gameObject);

        Image bgImg = GetOrAdd<Image>(panelObj);
        bgImg.sprite = null;
        bgImg.color = new Color(0.95f, 0.98f, 1.0f, 1f);
        bgImg.raycastTarget = true;
        SetupRect(panelObj, canvasObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        panelObj.transform.SetAsLastSibling();

        // Bottom pale-blue wash like Figma TeamPArty
        GameObject bottomWash = CreateOrFind(panelObj, "BottomPaleBlueWash");
        Image bwImg = GetOrAdd<Image>(bottomWash);
        bwImg.color = new Color(0.79f, 0.90f, 1f, 0.45f);
        bwImg.raycastTarget = false;
        SetupRect(bottomWash, panelObj, new Vector2(0f, 0f), new Vector2(1f, 0.18f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);

        // Giant faint "TEAM" watermark behind the 3 slanted cards
        GameObject watermarkObj = CreateOrFind(panelObj, "TeamWatermark");
        TextMeshProUGUI wmTMP = GetOrAdd<TextMeshProUGUI>(watermarkObj);
        wmTMP.text = "TEAM";
        wmTMP.fontSize = 360;
        wmTMP.fontStyle = FontStyles.Bold;
        wmTMP.alignment = TextAlignmentOptions.Left;
        wmTMP.color = new Color(0.76f, 0.88f, 1f, 0.48f);
        wmTMP.raycastTarget = false;
        if (font != null) wmTMP.font = font;
        SetupRect(watermarkObj, panelObj, new Vector2(0.02f, 0.16f), new Vector2(0.95f, 0.84f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Top-left Back arrow + Top-right Resume Play button (exact Figma TeamPArty top bar)
        GameObject backBtnObj = CreatePauseIconButton(panelObj, "Btn_TeamBack", "",
            backIcon, new Vector2(0.015f, 0.885f), new Vector2(0.068f, 0.975f), font);
        GameObject resumeBtnObj = CreatePauseIconButton(panelObj, "Btn_TeamResume", "",
            resumeIcon, new Vector2(0.932f, 0.885f), new Vector2(0.985f, 0.975f), font);

        // 3 Slanted Hero Slots (exact Figma 1920x1080 coordinates: Slot 2 flipped 180° with upright portrait!)
        Vector4[] slotRects =
        {
            new Vector4(356f, 565f, 225f, 643f),
            new Vector4(675f, 521f, 262f, 711f),
            new Vector4(987f, 575f, 243f, 706f)
        };
        Vector2[] numberCorners =
        {
            new Vector2(422f, 950f),
            new Vector2(665f, 907f),
            new Vector2(1002f, 928f)
        };
        Color shadowGrey = new Color32(44, 44, 44, 255);
        Color brightBlue = new Color(0f, 0.584f, 1f, 1f);
        Vector2 shadowOffset = new Vector2(-28f, -36f);

        Button[] slotButtons = new Button[3];
        Image[] slotPortraits = new Image[3];
        GameObject[] slotSelected = new GameObject[3];
        TextMeshProUGUI[] slotStats = new TextMeshProUGUI[3];

        for (int i = 0; i < 3; i++)
        {
            Vector4 r = slotRects[i];
            bool upsideDown = (i == 1);
            Vector3 flip = new Vector3(0f, 0f, upsideDown ? 180f : 0f);

            GameObject slotObj = CreateOrFind(panelObj, $"Slot_{i + 1}");
            RectTransform slotRt = SetupRect(slotObj, panelObj,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(r.x, -r.y), new Vector2(r.z, r.w));
            Image hitImg = GetOrAdd<Image>(slotObj);
            hitImg.color = new Color(1f, 1f, 1f, 0.001f);
            hitImg.raycastTarget = true;
            Button slotBtn = GetOrAdd<Button>(slotObj);
            slotBtn.targetGraphic = hitImg;
            slotBtn.transition = Selectable.Transition.None;
            slotButtons[i] = slotBtn;

            // Blue selection highlight ring when picking for this slot
            GameObject selRing = CreateOrFind(slotObj, "SelectedHighlight");
            Image selImg = GetOrAdd<Image>(selRing);
            selImg.sprite = frameArt;
            selImg.color = brightBlue;
            selImg.raycastTarget = false;
            RectTransform selRt = SetupRect(selRing, slotObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
            selRt.localEulerAngles = flip;
            selRing.SetActive(false);
            slotSelected[i] = selRing;

            // Hard dark Figma drop shadow behind slanted frame
            GameObject shObj = CreateOrFind(slotObj, "Shadow");
            Image shImg = GetOrAdd<Image>(shObj);
            shImg.sprite = frameArt;
            shImg.color = shadowGrey;
            shImg.raycastTarget = false;
            RectTransform shRt = SetupRect(shObj, slotObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), shadowOffset, Vector2.zero);
            shRt.localEulerAngles = flip;

            // Masked slanted frame + upright tall hero portrait inside
            GameObject frameObj = CreateOrFind(slotObj, "Frame");
            Image frameImg = GetOrAdd<Image>(frameObj);
            frameImg.sprite = frameArt;
            frameImg.color = Color.white;
            frameImg.raycastTarget = false;
            Mask mask = GetOrAdd<Mask>(frameObj);
            mask.showMaskGraphic = true;
            RectTransform frameRt = SetupRect(frameObj, slotObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            frameRt.localEulerAngles = flip;

            GameObject holderObj = CreateOrFind(frameObj, "PortraitHolder");
            RectTransform holderRt = SetupRect(holderObj, frameObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            holderRt.localEulerAngles = flip; // un-flip inside upside-down slot 2 so hero stands upright!

            GameObject portraitObj = CreateOrFind(holderObj, "Portrait");
            Image pImg = GetOrAdd<Image>(portraitObj);
            pImg.sprite = heroEntries[i % heroEntries.Length].tallPortrait;
            pImg.color = Color.white;
            pImg.raycastTarget = false;
            float artH = r.w * 1.25f;
            SetupRect(portraitObj, holderObj,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.53f, 0.81f),
                new Vector2(0f, -r.w * 0.22f), new Vector2(artH * 0.72f, artH));
            slotPortraits[i] = pImg;

            // Subtle dark bottom label tag showing active hero name + HP
            GameObject statObj = CreateOrFind(slotObj, "StatTag");
            TextMeshProUGUI stTMP = GetOrAdd<TextMeshProUGUI>(statObj);
            stTMP.text = "HERO";
            stTMP.fontSize = 18;
            stTMP.fontStyle = FontStyles.Bold;
            stTMP.alignment = TextAlignmentOptions.Center;
            stTMP.color = new Color(0.12f, 0.16f, 0.24f, 1f);
            stTMP.raycastTarget = false;
            if (font != null) stTMP.font = font;
            SetupRect(statObj, slotObj, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(40f, 30f));
            slotStats[i] = stTMP;
        }

        // Big blue 1 / 2 / 3 numbers layered over all slots (with dark offset shadow like Figma)
        GameObject numbersLayer = CreateOrFind(panelObj, "Numbers");
        SetupRect(numbersLayer, panelObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        for (int i = 0; i < 3; i++)
        {
            if (numberSprites[i] == null) continue;
            Vector2 numSize = new Vector2(numberSprites[i].rect.width, numberSprites[i].rect.height) * 0.5f;
            Vector2 corner = new Vector2(numberCorners[i].x, -numberCorners[i].y);

            GameObject nSh = CreateOrFind(numbersLayer, $"Number{i + 1}Shadow");
            Image nShImg = GetOrAdd<Image>(nSh);
            nShImg.sprite = numberSprites[i];
            nShImg.color = shadowGrey;
            nShImg.raycastTarget = false;
            SetupRect(nSh, numbersLayer, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, corner + new Vector2(-14f, -26f), numSize);

            GameObject nArt = CreateOrFind(numbersLayer, $"Number{i + 1}");
            Image nImg = GetOrAdd<Image>(nArt);
            nImg.sprite = numberSprites[i];
            nImg.color = Color.white;
            nImg.raycastTarget = false;
            SetupRect(nArt, numbersLayer, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, corner, numSize);
        }

        // Subtitle helper at bottom-left so player knows they can click any card
        GameObject clickTip = CreateOrFind(panelObj, "ClickHint");
        TextMeshProUGUI tipTMP = GetOrAdd<TextMeshProUGUI>(clickTip);
        tipTMP.text = "CLICK A SLOT (1, 2, OR 3) TO SWAP CHARACTER";
        tipTMP.fontSize = 20;
        tipTMP.fontStyle = FontStyles.Bold;
        tipTMP.alignment = TextAlignmentOptions.Left;
        tipTMP.color = new Color(0.08f, 0.36f, 0.72f, 0.88f);
        tipTMP.raycastTarget = false;
        if (font != null) tipTMP.font = font;
        SetupRect(clickTip, panelObj, new Vector2(0.03f, 0.02f), new Vector2(0.68f, 0.07f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);

        // ---- RIGHT SIDEBAR: Official Figma TeamPartySelec (485px wide blue panel) ----
        GameObject sideBar = CreateOrFind(panelObj, "TeamPartySelectSidebar");
        SetupRect(sideBar, panelObj, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(485f, 0f));

        GameObject sbShadow = CreateOrFind(sideBar, "LeftDropShadow");
        Image sbShImg = GetOrAdd<Image>(sbShadow);
        sbShImg.color = new Color(0f, 0f, 0f, 0.25f);
        sbShImg.raycastTarget = false;
        SetupRect(sbShadow, sideBar, Vector2.zero, new Vector2(0f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(24f, 0f));

        GameObject sbBg = CreateOrFind(sideBar, "Background");
        Image sbBgImg = GetOrAdd<Image>(sbBg);
        sbBgImg.sprite = sidebarBg;
        sbBgImg.color = sidebarBg != null ? Color.white : new Color(0.04f, 0.56f, 0.98f, 0.92f);
        sbBgImg.raycastTarget = true;
        SetupRect(sbBg, sideBar, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject sbHintObj = CreateOrFind(sideBar, "HintText");
        TextMeshProUGUI sbHintTMP = GetOrAdd<TextMeshProUGUI>(sbHintObj);
        sbHintTMP.text = "SELECT CHARACTER FOR SLOT 1";
        sbHintTMP.fontSize = 21;
        sbHintTMP.fontStyle = FontStyles.Bold;
        sbHintTMP.alignment = TextAlignmentOptions.Left;
        sbHintTMP.color = Color.white;
        sbHintTMP.raycastTarget = false;
        if (font != null) sbHintTMP.font = font;
        SetupRect(sbHintObj, sideBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(28f, -34f), new Vector2(-56f, 44f));

        Button[] heroRowBtns = new Button[heroEntries.Length];
        TextMeshProUGUI[] heroRowTags = new TextMeshProUGUI[heroEntries.Length];

        for (int h = 0; h < heroEntries.Length; h++)
        {
            GameObject rowObj = CreateOrFind(sideBar, $"HeroRow_{heroEntries[h].displayName}");
            SetupRect(rowObj, sideBar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -142f - h * 134f), new Vector2(435f, 112f));

            Image rowBg = GetOrAdd<Image>(rowObj);
            rowBg.sprite = heroEntries[h].listRowSprite;
            rowBg.color = Color.white;
            rowBg.preserveAspect = true;
            rowBg.raycastTarget = true;

            Button rowBtn = GetOrAdd<Button>(rowObj);
            rowBtn.targetGraphic = rowBg;
            rowBtn.transition = Selectable.Transition.ColorTint;
            ColorBlock rcb = rowBtn.colors;
            rcb.normalColor = Color.white;
            rcb.highlightedColor = new Color(0.86f, 0.95f, 1f, 1f);
            rcb.pressedColor = new Color(0.70f, 0.86f, 1f, 1f);
            rowBtn.colors = rcb;
            heroRowBtns[h] = rowBtn;

            // Status tag (SLOT 1 / SLOT 2 / SLOT 3 / BENCH) on right edge (hero_*_list_row.png already bakes the white hero name!)
            GameObject rTagObj = CreateOrFind(rowObj, "StatusTag");
            TextMeshProUGUI rtTMP = GetOrAdd<TextMeshProUGUI>(rTagObj);
            rtTMP.text = "BENCH";
            rtTMP.fontSize = 18;
            rtTMP.fontStyle = FontStyles.Bold;
            rtTMP.alignment = TextAlignmentOptions.Right;
            rtTMP.color = new Color(0.85f, 0.95f, 1f, 0.95f);
            rtTMP.raycastTarget = false;
            if (font != null) rtTMP.font = font;
            SetupRect(rTagObj, rowObj, new Vector2(0.68f, 0.16f), new Vector2(0.98f, 0.84f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
            heroRowTags[h] = rtTMP;
        }

        // Divider + "INSERT YOUR CHARACTERS" footer matching Figma TeamPartySelec
        GameObject divLine = CreateOrFind(sideBar, "FooterLine");
        Image dlImg = GetOrAdd<Image>(divLine);
        dlImg.color = new Color(1f, 1f, 1f, 0.85f);
        dlImg.raycastTarget = false;
        SetupRect(divLine, sideBar, new Vector2(0.10f, 0.19f), new Vector2(0.90f, 0.194f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject footerObj = CreateOrFind(sideBar, "FooterTitle");
        TextMeshProUGUI fTMP = GetOrAdd<TextMeshProUGUI>(footerObj);
        fTMP.text = "INSERT YOUR\nCHARACTERS";
        fTMP.fontSize = 36;
        fTMP.lineSpacing = -6f;
        fTMP.fontStyle = FontStyles.Bold;
        fTMP.alignment = TextAlignmentOptions.Center;
        fTMP.color = Color.white;
        fTMP.raycastTarget = false;
        if (font != null) fTMP.font = font;
        SetupRect(footerObj, sideBar, new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.18f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        sideBar.SetActive(false);

        BattleTeamPartyUI comp = GetOrAdd<BattleTeamPartyUI>(panelObj);
        comp.battleManager = bm;
        comp.uiController = uiCtrl;
        comp.btnBack = backBtnObj.GetComponent<Button>();
        comp.btnResume = resumeBtnObj.GetComponent<Button>();
        comp.slotButtons = slotButtons;
        comp.slotPortraits = slotPortraits;
        comp.slotSelectedHighlights = slotSelected;
        comp.slotStatLabels = slotStats;
        comp.sideBarPanel = sideBar;
        comp.sideBarHintText = sbHintTMP;
        comp.heroRowButtons = heroRowBtns;
        comp.heroRowStatusTags = heroRowTags;
        comp.heroEntries = heroEntries;

        panelObj.SetActive(false);
        return comp;
    }

    // ============================================================
    // OFFICIAL FIGMA SETTINGS SCREEN (Audio + Video)
    // ============================================================
    static BattleSettingsUI BuildSettingsScreen(
        GameObject canvasObj,
        BattleManager bm,
        TMP_FontAsset font)
    {
        Color ink = new Color(0.173f, 0.173f, 0.173f, 1f);
        Color blue = new Color(0f, 0.584f, 1f, 1f);

        Sprite bgArt = LoadSprite($"{UI_SETTINGS_DIR}/background.png");
        Sprite gearArt = LoadSprite($"{UI_SETTINGS_DIR}/gearIcon.png");
        Sprite trackArt = LoadSprite($"{UI_SETTINGS_DIR}/sliderTrack.png");
        Sprite knobArt = LoadSprite($"{UI_SETTINGS_DIR}/sliderKnob.png");
        Sprite dropFieldArt = LoadSprite($"{UI_SETTINGS_DIR}/dropdownField.png");
        Sprite dropArrowArt = LoadSprite($"{UI_SETTINGS_DIR}/dropdownArrow.png");

        GameObject panelObj = CreateOrFind(canvasObj, "SettingsScreenPanel");
        for (int c = panelObj.transform.childCount - 1; c >= 0; c--)
            Object.DestroyImmediate(panelObj.transform.GetChild(c).gameObject);

        Image bgImg = GetOrAdd<Image>(panelObj);
        bgImg.sprite = bgArt;
        bgImg.color = Color.white;
        bgImg.raycastTarget = true;
        SetupRect(panelObj, canvasObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        panelObj.transform.SetAsLastSibling();

        // Crisp white Figma Header (124px tall)
        GameObject headerObj = CreateOrFind(panelObj, "Header");
        Image hBg = GetOrAdd<Image>(headerObj);
        hBg.color = Color.white;
        hBg.raycastTarget = true;
        SetupRect(headerObj, panelObj, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 118f));

        GameObject gearObj = CreateOrFind(headerObj, "GearIcon");
        Image gImg = GetOrAdd<Image>(gearObj);
        gImg.sprite = gearArt;
        gImg.color = Color.white;
        gImg.preserveAspect = true;
        gImg.raycastTarget = false;
        SetupRect(gearObj, headerObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(52f, 52f));

        GameObject titleObj = CreateOrFind(headerObj, "Title");
        TextMeshProUGUI titleTMP = GetOrAdd<TextMeshProUGUI>(titleObj);
        titleTMP.text = "SETTINGS";
        titleTMP.fontSize = 36;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Left;
        titleTMP.color = ink;
        titleTMP.raycastTarget = false;
        if (font != null) titleTMP.font = font;
        SetupRect(titleObj, headerObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(114f, 0f), new Vector2(500f, 60f));

        // Top-right Close ("X") button
        GameObject closeObj = CreateOrFind(headerObj, "Btn_CloseSettings");
        Image closeImg = GetOrAdd<Image>(closeObj);
        closeImg.color = new Color(0.92f, 0.95f, 0.99f, 1f);
        closeImg.raycastTarget = true;
        Button closeBtn = GetOrAdd<Button>(closeObj);
        closeBtn.targetGraphic = closeImg;
        SetupRect(closeObj, headerObj, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-42f, 0f), new Vector2(130f, 52f));
        GameObject closeTxtObj = CreateOrFind(closeObj, "Text");
        TextMeshProUGUI closeTMP = GetOrAdd<TextMeshProUGUI>(closeTxtObj);
        closeTMP.text = "< BACK";
        closeTMP.fontSize = 22;
        closeTMP.fontStyle = FontStyles.Bold;
        closeTMP.alignment = TextAlignmentOptions.Center;
        closeTMP.color = ink;
        closeTMP.raycastTarget = false;
        if (font != null) closeTMP.font = font;
        SetupRect(closeTxtObj, closeObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Body container for AUDIO & VIDEO rows matching Figma Settings layout
        GameObject bodyObj = CreateOrFind(panelObj, "SettingsBody");
        SetupRect(bodyObj, panelObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform bodyRt = bodyObj.GetComponent<RectTransform>();
        bodyRt.offsetMin = new Vector2(96f, 40f);
        bodyRt.offsetMax = new Vector2(-96f, -138f);

        float curY = -12f;
        CreateSettingsSectionHeader(bodyObj, "Section_Audio", "AUDIO", curY, blue, font);
        curY -= 58f;

        CreateSettingsSliderRow(bodyObj, "Row_MasterVolume", LoadSprite($"{UI_SETTINGS_DIR}/rowMasterVolume.png"),
            "MASTER VOLUME", curY, trackArt, knobArt, ink, blue, font, out Slider masterSlider, out TextMeshProUGUI masterVal);
        curY -= 104f;

        CreateSettingsSliderRow(bodyObj, "Row_MusicVolume", LoadSprite($"{UI_SETTINGS_DIR}/rowMusicVolume.png"),
            "MUSIC VOLUME", curY, trackArt, knobArt, ink, blue, font, out Slider musicSlider, out TextMeshProUGUI musicVal);
        curY -= 104f;

        CreateSettingsSliderRow(bodyObj, "Row_SfxVolume", LoadSprite($"{UI_SETTINGS_DIR}/rowSfxVolume.png"),
            "SFX VOLUME", curY, trackArt, knobArt, ink, blue, font, out Slider sfxSlider, out TextMeshProUGUI sfxVal);
        curY -= 130f;

        CreateSettingsSectionHeader(bodyObj, "Section_Video", "VIDEO", curY, blue, font);
        curY -= 58f;

        CreateSettingsCycleRow(bodyObj, "Row_Fullscreen", LoadSprite($"{UI_SETTINGS_DIR}/rowFullscreen.png"),
            "FULLSCREEN", curY, dropFieldArt, dropArrowArt, ink, font, out Button fsBtn, out TextMeshProUGUI fsVal);
        curY -= 104f;

        CreateSettingsCycleRow(bodyObj, "Row_Resolution", LoadSprite($"{UI_SETTINGS_DIR}/rowResolution.png"),
            "RESOLUTION", curY, dropFieldArt, dropArrowArt, ink, font, out Button resBtn, out TextMeshProUGUI resVal);
        curY -= 104f;

        CreateSettingsCycleRow(bodyObj, "Row_VSync", LoadSprite($"{UI_SETTINGS_DIR}/rowVSync.png"),
            "VSYNC", curY, dropFieldArt, dropArrowArt, ink, font, out Button vsBtn, out TextMeshProUGUI vsVal);

        BattleSettingsUI comp = GetOrAdd<BattleSettingsUI>(panelObj);
        comp.battleManager = bm;
        comp.btnClose = closeBtn;
        comp.masterSlider = masterSlider;
        comp.musicSlider = musicSlider;
        comp.sfxSlider = sfxSlider;
        comp.masterValueText = masterVal;
        comp.musicValueText = musicVal;
        comp.sfxValueText = sfxVal;
        comp.btnFullscreenCycle = fsBtn;
        comp.fullscreenValueText = fsVal;
        comp.btnResolutionCycle = resBtn;
        comp.resolutionValueText = resVal;
        comp.btnVsyncCycle = vsBtn;
        comp.vsyncValueText = vsVal;

        panelObj.SetActive(false);
        return comp;
    }

    static void CreateSettingsSectionHeader(GameObject parent, string name, string text, float yPos, Color color, TMP_FontAsset font)
    {
        GameObject obj = CreateOrFind(parent, name);
        TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(obj);
        tmp.text = text;
        tmp.fontSize = 26;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = color;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        SetupRect(obj, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, yPos), new Vector2(0f, 44f));
    }

    static void CreateSettingsSliderRow(GameObject parent, string name, Sprite rowBg, string label, float yPos,
        Sprite trackArt, Sprite knobArt, Color ink, Color blue, TMP_FontAsset font,
        out Slider slider, out TextMeshProUGUI valueTMP)
    {
        GameObject rowObj = CreateOrFind(parent, name);
        Image rBg = GetOrAdd<Image>(rowObj);
        rBg.sprite = rowBg;
        rBg.color = rowBg != null ? Color.white : new Color(0.92f, 0.94f, 0.97f, 0.92f);
        rBg.raycastTarget = false;
        SetupRect(rowObj, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, yPos), new Vector2(0f, 96f));

        GameObject lblObj = CreateOrFind(rowObj, "Label");
        TextMeshProUGUI lblTMP = GetOrAdd<TextMeshProUGUI>(lblObj);
        lblTMP.text = label;
        lblTMP.fontSize = 26;
        lblTMP.fontStyle = FontStyles.Bold;
        lblTMP.alignment = TextAlignmentOptions.Left;
        lblTMP.color = ink;
        lblTMP.raycastTarget = false;
        if (font != null) lblTMP.font = font;
        SetupRect(lblObj, rowObj, new Vector2(0.03f, 0.10f), new Vector2(0.55f, 0.85f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject sliderObj = CreateOrFind(rowObj, "Slider");
        SetupRect(sliderObj, rowObj, new Vector2(0.62f, 0.25f), new Vector2(0.86f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        slider = GetOrAdd<Slider>(sliderObj);
        slider.minValue = 0f;
        slider.maxValue = 100f;
        slider.wholeNumbers = true;

        GameObject trackObj = CreateOrFind(sliderObj, "Background");
        Image tImg = GetOrAdd<Image>(trackObj);
        tImg.sprite = trackArt;
        tImg.color = Color.white;
        SetupRect(trackObj, sliderObj, new Vector2(0f, 0.36f), new Vector2(1f, 0.64f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject fillArea = CreateOrFind(sliderObj, "Fill Area");
        SetupRect(fillArea, sliderObj, new Vector2(0f, 0.36f), new Vector2(1f, 0.64f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject fillObj = CreateOrFind(fillArea, "Fill");
        Image fImg = GetOrAdd<Image>(fillObj);
        fImg.color = blue;
        SetupRect(fillObj, fillArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject handleArea = CreateOrFind(sliderObj, "Handle Slide Area");
        SetupRect(handleArea, sliderObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject handleObj = CreateOrFind(handleArea, "Handle");
        Image hImg = GetOrAdd<Image>(handleObj);
        hImg.sprite = knobArt;
        hImg.color = Color.white;
        hImg.preserveAspect = true;
        SetupRect(handleObj, handleArea, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));

        slider.fillRect = fillObj.GetComponent<RectTransform>();
        slider.handleRect = handleObj.GetComponent<RectTransform>();
        slider.targetGraphic = hImg;

        GameObject valObj = CreateOrFind(rowObj, "ValueText");
        valueTMP = GetOrAdd<TextMeshProUGUI>(valObj);
        valueTMP.text = "100%";
        valueTMP.fontSize = 24;
        valueTMP.fontStyle = FontStyles.Bold;
        valueTMP.alignment = TextAlignmentOptions.Right;
        valueTMP.color = ink;
        valueTMP.raycastTarget = false;
        if (font != null) valueTMP.font = font;
        SetupRect(valObj, rowObj, new Vector2(0.88f, 0.14f), new Vector2(0.97f, 0.80f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
    }

    static void CreateSettingsCycleRow(GameObject parent, string name, Sprite rowBg, string label, float yPos,
        Sprite fieldArt, Sprite arrowArt, Color ink, TMP_FontAsset font,
        out Button cycleButton, out TextMeshProUGUI valueTMP)
    {
        GameObject rowObj = CreateOrFind(parent, name);
        Image rBg = GetOrAdd<Image>(rowObj);
        rBg.sprite = rowBg;
        rBg.color = rowBg != null ? Color.white : new Color(0.92f, 0.94f, 0.97f, 0.92f);
        rBg.raycastTarget = false;
        SetupRect(rowObj, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, yPos), new Vector2(0f, 96f));

        GameObject lblObj = CreateOrFind(rowObj, "Label");
        TextMeshProUGUI lblTMP = GetOrAdd<TextMeshProUGUI>(lblObj);
        lblTMP.text = label;
        lblTMP.fontSize = 26;
        lblTMP.fontStyle = FontStyles.Bold;
        lblTMP.alignment = TextAlignmentOptions.Left;
        lblTMP.color = ink;
        lblTMP.raycastTarget = false;
        if (font != null) lblTMP.font = font;
        SetupRect(lblObj, rowObj, new Vector2(0.03f, 0.10f), new Vector2(0.55f, 0.85f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject btnObj = CreateOrFind(rowObj, "OptionButton");
        Image btnImg = GetOrAdd<Image>(btnObj);
        btnImg.sprite = fieldArt;
        btnImg.color = Color.white;
        btnImg.raycastTarget = true;
        cycleButton = GetOrAdd<Button>(btnObj);
        cycleButton.targetGraphic = btnImg;
        SetupRect(btnObj, rowObj, new Vector2(0.62f, 0.16f), new Vector2(0.96f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject valObj = CreateOrFind(btnObj, "ValueText");
        valueTMP = GetOrAdd<TextMeshProUGUI>(valObj);
        valueTMP.text = "ON";
        valueTMP.fontSize = 22;
        valueTMP.fontStyle = FontStyles.Bold;
        valueTMP.alignment = TextAlignmentOptions.Left;
        valueTMP.color = ink;
        valueTMP.raycastTarget = false;
        if (font != null) valueTMP.font = font;
        SetupRect(valObj, btnObj, new Vector2(0.08f, 0.0f), new Vector2(0.84f, 1.0f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject arrObj = CreateOrFind(btnObj, "Arrow");
        Image arrImg = GetOrAdd<Image>(arrObj);
        arrImg.sprite = arrowArt;
        arrImg.color = Color.white;
        arrImg.preserveAspect = true;
        arrImg.raycastTarget = false;
        SetupRect(arrObj, btnObj, new Vector2(0.86f, 0.25f), new Vector2(0.95f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
    }

    static void BuildFigmaWinScreen(
        GameObject canvasObj,
        TMP_FontAsset font,
        out GameObject panelObj,
        out TextMeshProUGUI subtitleTMP,
        out Button nextStageButton,
        out Button backToMenuButton)
    {
        // Exact match to Figma 'finish' (4290:104): clean dark veil over combat + bold STAGE CLEARED + right white bar
        panelObj = CreateOrFind(canvasObj, "WinScreenPanel");
        Image veilImg = GetOrAdd<Image>(panelObj);
        veilImg.sprite = null;
        veilImg.color = new Color(0.04f, 0.06f, 0.11f, 0.62f);
        veilImg.raycastTarget = true;
        SetupRect(panelObj, canvasObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        panelObj.transform.SetAsLastSibling();

        // Hide legacy Card if migrating from old WinScreenPanel
        Transform oldCard = panelObj.transform.Find("Card");
        if (oldCard != null) oldCard.gameObject.SetActive(false);

        // Right-edge crisp white vertical accent bar with dark shadow lip (Figma Group 36: x=3596..3840, y=0..1607)
        GameObject barShadow = CreateOrFind(panelObj, "RightBarShadow");
        Image bsImg = GetOrAdd<Image>(barShadow);
        bsImg.color = new Color(0.14f, 0.14f, 0.17f, 0.95f);
        bsImg.raycastTarget = false;
        SetupRect(barShadow, panelObj, new Vector2(0.932f, 0.242f), new Vector2(1.0f, 1.0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

        GameObject rightBar = CreateOrFind(panelObj, "RightAccentBar");
        Image rbImg = GetOrAdd<Image>(rightBar);
        rbImg.color = Color.white;
        rbImg.raycastTarget = false;
        SetupRect(rightBar, panelObj, new Vector2(0.936f, 0.256f), new Vector2(1.0f, 1.0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

        // Bold "STAGE\nCLEARED" typography with hard dark offset shadow (Figma Group 35: x=1557..3596, y=615..1401)
        GameObject titleObj = CreateOrFind(panelObj, "StageClearedTitle");
        TextMeshProUGUI titleTMP = GetOrAdd<TextMeshProUGUI>(titleObj);
        titleTMP.text = "STAGE\nCLEARED";
        titleTMP.fontSize = 148;
        titleTMP.lineSpacing = -18f;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Left;
        titleTMP.color = Color.white;
        titleTMP.raycastTarget = false;
        if (font != null) titleTMP.font = font;
        Shadow titleShadow = GetOrAdd<Shadow>(titleObj);
        titleShadow.effectColor = new Color(0.15f, 0.16f, 0.19f, 1f);
        titleShadow.effectDistance = new Vector2(10f, -10f);
        SetupRect(titleObj, panelObj, new Vector2(0.405f, 0.34f), new Vector2(0.93f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Subtle boss defeated subtitle below STAGE CLEARED
        GameObject subObj = CreateOrFind(panelObj, "SubtitleText");
        subtitleTMP = GetOrAdd<TextMeshProUGUI>(subObj);
        subtitleTMP.text = "BOSS DEFEATED!";
        subtitleTMP.fontSize = 24;
        subtitleTMP.fontStyle = FontStyles.Bold;
        subtitleTMP.alignment = TextAlignmentOptions.Left;
        subtitleTMP.color = new Color(0.86f, 0.94f, 1f, 1f);
        subtitleTMP.raycastTarget = false;
        if (font != null) subtitleTMP.font = font;
        Shadow subShadow = GetOrAdd<Shadow>(subObj);
        subShadow.effectColor = new Color(0.05f, 0.08f, 0.14f, 0.95f);
        subShadow.effectDistance = new Vector2(3f, -3f);
        SetupRect(subObj, panelObj, new Vector2(0.41f, 0.27f), new Vector2(0.90f, 0.34f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Action buttons styled cleanly to match Figma typography
        GameObject nextBtnObj = CreateFigmaTextButton(panelObj, "Btn_NextStage", "NEXT STAGE",
            new Vector2(0.41f, 0.16f), new Vector2(0.64f, 0.24f), new Color(0.04f, 0.53f, 0.94f, 0.96f), font);

        GameObject menuBtnObj = CreateFigmaTextButton(panelObj, "Btn_WinBackToMenu", "BACK TO MENU",
            new Vector2(0.66f, 0.16f), new Vector2(0.89f, 0.24f), new Color(0.16f, 0.20f, 0.28f, 0.96f), font);
        Outline menuOutline = GetOrAdd<Outline>(menuBtnObj);
        menuOutline.effectColor = new Color(1f, 1f, 1f, 0.85f);
        menuOutline.effectDistance = new Vector2(2f, -2f);

        nextStageButton = nextBtnObj.GetComponent<Button>();
        backToMenuButton = menuBtnObj.GetComponent<Button>();
        panelObj.SetActive(false);
    }

    static void BuildFigmaLoseScreen(
        GameObject canvasObj,
        Sprite bgCitySprite,
        Sprite discSprite,
        TMP_FontAsset font,
        out GameObject panelObj,
        out TextMeshProUGUI subtitleTMP,
        out Button restartButton,
        out Button quitButton)
    {
        // Exact match to Figma 'Gameover2' (2162:51): blue-tinted city street + white left bar + disc + GAME OVER + RETRY/QUIT
        panelObj = CreateOrFind(canvasObj, "LoseScreenPanel");
        Image bgImg = GetOrAdd<Image>(panelObj);
        bgImg.sprite = bgCitySprite;
        bgImg.color = bgCitySprite != null ? new Color(0.28f, 0.58f, 0.95f, 1f) : new Color(0.08f, 0.34f, 0.72f, 0.98f);
        bgImg.preserveAspect = false;
        bgImg.raycastTarget = true;
        SetupRect(panelObj, canvasObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        panelObj.transform.SetAsLastSibling();

        Transform oldCard = panelObj.transform.Find("Card");
        if (oldCard != null) oldCard.gameObject.SetActive(false);

        // Translucent Lazulite blue wash overlay over city background (Figma Rectangle 34)
        GameObject washObj = CreateOrFind(panelObj, "BlueWash");
        Image washImg = GetOrAdd<Image>(washObj);
        washImg.color = new Color(0.06f, 0.38f, 0.80f, 0.46f);
        washImg.raycastTarget = false;
        SetupRect(washObj, panelObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Left vertical white sidebar with dark bottom edge shadow (Figma Group 34: x=0..244, y=0..1607)
        GameObject leftShadow = CreateOrFind(panelObj, "LeftBarShadow");
        Image lsImg = GetOrAdd<Image>(leftShadow);
        lsImg.color = new Color(0.14f, 0.14f, 0.17f, 0.96f);
        lsImg.raycastTarget = false;
        SetupRect(leftShadow, panelObj, new Vector2(0f, 0.242f), new Vector2(0.064f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);

        GameObject leftBar = CreateOrFind(panelObj, "LeftAccentBar");
        Image lbImg = GetOrAdd<Image>(leftBar);
        lbImg.color = Color.white;
        lbImg.raycastTarget = false;
        SetupRect(leftBar, panelObj, new Vector2(0f, 0.256f), new Vector2(0.064f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);

        // Official cracked blue vinyl/disc emblem at top-left (Figma recplayer: x=26, y=26)
        GameObject discObj = CreateOrFind(panelObj, "GameOverDisc");
        Image discImg = GetOrAdd<Image>(discObj);
        discImg.sprite = discSprite;
        discImg.color = discSprite != null ? Color.white : new Color(0.04f, 0.54f, 0.96f, 1f);
        discImg.preserveAspect = true;
        discImg.raycastTarget = false;
        SetupRect(discObj, panelObj, new Vector2(0.006f, 0.898f), new Vector2(0.060f, 0.986f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Huge bold "GAME\nOVER" typography with hard dark offset shadow (Figma Group 35: x=297..1550, y=610..1395)
        GameObject titleObj = CreateOrFind(panelObj, "GameOverTitle");
        TextMeshProUGUI titleTMP = GetOrAdd<TextMeshProUGUI>(titleObj);
        titleTMP.text = "GAME\nOVER";
        titleTMP.fontSize = 156;
        titleTMP.lineSpacing = -16f;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Left;
        titleTMP.color = Color.white;
        titleTMP.raycastTarget = false;
        if (font != null) titleTMP.font = font;
        Shadow titleShadow = GetOrAdd<Shadow>(titleObj);
        titleShadow.effectColor = new Color(0.14f, 0.15f, 0.18f, 1f);
        titleShadow.effectDistance = new Vector2(10f, -10f);
        SetupRect(titleObj, panelObj, new Vector2(0.078f, 0.33f), new Vector2(0.52f, 0.74f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Subtle defeat reason subtitle
        GameObject subObj = CreateOrFind(panelObj, "SubtitleText");
        subtitleTMP = GetOrAdd<TextMeshProUGUI>(subObj);
        subtitleTMP.text = "ALL PARTY MEMBERS DOWNED";
        subtitleTMP.fontSize = 22;
        subtitleTMP.fontStyle = FontStyles.Bold;
        subtitleTMP.alignment = TextAlignmentOptions.Left;
        subtitleTMP.color = new Color(0.88f, 0.95f, 1f, 0.95f);
        subtitleTMP.raycastTarget = false;
        if (font != null) subtitleTMP.font = font;
        SetupRect(subObj, panelObj, new Vector2(0.082f, 0.26f), new Vector2(0.52f, 0.33f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Right-side Figma RETRY & QUIT clean text buttons (Figma Group 33: x=3132..3774, y=800..1164)
        GameObject retryBtnObj = CreateFigmaGhostMenuButton(panelObj, "Btn_Restart", ">  RETRY",
            new Vector2(0.76f, 0.54f), new Vector2(0.97f, 0.64f), font);

        GameObject quitBtnObj = CreateFigmaGhostMenuButton(panelObj, "Btn_LoseBackToMenu", "QUIT",
            new Vector2(0.76f, 0.43f), new Vector2(0.97f, 0.53f), font);

        restartButton = retryBtnObj.GetComponent<Button>();
        quitButton = quitBtnObj.GetComponent<Button>();
        panelObj.SetActive(false);
    }

    static GameObject CreateFigmaTextButton(GameObject parent, string name, string label,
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
        cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        btn.colors = cb;

        Shadow sh = GetOrAdd<Shadow>(btnObj);
        sh.effectColor = new Color(0.05f, 0.06f, 0.10f, 0.90f);
        sh.effectDistance = new Vector2(5f, -5f);

        SetupRect(btnObj, parent, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject textObj = CreateOrFind(btnObj, "Text");
        textObj.SetActive(true);
        TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(textObj);
        tmp.text = label;
        tmp.fontSize = 24;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        SetupRect(textObj, btnObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        return btnObj;
    }

    static GameObject CreateFigmaGhostMenuButton(GameObject parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, TMP_FontAsset font)
    {
        GameObject btnObj = CreateOrFind(parent, name);
        Image img = GetOrAdd<Image>(btnObj);
        img.sprite = null;
        img.color = new Color(1f, 1f, 1f, 0.001f);
        img.raycastTarget = true;

        Button btn = GetOrAdd<Button>(btnObj);
        btn.transition = Selectable.Transition.ColorTint;
        SetupRect(btnObj, parent, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject textObj = CreateOrFind(btnObj, "Text");
        textObj.SetActive(true);
        TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(textObj);
        tmp.text = label;
        tmp.fontSize = 42;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Right;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        Shadow sh = GetOrAdd<Shadow>(textObj);
        sh.effectColor = new Color(0.10f, 0.12f, 0.16f, 1f);
        sh.effectDistance = new Vector2(5f, -5f);
        SetupRect(textObj, btnObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        btn.targetGraphic = tmp;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.78f, 0.92f, 1f, 1f);
        cb.pressedColor = new Color(0.60f, 0.80f, 1f, 1f);
        btn.colors = cb;

        return btnObj;
    }

    static GameObject CreatePauseIconButton(
        GameObject parent,
        string name,
        string label,
        Sprite iconSprite,
        Vector2 anchorMin,
        Vector2 anchorMax,
        TMP_FontAsset font)
    {
        GameObject btnObj = CreateOrFind(parent, name);
        Image hitImg = GetOrAdd<Image>(btnObj);
        hitImg.sprite = null;
        hitImg.color = new Color(1f, 1f, 1f, 0.001f); // invisible click area covering icon + label
        hitImg.raycastTarget = true;

        Button btn = GetOrAdd<Button>(btnObj);
        btn.transition = Selectable.Transition.ColorTint;
        SetupRect(btnObj, parent, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        GameObject iconObj = CreateOrFind(btnObj, "Icon");
        Image iconImg = GetOrAdd<Image>(iconObj);
        iconImg.sprite = iconSprite;
        iconImg.color = iconSprite != null ? Color.white : new Color(0.02f, 0.44f, 0.85f, 1f);
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        SetupRect(iconObj, btnObj,
            anchorMin: new Vector2(0.12f, 0.24f),
            anchorMax: new Vector2(0.88f, 0.98f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        btn.targetGraphic = iconImg;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.82f, 0.92f, 1f, 1f);
        cb.pressedColor = new Color(0.65f, 0.80f, 0.96f, 1f);
        btn.colors = cb;

        GameObject textObj = CreateOrFind(btnObj, "Text");
        textObj.SetActive(true);
        TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(textObj);
        tmp.text = label;
        tmp.fontSize = 22;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.05f, 0.19f, 0.38f, 1f);
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        SetupRect(textObj, btnObj,
            anchorMin: new Vector2(-0.15f, 0.0f),
            anchorMax: new Vector2(1.15f, 0.24f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            sizeDelta: Vector2.zero);

        return btnObj;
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
        ctrl.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);

        Sprite[] idleFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Idle", idleCount);
        Sprite[] walkFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Walk", walkCount);
        Sprite[] atkFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Attack", atkCount);
        Sprite[] specFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Special", specCount);
        Sprite[] hurtFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Hurt", hurtCount);
        Sprite[] downedFrames = LoadSequence($"{FRIENDLY_ANIM_FRAMES_DIR}/{charKey}/Downed", downedCount);

        AnimationClip walkClip = walkFrames.Length > 0
            ? CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Walk.anim", walkFrames, 14f, true)
            : null;

        AnimationClip idleClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Idle.anim", idleFrames, 6f, true);
        AnimationClip atkClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Attack.anim", atkFrames, 15f, false);
        AnimationClip specClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Special.anim", specFrames, 13f, false);
        AnimationClip hurtClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Hurt.anim", hurtFrames, 9f, false);
        AnimationClip downedClip = CreateSpriteAnimClip($"{FRIENDLY_ANIMATORS_DIR}/{charKey}_Downed.anim", downedFrames, 8f, false);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        if (walkClip != null)
        {
            AnimatorState walkState = sm.AddState("Walk");
            walkState.motion = walkClip;
            var idleToWalk = idleState.AddTransition(walkState);
            idleToWalk.AddCondition(AnimatorConditionMode.If, 0, "IsWalking");
            idleToWalk.hasExitTime = false;
            idleToWalk.duration = 0f;
            var walkToIdle = walkState.AddTransition(idleState);
            walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWalking");
            walkToIdle.hasExitTime = false;
            walkToIdle.duration = 0f;
        }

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

        if (expWalk.Length > 0)
            CreateSpriteAnimClip($"{BOSS_ANIMATORS_DIR}/Experiment819_Walk.anim", expWalk, 8f, true);

        result[BossType.Experiment819] = BuildBossController(
            "Experiment819",
            expIdlePingPong, 6f,
            expAtk, 10f,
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
        Sprite[] dieFrames, float dieFps)
    {
        string ctrlPath = $"{BOSS_ANIMATORS_DIR}/{bossKey}.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            AssetDatabase.DeleteAsset(ctrlPath);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimationClip idleClip = CreateSpriteAnimClip($"{BOSS_ANIMATORS_DIR}/{bossKey}_Idle.anim", idleFrames, idleFps, true);
        AnimationClip atkClip = CreateSpriteAnimClip($"{BOSS_ANIMATORS_DIR}/{bossKey}_Attack.anim", atkFrames, atkFps, false);
        AnimationClip hurtClip = CreateSpriteAnimClip($"{BOSS_ANIMATORS_DIR}/{bossKey}_Hurt.anim", hurtFrames, hurtFps, false);
        AnimationClip dieClip = CreateSpriteAnimClip($"{BOSS_ANIMATORS_DIR}/{bossKey}_Die.anim", dieFrames, dieFps, false);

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

    static void ConfigureBoss(GameObject bossObj, Dictionary<BossType, RuntimeAnimatorController> controllers, TextMeshProUGUI bossNameTMP, Sprite groundShadowSprite)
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
        bossSr.sortingLayerName = "Characters";
        bossSr.sortingOrder = 5;

        GetOrAdd<Animator>(bossObj);
        BossAnimator bossAnim = GetOrAdd<BossAnimator>(bossObj);

        controllers.TryGetValue(BossType.Experiment819, out var expCtrl);
        controllers.TryGetValue(BossType.SludgeCore, out var scCtrl);
        controllers.TryGetValue(BossType.WastesUnit, out var waCtrl);

        // Pixel-matched to Figma Spider/Boss zone on right side of street
        bossObj.transform.localPosition = new Vector3(5.12f, 1.02f, 0f);

        bossAnim.presets = new[]
        {
            new BossAnimator.BossPreset
            {
                bossType = BossType.Experiment819,
                displayName = "EXPERIMENT 819",
                previewSprite = expIdle,
                controller = expCtrl,
                flipX = false,
                scale = new Vector3(2.25f, 2.25f, 1f)
            },
            new BossAnimator.BossPreset
            {
                bossType = BossType.SludgeCore,
                displayName = "SLUDGE CORE",
                previewSprite = scIdle,
                controller = scCtrl,
                flipX = false,
                scale = new Vector3(1.85f, 1.85f, 1f)
            },
            new BossAnimator.BossPreset
            {
                bossType = BossType.WastesUnit,
                displayName = "W.ASTES UNIT",
                previewSprite = waIdle,
                controller = waCtrl,
                flipX = false,
                scale = new Vector3(1.95f, 1.95f, 1f)
            }
        };

        bossAnim.ApplyBossPreset(bossAnim.activeBoss);

        // Ground contact shadow beneath the boss
        if (groundShadowSprite != null)
        {
            GameObject shadowObj = CreateOrFindWorldChild(bossObj, "GroundShadow");
            SpriteRenderer shSr = GetOrAdd<SpriteRenderer>(shadowObj);
            shSr.sprite = groundShadowSprite;
            shSr.color = new Color(1f, 1f, 1f, 0.78f);
            shSr.sortingLayerName = "Characters";
            shSr.sortingOrder = 0;
            shadowObj.transform.localPosition = new Vector3(0f, -1.24f, 0f);
            shadowObj.transform.localScale = new Vector3(1.50f, 0.95f, 1f);
        }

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

            TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
            bool standaloneCompressed = standalone.overridden && standalone.textureCompression != TextureImporterCompression.Uncompressed;

            bool needsReimport = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || !importer.alphaIsTransparency
                || importer.filterMode != filterMode
                || importer.isReadable != readable
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || standaloneCompressed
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
                importer.maxTextureSize = 2048;

                standalone.name = "Standalone";
                standalone.overridden = false;
                standalone.textureCompression = TextureImporterCompression.Uncompressed;
                standalone.maxTextureSize = 2048;
                importer.SetPlatformTextureSettings(standalone);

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
        Vector3 formationPos,
        Sprite groundShadowSprite)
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
        if (unitSr != null)
        {
            unitSr.sortingLayerName = "Characters";
            // Lower-Y characters sit visually closer to the camera and sort cleanly in front
            unitSr.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(6f - formationPos.y * 2f), 2, 12);
        }
        int sortingLayerId = unitSr != null ? unitSr.sortingLayerID : 0;
        int baseOrder = unitSr != null ? unitSr.sortingOrder : 5;

        // Ground contact shadow beneath character feet so they feel planted on the road
        if (groundShadowSprite != null)
        {
            GameObject shadowObj = CreateOrFindWorldChild(unitObj, "GroundShadow");
            SpriteRenderer shSr = GetOrAdd<SpriteRenderer>(shadowObj);
            shSr.sprite = groundShadowSprite;
            shSr.color = new Color(1f, 1f, 1f, 0.72f);
            shSr.sortingLayerID = sortingLayerId;
            shSr.sortingOrder = 0;
            shadowObj.transform.localPosition = new Vector3(0f, -0.78f, 0f);
            shadowObj.transform.localScale = new Vector3(0.95f, 0.65f, 1f);
        }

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
        sr.sortingLayerName = "Background";
        sr.sortingOrder = 0;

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
        // Official Figma item icons are crisp white silhouettes, tinted dark ink inside the white rounded slot squares
        iconImg.color = new Color(0.08f, 0.13f, 0.22f, alpha);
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
