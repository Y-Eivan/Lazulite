using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the Credits page from the LOG window's own objects (ModalLayer in Prefabs/SharedGameHUD.prefab: white
// strip, blue panel, watermark, X button), then puts it in the main menu and connects the CREDITS button.
// Rebuilding replaces hand edits to CreditsPage.prefab, so change names here or edit the prefab, not both.
static class CreditsPageBuilder
{
    const string HudPath = "Assets/Scenes/Prefabs/SharedGameHUD.prefab";
    const string PagePath = "Assets/Scenes/Prefabs/CreditsPage.prefab";
    const string ScenePath = "Assets/Scenes/MainMenuScene.unity";

    static readonly Color NameBlue = new Color32(0x71, 0xC5, 0xFF, 0xFF);   // speaker names in the LOG window
    static readonly Color DetailWhite = new Color32(0xEA, 0xF2, 0xFF, 0xB8); // dialogue lines in the LOG window

    // name, role(s), smaller line under the role
    static readonly (string name, string role, string detail)[] Team =
    {
        ("Yonathan Eivan", "Lead Developer", "Story, Map, Shop, Menu and Save Systems"),
        ("Davin Juandika", "Combat Developer", "Battle Systems and Combat Animation"),
        ("Jason Siddharta", "Music Producer\nUI/UX Designer", null),
        ("Ricky Dwi Putra", "Character Designer\nTechnical Writer", null),
        ("Theodore Aryasatya Dhewantara", "Enemy Designer", null),
        ("Bryan Imanuel", "Event Designer", null),
    };

    [MenuItem("Lazulite/Build Credits Page")]
    static void Run()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Stop Play mode first, then run Lazulite > Build Credits Page.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildPrefab();
        AddToMainMenu();
        Debug.Log("CreditsPageBuilder: built " + PagePath + " and connected the CREDITS button in " + ScenePath + ".");
    }

    static void BuildPrefab()
    {
        GameObject hud = PrefabUtility.LoadPrefabContents(HudPath);
        GameObject page = null;
        try
        {
            Transform source = hud.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "ModalLayer");
            if (source == null) throw new System.Exception("No ModalLayer (the LOG window) in " + HudPath);
            page = Object.Instantiate(source.gameObject);
            page.name = "CreditsPage";

            Transform band = Need(page.transform, "Band"), panel = Need(page.transform, "Panel");
            band.gameObject.SetActive(true);
            Need(band, "LeftWord").GetComponent<TMP_Text>().text = "LAZELITE";
            var rightWord = Need(band, "RightWord").GetComponent<TMP_Text>();
            rightWord.text = "TEAM";
            rightWord.fontSize = 56; // one letter longer than LOG, in the same small corner
            // Darker than the LOG window: the menu behind is the same blue as the panel.
            page.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.88f);
            var watermark = Need(panel, "Watermark").GetComponent<TMP_Text>();
            watermark.gameObject.SetActive(true);
            watermark.text = "CREDITS";
            watermark.fontSize = 290;

            // The rows take the place of the log's scrolling text.
            Transform scrollArea = Need(panel, "ScrollArea");
            TMP_FontAsset titleFont = watermark.font;
            TMP_FontAsset bodyFont = Need(scrollArea, "Viewport/PanelBody").GetComponent<TMP_Text>().font;
            foreach (string unused in new[] { "ScrollArea", "PanelTitle", "ConfirmReturnButton" })
                Object.DestroyImmediate(Need(panel, unused).gameObject);
            RectTransform rows = Rect("Rows", panel, new Vector2(30, 5), new Vector2(1206, 636));
            rows.SetSiblingIndex(watermark.transform.GetSiblingIndex() + 1);
            for (int i = 0; i < Team.Length; i++) Row(rows, i, titleFont, bodyFont);

            var close = Need(panel, "CloseButton").GetComponent<Button>();
            close.onClick = new Button.ButtonClickedEvent(); // it still pointed at the HUD's panel
            var so = new SerializedObject(page.AddComponent<CreditsPageUI>());
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.ApplyModifiedPropertiesWithoutUndo();

            page.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(page, PagePath);
        }
        finally
        {
            if (page != null) Object.DestroyImmediate(page);
            PrefabUtility.UnloadPrefabContents(hud);
        }
    }

    // Name on the left, role on the right, a thin line under every row but the last.
    static void Row(RectTransform rows, int index, TMP_FontAsset titleFont, TMP_FontAsset bodyFont)
    {
        var (name, role, detail) = Team[index];
        float height = rows.sizeDelta.y / Team.Length, half = rows.sizeDelta.x / 2f;
        RectTransform row = Rect(name, rows, new Vector2(0, rows.sizeDelta.y / 2f - height * (index + 0.5f)), new Vector2(rows.sizeDelta.x, height));

        TMP_Text nameText = Text(row, "Name", name, titleFont, 33, NameBlue, new Vector2(-half + 330, 0), new Vector2(660, height));
        nameText.fontStyle = FontStyles.UpperCase;
        string roles = detail == null ? role : $"{role}\n<size=22><color=#{ColorUtility.ToHtmlStringRGBA(DetailWhite)}>{detail}</color></size>";
        Text(row, "Role", roles, bodyFont, 29, Color.white, new Vector2(half - 260, 0), new Vector2(520, height));

        if (index == Team.Length - 1) return;
        var line = Rect("Line", row, new Vector2(0, -height / 2f), new Vector2(rows.sizeDelta.x, 2)).gameObject.AddComponent<Image>();
        line.color = new Color(1f, 1f, 1f, 0.16f);
        line.raycastTarget = false;
    }

    static void AddToMainMenu()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToList();
        MainMenuController menu = all.Select(t => t.GetComponent<MainMenuController>()).FirstOrDefault(c => c != null);
        Button button = all.FirstOrDefault(t => t.name == "CreditsButton")?.GetComponent<Button>();
        if (menu == null || button == null) throw new System.Exception("No MainMenuController or CreditsButton in " + ScenePath);

        foreach (Transform old in all.Where(t => t != null && t.GetComponent<CreditsPageUI>() != null))
            Object.DestroyImmediate(old.gameObject);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PagePath);
        var page = (GameObject)PrefabUtility.InstantiatePrefab(asset, button.GetComponentInParent<Canvas>(true).rootCanvas.transform);
        page.transform.SetAsLastSibling(); // drawn above the menu
        page.SetActive(false);

        button.interactable = true;
        var so = new SerializedObject(menu);
        so.FindProperty("creditsButton").objectReferenceValue = button;
        so.FindProperty("creditsPage").objectReferenceValue = page.GetComponent<CreditsPageUI>();
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------- Pieces ----------

    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer }.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static TMP_Text Text(Transform parent, string name, string value, TMP_FontAsset font, float size, Color color, Vector2 position, Vector2 area)
    {
        var text = Rect(name, parent, position, area).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Left; // left, middle
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    static Transform Need(Transform parent, string path)
    {
        Transform child = parent.Find(path);
        if (child == null) throw new System.Exception($"'{path}' not found under '{parent.name}'.");
        return child;
    }
}
