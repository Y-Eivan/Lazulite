using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One-off migration of SharedGameHUD.prefab to the new design:
//  - Top bar: Hide + Log (top left), Skip + Auto (top right). Party/Bag/Menu and the dropdown are removed.
//  - Pause screen (P / Esc / gamepad Start): Exit + Resume, party slots, PAUSE title,
//    and three squares: Party/Bag, Settings, Save (disabled until saving exists).
//  - Shared panel: white strip with two words (DIALOGUE / LOG etc.), watermark, top/bottom fades, scrollbar.
// Icons and portraits are placeholders: assign sprites to the "Icon"/"Portrait" Images in the prefab later.
// Run from the menu: Lazulite > Rebuild Shared HUD. Safe to delete after it has run.
static class SharedHudRebuilder
{
    const string HudPath = "Assets/Scenes/Prefabs/SharedGameHUD.prefab";
    const string DialogueArt = "Assets/Scenes/Assets/UI/dialogue/";
    static readonly string[] ScenePaths =
    {
        "Assets/Scenes/ExplorationScene.unity", "Assets/Scenes/ExploreScene.unity",
        "Assets/Scenes/RestScene.unity", "Assets/Scenes/LootScene.unity", "Assets/Scenes/BossScene.unity",
        "Assets/Scenes/BattleScene.unity", // has the HUD after Lazulite > Use Shared Pause in Battle
    };

    static readonly Color Blue = new Color(0f, 0.584f, 1f);          // #0095FF, buttons and squares
    static readonly Color PanelBlue = new Color(0f, 0.357f, 0.612f); // #005B9C, panel and shadows
    static readonly Color Ink = new Color(0.173f, 0.173f, 0.173f);   // #2C2C2C, line and bar backs
    static readonly Color Red = new Color(0.86f, 0.22f, 0.22f);

    static TMP_FontAsset font;

