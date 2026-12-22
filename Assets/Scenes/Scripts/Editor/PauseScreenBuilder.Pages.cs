using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// The Team and Backpack pages that open from the pause screen's big buttons.
//  - Team (ArtReference/team_party.png): 3 slanted slots (the middle one upside down, as the notes ask),
//    big 1/2/3 numbers, and a side bar listing the party to pick from.
//  - Backpack (ArtReference/backpack.png): a scrolling grid of item cards, 4 per row.
// Both share the white page with the faint word behind, Back (top left), gold and Resume (top right).
static partial class PauseScreenBuilder
{
    const string TeamArt = "Assets/Scenes/Assets/UI/TeamParty/";
    static readonly Color PaleBlue = new Color(0.80f, 0.90f, 1f);
    static readonly Color BrightBlue = new Color(0f, 0.584f, 1f); // #0095FF
    static readonly Color ShadowGrey = new Color32(44, 44, 44, 255); // the mockup's drop shadows

    static void BuildPages(Transform pause, SharedGameHUD hud)
    {
        var so = new SerializedObject(hud);
        so.FindProperty("teamScreen").objectReferenceValue = BuildTeamPage(pause, hud);
        so.FindProperty("bagScreen").objectReferenceValue = BuildBagPage(pause, hud);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Team ----------

    // Team page slots: the tall art is this many times the slot's height, with the face this far down the slot.
    const float PortraitScale = 1.25f;
    const float FaceFromTop = 0.22f;
    // Where each face is in its tall art (0-1 from the top left), in HeroIds order: raven, yves, nero, lumi.
    static readonly Vector2[] HeroFaces =
        { new Vector2(0.53f, 0.19f), new Vector2(0.55f, 0.18f), new Vector2(0.52f, 0.26f), new Vector2(0.52f, 0.20f) };

    static PauseTeamScreen BuildTeamPage(Transform pause, SharedGameHUD hud)
    {
        RectTransform page = NewPage(pause, "TeamScreen", "TEAM");
        var screen = page.gameObject.AddComponent<PauseTeamScreen>();
        TMP_Text gold = PageTopBar(page, hud, screen.Back);

        // Measured from the mockup (canvas units, y from the top): each slot's centre and size, and the bottom
        // left corner of each big number.
        Vector4[] slotRects = { new Vector4(356, 565, 225, 643), new Vector4(675, 521, 262, 711), new Vector4(987, 575, 243, 706) };
        Vector2[] numberCorners = { new Vector2(422, 950), new Vector2(665, 907), new Vector2(1002, 928) };
        var shadowOffset = new Vector2(-30, -40);
        int count = slotRects.Length;
        var buttons = new Object[count];
        var filled = new Object[count];
        var empty = new Object[count];
        var selected = new Object[count];
        var portraits = new Object[count];
        Sprite frameArt = Load(TeamArt + "team_slot_frame.png");
        Sprite emptyArt = Load(TeamArt + "team_slot_empty.png");
        Sprite firstPortrait = Load(HeroArt + "hero_raven_tall.png");

        for (int i = 0; i < count; i++)
        {
            Vector4 r = slotRects[i];
            bool upsideDown = i == 1; // the notes: slots 1 and 3 use the frame as is, slot 2 upside down
            var flip = new Vector3(0, 0, upsideDown ? 180 : 0);
            RectTransform slot = NewRect("Slot" + (i + 1), page);
            Place(slot, new Vector2(0, 1), new Vector2(0, 1), Center, new Vector2(r.x, -r.y), new Vector2(r.z, r.w));
            Image hit = AddImage(slot, null, Color.clear, true);
            buttons[i] = MakeButton(slot.gameObject, hit, null);

            RectTransform outline = Silhouette(slot, "Selected", frameArt, BrightBlue);
            outline.sizeDelta = new Vector2(24, 24);
            outline.localEulerAngles = flip;
            outline.gameObject.SetActive(false);
            selected[i] = outline.gameObject;

            // ---- A hero in the slot: shadow, then the frame cut to shape with the hero's tall art in it ----
            RectTransform full = Stretch(NewRect("Filled", slot), Vector2.zero);
            filled[i] = full.gameObject;
            RectTransform shadow = Silhouette(full, "Shadow", frameArt, ShadowGrey);
            shadow.anchoredPosition = shadowOffset;
            shadow.localEulerAngles = flip;
            RectTransform frame = Stretch(NewRect("Frame", full), Vector2.zero);
            AddImage(frame, frameArt, Color.white, false);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            frame.localEulerAngles = flip;
            // The holder turns back upright inside the upside-down frame, so every portrait stands the same way.
            RectTransform holder = Stretch(NewRect("PortraitHolder", frame), Vector2.zero);
            holder.localEulerAngles = flip;
            // The tall art (hero_<id>_tall.png), head to thighs as in the mockup: 1.25x the slot's height, with the
            // face 22% down from the top. PauseTeamScreen sets the width and puts the pivot on each hero's face.
            float artHeight = r.w * PortraitScale;
            RectTransform portrait = NewRect("Portrait", holder);
            Place(portrait, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.53f, 0.81f),
                new Vector2(0, -r.w * FaceFromTop), new Vector2(artHeight * 0.75f, artHeight));
            portraits[i] = AddImage(portrait, firstPortrait, Color.white, false);

            // ---- No hero: the EMPTY frame (its own shape and shadow), flipped the same way ----
            RectTransform none = Stretch(NewRect("Empty", slot), Vector2.zero);
            none.sizeDelta = new Vector2(r.w * emptyArt.rect.width / emptyArt.rect.height - r.z, 0); // keep the art's shape
            none.localEulerAngles = flip;
            RectTransform noneShadow = Silhouette(none, "Shadow", emptyArt, ShadowGrey);
            noneShadow.anchoredPosition = upsideDown ? -shadowOffset : shadowOffset; // inside the flip, so turn it back
            AddImage(Stretch(NewRect("Art", none), Vector2.zero), emptyArt, Color.white, false);
            none.gameObject.SetActive(false);
            empty[i] = none.gameObject;
        }

        // The big numbers go over all the slots (number 2 overlaps slot 3, as in the mockup), with a dark copy behind.
        RectTransform numbers = Stretch(NewRect("Numbers", page), Vector2.zero);
        for (int i = 0; i < count; i++)
        {
            Sprite number = Load(TeamArt + "team_number_" + (i + 1) + ".png");
            Vector2 numberSize = new Vector2(number.rect.width, number.rect.height) * 0.5f;
            var corner = new Vector2(numberCorners[i].x, -numberCorners[i].y);
            RectTransform numberShadow = Silhouette(numbers, "Number" + (i + 1) + "Shadow", number, ShadowGrey);
            Place(numberShadow, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, corner + new Vector2(-16, -32), numberSize);
            RectTransform numberArt = NewRect("Number" + (i + 1), numbers);
            Place(numberArt, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, corner, numberSize);
            AddImage(numberArt, number, Color.white, false);
        }

        // ---------- Side bar: the party, to pick from ----------
        RectTransform bar = NewRect("SideBar", page);
        Place(bar, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), Vector2.zero, new Vector2(485, 0));
        // Drop shadow: a black 25% strip along the bar's left edge (the bar art itself is already 80% opaque).
        RectTransform barShadow = NewRect("Shadow", bar);
        Place(barShadow, Vector2.zero, new Vector2(0, 1), new Vector2(1, 0.5f), Vector2.zero, new Vector2(24, 0));
        AddImage(barShadow, null, new Color(0, 0, 0, 0.25f), false);
        // Raycast on, so clicks on the bar don't reach the slots under it.
        AddImage(Stretch(NewRect("Background", bar), Vector2.zero), Load(TeamArt + "team_sidebar_bg.png"), Color.white, true);

