using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One-off migration: builds Prefabs/ChoicePanel.prefab with the choice art and swaps it into
// both VN canvases, so the hub (VNEventCanvas) and event scenes (VNExploreCanvas) share one panel.
// Run from the menu: Lazulite > Build Shared Choice Panel. Safe to delete after it has run.
static class ChoicePanelPrefabBuilder
{
    const string ArtFolder = "Assets/Scenes/Assets/UI/Choice/";
    const string PanelPath = "Assets/Scenes/Prefabs/ChoicePanel.prefab";
    const string EventCanvasPath = "Assets/Scenes/Prefabs/VNExploreCanvas.prefab"; // VNDialogueUI (Explore/Rest/Loot/Boss)
    const string HubCanvasPath = "Assets/Scenes/Prefabs/VNEventCanvas.prefab";     // ExplorationUI hub
    const string HubScenePath = "Assets/Scenes/ExplorationScene.unity";
    static readonly string[] EventScenePaths =
    {
        "Assets/Scenes/ExploreScene.unity", "Assets/Scenes/RestScene.unity",
        "Assets/Scenes/LootScene.unity", "Assets/Scenes/BossScene.unity",
    };

    static readonly Vector2 ChoiceSize = new Vector2(631f, 132f); // choiceFrame.png (701x147) at 90% (17 Dec: bigger)
    static readonly Vector2 PointerSize = new Vector2(58f, 75f);  // choicePointer.png (72x94) at 80%