    [MenuItem("Lazulite/Rebuild Shared HUD (Top Bar, Pause, Log)")]
    static void Rebuild()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            StageUtility.GoToMainStage();
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] previousScenes = EditorSceneManager.GetSceneManagerSetup();

        GameObject root = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            if (root.transform.Find("PauseLayer") != null)
            {
                EditorUtility.DisplayDialog("Shared HUD", "SharedGameHUD already has a PauseLayer. Nothing was changed.", "OK");
                return;
            }
            Build(root);
            PrefabUtility.SaveAsPrefabAsset(root, HudPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // Scenes may still hold overrides for the removed Party/Bag/Menu/dropdown objects.
        foreach (string path in ScenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            GameObject[] instances = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .Where(PrefabUtility.IsOutermostPrefabInstanceRoot).ToArray();
            PrefabUtility.RemoveUnusedOverrides(instances, InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if (previousScenes.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previousScenes);

        Object hudAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
        Selection.activeObject = hudAsset;
        EditorGUIUtility.PingObject(hudAsset);
        Debug.Log("Rebuilt " + HudPath + ": new top bar, pause screen (P) and skinned panel.");
    }

    static void Build(GameObject root)
    {
        var hud = root.GetComponent<SharedGameHUD>();
        Transform modal = Need(root.transform, "ModalLayer");
        Transform panel = Need(modal, "Panel");
        font = Need(panel, "PanelTitle").GetComponent<TMP_Text>().font;

        // ---------- Top bar ----------
        Transform topBar = Need(root.transform, "TopBar");
        Transform runStatus = Need(topBar, "RunStatus");
        foreach (string old in new[] { "PartyButton", "BagButton", "MenuButton" })
        {
            Transform t = topBar.Find(old);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
        var barImage = topBar.GetComponent<Image>();
        if (barImage != null) { barImage.color = Color.clear; barImage.raycastTarget = false; }
        Place((RectTransform)topBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 150));

        TopButton(topBar, "HideButton", "HIDE", true, 30, hud.HideUI, out _);
        TopButton(topBar, "LogButton", "LOG", true, 130, hud.OpenLogs, out _);
        Button auto = TopButton(topBar, "AutoButton", "AUTO", false, 30, hud.ToggleAuto, out GameObject autoMark);
        Button skip = TopButton(topBar, "SkipButton", "SKIP", false, 130, hud.ToggleSkip, out GameObject skipMark);

        Transform dropdown = root.transform.Find("DropdownLayer");
        if (dropdown != null) Object.DestroyImmediate(dropdown.gameObject);

        // ---------- Pause screen ----------
        RectTransform pause = NewRect("PauseLayer", root.transform);
        Stretch(pause);
        pause.SetSiblingIndex(modal.GetSiblingIndex()); // under the panel so Party/Bag/Settings open on top
        AddImage(pause, null, Color.white, true);       // blocks clicks to the dialogue underneath

        RectTransform gradient = NewRect("BottomGradient", pause);
        Place(gradient, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 320));
        var gradientGraphic = gradient.gameObject.AddComponent<LoadingBackgroundGraphic>();
        gradientGraphic.raycastTarget = false;
        var gradientSo = new SerializedObject(gradientGraphic);
        gradientSo.FindProperty("topColor").colorValue = Color.white;
        gradientSo.FindProperty("bottomColor").colorValue = new Color(0.74f, 0.87f, 1f);
        gradientSo.ApplyModifiedPropertiesWithoutUndo();

        RectTransform city = NewRect("CitySplash (assign art, then enable)", pause);
        Place(city, Center, Center, Center, new Vector2(-60, 140), new Vector2(760, 900));
        AddImage(city, null, new Color(Blue.r, Blue.g, Blue.b, 0.8f), false).preserveAspect = true;
        city.gameObject.SetActive(false);

        RectTransform line = NewRect("DiagonalLine", pause);
        Place(line, Center, Center, Center, new Vector2(0, 243), new Vector2(2800, 26));
        line.localEulerAngles = new Vector3(0, 0, 10);
        AddImage(line, null, Ink, false);

        RectTransform title = ShadowText(pause, "PauseTitle", "PAUSE", 300, Color.white, PanelBlue, new Vector2(14, -14));
        Place(title, Center, Center, Center, new Vector2(-60, 140), new Vector2(1200, 380));
        title.localEulerAngles = new Vector3(0, 0, 12);

        runStatus.SetParent(pause, false);
        Place((RectTransform)runStatus, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(800, 56));
        var statusText = runStatus.GetComponent<TMP_Text>();
        statusText.color = PanelBlue;
        statusText.fontSize = 32;

        CornerButton(pause, "ExitButton", "EXIT", true, hud.AskReturnToMenu);
        CornerButton(pause, "ResumeButton", "RESUME", false, hud.ClosePause);

        var slots = new GameObject[3];
        var names = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
            slots[i] = PartySlot(pause, i, out names[i]);
        TMP_Text emptyParty = Text(pause, "PartyEmpty", "", 30, PanelBlue, TextAlignmentOptions.Left); // kept hidden (10 Dec)
        Place(emptyParty.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(60, -390), new Vector2(460, 60));

        Square(pause, "PartyBagButton", "PARTY\n<size=70%>BAG</size>", new Vector2(-191, 269), -3, hud.OpenPartyBag, true);
        Square(pause, "SettingsButton", "SETTINGS", new Vector2(-256, -2), -6, hud.OpenSettings, true);
        pause.gameObject.SetActive(false);

        // ---------- Shared panel skin ----------
        RectTransform band = NewRect("Band", modal);
        band.SetSiblingIndex(panel.GetSiblingIndex()); // behind the blue panel
        Place(band, Center, Center, Center, new Vector2(0, 110), new Vector2(1920, 542));
        AddImage(band, LoadSprite("Rectangle 53.png"), Color.white, false);
        TMP_Text bandLeft = Text(band, "LeftWord", "DIALOGUE", 84, Blue, TextAlignmentOptions.Center, FontStyles.Bold | FontStyles.Italic);
        Place(bandLeft.rectTransform, Center, Center, Center, new Vector2(-660, -30), new Vector2(600, 120));
        bandLeft.rectTransform.localEulerAngles = new Vector3(0, 0, -21);
        TMP_Text bandRight = Text(band, "RightWord", "LOG", 84, Blue, TextAlignmentOptions.Center, FontStyles.Bold | FontStyles.Italic);
        Place(bandRight.rectTransform, Center, Center, Center, new Vector2(725, 0), new Vector2(380, 120));
        bandRight.rectTransform.localEulerAngles = new Vector3(0, 0, 6);

        TMP_Text watermark = Text(panel, "Watermark", "LOGS", 300, new Color(0f, 0.27f, 0.47f, 0.6f), TextAlignmentOptions.Center);
        watermark.rectTransform.SetSiblingIndex(0); // behind the text
        Place(watermark.rectTransform, Center, Center, Center, new Vector2(0, 20), new Vector2(1500, 420));
        watermark.rectTransform.localEulerAngles = new Vector3(0, 0, 3);

        Transform scrollArea = Need(panel, "ScrollArea");
        Transform viewport = Need(scrollArea, "Viewport");
        RectTransform topFade = NewRect("TopFade", viewport);
        Place(topFade, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 80));
        AddImage(topFade, LoadSprite("Rectangle 55.png"), Color.white, false);
        RectTransform bottomFade = NewRect("BottomFade", viewport);
        Place(bottomFade, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 80));
        AddImage(bottomFade, LoadSprite("Rectangle 56.png"), Color.white, false);

        // Track sits in the gap right of the viewport (viewport insets: right 139, top 89).
        RectTransform bar = NewRect("Scrollbar", scrollArea);
        bar.anchorMin = new Vector2(1, 0);
        bar.anchorMax = Vector2.one;
        bar.pivot = new Vector2(1, 0.5f);
        bar.offsetMin = new Vector2(-112, 0);
        bar.offsetMax = new Vector2(-100, -89);
        AddImage(bar, LoadSprite("Line 1.png"), new Color(1, 1, 1, 0.7f), true);
        RectTransform sliding = NewRect("SlidingArea", bar);
        Stretch(sliding);
        RectTransform handle = NewRect("Handle", sliding);
        Stretch(handle);
        handle.offsetMin = new Vector2(-4, 0);
        handle.offsetMax = new Vector2(4, 0);
        Image handleImage = AddImage(handle, LoadSprite("Rectangle 50.png"), Color.white, true);
        var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        // ---------- Wire SharedGameHUD ----------
        var so = new SerializedObject(hud);
        Set(so, "autoButton", auto);
        Set(so, "skipButton", skip);
        Set(so, "autoActiveMark", autoMark);
        Set(so, "skipActiveMark", skipMark);
        Set(so, "pauseLayer", pause.gameObject);
        SetArray(so, "partySlots", slots);
        SetArray(so, "partyNames", names);
        Set(so, "partyEmptyText", emptyParty);
        Set(so, "scrollbar", scrollbar);
        Set(so, "band", band.gameObject);
        Set(so, "bandLeftText", bandLeft);
        Set(so, "bandRightText", bandRight);
        Set(so, "watermarkText", watermark);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Pieces ----------

    static Button TopButton(Transform parent, string name, string label, bool left, float inset,
        UnityAction action, out GameObject activeMark)
    {
        Vector2 anchor = left ? new Vector2(0, 1) : Vector2.one;
        RectTransform rt = NewRect(name, parent);
        Place(rt, anchor, anchor, anchor, new Vector2(left ? inset : -inset, -18), new Vector2(90, 118));
        AddImage(rt, null, Color.clear, true); // whole button is clickable

        RectTransform icon = NewRect("Icon", rt);
        Place(icon, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(72, 72));
        Image iconImage = AddImage(icon, null, Blue, false);
        iconImage.preserveAspect = true;

        RectTransform text = ShadowText(rt, "Label", label, 24, Color.white, Ink, new Vector2(2, -2));
        Place(text, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(110, 30));

        RectTransform mark = NewRect("ActiveMark", rt);
        Place(mark, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 2), new Vector2(54, 6));
        AddImage(mark, null, Blue, false);
        mark.gameObject.SetActive(false);
        activeMark = mark.gameObject;

        return MakeButton(rt.gameObject, iconImage, action);
    }

    static void CornerButton(Transform parent, string name, string label, bool left, UnityAction action)
    {
        Vector2 anchor = left ? new Vector2(0, 1) : Vector2.one;
        RectTransform rt = NewRect(name, parent);
        Place(rt, anchor, anchor, anchor, new Vector2(left ? 40 : -40, -30), new Vector2(110, 140));
        AddImage(rt, null, Color.clear, true);

        RectTransform icon = NewRect("Icon", rt);
        Place(icon, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(84, 84));
        Image iconImage = AddImage(icon, null, PanelBlue, false);
        iconImage.preserveAspect = true;

        RectTransform underline = NewRect("Underline", rt);
        Place(underline, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(84, 6));
        AddImage(underline, null, PanelBlue, false);

        TMP_Text text = Text(rt, "Label", label, 22, PanelBlue, TextAlignmentOptions.Center);
        Place(text.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(140, 30));

        MakeButton(rt.gameObject, iconImage, action);
    }

    static GameObject PartySlot(Transform parent, int index, out TMP_Text name)
    {
        RectTransform slot = NewRect("PartySlot" + (index + 1), parent);
        Place(slot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(50, -390 - index * 192), new Vector2(480, 180));

        RectTransform frame = NewRect("PortraitFrame", slot);
        Place(frame, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(200, 160));
        frame.localEulerAngles = new Vector3(0, 0, 6);
        AddImage(frame, null, Blue, false);
        RectTransform portrait = NewRect("Portrait", frame);
        Stretch(portrait);
        portrait.offsetMin = new Vector2(8, 8);
        portrait.offsetMax = new Vector2(-8, -8);
        AddImage(portrait, null, new Color(0.82f, 0.87f, 0.93f), false).preserveAspect = true;

        name = Text(slot, "Name", "MEMBER", 30, PanelBlue, TextAlignmentOptions.Left);
        Place(name.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(225, 14), new Vector2(250, 40));

        Bar(slot, "HpBar", new Vector2(215, -6), Blue);
        Bar(slot, "SecondBar", new Vector2(215, -40), Red);
        return slot.gameObject;
    }

    static void Bar(Transform parent, string name, Vector2 position, Color fill)
    {
        RectTransform back = NewRect(name, parent);
        Place(back, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), position, new Vector2(250, 22));
        AddImage(back, null, Ink, false);
        RectTransform fillRect = NewRect("Fill", back);
        Stretch(fillRect);
        fillRect.offsetMin = new Vector2(6, 7);
        fillRect.offsetMax = new Vector2(-6, -7);
        AddImage(fillRect, null, fill, false);
    }

    static void Square(Transform parent, string name, string label, Vector2 position, float angle,
        UnityAction action, bool interactable)
    {
        RectTransform rt = NewRect(name, parent);
        Place(rt, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Center, position, new Vector2(300, 250));
        rt.localEulerAngles = new Vector3(0, 0, angle);

        RectTransform shadow = NewRect("Shadow", rt);
        Stretch(shadow);
        shadow.anchoredPosition = new Vector2(14, -16);
        AddImage(shadow, null, PanelBlue, false);
        RectTransform face = NewRect("Face", rt);
        Stretch(face);
        Image faceImage = AddImage(face, null, Blue, true);

        RectTransform text = ShadowText(rt, "Label", label, 52, Color.white, PanelBlue, new Vector2(4, -4));
        Stretch(text);

        Button button = MakeButton(rt.gameObject, faceImage, action);
        button.interactable = interactable;
    }

    static Button MakeButton(GameObject target, Graphic graphic, UnityAction action)
    {
        var button = target.AddComponent<Button>();
        button.targetGraphic = graphic;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.93f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.7f, 0.8f, 0.92f);
        colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.55f);
        button.colors = colors;
        if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    // ---------- Helpers ----------

    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = Center;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Image AddImage(Component target, Sprite sprite, Color color, bool raycast)
    {
        var image = target.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    static TMP_Text Text(Transform parent, string name, string value, float size, Color color,
        TextAlignmentOptions alignment, FontStyles style = FontStyles.Bold)
    {
        RectTransform rt = NewRect(name, parent);
        var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    // White text with an offset coloured copy behind it, readable on any background.
    static RectTransform ShadowText(Transform parent, string name, string value, float size, Color face, Color shadow, Vector2 offset)
    {
        RectTransform holder = NewRect(name, parent);
        TMP_Text back = Text(holder, "Shadow", value, size, shadow, TextAlignmentOptions.Center);
        Stretch(back.rectTransform);
        back.rectTransform.anchoredPosition = offset;
        TMP_Text front = Text(holder, "Text", value, size, face, TextAlignmentOptions.Center);
        Stretch(front.rectTransform);
        return holder;
    }

    static Sprite LoadSprite(string file)
    {
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(DialogueArt + file).OfType<Sprite>().FirstOrDefault();
        if (sprite == null) throw new System.Exception("No sprite found in " + DialogueArt + file);
        return sprite;
    }

    static Transform Need(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child == null) throw new System.Exception($"'{name}' not found under '{parent.name}'.");
        return child;
    }

    static void Set(SerializedObject so, string field, Object value)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property == null) throw new System.Exception("SharedGameHUD has no field " + field + ". Let Unity recompile first.");
        property.objectReferenceValue = value;
    }

    static void SetArray(SerializedObject so, string field, Object[] values)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property == null) throw new System.Exception("SharedGameHUD has no field " + field + ". Let Unity recompile first.");
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