        TMP_Text hint = Text(bar, "Hint", "PICK A HERO FOR SLOT 1", 22, Color.white, TextAlignmentOptions.Left);
        Place(hint.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(-50, 40));

        var rows = new Object[HeroIds.Length];
        var rowArt = new Object[HeroIds.Length];
        for (int i = 0; i < HeroIds.Length; i++)
        {
            RectTransform row = NewRect("Hero" + (i + 1), bar);
            Place(row, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(21, -145 - i * 134), new Vector2(400, 109));
            Image art = AddImage(row, Load(HeroArt + "hero_" + HeroIds[i] + "_list_row.png"), Color.white, true);
            art.preserveAspect = true;
            rows[i] = MakeButton(row.gameObject, art, null);
            rowArt[i] = art;
        }

        RectTransform line = NewRect("Line", bar);
        Place(line, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 219), new Vector2(-170, 3));
        AddImage(line, null, Color.white, false);
        TMP_Text footer = Text(bar, "Footer", "INSERT YOUR\nCHARACTERS", 54, Color.white, TextAlignmentOptions.Center);
        Place(footer.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 25), new Vector2(-30, 170));
        bar.gameObject.SetActive(false);

        var screenSo = new SerializedObject(screen);
        SetArray(screenSo, "slotButtons", buttons);
        SetArray(screenSo, "slotFilled", filled);
        SetArray(screenSo, "slotEmpty", empty);
        SetArray(screenSo, "slotSelected", selected);
        SetArray(screenSo, "slotPortraits", portraits);
        SetArray(screenSo, "slotNames", new Object[0]); // the mockup's slots show only the art
        SetArray(screenSo, "slotStats", new Object[0]);
        screenSo.FindProperty("sideBar").objectReferenceValue = bar.gameObject;
        screenSo.FindProperty("sideBarHint").objectReferenceValue = hint;
        SetArray(screenSo, "heroRows", rows);
        SetArray(screenSo, "heroRowArt", rowArt);
        SetArray(screenSo, "heroRowTags", new Object[0]); // the mockup's rows have no tag
        screenSo.FindProperty("goldText").objectReferenceValue = gold;
        screenSo.FindProperty("motion").objectReferenceValue = AddSlotMotion(page, bar, buttons);
        SerializedProperty heroArt = screenSo.FindProperty("heroArt");
        heroArt.arraySize = HeroIds.Length;
        for (int i = 0; i < HeroIds.Length; i++)
        {
            SerializedProperty entry = heroArt.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("heroId").stringValue = HeroIds[i];
            entry.FindPropertyRelative("portrait").objectReferenceValue = Load(HeroArt + "hero_" + HeroIds[i] + "_tall.png");
            entry.FindPropertyRelative("face").vector2Value = HeroFaces[i];
            entry.FindPropertyRelative("listRow").objectReferenceValue = Load(HeroArt + "hero_" + HeroIds[i] + "_list_row.png");
        }
        screenSo.ApplyModifiedPropertiesWithoutUndo();
        page.gameObject.SetActive(false);
        return screen;
    }

    // How close each slot feels in the parallax: the middle one is the biggest, so it moves most.
    static readonly float[] SlotDepths = { 1f, 1.35f, 1.15f };

    static TeamSlotMotion AddSlotMotion(RectTransform page, RectTransform bar, Object[] buttons)
    {
        var motion = page.gameObject.AddComponent<TeamSlotMotion>();
        var so = new SerializedObject(motion);
        so.FindProperty("pointerArea").objectReferenceValue = page;
        so.FindProperty("sideBar").objectReferenceValue = bar;
        so.FindProperty("watermark").objectReferenceValue = Need(page, "Watermark");
        SerializedProperty slots = so.FindProperty("slots");
        slots.arraySize = buttons.Length;
        for (int i = 0; i < buttons.Length; i++)
        {
            SerializedProperty entry = slots.GetArrayElementAtIndex(i);
            Transform slot = ((Button)buttons[i]).transform;
            entry.FindPropertyRelative("button").objectReferenceValue = buttons[i];
            entry.FindPropertyRelative("filled").objectReferenceValue = Need(slot, "Filled");
            entry.FindPropertyRelative("filledShadow").objectReferenceValue = Need(slot, "Filled/Shadow");
            entry.FindPropertyRelative("portrait").objectReferenceValue = Need(slot, "Filled/Frame/PortraitHolder/Portrait");
            entry.FindPropertyRelative("empty").objectReferenceValue = Need(slot, "Empty");
            entry.FindPropertyRelative("emptyShadow").objectReferenceValue = Need(slot, "Empty/Shadow");
            entry.FindPropertyRelative("selected").objectReferenceValue = Need(slot, "Selected");
            entry.FindPropertyRelative("number").objectReferenceValue = Need(page, "Numbers/Number" + (i + 1));
            entry.FindPropertyRelative("numberShadow").objectReferenceValue = Need(page, "Numbers/Number" + (i + 1) + "Shadow");
            entry.FindPropertyRelative("depth").floatValue = SlotDepths[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return motion;
    }

    // ---------- Backpack ----------

    static PauseBagScreen BuildBagPage(Transform pause, SharedGameHUD hud)
    {
        RectTransform page = NewPage(pause, "BagScreen", "ITEMS");
        var screen = page.gameObject.AddComponent<PauseBagScreen>();
        TMP_Text gold = PageTopBar(page, hud, screen.Back);

        // Scrolling grid of cards, 4 per row.
        RectTransform scrollRect = NewRect("Scroll", page);
        Place(scrollRect, Vector2.zero, Vector2.one, Center, new Vector2(0, -60), new Vector2(-300, -120));
        var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40;
        RectTransform viewport = Stretch(NewRect("Viewport", scrollRect), new Vector2(-40, 0));
        viewport.anchoredPosition = new Vector2(-20, 0);
        AddImage(viewport, null, Color.clear, true); // catches scroll-wheel and drags between cards
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = NewRect("Content", viewport);
        Place(content, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(300, 262);
        grid.spacing = new Vector2(70, 50);
        grid.padding = new RectOffset(20, 20, 10, 80);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = content;

        RectTransform barRect = NewRect("Scrollbar", scrollRect);
        Place(barRect, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(10, -60));
        AddImage(barRect, null, PaleBlue, true);
        RectTransform handleArea = Stretch(NewRect("Sliding Area", barRect), Vector2.zero);
        RectTransform handle = Stretch(NewRect("Handle", handleArea), Vector2.zero);
        Image handleImage = AddImage(handle, null, BrightBlue, true);
        var scrollbar = barRect.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        // The card that Open() copies for each kind of item.
        RectTransform card = NewRect("ItemCardTemplate", content);
        Image cardArt = AddImage(card, Load(ShopArt + "shop_item_card.png"), Color.white, true);
        MakeButton(card.gameObject, cardArt, null);
        RectTransform tag = NewRect("NameTag", card);
        Place(tag, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -22), new Vector2(216, 49));
        AddImage(tag, Load(ShopArt + "shop_item_name_tag.png"), Color.white, false);
        TMP_Text tagLabel = Text(tag, "Label", "ITEM", 18, Color.white, TextAlignmentOptions.Left);
        Place(tagLabel.rectTransform, Vector2.zero, Vector2.one, Center, new Vector2(4, 0), new Vector2(-24, 0));
        tagLabel.enableAutoSizing = true;
        tagLabel.fontSizeMin = 10;
        tagLabel.fontSizeMax = 18;
        RectTransform icon = NewRect("Icon", card);
        Place(icon, Center, Center, Center, new Vector2(14, -14), new Vector2(150, 150));
        AddImage(icon, Load(ShopArt + "shop_slot_empty.png"), Color.white, false).preserveAspect = true;
        TMP_Text amount = Text(card, "Count", "x1", 32, Color.white, TextAlignmentOptions.Right);
        Place(amount.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 16), new Vector2(110, 44));
        card.gameObject.SetActive(false);

        TMP_Text emptyText = Text(page, "EmptyText", "YOUR BAG IS EMPTY", 48, PanelBlue, TextAlignmentOptions.Center);
        Place(emptyText.rectTransform, Center, Center, Center, new Vector2(0, 40), new Vector2(1000, 80));

        // ---------- Item info: what the clicked item does ----------
        RectTransform info = Stretch(NewRect("ItemInfo", page), Vector2.zero);
        Image dim = AddImage(info, null, new Color(1, 1, 1, 0.7f), true);
        var dimButton = MakeButton(info.gameObject, dim, screen.HideInfo);
        dimButton.transition = Selectable.Transition.None;
        RectTransform panel = NewRect("Panel", info);
        Place(panel, Center, Center, Center, new Vector2(0, 40), new Vector2(924, 336));
        AddImage(panel, Load(ShopArt + "shop_info_panel.png"), Color.white, true);
        TMP_Text infoName = Text(panel, "Name", "ITEM", 34, Color.white, TextAlignmentOptions.Center);
        Place(infoName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(-160, 46));
        TMP_Text infoBody = Text(panel, "Body", "", 24, Color.white, TextAlignmentOptions.Center);
        Place(infoBody.rectTransform, Vector2.zero, Vector2.one, Center, new Vector2(0, -24), new Vector2(-180, -120));
        infoBody.fontStyle = FontStyles.Normal;
        // Item descriptions are reading text: Montserrat, once Lazulite > Apply Fonts has made it.
        var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArtFontSetup.BodyFontAsset);
        if (bodyFont != null) infoBody.font = bodyFont;
        infoBody.textWrappingMode = TextWrappingModes.Normal;
        infoBody.enableAutoSizing = true;
        infoBody.fontSizeMin = 14;
        infoBody.fontSizeMax = 24;
        RectTransform close = NewRect("CloseButton", info);
        Place(close, Center, Center, Center, new Vector2(0, -205), new Vector2(247, 101));
        Image closeArt = AddImage(close, Load(ShopArt + "button_cancel.png"), Color.white, true);
        MakeButton(close.gameObject, closeArt, screen.HideInfo);
        TMP_Text closeLabel = Text(close, "Label", "CLOSE", 34, Color.white, TextAlignmentOptions.Center);
        Place(closeLabel.rectTransform, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);
        info.gameObject.SetActive(false);

        var screenSo = new SerializedObject(screen);
        screenSo.FindProperty("grid").objectReferenceValue = content;
        screenSo.FindProperty("cardTemplate").objectReferenceValue = card.gameObject;
        screenSo.FindProperty("emptyText").objectReferenceValue = emptyText.gameObject;
        screenSo.FindProperty("scroll").objectReferenceValue = scroll;
        screenSo.FindProperty("goldText").objectReferenceValue = gold;
        screenSo.FindProperty("missingIcon").objectReferenceValue = Load(ShopArt + "shop_slot_empty.png");
        screenSo.FindProperty("infoLayer").objectReferenceValue = info.gameObject;
        screenSo.FindProperty("infoName").objectReferenceValue = infoName;
        screenSo.FindProperty("infoBody").objectReferenceValue = infoBody;
        screenSo.ApplyModifiedPropertiesWithoutUndo();
        page.gameObject.SetActive(false);
        return screen;
    }

    // ---------- Shared page pieces ----------

    // A full-screen white page with the light blue fade at the bottom and a faint word behind everything.
    static RectTransform NewPage(Transform pause, string name, string watermark)
    {
        RectTransform page = Stretch(NewRect(name, pause), Vector2.zero);
        AddImage(page, null, Color.white, true); // blocks clicks to the pause screen underneath

        RectTransform gradient = NewRect("BottomGradient", page);
        Place(gradient, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 320));
        var gradientGraphic = gradient.gameObject.AddComponent<LoadingBackgroundGraphic>();
        gradientGraphic.raycastTarget = false;
        var gradientSo = new SerializedObject(gradientGraphic);
        gradientSo.FindProperty("topColor").colorValue = Color.white;
        gradientSo.FindProperty("bottomColor").colorValue = new Color(0.74f, 0.87f, 1f);
        gradientSo.ApplyModifiedPropertiesWithoutUndo();

        TMP_Text word = Text(page, "Watermark", watermark, 560, PaleBlue, TextAlignmentOptions.Center);
        Place(word.rectTransform, Vector2.zero, Vector2.one, Center, new Vector2(0, 20), Vector2.zero);
        word.characterSpacing = -4;
        return page;
    }

    // Back (top left), gold and Resume (top right), as on the pause screen. Returns the gold amount text.
    static TMP_Text PageTopBar(RectTransform page, SharedGameHUD hud, UnityAction back)
    {
        RectTransform backButton = NewRect("BackButton", page);
        Place(backButton, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -26), new Vector2(80, 89));
        Image backArt = AddImage(backButton, Load(TopBarIcons + "Back.png"), Color.white, true);
        backArt.preserveAspect = true;
        MakeButton(backButton.gameObject, backArt, back);

        RectTransform resume = NewRect("ResumeButton", page);
        Place(resume, Vector2.one, Vector2.one, Vector2.one, new Vector2(-40, -26), new Vector2(80, 89));
        Image resumeArt = AddImage(resume, Load(MapArt + "arrowRight.png"), Color.white, true);
        resumeArt.preserveAspect = true;
        MakeButton(resume.gameObject, resumeArt, hud.ClosePause);

        RectTransform gold = NewRect("GoldCounter", page);
        Place(gold, Vector2.one, Vector2.one, Vector2.one, new Vector2(-136, -30), new Vector2(232, 89));
        AddImage(gold, Load(PauseArt + "gold_counter_tag.png"), Color.white, false);
        TMP_Text goldText = Text(gold, "Amount", "0", 42, Color.white, TextAlignmentOptions.Right);
        Place(goldText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 3), new Vector2(128, 64));
        RectTransform coins = NewRect("Coins", gold);
        Place(coins, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(154, 3), new Vector2(50, 50));
        AddImage(coins, Load(ShopArt + "icon_gold.png"), Color.white, false).preserveAspect = true;
        return goldText;
    }

    // A solid-colour copy of a sprite's shape: a Mask cut to the sprite, filled with one colour. Tinting the sprite
    // only darkens its own colours (the dark blue frame can't turn grey or bright blue), so shadows and outlines use this.
    static RectTransform Silhouette(Transform parent, string name, Sprite shape, Color color)
    {
        RectTransform rt = Stretch(NewRect(name, parent), Vector2.zero);
        AddImage(rt, shape, Color.white, false);
        rt.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        AddImage(Stretch(NewRect("Fill", rt), Vector2.zero), null, color, false);
        return rt;
    }

    // Fills the parent; grow makes it that much bigger in total (split evenly on both sides).
    static RectTransform Stretch(RectTransform rt, Vector2 grow)
    {
        Place(rt, Vector2.zero, Vector2.one, Center, Vector2.zero, grow);
        return rt;
    }
}
