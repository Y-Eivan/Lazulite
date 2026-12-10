using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// One-off: builds Prefabs/SettingsPage.prefab from the Figma exports in UI/Settings and nests it in
// SharedGameHUD (opened by the pause screen's Settings square). Also removes the old volume/text-speed
// sliders from the shared panel. Run from the menu: Lazulite > Build Settings Page. Delete afterwards.
static class SettingsPageBuilder
{
    const string Art = "Assets/Scenes/Assets/UI/Settings/";
    const string CloseIcon = "Assets/Scenes/Assets/UI/dialogue/Vector.png";
    const string PagePath = "Assets/Scenes/Prefabs/SettingsPage.prefab";
    const string HudPath = "Assets/Scenes/Prefabs/SharedGameHUD.prefab";

    static readonly Color Ink = new Color(0.173f, 0.173f, 0.173f);
    static readonly Color Blue = new Color(0f, 0.584f, 1f);
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    static readonly Vector2 LeftMid = new Vector2(0f, 0.5f);

    // Row art is 3410x213 at 2x: 1705x106 on the 1920x1080 canvas. The top 20 units are empty
    // (room for the ghost text), so controls sit 10 units below the row's centre.
    const float RowWidth = 1702f, RowHeight = 106f, RowCenterY = -10f;
    const float ControlX = 1147f, ControlWidth = 357f, ValueX = 1520f;

    static TMP_FontAsset font;

