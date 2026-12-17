using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Lays out the pause screen (map, events, rest, loot, battle) from the art team's Figma "Paused" frame
// (ArtReference/pause.png). It reuses the art the battle and map already use where it exists:
//  - top left: Exit and Settings (the battle's top-bar icons). No Save: the game saves itself after each stage.
//  - top right: gold counter, and Resume (the map's corner arrow)
//  - centre: the upside-down city and the PAUSE title from the battle pause, with the same parallax
//  - left: the next fight's 3 heroes as cards with the HP (blue) / SP (red) bar art
//  - right: Backpack, Map and Team buttons
//  - Team and Backpack pages for the big buttons (PauseScreenBuilder.Pages.cs)
// The same menu item also puts the hero art in the main menu's polygon (MainMenuHeroArtBuilder).
// Safe to run again: it replaces what it built before.
static partial class PauseScreenBuilder
{
    const string HudPath = "Assets/Scenes/Prefabs/SharedGameHUD.prefab";
    const string PauseArt = "Assets/Scenes/Assets/UI/Pause/";
    const string HeroArt = "Assets/Scenes/Assets/UI/Heroes/";
    const string ShopArt = "Assets/Scenes/Assets/UI/Shop/";
    const string TopBarIcons = "Assets/Scenes/Assets/UI/Combat/TopBarIcons/";
    const string BattlePauseArt = "Assets/Scenes/Assets/UI/Combat/PauseScreen/";
    const string MapArt = "Assets/Scenes/Assets/UI/Map/";
    static readonly string[] HeroIds = { "raven", "yves", "nero", "lumi" };
    const float PauseButtonLeftScale = 1.5f; // pause buttons slide 1.5x further left than right
    static readonly string[] ScenePaths =
    {
        "Assets/Scenes/ExplorationScene.unity", "Assets/Scenes/ExploreScene.unity", "Assets/Scenes/RestScene.unity",
        "Assets/Scenes/LootScene.unity", "Assets/Scenes/BossScene.unity", "Assets/Scenes/MapScene.unity",
        "Assets/Scenes/ShopScene.unity", // skipped until Lazulite > Build Shop Scene has made it
        "Assets/Scenes/BattleScene.unity", // has the HUD after Lazulite > Use Shared Pause in Battle
    };
    // Built by the older layout (SharedHudRebuilder) or by an earlier run of this builder.
    static readonly string[] Replaced =
    {
        "ExitButton", "ResumeButton", "PartySlot1", "PartySlot2", "PartySlot3", "PartyEmpty",
        "PartyBagButton", "SettingsButton", "SaveButton", "TopLeftButtons", "GoldCounter",
        "BackpackButton", "MapButton", "TeamButton",
        "PauseTitle", "CitySplash (assign art, then enable)", "UpsideDownCity", "BigPauseTitle",
        "TeamScreen", "BagScreen",
    };

    static readonly Color PanelBlue = new Color(0f, 0.357f, 0.612f); // #005B9C
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    static TMP_FontAsset font;

