using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One-off: builds MapScene.unity and Prefabs/MapNode.prefab with placeholder art (UI/Map/Placeholder),
// adds MapScene to the build list and points the main menu's New Game at it.
// Run from the menu: Lazulite > Build Map Scene. Delete afterwards.
static class MapSceneBuilder
{
    const string ScenePath = "Assets/Scenes/MapScene.unity";
    const string NodePath = "Assets/Scenes/Prefabs/MapNode.prefab";
    const string MenuScenePath = "Assets/Scenes/MainMenuScene.unity";
    const string HudPath = "Assets/Scenes/Prefabs/SharedGameHUD.prefab";
    const string Art = "Assets/Scenes/Assets/UI/Map/Placeholder/";

    static readonly Color Blue = new Color(0f, 0.584f, 1f);
    static readonly Color Ink = new Color(0.173f, 0.173f, 0.173f);
    static TMP_FontAsset font;

    [MenuItem("Lazulite/Build Map Scene")]
    static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            LazuliteAutoBuild.Dialog("Map Scene", ScenePath + " already exists. Nothing was changed.", "OK");
            return;
        }
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            StageUtility.GoToMainStage();
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
        font = hud != null ? hud.GetComponentInChildren<TMP_Text>(true)?.font : null;
        if (font == null) font = TMP_Settings.defaultFontAsset;

        MapNodeView nodePrefab = BuildNodePrefab();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraGo.tag = "MainCamera";
        var camera = cameraGo.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.white;
        camera.orthographic = true;
        cameraGo.transform.position = new Vector3(0f, 0f, -10f);

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var canvasGo = new GameObject("MapCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;
        Transform canvas = canvasGo.transform;

        Image background = NewImage("Background", canvas, null, Color.white);
        Stretch(background.rectTransform);
        background.raycastTarget = false;
        Image fade = NewImage("BottomFade", canvas, LoadArt("bottomFade"), Color.white);
        Stretch(fade.rectTransform);
        fade.rectTransform.anchorMax = new Vector2(1f, 0.32f);
        fade.raycastTarget = false;

        // Scroll view: Viewport (masked) > Content > Lines, Nodes.
        var scrollGo = new GameObject("MapScroll", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(canvas, false);
        Stretch((RectTransform)scrollGo.transform);
        var scroll = scrollGo.GetComponent<ScrollRect>();
        Image viewport = NewImage("Viewport", scrollGo.transform, null, new Color(1f, 1f, 1f, 0f));
        Stretch(viewport.rectTransform);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = NewRect("Content", viewport.transform);
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.sizeDelta = new Vector2(1920f, 0f);
        RectTransform lines = NewRect("Lines", content);
        Stretch(lines);
        RectTransform nodes = NewRect("Nodes", content);
        Stretch(nodes);
        scroll.viewport = viewport.rectTransform;
        scroll.content = content;
        scroll.horizontal = true;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        RectTransform youAreHere = BuildYouAreHere(nodes);

        Button left = BuildArrow("LeftArrow", canvas, new Vector2(0f, 1f), new Vector2(60f, -60f), 180f);
        Button right = BuildArrow("RightArrow", canvas, new Vector2(1f, 1f), new Vector2(-60f, -60f), 0f);

        TMP_Text info = NewText("Info", canvas, "CHAPTER 1   SEED 0", 22, Ink, TextAlignmentOptions.BottomLeft);
        info.rectTransform.anchorMin = info.rectTransform.anchorMax = info.rectTransform.pivot = Vector2.zero;
        info.rectTransform.anchoredPosition = new Vector2(40f, 32f);
        info.rectTransform.sizeDelta = new Vector2(700f, 70f);
        info.alpha = 0.6f;

        // Pause menu (Esc / P): the same shared HUD the dialogue scenes use. Its dialogue top bar hides itself here.
        var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scenes/Prefabs/SharedGameHUD.prefab");
        if (hudPrefab != null)
        {
            var hudObj = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, canvas);
            var hudRect = (RectTransform)hudObj.transform;
            hudRect.anchorMin = Vector2.zero;
            hudRect.anchorMax = Vector2.one;
            hudRect.offsetMin = hudRect.offsetMax = Vector2.zero;
        }

        var viewGo = new GameObject("MapView", typeof(MapView));
        var so = new SerializedObject(viewGo.GetComponent<MapView>());
        so.FindProperty("scroll").objectReferenceValue = scroll;
        so.FindProperty("lineLayer").objectReferenceValue = lines;
        so.FindProperty("nodeLayer").objectReferenceValue = nodes;
        // Reload after NewScene: the reference taken before it can come back empty.
        so.FindProperty("loadingScreenPrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<LoadingScreenUI>("Assets/Scenes/Prefabs/LoadingCanvas.prefab");
        so.FindProperty("nodePrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>(NodePath).GetComponent<MapNodeView>();
        so.FindProperty("youAreHere").objectReferenceValue = youAreHere;
        so.FindProperty("leftArrow").objectReferenceValue = left;
        so.FindProperty("rightArrow").objectReferenceValue = right;
        so.FindProperty("infoText").objectReferenceValue = info;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuild();
        PointMenuAtMap();
        EditorSceneManager.OpenScene(ScenePath);
        LazuliteAutoBuild.Dialog("Map Scene",
            "Built MapScene and MapNode.prefab, added MapScene to the build list and pointed New Game at it.\n\n" +
            "Press Play in MapScene to try it. Each run gets a new seed; set Test Seed on the MapView object to repeat one.",
            "OK");
    }

    static MapNodeView BuildNodePrefab()
    {
        Sprite tileSprite = LoadArt("tile");
        var root = new GameObject("MapNode", typeof(RectTransform), typeof(Button), typeof(MapNodeView));
        var rect = (RectTransform)root.transform;
        rect.sizeDelta = new Vector2(240f, 150f);

        Image glow = NewImage("Glow", root.transform, tileSprite, new Color(0f, 0.584f, 1f, 0.35f));
        glow.rectTransform.sizeDelta = new Vector2(270f, 124f);
        glow.rectTransform.anchoredPosition = new Vector2(0f, 8f);
        glow.raycastTarget = false;
        var glowShadow = glow.gameObject.AddComponent<Outline>();
        glowShadow.effectColor = new Color(0f, 0.584f, 1f, 0.35f);
        glowShadow.effectDistance = new Vector2(8f, -8f);

        Image tileBase = NewImage("Base", root.transform, tileSprite, new Color(0f, 0.36f, 0.7f));
        tileBase.rectTransform.sizeDelta = new Vector2(220f, 96f);
        tileBase.rectTransform.anchoredPosition = new Vector2(0f, -2f);
        tileBase.raycastTarget = false;

        Image tile = NewImage("Tile", root.transform, tileSprite, Blue);
        tile.rectTransform.sizeDelta = new Vector2(220f, 96f);
        tile.rectTransform.anchoredPosition = new Vector2(0f, 8f);

        TMP_Text title = NewText("Title", tile.transform, "EVENT", 34, Color.white, TextAlignmentOptions.Center);
        Stretch(title.rectTransform);
        title.fontStyle = FontStyles.Bold;

        Image bar = NewImage("LabelBar", root.transform, LoadArt("labelBar"), Ink);
        bar.rectTransform.sizeDelta = new Vector2(170f, 22f);
        bar.rectTransform.anchoredPosition = new Vector2(-18f, -54f);
        bar.raycastTarget = false;
        TMP_Text subtitle = NewText("Subtitle", bar.transform, "ENCOUNTER", 13, Color.white, TextAlignmentOptions.Left);
        Stretch(subtitle.rectTransform);
        subtitle.rectTransform.offsetMin = new Vector2(14f, 0f);
        subtitle.fontStyle = FontStyles.Bold;

        var button = root.GetComponent<Button>();
        button.targetGraphic = tile;
        var colors = button.colors;
        colors.disabledColor = Color.white; // MapNodeView sets the colours itself
        colors.highlightedColor = new Color(0.85f, 0.93f, 1f);
        button.colors = colors;
        var nav = button.navigation;
        nav.mode = Navigation.Mode.Automatic;
        button.navigation = nav;

        var view = root.GetComponent<MapNodeView>();
        view.button = button;
        view.tile = tile;
        view.glow = glow;
        view.title = title;
        view.labelBar = bar;
        view.subtitle = subtitle;

        PrefabUtility.SaveAsPrefabAsset(root, NodePath);
        Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(NodePath).GetComponent<MapNodeView>();
    }

    static RectTransform BuildYouAreHere(Transform parent)
    {
        RectTransform marker = NewRect("YouAreHere", parent);
        marker.anchorMin = marker.anchorMax = new Vector2(0f, 0.5f);
        marker.sizeDelta = new Vector2(220f, 70f);
        TMP_Text label = NewText("Label", marker, "YOU'RE HERE", 20, Blue, TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.Bold;
        label.rectTransform.anchoredPosition = new Vector2(0f, 18f);
        label.rectTransform.sizeDelta = new Vector2(220f, 30f);
        label.raycastTarget = false;
        Image arrow = NewImage("Arrow", marker, LoadArt("arrowDown"), Blue);
        arrow.rectTransform.sizeDelta = new Vector2(22f, 18f);
        arrow.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        arrow.raycastTarget = false;
        marker.gameObject.SetActive(false);
        return marker;
    }

    static Button BuildArrow(string name, Transform parent, Vector2 anchor, Vector2 position, float rotation)
    {
        Image box = NewImage(name, parent, null, Blue);
        box.rectTransform.anchorMin = box.rectTransform.anchorMax = anchor;
        box.rectTransform.anchoredPosition = position;
        box.rectTransform.sizeDelta = new Vector2(56f, 56f);
        var button = box.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.3f);
        button.colors = colors;
        Image icon = NewImage("Icon", box.transform, LoadArt("arrowRight"), Color.white);
        icon.rectTransform.sizeDelta = new Vector2(20f, 24f);
        icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
        icon.raycastTarget = false;
        Image underline = NewImage("Underline", box.transform, null, Blue);
        underline.rectTransform.anchorMin = new Vector2(0f, 0f);
        underline.rectTransform.anchorMax = new Vector2(1f, 0f);
        underline.rectTransform.sizeDelta = new Vector2(10f, 3f);
        underline.rectTransform.anchoredPosition = new Vector2(0f, -9f);
        underline.raycastTarget = false;
        return button;
    }

    static void AddToBuild()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == ScenePath)) return;
        int menu = scenes.FindIndex(s => s.path == MenuScenePath);
        scenes.Insert(menu < 0 ? scenes.Count : menu + 1, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static void PointMenuAtMap()
    {
        Scene menu = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Additive);
        foreach (GameObject root in menu.GetRootGameObjects())
            foreach (MainMenuController controller in root.GetComponentsInChildren<MainMenuController>(true))
            {
                var so = new SerializedObject(controller);
                so.FindProperty("explorationScene").stringValue = GameSession.MapScene;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        EditorSceneManager.SaveScene(menu);
        EditorSceneManager.CloseScene(menu, true);
    }

    // ---- helpers ----

    static Sprite LoadArt(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
        if (sprite == null) Debug.LogWarning("Map placeholder art missing: " + Art + name + ".png");
        return sprite;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var image = NewRect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    static TMP_Text NewText(string name, Transform parent, string text, float size, Color color,
        TextAlignmentOptions alignment)
    {
        var tmp = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