    [MenuItem("Lazulite/Build Settings Page")]
    static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PagePath) != null)
        {
            EditorUtility.DisplayDialog("Settings Page", PagePath + " already exists. Nothing was changed.", "OK");
            return;
        }
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            StageUtility.GoToMainStage();
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        }

        GameObject hud = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            font = Need(hud.transform, "ModalLayer/Panel/PanelTitle").GetComponent<TMP_Text>().font;

            GameObject page = BuildPage();
            PrefabUtility.SaveAsPrefabAsset(page, PagePath);
            Object.DestroyImmediate(page);

            var pageAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PagePath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(pageAsset, hud.transform);
            instance.name = "SettingsPage";
            Transform modal = Need(hud.transform, "ModalLayer");
            instance.transform.SetSiblingIndex(modal.GetSiblingIndex() + 1); // above pause and panel
            instance.SetActive(false);

            Transform oldSettings = hud.transform.Find("ModalLayer/Panel/SettingsActions");
            if (oldSettings != null) Object.DestroyImmediate(oldSettings.gameObject);

            var so = new SerializedObject(hud.GetComponent<SharedGameHUD>());
            SerializedProperty field = so.FindProperty("settingsPage");
            if (field == null) throw new System.Exception("SharedGameHUD has no settingsPage field. Let Unity recompile first.");
            field.objectReferenceValue = instance.GetComponent<SettingsPageUI>();
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(hud, HudPath);
            Selection.activeObject = pageAsset;
            EditorGUIUtility.PingObject(pageAsset);
            Debug.Log("Built " + PagePath + " and added it to SharedGameHUD.");
        }
        finally { PrefabUtility.UnloadPrefabContents(hud); }
    }

    static GameObject BuildPage()
    {
        RectTransform root = NewRect("SettingsPage", null);
        Stretch(root);
        AddImage(root, LoadArt("background.png"), Color.white, true); // also blocks clicks behind
        var ui = root.gameObject.AddComponent<SettingsPageUI>();

        // ---- Header ----
        RectTransform header = NewRect("Header", root);
        Place(header, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 124));
        AddImage(header, null, Color.white, true);
        RectTransform gear = NewRect("GearIcon", header);
        Place(gear, LeftMid, LeftMid, LeftMid, new Vector2(40, 0), new Vector2(52, 52));
        AddImage(gear, LoadArt("gearIcon.png"), Color.white, false).preserveAspect = true;
        TMP_Text title = Text(header, "Title", "SETTINGS", 36, Ink, TextAlignmentOptions.Left);
        Place(title.rectTransform, LeftMid, LeftMid, LeftMid, new Vector2(108, 0), new Vector2(600, 60));

        RectTransform close = NewRect("CloseButton", header);
        Place(close, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-44, 0), new Vector2(56, 56));
        Image closeImage = AddImage(close, AssetDatabase.LoadAllAssetsAtPath(CloseIcon).OfType<Sprite>().FirstOrDefault(), Ink, true);
        closeImage.preserveAspect = true;
        Button closeButton = StyledButton(close.gameObject, closeImage);
        UnityEventTools.AddPersistentListener(closeButton.onClick, ui.Close);

        // ---- Scrolling body ----
        RectTransform scrollRt = NewRect("Scroll", root);
        Stretch(scrollRt);
        scrollRt.offsetMax = new Vector2(0, -124);
        var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = NewRect("Viewport", scrollRt);
        Stretch(viewport);
        viewport.offsetMin = new Vector2(40, 20);
        viewport.offsetMax = new Vector2(-110, -10);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = NewRect("Content", viewport);
        Place(content, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 0));
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 0, 10, 40);
        layout.spacing = -11; // rows overlap their empty top strip, as in the design
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform bar = NewRect("Scrollbar", scrollRt);
        bar.anchorMin = new Vector2(1, 0);
        bar.anchorMax = Vector2.one;
        bar.pivot = new Vector2(1, 0.5f);
        bar.offsetMin = new Vector2(-70, 40);
        bar.offsetMax = new Vector2(-64, -30);
        AddImage(bar, LoadArt("scrollTrack.png"), Color.white, true);
        RectTransform sliding = NewRect("SlidingArea", bar);
        Stretch(sliding);
        RectTransform handle = NewRect("Handle", sliding);
        Stretch(handle);
        handle.offsetMin = new Vector2(-2, 0);
        handle.offsetMax = new Vector2(1, 0);
        Image handleImage = AddImage(handle, LoadArt("scrollHandle.png"), Color.white, true);
        var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        // ---- Rows ----
        Section(content, "AUDIO");
        SliderRow(content, "MasterVolume", "rowMasterVolume.png", "MASTER VOLUME", 0, 100, out Slider master, out TMP_Text masterValue);
        SliderRow(content, "MusicVolume", "rowMusicVolume.png", "MUSIC VOLUME", 0, 100, out Slider music, out TMP_Text musicValue);
        SliderRow(content, "SfxVolume", "rowSfxVolume.png", "SFX VOLUME", 0, 100, out Slider sfx, out TMP_Text sfxValue);
        Section(content, "VIDEO");
        TMP_Dropdown fullscreen = DropdownRow(content, "Fullscreen", "rowFullscreen.png", "FULLSCREEN");
        TMP_Dropdown resolution = DropdownRow(content, "Resolution", "rowResolution.png", "RESOLUTION");
        TMP_Dropdown vsync = DropdownRow(content, "VSync", "rowVSync.png", "V-SYNC");

        var so = new SerializedObject(ui);
        so.FindProperty("masterSlider").objectReferenceValue = master;
        so.FindProperty("musicSlider").objectReferenceValue = music;
        so.FindProperty("sfxSlider").objectReferenceValue = sfx;
        so.FindProperty("masterValue").objectReferenceValue = masterValue;
        so.FindProperty("musicValue").objectReferenceValue = musicValue;
        so.FindProperty("sfxValue").objectReferenceValue = sfxValue;
        so.FindProperty("fullscreenDropdown").objectReferenceValue = fullscreen;
        so.FindProperty("resolutionDropdown").objectReferenceValue = resolution;
        so.FindProperty("vsyncDropdown").objectReferenceValue = vsync;
        so.FindProperty("scroll").objectReferenceValue = scroll;
        so.ApplyModifiedPropertiesWithoutUndo();
        return root.gameObject;
    }

    static void Section(Transform content, string label)
    {
        RectTransform section = NewRect("Section " + label, content);
        section.sizeDelta = new Vector2(RowWidth, 84);
        section.gameObject.AddComponent<LayoutElement>().preferredHeight = 84;
        TMP_Text text = Text(section, "Label", label, 30, Ink, TextAlignmentOptions.BottomLeft, FontStyles.Normal);
        Place(text.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0, 22), new Vector2(400, 44));
        RectTransform underline = NewRect("Underline", section);
        Place(underline, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0, 14), new Vector2(64, 5));
        underline.localEulerAngles = new Vector3(0, 0, 3);
        AddImage(underline, null, Ink, false);
    }

    // Row background: the exported art, or (for rows without art yet) a plain bar with live ghost text.
    static RectTransform Row(Transform content, string name, string art, string label)
    {
        RectTransform row = NewRect(name + "Row", content);
        row.sizeDelta = new Vector2(RowWidth, RowHeight);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;

        if (art != null)
            AddImage(row, LoadArt(art), Color.white, false);
        else
        {
            RectTransform shade = NewRect("Bar (placeholder until row art)", row);
            Stretch(shade);
            shade.offsetMin = new Vector2(0, 12);
            shade.offsetMax = new Vector2(0, -20);
            AddImage(shade, null, new Color(0.18f, 0.18f, 0.18f, 0.29f), false);
            RectTransform edge = NewRect("Edge", row);
            Place(edge, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 12));
            AddImage(edge, null, Color.white, false);
            TMP_Text ghost = Text(row, "Ghost", label, 88, new Color(1, 1, 1, 0.12f), TextAlignmentOptions.Left);
            Place(ghost.rectTransform, LeftMid, LeftMid, LeftMid, new Vector2(0, 0), new Vector2(1000, 100));
        }

        TMP_Text labelText = Text(row, "Label", label, 30, Color.white, TextAlignmentOptions.Left);
        labelText.characterSpacing = 8;
        Place(labelText.rectTransform, LeftMid, LeftMid, LeftMid, new Vector2(30, RowCenterY), new Vector2(800, 50));
        return row;
    }

    static void SliderRow(Transform content, string name, string art, string label, float min, float max,
        out Slider slider, out TMP_Text value)
    {
        RectTransform row = Row(content, name, art, label);

        RectTransform root = NewRect("Slider", row);
        Place(root, LeftMid, LeftMid, LeftMid, new Vector2(ControlX, RowCenterY), new Vector2(ControlWidth, 30));
        RectTransform track = NewRect("Track", root);
        Place(track, new Vector2(0, 0.5f), new Vector2(1, 0.5f), Center, Vector2.zero, new Vector2(0, 6));
        Image trackImage = AddImage(track, LoadArt("sliderTrack.png"), Color.white, true);
        trackImage.type = Image.Type.Sliced;
        RectTransform area = NewRect("HandleArea", root);
        Stretch(area);
        area.offsetMin = new Vector2(11, 0);
        area.offsetMax = new Vector2(-11, 0);
        RectTransform knob = NewRect("Knob", area);
        knob.anchorMin = new Vector2(0, 0);
        knob.anchorMax = new Vector2(0, 1);
        knob.pivot = Center;
        knob.sizeDelta = new Vector2(22, -8);
        Image knobImage = AddImage(knob, LoadArt("sliderKnob.png"), Color.white, true);
        knobImage.preserveAspect = true;

        slider = root.gameObject.AddComponent<Slider>();
        slider.handleRect = knob;
        slider.targetGraphic = knobImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = true;
        slider.value = max;
        SetColors(slider);

        value = Text(row, "Value", "100", 30, Color.white, TextAlignmentOptions.Left);
        Place(value.rectTransform, LeftMid, LeftMid, LeftMid, new Vector2(ValueX, RowCenterY), new Vector2(150, 50));
    }

    static TMP_Dropdown DropdownRow(Transform content, string name, string art, string label)
    {
        RectTransform row = Row(content, name, art, label);

        GameObject go = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
        go.name = "Dropdown";
        var rt = (RectTransform)go.transform;
        rt.SetParent(row, false);
        Place(rt, LeftMid, LeftMid, LeftMid, new Vector2(ControlX, RowCenterY), new Vector2(ControlWidth, 34));
        var dropdown = go.GetComponent<TMP_Dropdown>();
        var field = go.GetComponent<Image>();
        field.sprite = LoadArt("dropdownField.png");
        field.type = Image.Type.Simple;
        field.color = Color.white;
        SetColors(dropdown);

        foreach (TMP_Text text in go.GetComponentsInChildren<TMP_Text>(true))
        {
            text.font = font;
            text.color = Ink;
            text.fontStyle = FontStyles.Bold;
            text.fontSize = 22;
            text.alignment = TextAlignmentOptions.Left;
        }
        RectTransform caption = dropdown.captionText.rectTransform;
        caption.offsetMin = new Vector2(24, 0);
        caption.offsetMax = new Vector2(-10, 0);

        // The design's arrow sits just outside the right end of the white field.
        var arrow = (RectTransform)go.transform.Find("Arrow");
        Place(arrow, new Vector2(1, 0.5f), new Vector2(1, 0.5f), LeftMid, new Vector2(22, 0), new Vector2(31, 25));
        Image arrowImage = arrow.GetComponent<Image>();
        arrowImage.sprite = LoadArt("dropdownArrow.png");
        arrowImage.color = Color.white;
        arrowImage.preserveAspect = true;

        // Opened list: white panel, dark text, light-blue highlight, blue marker on the chosen option.
        var template = (RectTransform)go.transform.Find("Template");
        template.sizeDelta = new Vector2(0, 220);
        template.GetComponent<Image>().color = Color.white;
        var item = (RectTransform)template.Find("Viewport/Content/Item");
        item.sizeDelta = new Vector2(item.sizeDelta.x, 44);
        var itemContent = (RectTransform)template.Find("Viewport/Content");
        itemContent.sizeDelta = new Vector2(itemContent.sizeDelta.x, 44);
        Toggle toggle = item.GetComponent<Toggle>();
        ColorBlock colors = toggle.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.78f, 0.9f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.6f, 0.8f, 1f);
        toggle.colors = colors;
        var check = (RectTransform)item.Find("Item Checkmark");
        Place(check, LeftMid, LeftMid, LeftMid, new Vector2(8, 0), new Vector2(6, 26));
        check.GetComponent<Image>().color = Blue;
        var itemLabel = (RectTransform)item.Find("Item Label");
        itemLabel.offsetMin = new Vector2(24, itemLabel.offsetMin.y);
        Transform listBar = template.Find("Scrollbar");
        if (listBar != null)
        {
            listBar.GetComponent<Image>().color = new Color(0, 0, 0, 0.08f);
            Transform listHandle = listBar.Find("Sliding Area/Handle");
            if (listHandle != null) listHandle.GetComponent<Image>().color = Ink;
        }
        return dropdown;
    }

    // ---- Helpers ----

    static void SetColors(Selectable selectable)
    {
        ColorBlock colors = selectable.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.93f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.7f, 0.8f, 0.92f);
        colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.55f);
        selectable.colors = colors;
    }

    static Button StyledButton(GameObject target, Graphic graphic)
    {
        var button = target.AddComponent<Button>();
        button.targetGraphic = graphic;
        SetColors(button);
        return button;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        if (parent != null) go.transform.SetParent(parent, false);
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

    static Sprite LoadArt(string file)
    {
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(Art + file).OfType<Sprite>().FirstOrDefault();
        if (sprite == null) throw new System.Exception("No sprite found in " + Art + file + ". Let Unity import it first.");
        return sprite;
    }

    static Transform Need(Transform parent, string path)
    {
        Transform child = parent.Find(path);
        if (child == null) throw new System.Exception($"'{path}' not found under '{parent.name}'.");
        return child;
    }
}