    [MenuItem("Lazulite/Build Shared Choice Panel")]
    static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath) != null)
        {
            EditorUtility.DisplayDialog("Choice Panel", PanelPath + " already exists. Nothing was changed.", "OK");
            return;
        }
        if (!PrepareEditor()) return;

        Sprite frame = LoadSprite("choiceFrame.png");
        Sprite pointer = LoadSprite("choicePointer.png");
        Sprite fade = LoadSprite("Fade.png");

        // 1. Restyle the event canvas's panel and save it as the shared prefab asset.
        GameObject eventCanvas = PrefabUtility.LoadPrefabContents(EventCanvasPath);
        try
        {
            Transform panel = FindChild(eventCanvas.transform, "ChoicePanel");
            Restyle(panel, frame, pointer, fade);
            PrefabUtility.SaveAsPrefabAsset(panel.gameObject, PanelPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(eventCanvas); }

        Connect(AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath));
    }

    // Puts a ChoicePanel instance back into both canvases (if missing) and re-links VNDialogueUI and
    // the hub's ExplorationUI to it. Run again whenever the panel is removed or references break.
    [MenuItem("Lazulite/Re-add Choice Panel to Canvases")]
    static void Reconnect()
    {
        GameObject panelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
        if (panelAsset == null)
        {
            EditorUtility.DisplayDialog("Choice Panel", PanelPath + " does not exist. Run Build Shared Choice Panel first.", "OK");
            return;
        }
        if (!PrepareEditor()) return;
        Connect(panelAsset);
    }

    static SceneSetup[] previousScenes;

    // Leaves Prefab Mode (the canvas prefabs are rewritten) and saves open scenes; false if cancelled.
    static bool PrepareEditor()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            StageUtility.GoToMainStage();
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return false;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        previousScenes = EditorSceneManager.GetSceneManagerSetup();
        return true;
    }

    static void Connect(GameObject panelAsset)
    {
        // 1. Event canvas: panel instance + VNDialogueUI references.
        GameObject eventCanvas = PrefabUtility.LoadPrefabContents(EventCanvasPath);
        try
        {
            GameObject eventPanel = EnsureInstance(eventCanvas.transform, panelAsset);
            var dialogue = eventCanvas.GetComponentInChildren<VNDialogueUI>(true);
            Transform list = FindChild(eventPanel.transform, "ChoiceList");
            var so = new SerializedObject(dialogue);
            so.FindProperty("choicePanel").objectReferenceValue = eventPanel;
            so.FindProperty("choiceList").objectReferenceValue = list;
            so.FindProperty("choiceTemplate").objectReferenceValue = list.Find("Choice1").GetComponent<Button>();
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(eventCanvas, EventCanvasPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(eventCanvas); }

        // 2. Hub canvas: panel instance (its ExplorationUI is in the scene).
        GameObject hubCanvas = PrefabUtility.LoadPrefabContents(HubCanvasPath);
        try
        {
            EnsureInstance(hubCanvas.transform, panelAsset);
            PrefabUtility.SaveAsPrefabAsset(hubCanvas, HubCanvasPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(hubCanvas); }

        // 3. Re-link the hub's ExplorationUI to the panel and its three buttons.
        Scene hubScene = EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Single);
        var hub = Object.FindFirstObjectByType<ExplorationUI>(FindObjectsInactive.Include);
        GameObject hubPanel = FindPanelInstance(hubScene, panelAsset);
        Transform hubList = FindChild(hubPanel.transform, "ChoiceList");
        var hubSo = new SerializedObject(hub);
        hubSo.FindProperty("choicePanel").objectReferenceValue = hubPanel;
        SerializedProperty buttons = hubSo.FindProperty("choiceButtons");
        buttons.arraySize = 3;
        for (int i = 0; i < 3; i++)
            buttons.GetArrayElementAtIndex(i).objectReferenceValue =
                hubList.Find("Choice" + (i + 1)).GetComponent<Button>();
        hubSo.ApplyModifiedPropertiesWithoutUndo();
        CleanAndSave(hubScene);

        // 4. Drop scene overrides that pointed at removed choice objects.
        foreach (string path in EventScenePaths)
            CleanAndSave(EditorSceneManager.OpenScene(path, OpenSceneMode.Single));

        if (previousScenes != null && previousScenes.Length > 0)
            EditorSceneManager.RestoreSceneManagerSetup(previousScenes);
        AssetDatabase.SaveAssets();
        Selection.activeObject = panelAsset;
        EditorGUIUtility.PingObject(panelAsset);
        Debug.Log("Connected " + PanelPath + " to VNEventCanvas, VNExploreCanvas and ExplorationScene.");
    }

    static void Restyle(Transform panel, Sprite frame, Sprite pointer, Sprite fade)
    {
        // Full-screen tint behind the choices.
        var fadeGo = new GameObject("Fade", typeof(RectTransform), typeof(Image));
        fadeGo.transform.SetParent(panel, false);
        fadeGo.transform.SetSiblingIndex(0);
        Stretch((RectTransform)fadeGo.transform);
        var fadeImage = fadeGo.GetComponent<Image>();
        fadeImage.sprite = fade;
        fadeImage.raycastTarget = false;

        // The frames are wide, so stack choices vertically instead of side by side.
        Transform list = FindChild(panel, "ChoiceList");
        Object.DestroyImmediate(list.GetComponent<HorizontalLayoutGroup>());
        var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 50f; // a clear gap between the slanted frames
        var listRect = (RectTransform)list;
        listRect.sizeDelta = new Vector2(ChoiceSize.x, listRect.sizeDelta.y);
        listRect.anchoredPosition = new Vector2(-ChoiceSize.x / 2f - 45f, 150f); // right side, clear of the dialogue box
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var listImage = list.GetComponent<Image>();
        // Invisible click blocker; its sprite reference was already missing.
        if (listImage != null) { listImage.sprite = null; listImage.color = Color.clear; }

        foreach (Button button in list.GetComponentsInChildren<Button>(true))
        {
            ((RectTransform)button.transform).sizeDelta = ChoiceSize;

            var image = button.GetComponent<Image>();
            image.sprite = frame;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;

            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.85f, 0.93f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.7f, 0.8f, 0.92f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            button.colors = colors;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18f; // the longest choice (58 letters) fits on two lines at 18-22
            label.fontSizeMax = 40f;
            // Keeps text inside the blue: the frame's right end is cut diagonally and its top and bottom slope,
            // so the box stops short of the right tip and sits in the band (checked against choiceFrame.png).
            label.margin = new Vector4(56f, 20f, 135f, 45f);
            var labelRect = label.rectTransform; // fills its frame, so the margins above are measured from the frame
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            label.raycastTarget = false;
            // Choices are reading text: Montserrat, like the dialogue (Lazulite > Apply Fonts makes the asset).
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArtFontSetup.BodyFontAsset);
            if (bodyFont != null) { label.font = bodyFont; label.fontStyle &= ~FontStyles.Bold; }

            var pointerGo = new GameObject("Pointer", typeof(RectTransform), typeof(Image));
            var pointerRect = (RectTransform)pointerGo.transform;
            pointerRect.SetParent(button.transform, false);
            pointerRect.anchorMin = pointerRect.anchorMax = new Vector2(0f, 0.5f);
            pointerRect.pivot = new Vector2(1f, 0.5f);
            pointerRect.anchoredPosition = new Vector2(10f, 0f);
            pointerRect.sizeDelta = PointerSize;
            var pointerImage = pointerGo.GetComponent<Image>();
            pointerImage.sprite = pointer;
            pointerImage.preserveAspect = true;
            pointerImage.raycastTarget = false;
            pointerGo.SetActive(false);

            var visual = button.gameObject.AddComponent<ChoiceButtonVisual>();
            var so = new SerializedObject(visual);
            so.FindProperty("pointer").objectReferenceValue = pointerRect;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // Returns the canvas's ChoicePanel instance, adding one (as the last child, where it always was)
    // if missing and replacing a ChoicePanel that is not linked to the prefab.
    static GameObject EnsureInstance(Transform canvasRoot, GameObject panelAsset)
    {
        Transform old = canvasRoot.Find("ChoicePanel");
        if (old != null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(old.gameObject) == panelAsset)
            return old.gameObject;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(panelAsset, canvasRoot);
        instance.name = "ChoicePanel";
        if (old != null)
        {
            instance.transform.SetSiblingIndex(old.GetSiblingIndex());
            instance.SetActive(old.gameObject.activeSelf);
            Object.DestroyImmediate(old.gameObject);
        }
        return instance;
    }

    static GameObject FindPanelInstance(Scene scene, GameObject panelAsset)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Select(t => t.gameObject)
            .First(go => PrefabUtility.IsAnyPrefabInstanceRoot(go) &&
                         PrefabUtility.GetCorrespondingObjectFromOriginalSource(go) == panelAsset);
    }

    static void CleanAndSave(Scene scene)
    {
        GameObject[] instanceRoots = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Select(t => t.gameObject)
            .Where(PrefabUtility.IsOutermostPrefabInstanceRoot)
            .ToArray();
        PrefabUtility.RemoveUnusedOverrides(instanceRoots, InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static Sprite LoadSprite(string file)
    {
        string path = ArtFolder + file;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Transform FindChild(Transform root, string name)
    {
        Transform found = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        if (found == null) throw new System.Exception($"'{name}' not found under '{root.name}'.");
        return found;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
