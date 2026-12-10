using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// One-off: swaps the map's placeholder art for the Figma exports in UI/Map (tiles, label bars,
// boss glow and warning icon, YOU'RE HERE arrow, corner arrow buttons). Edits MapNode.prefab and
// MapScene in place, so MapView settings such as Test Seed are kept.
// Run from the menu: Lazulite > Apply Map Art. Delete afterwards.
static class MapArtApplier
{
    const string ScenePath = "Assets/Scenes/MapScene.unity";
    const string NodePath = "Assets/Scenes/Prefabs/MapNode.prefab";
    const string Art = "Assets/Scenes/Assets/UI/Map/";

    [MenuItem("Lazulite/Apply Map Art")]
    static void Apply()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(NodePath) == null ||
            AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            EditorUtility.DisplayDialog("Map Art", "Run Lazulite > Build Map Scene first.", "OK");
            return;
        }
        if (LoadArt("tileBlue") == null) return;
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            StageUtility.GoToMainStage();
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ApplyToNode();
        ApplyToScene();
        EditorUtility.DisplayDialog("Map Art",
            "MapNode.prefab and MapScene now use the UI/Map art. Press Play in MapScene to check it.", "OK");
    }

    static void ApplyToNode()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(NodePath);
        try
        {
            var view = root.GetComponent<MapNodeView>();
            Transform t = root.transform;

            var group = root.GetComponent<CanvasGroup>();
            if (group == null) group = root.AddComponent<CanvasGroup>();
            view.group = group;

            Transform oldBase = t.Find("Base");
            if (oldBase != null) Object.DestroyImmediate(oldBase.gameObject);

            Image glow = t.Find("Glow").GetComponent<Image>();
            var outline = glow.GetComponent<Outline>();
            if (outline != null) Object.DestroyImmediate(outline);
            SetSprite(glow, "dangerGlow");
            glow.rectTransform.anchoredPosition = Vector2.zero;
            glow.transform.SetAsFirstSibling();
            glow.gameObject.SetActive(false);
            view.glow = glow;

            Image tile = t.Find("Tile").GetComponent<Image>();
            SetSprite(tile, "tileBlue");
            tile.rectTransform.anchoredPosition = new Vector2(0f, 6f);

            // Title sits on the tile's top face, above the darker edge.
            TMP_Text title = tile.transform.Find("Title").GetComponent<TMP_Text>();
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = Vector2.one;
            title.rectTransform.offsetMin = new Vector2(0f, 10f);
            title.rectTransform.offsetMax = Vector2.zero;
            title.fontSize = 34;
            title.fontStyle = FontStyles.Bold;

            Transform oldWarning = tile.transform.Find("Warning");
            if (oldWarning != null) Object.DestroyImmediate(oldWarning.gameObject);
            Image warning = NewImage("Warning", tile.transform, "dangerIcon");
            warning.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            Image mark = NewImage("Mark", warning.transform, "dangerMark");
            mark.rectTransform.anchoredPosition = new Vector2(-4f, -6f);
            warning.gameObject.SetActive(false);
            view.warning = warning.gameObject;

            Image bar = t.Find("LabelBar").GetComponent<Image>();
            SetSprite(bar, "labelBarDark");
            bar.rectTransform.anchoredPosition = new Vector2(-16f, -50f);
            bar.transform.SetAsLastSibling();
            TMP_Text subtitle = bar.transform.Find("Subtitle").GetComponent<TMP_Text>();
            subtitle.rectTransform.offsetMin = new Vector2(16f, 0f);
            subtitle.rectTransform.offsetMax = Vector2.zero;
            subtitle.fontSize = 11;
            subtitle.alignment = TextAlignmentOptions.Left;

            view.tile = tile;
            view.title = title;
            view.labelBar = bar;
            view.subtitle = subtitle;
            PrefabUtility.SaveAsPrefabAsset(root, NodePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void ApplyToScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        MapView mapView = Object.FindFirstObjectByType<MapView>(FindObjectsInactive.Include);
        var so = new SerializedObject(mapView);

        SetArrow(so.FindProperty("leftArrow").objectReferenceValue as Button, "arrowLeft");
        SetArrow(so.FindProperty("rightArrow").objectReferenceValue as Button, "arrowRight");

        var youAreHere = so.FindProperty("youAreHere").objectReferenceValue as RectTransform;
        if (youAreHere != null)
        {
            Image arrow = youAreHere.Find("Arrow").GetComponent<Image>();
            SetSprite(arrow, "youAreHereArrow");
            arrow.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            EditorUtility.SetDirty(arrow);
        }

        if (so.FindProperty("nodePrefab").objectReferenceValue == null)
            so.FindProperty("nodePrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(NodePath).GetComponent<MapNodeView>();
        so.FindProperty("tileSprite").objectReferenceValue = LoadArt("tileBlue");
        so.FindProperty("bossTileSprite").objectReferenceValue = LoadArt("tileDanger");
        so.FindProperty("clearedTileSprite").objectReferenceValue = LoadArt("tileCleared");
        so.FindProperty("defeatedTileSprite").objectReferenceValue = LoadArt("tileDefeated");
        so.FindProperty("barSprite").objectReferenceValue = LoadArt("labelBarDark");
        so.FindProperty("bossBarSprite").objectReferenceValue = LoadArt("labelBarBlue");
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // The arrow exports include the button box and underline, so the old pieces go.
    static void SetArrow(Button button, string art)
    {
        if (button == null) return;
        foreach (string child in new[] { "Icon", "Underline" })
        {
            Transform old = button.transform.Find(child);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        var image = button.GetComponent<Image>();
        SetSprite(image, art);
        button.targetGraphic = image;
        EditorUtility.SetDirty(button.gameObject);
    }

    static Image NewImage(string name, Transform parent, string art)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        SetSprite(image, art);
        image.raycastTarget = false;
        return image;
    }

    // Map art is imported at 200 pixels per unit, so native size = the 2x export shown at 1x.
    static void SetSprite(Image image, string art)
    {
        image.sprite = LoadArt(art);
        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.SetNativeSize();
    }

    static Sprite LoadArt(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
        if (sprite == null) Debug.LogError("Map art missing: " + Art + name + ".png");
        return sprite;
    }
}
