using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds STAGE CLEARED (24 Dec) from the Figma frame "finish" as Prefabs/StageClearedScreen.prefab, gives it to the
// battle (BattleFlowController in BattleScene), and gives the event, rest and loot scenes the loading screen they
// show when their dialogue ends. Positions are in the 1920x1080 frame; the art is exported at 2x. Running it again
// rebuilds the prefab, so hand edits to the prefab are lost.
static class StageClearedBuilder
{
    const string PrefabPath = "Assets/Scenes/Prefabs/StageClearedScreen.prefab";
    const string LoadingPath = "Assets/Scenes/Prefabs/LoadingCanvas.prefab";
    const string ArtFolder = "Assets/Scenes/Assets/UI/StageCleared/stagecleared_";
    const int SortingOrder = 32000; // over everything, like the loading screen
    const float ShatterMargin = 22f; // the shattered art has this much extra room on each side for its loose pieces

    [MenuItem("Lazulite/Build Stage Cleared Screen")]
    static void Build()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() != null) StageUtility.GoToMainStage();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var loading = AssetDatabase.LoadAssetAtPath<LoadingScreenUI>(LoadingPath);
        if (loading == null) { Debug.LogError("No loading screen at " + LoadingPath + ". Nothing was built."); return; }
        if (!BuildPrefab(loading)) return;

        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        InScene<BattleManager>("BattleScene", battle =>
        {
            var flow = battle.GetComponent<BattleFlowController>();
            if (flow == null) flow = battle.gameObject.AddComponent<BattleFlowController>();
            SetPrefab<StageClearedScreen>(flow, "stageClearedPrefab", PrefabPath);
        });
        InScene<ExploreController>("ExploreScene", c => SetPrefab<LoadingScreenUI>(c, "loadingScreenPrefab", LoadingPath));
        InScene<RestController>("RestScene", c => SetPrefab<LoadingScreenUI>(c, "loadingScreenPrefab", LoadingPath));
        InScene<LootController>("LootScene", c => SetPrefab<LoadingScreenUI>(c, "loadingScreenPrefab", LoadingPath));
        if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
        LazuliteAutoBuild.Dialog("Stage Cleared", "Built StageClearedScreen.prefab and connected it.", "OK");
    }

    static void InScene<T>(string sceneName, System.Action<T> change) where T : Component
    {
        Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/{sceneName}.unity", OpenSceneMode.Single);
        var target = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        if (target == null) { Debug.LogError($"{sceneName} has no {typeof(T).Name}. It was not changed."); return; }
        change(target);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static bool BuildPrefab(LoadingScreenUI loading)
    {
        foreach (string name in new[] { "gradient", "strip", "stage", "cleared", "stage_broken", "cleared_broken" })
            if (Art(name) == null)
            {
                Debug.LogError($"Stage Cleared: no sprite at {ArtFolder}{name}.png. Nothing was built.");
                return false;
            }
        KeepGradientSmooth();

        GameObject root = GameOverScreenBuilder.NewRect("StageClearedScreen", null);
        try
        {
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            Image shade = Picture(root.transform, "Shade", "gradient");
            shade.raycastTarget = true; // blocks the battle UI underneath
            GameOverScreenBuilder.Stretch(shade.rectTransform);
            var fade = shade.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0f;

            // CLEARED first, so STAGE is drawn over it.
            RectTransform cleared = Word(root.transform, "Cleared", "cleared", 775.5f, 526f, 988f, 182.5f);
            RectTransform stage = Word(root.transform, "Stage", "stage", 772f, 320f, 687.5f, 182.5f);

            // On top, so the words come out from behind it (white on white would hide them).
            RectTransform strip = Picture(root.transform, "Strip", "strip").rectTransform;
            GameOverScreenBuilder.Place(strip, new Vector2(1f, 1f), 1788f, 0f, 133f, 826f);

            // The same split as the loading screen, with the same settings.
            var split = root.AddComponent<LoadingScreenSplit>();
            var original = loading.GetComponentInChildren<LoadingScreenSplit>(true);
            if (original != null) EditorUtility.CopySerialized(original, split);

            var screen = root.AddComponent<StageClearedScreen>();
            Set(screen, "shade", fade);
            Set(screen, "strip", strip);
            Set(screen, "stage", stage);
            Set(screen, "cleared", cleared);
            Set(screen, "split", split);
            SetList(screen, "wholeWords", stage.Find("Whole").gameObject, cleared.Find("Whole").gameObject);
            SetList(screen, "shatteredWords", stage.Find("Shattered").gameObject, cleared.Find("Shattered").gameObject);
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) != null;
        }
        finally { Object.DestroyImmediate(root); }
    }

    static RectTransform Word(Transform parent, string name, string art, float x, float y, float width, float height)
    {
        var word = (RectTransform)GameOverScreenBuilder.NewRect(name, parent).transform;
        GameOverScreenBuilder.Place(word, new Vector2(1f, 0.5f), x, y, width, height);
        GameOverScreenBuilder.PlaceInside(Picture(word, "Whole", art).rectTransform, 0f, 0f, width, height);
        Image shattered = Picture(word, "Shattered", art + "_broken");
        GameOverScreenBuilder.PlaceInside(shattered.rectTransform, -ShatterMargin, -ShatterMargin,
            width + ShatterMargin * 2f, height + ShatterMargin * 2f);
        shattered.gameObject.SetActive(false);
        return word;
    }

    // Any compression shows bands in the gradient, and it's a tiny file.
    static void KeepGradientSmooth()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(ArtFolder + "gradient.png");
        if (importer.textureCompression == TextureImporterCompression.Uncompressed) return;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + name + ".png");

    static Image Picture(Transform parent, string name, string art)
    {
        var image = GameOverScreenBuilder.NewRect(name, parent).AddComponent<Image>();
        image.sprite = Art(art);
        image.raycastTarget = false;
        return image;
    }

    // Loaded only now: opening a scene unloads prefabs that nothing uses yet, which empties an earlier reference.
    static void SetPrefab<T>(Object target, string field, string path) where T : Component =>
        Set(target, field, AssetDatabase.LoadAssetAtPath<T>(path));

    static void Set(Object target, string field, Object value)
    {
        if (value == null) { Debug.LogError($"{target.name}: nothing to put in {field}."); return; }
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetList(Object target, string field, params Object[] values)
    {
        var so = new SerializedObject(target);
        SerializedProperty list = so.FindProperty(field);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
