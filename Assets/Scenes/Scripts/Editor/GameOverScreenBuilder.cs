using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the Game Over screen (24 Dec) from the Figma frame "Gameover2" as Prefabs/GameOverScreen.prefab and puts it
// in BattleScene in place of the old DEFEAT card. RETRY restarts the fight and QUIT goes to the main menu, through the
// same BattleUIController buttons as before. Positions are in the 1920x1080 frame, measured from the mockup's top left;
// the art is exported at 2x. Running it again rebuilds the prefab, so hand edits to the prefab are lost.
public static class GameOverScreenBuilder
{
    const string ScenePath = "Assets/Scenes/BattleScene.unity";
    const string PrefabPath = "Assets/Scenes/Prefabs/GameOverScreen.prefab";
    const string ArtFolder = "Assets/Scenes/Assets/UI/GameOver/gameover_";
    const string OldPanelName = "LoseScreenPanel";
    const string ScreenName = "GameOverScreen";
    const int SortingOrder = 90; // above the battle UI and its comic pop-ups, below the shared HUD (100)

    // Hover, from the mockup: RETRY is drawn hovered, 47 px left of QUIT's right edge, with the arrow 70 px before it.
    const float HoverShift = 47f, ArrowGap = 70f, ClickPadding = 14f;

    [MenuItem("Lazulite/Build Game Over Screen")]
    static void Build()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() != null) StageUtility.GoToMainStage();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (BuildPrefab() == null) return;

        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var battleUi = Object.FindFirstObjectByType<BattleUIController>(FindObjectsInactive.Include);
        Canvas canvas = battleUi != null ? battleUi.GetComponentInParent<Canvas>(true) : null;
        bool found = canvas != null;
        if (!found) Debug.LogError("BattleScene has no BattleUIController on a canvas. The scene was not changed.");
        else
        {
            PutInScene(canvas.rootCanvas.gameObject, battleUi);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
        LazuliteAutoBuild.Dialog("Game Over screen", found
            ? "Built GameOverScreen.prefab and put it in BattleScene." : "BattleScene was not changed.", "OK");
    }

    // Also used by Lazulite > Setup Battle UI, so that tool doesn't bring the old DEFEAT card back.
    public static void PutInScene(GameObject canvasObj, BattleUIController battleUi)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) prefab = BuildPrefab();
        if (prefab == null) return;

        int index = -1;
        foreach (Transform old in canvasObj.transform.Cast<Transform>()
                     .Where(t => t.name == OldPanelName || t.name == ScreenName).ToArray())
        {
            if (index < 0) index = old.GetSiblingIndex();
            Object.DestroyImmediate(old.gameObject);
        }

        var screen = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvasObj.transform);
        Stretch((RectTransform)screen.transform);
        if (index >= 0) screen.transform.SetSiblingIndex(index);
        screen.SetActive(false); // BattleUIController.ShowLoseScreen opens it

        battleUi.loseScreenPanel = screen;
        battleUi.loseSubtitleText = null;
        battleUi.btnRestart = screen.transform.Find("Floating/RetryButton").GetComponent<Button>();
        battleUi.btnLoseBackToMenu = screen.transform.Find("Floating/QuitButton").GetComponent<Button>();
        EditorUtility.SetDirty(battleUi);
    }

    static GameObject BuildPrefab()
    {
        string[] names = { "background", "strip", "record", "title", "retry", "quit", "arrow" };
        foreach (string name in names)
            if (Art(name) == null)
            {
                Debug.LogError($"Game Over screen: no sprite at {ArtFolder}{name}.png. Nothing was built.");
                return null;
            }
        KeepGradientSmooth();

        GameObject root = NewRect(ScreenName, null);
        try
        {
            Stretch((RectTransform)root.transform);
            var canvas = root.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            root.AddComponent<GraphicRaycaster>();

            // The blue tint is baked into the background. It covers the screen on any shape of window.
            Image background = Picture(root.transform, "Background", "background");
            background.raycastTarget = true; // blocks the battle UI underneath
            var fit = background.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // first: without a mode the ratio resets itself
            fit.aspectRatio = 16f / 9f;

            Place(Picture(root.transform, "Strip", "strip").rectTransform, new Vector2(0f, 1f), 0f, 0f, 125f, 825f);
            Place(Picture(root.transform, "Record", "record").rectTransform, new Vector2(0f, 1f), 16f, 13f, 121f, 100f);

            // Everything in here follows the cursor (parallax).
            var floating = (RectTransform)NewRect("Floating", root.transform).transform;
            Stretch(floating);
            RectTransform title = Picture(floating, "Title", "title").rectTransform;
            Place(title, new Vector2(0f, 0.5f), 148f, 305f, 630f, 402.5f);
            Button retry = MenuButton(floating, "RetryButton", "retry", 1685.5f, 415f, 199.5f, 50f);
            Button quit = MenuButton(floating, "QuitButton", "quit", 1735f, 521f, 150f, 58.5f);
            Link(retry, quit);
            Link(quit, retry);

            AddParallax(root, floating, title, (RectTransform)retry.transform, (RectTransform)quit.transform);
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { Object.DestroyImmediate(root); }
    }

    // x, y, width and height are the word's at rest.
    static Button MenuButton(Transform parent, string name, string art, float x, float y, float width, float height)
    {
        float room = HoverShift + ArrowGap; // how far left the arrow ends up
        GameObject obj = NewRect(name, parent);
        Place((RectTransform)obj.transform, new Vector2(1f, 0.5f), x - room - ClickPadding, y - ClickPadding,
            width + room + ClickPadding * 2f, height + ClickPadding * 2f);
        var area = obj.AddComponent<Image>();
        area.color = Color.clear; // only catches the pointer
        var button = obj.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = area;

        var content = (RectTransform)NewRect("Content", obj.transform).transform;
        Stretch(content);
        RectTransform word = Picture(content, "Word", art).rectTransform;
        PlaceInside(word, room + ClickPadding, ClickPadding, width, height);
        Image arrow = Picture(content, "Arrow", "arrow");
        PlaceInside(arrow.rectTransform, room + ClickPadding - ArrowGap, ClickPadding + 2f, 40f, 45.5f);
        var fade = arrow.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0f;
        fade.blocksRaycasts = fade.interactable = false;

        var so = new SerializedObject(obj.AddComponent<GameOverButtonHover>());
        so.FindProperty("content").objectReferenceValue = content;
        so.FindProperty("arrow").objectReferenceValue = fade;
        so.FindProperty("hoverShift").vector2Value = new Vector2(-HoverShift, 0f);
        so.FindProperty("slideRoom").floatValue = room;
        so.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    // Same cursor-follow as the main menu. The buttons move more than the title, so they feel closer.
    static void AddParallax(GameObject root, RectTransform floating, RectTransform title, params RectTransform[] buttons)
    {
        var so = new SerializedObject(root.AddComponent<MainMenuParallax>());
        so.FindProperty("movingArtwork").objectReferenceValue = floating;
        so.FindProperty("pointerArea").objectReferenceValue = root.transform;
        so.FindProperty("movement").vector2Value = new Vector2(8f, 5f);
        so.FindProperty("tiltDegrees").floatValue = 0f;
        so.FindProperty("rollDegrees").floatValue = 0f;
        so.FindProperty("zoom").floatValue = 1f;
        SerializedProperty layers = so.FindProperty("depthLayers");
        layers.arraySize = buttons.Length + 1;
        SetLayer(layers.GetArrayElementAtIndex(0), title, new Vector2(6f, 4f));
        for (int i = 0; i < buttons.Length; i++)
            SetLayer(layers.GetArrayElementAtIndex(i + 1), buttons[i], new Vector2(14f, 9f));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetLayer(SerializedProperty layer, RectTransform target, Vector2 movement)
    {
        layer.FindPropertyRelative("target").objectReferenceValue = target;
        layer.FindPropertyRelative("extraMovement").vector2Value = movement;
    }

    static void Link(Button from, Button to)
    {
        from.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = to, selectOnDown = to };
    }

    // Normal compression shows bands in the background's gradient.
    static void KeepGradientSmooth()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(ArtFolder + "background.png");
        if (importer.textureCompression == TextureImporterCompression.CompressedHQ) return;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
    }

    static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + name + ".png");

    static Image Picture(Transform parent, string name, string art)
    {
        var image = NewRect(name, parent).AddComponent<Image>();
        image.sprite = Art(art);
        image.raycastTarget = false;
        return image;
    }

    internal static GameObject NewRect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
        if (parent != null) obj.transform.SetParent(parent, false);
        return obj;
    }

    internal static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    // Frame position (from the top left of 1920x1080), kept relative to the given screen edge.
    internal static void Place(RectTransform rect, Vector2 anchor, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x - anchor.x * 1920f, (1f - anchor.y) * 1080f - y);
    }

    internal static void PlaceInside(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, -y);
    }
}