    [MenuItem("Lazulite/Rebuild 16 Dec Screens (Pause, Team, Bag, Main Menu)")]
    static void Rebuild()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() != null) StageUtility.GoToMainStage();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        Run();
        if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
        EditorUtility.DisplayDialog("16 Dec screens",
            "Rebuilt the pause screen with its Team and Backpack pages, and added the hero art to the main menu.", "OK");
    }

    // For a command-line run: Unity -batchmode -executeMethod PauseScreenBuilder.RunBatch -quit
    public static void RunBatch()
    {
        AssetDatabase.Refresh();
        Run();
    }

    static void Run()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            Build(root);
            PrefabUtility.SaveAsPrefabAsset(root, HudPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // Scene copies of the HUD may still hold changes to the removed objects.
        foreach (string path in ScenePaths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            GameObject[] instances = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .Where(PrefabUtility.IsOutermostPrefabInstanceRoot).ToArray();
            PrefabUtility.RemoveUnusedOverrides(instances, InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("PauseScreenBuilder: rebuilt the pause screen in " + HudPath);
        MainMenuHeroArtBuilder.Run();
    }

    static void Build(GameObject root)
    {
        var hud = root.GetComponent<SharedGameHUD>();
        Transform pause = Need(root.transform, "PauseLayer");
        // Novecento Bold, like the rest of the game's labels (Lazulite > Apply Fonts).
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArtFontSetup.LabelFontAsset)
               ?? root.GetComponentsInChildren<TMP_Text>(true).Select(t => t.font).First(f => f != null);
        foreach (string name in Replaced)
        {
            Transform old = pause.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        PauseParallax oldParallax = pause.GetComponent<PauseParallax>();
        if (oldParallax != null) Object.DestroyImmediate(oldParallax);
        Transform line = Need(pause, "DiagonalLine");

        // ---------- Centre: city behind the line, PAUSE title in front ----------
        RectTransform city = NewRect("UpsideDownCity", pause);
        city.SetSiblingIndex(line.GetSiblingIndex());
        Place(city, new Vector2(0.28f, 0.2f), new Vector2(0.74f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        AddImage(city, Load(BattlePauseArt + "upsidedown.png"), Color.white, false).preserveAspect = true;

        RectTransform title = NewRect("BigPauseTitle", pause);
        title.SetSiblingIndex(line.GetSiblingIndex() + 1);
        Place(title, new Vector2(0.22f, 0.4f), new Vector2(0.72f, 0.88f), Center, Vector2.zero, Vector2.zero);
        AddImage(title, Load(BattlePauseArt + "BIGPAUSE.png"), Color.white, false).preserveAspect = true;

        // The "Stage 1-2 | Gold 20" line: the gold counter shows the gold, and the stage isn't needed here.
        foreach (RunStatusUI status in root.GetComponentsInChildren<RunStatusUI>(true)) Object.DestroyImmediate(status.gameObject);

        // ---------- Top left: Exit, Settings ----------
        RectTransform topLeft = NewRect("TopLeftButtons", pause);
        Place(topLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -26), new Vector2(400, 90));
        IconButton(topLeft, "ExitButton", TopBarIcons + "totitleScreen.png", 0, new Vector2(80, 82), hud.AskReturnToMenu);
        IconButton(topLeft, "SettingsButton", TopBarIcons + "Settings.png", 110, new Vector2(80, 84), hud.OpenSettings);

        // ---------- Top right: gold, Resume ----------
        RectTransform resume = NewRect("ResumeButton", pause);
        Place(resume, Vector2.one, Vector2.one, Vector2.one, new Vector2(-40, -26), new Vector2(80, 89));
        Image resumeArt = AddImage(resume, Load(MapArt + "arrowRight.png"), Color.white, true);
        resumeArt.preserveAspect = true;
        MakeButton(resume.gameObject, resumeArt, hud.ClosePause);

        RectTransform gold = NewRect("GoldCounter", pause);
        Place(gold, Vector2.one, Vector2.one, Vector2.one, new Vector2(-136, -30), new Vector2(232, 89));
        AddImage(gold, Load(PauseArt + "gold_counter_tag.png"), Color.white, false);
        TMP_Text goldText = Text(gold, "Amount", "0", 42, Color.white, TextAlignmentOptions.Right);
        Place(goldText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 3), new Vector2(128, 64));
        RectTransform coins = NewRect("Coins", gold);
        Place(coins, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(154, 3), new Vector2(50, 50));
        AddImage(coins, Load(ShopArt + "icon_gold.png"), Color.white, false).preserveAspect = true;

        // ---------- Left: party cards ----------
        var slots = new GameObject[3];
        var cards = new Image[3];
        Sprite firstCard = Load(HeroArt + "hero_raven_card_blue.png");
        for (int i = 0; i < 3; i++)
        {
            RectTransform slot = NewRect("PartySlot" + (i + 1), pause);
            slot.SetSiblingIndex(title.GetSiblingIndex() + 1);
            Place(slot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -290 - i * 262), new Vector2(300, 154));
            // Bars first so they sit behind the portrait's bottom edge, as in the mockup.
            ArtPiece(slot, "BarFrame", PauseArt + "pause_bar_frame.png", new Vector2(63, -124), new Vector2(237, 83));
            ArtBar(slot, "HpBar", PauseArt + "pause_bar_hp.png", new Vector2(30, -142), new Vector2(200, 43));
            ArtBar(slot, "SecondBar", PauseArt + "pause_bar_sp.png", new Vector2(24, -151), new Vector2(300, 57));
            RectTransform card = NewRect("Card", slot);
            Place(card, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);
            cards[i] = AddImage(card, firstCard, Color.white, false);
            cards[i].preserveAspect = true;
            slots[i] = slot.gameObject;
        }

        // ---------- Right: Backpack, Map, Team ----------
        RectTransform backpack = BigButton(pause, "BackpackButton", "pause_icon_backpack.png", new Vector2(-200, 250), hud.OpenBag);
        RectTransform map = BigButton(pause, "MapButton", "pause_icon_map.png", new Vector2(-280, -20), hud.OpenMap);
        RectTransform team = BigButton(pause, "TeamButton", "pause_icon_team.png", new Vector2(-390, -290), hud.OpenParty);

        // ---------- Same cursor parallax as the battle pause ----------
        var parallax = pause.gameObject.AddComponent<PauseParallax>();
        parallax.pointerArea = (RectTransform)pause;
        parallax.Add(city, new Vector2(4f, 2.5f));
        parallax.Add(title, new Vector2(48f, 28f));
        // 17 Dec: the buttons move more than in the battle pause, each one more than the one above it
        // (Backpack < Map < Team), and further to the left than to the right.
        parallax.Add(backpack, new Vector2(16f, 10f), PauseButtonLeftScale);
        parallax.Add(map, new Vector2(22f, 13f), PauseButtonLeftScale);
        parallax.Add(team, new Vector2(28f, 16f), PauseButtonLeftScale);

        // ---------- Team and Backpack pages, on top of everything above ----------
        BuildPages(pause, hud);

        // ---------- Wire SharedGameHUD ----------
        var so = new SerializedObject(hud);
        so.FindProperty("goldText").objectReferenceValue = goldText;
        SetArray(so, "partySlots", slots);
        SetArray(so, "partyNames", new Object[0]); // the names are part of the card art
        SetArray(so, "partyCards", cards);
        SerializedProperty heroCards = so.FindProperty("heroCards");
        heroCards.arraySize = HeroIds.Length;
        for (int i = 0; i < HeroIds.Length; i++)
        {
            SerializedProperty entry = heroCards.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("heroId").stringValue = HeroIds[i];
            entry.FindPropertyRelative("card").objectReferenceValue = Load(HeroArt + "hero_" + HeroIds[i] + "_card_blue.png");
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Pieces ----------

    static void IconButton(Transform parent, string name, string sprite, float x, Vector2 size, UnityAction action)
    {
        RectTransform rt = NewRect(name, parent);
        Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, 0), size);
        Image art = AddImage(rt, Load(sprite), Color.white, true);
        art.preserveAspect = true;
        MakeButton(rt.gameObject, art, action);
    }

    static void ArtPiece(Transform parent, string name, string sprite, Vector2 topLeft, Vector2 size)
    {
        RectTransform rt = NewRect(name, parent);
        Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), topLeft, size);
        AddImage(rt, Load(sprite), Color.white, false);
    }

    // A bar sprite that SharedGameHUD crops from the right (Filled image) to show how full it is.
    static void ArtBar(Transform parent, string name, string sprite, Vector2 topLeft, Vector2 size)
    {
        RectTransform rt = NewRect(name, parent);
        Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), topLeft, size);
        RectTransform fill = NewRect("Fill", rt);
        Place(fill, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);
        Image image = AddImage(fill, Load(sprite), Color.white, false);
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
    }

    static RectTransform BigButton(Transform parent, string name, string icon, Vector2 position, UnityAction action)
    {
        RectTransform rt = NewRect(name, parent);
        Place(rt, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Center, position, new Vector2(296, 267));

        RectTransform shadow = NewRect("Shadow", rt);
        Place(shadow, Center, Center, Center, new Vector2(10, -16), new Vector2(296, 267));
        AddImage(shadow, Load(PauseArt + "pause_button_shadow.png"), Color.white, false);
        RectTransform face = NewRect("Face", rt);
        Place(face, Center, Center, Center, Vector2.zero, new Vector2(296, 267));
        Image faceImage = AddImage(face, Load(PauseArt + "pause_button_face.png"), Color.white, true);
        RectTransform iconRect = NewRect("Icon", face);
        Place(iconRect, Center, Center, Center, new Vector2(0, 4), new Vector2(165, 165));
        iconRect.localEulerAngles = new Vector3(0, 0, -6);
        AddImage(iconRect, Load(PauseArt + icon), Color.white, false).preserveAspect = true;

        MakeButton(rt.gameObject, faceImage, action);
        return rt;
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

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static Image AddImage(Component target, Sprite sprite, Color color, bool raycast)
    {
        var image = target.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    static TMP_Text Text(Transform parent, string name, string value, float size, Color color, TextAlignmentOptions alignment)
    {
        RectTransform rt = NewRect(name, parent);
        var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    static Sprite Load(string path)
    {
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null) throw new System.Exception("No sprite at " + path + ". Is it imported as a Sprite?");
        return sprite;
    }

    static Transform Need(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child == null) throw new System.Exception($"'{name}' not found under '{parent.name}'.");
        return child;
    }

    static void SetArray(SerializedObject so, string field, IList<Object> values)
    {
        SerializedProperty array = so.FindProperty(field);
        array.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
