using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds ShopScene.unity from the art team's shop mockup (ArtReference/shop.png) and the art in UI/Shop,
// wires ShopController, and adds the scene to the build list after the map.
// Run from the menu: Lazulite > Build Shop Scene. Running it again rebuilds the scene from scratch.
static class ShopSceneBuilder
{
    const string ScenePath = "Assets/Scenes/ShopScene.unity";
    const string MapScenePath = "Assets/Scenes/MapScene.unity";
    const string HudPath = "Assets/Scenes/Prefabs/SharedGameHUD.prefab";
    const string Art = "Assets/Scenes/Assets/UI/Shop/";
    const string PurchaseSound = "Assets/Audio/SFX/SFX_UI_Confirm.wav";

    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    static readonly Color Dim = new Color(1f, 1f, 1f, 0.75f);

    // Positions measured from the mockup at 1920x1080 (canvas centre = 0,0).
    static readonly Vector2 CardSize = new Vector2(300f, 262f);
    static readonly float[] CardX = { 20f, 348f, 677f };
    static readonly float[] CardY = { 155f, -145f };
    static readonly float[] SlotX = { 743f, 861f, 979f, 1098f }; // bag slots, from the bar's left end
    static readonly Vector2 PanelForTopRow = new Vector2(0f, -152f);
    static readonly Vector2 PanelForBottomRow = new Vector2(0f, 215f);
    // Card face layout, measured from the art team's sheet of all the item cards (card centre = 0,0).
    // The icon box also holds the no-art square for items without an icon yet.
    static readonly Vector2 CardIconPosition = new Vector2(3f, -22f);
    static readonly Vector2 CardIconSize = new Vector2(122f, 122f);
    static readonly Vector2 EmptyMarkPosition = new Vector2(8f, -18f);
    static readonly Vector2 EmptyMarkSize = new Vector2(104f, 104f);
    // Price: digits then coins, tucked into the card's bottom-right corner below the icon.
    static readonly Vector2 PricePosition = new Vector2(-11f, 5f); // from the card's bottom-right corner
    static readonly Vector2 PriceSize = new Vector2(120f, 40f);
    const float PriceCoinSize = 36f;
    const float PriceCoinGap = 8f;

    static TMP_FontAsset labelFont;
    static TMP_FontAsset bodyFont;

    [MenuItem("Lazulite/Build Shop Scene")]
    static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !LazuliteAutoBuild.Dialog("Shop Scene", ScenePath + " already exists. Rebuild it from scratch?", "Rebuild", "Cancel"))
            return;
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            StageUtility.GoToMainStage();
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        labelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArtFontSetup.LabelFontAsset) ?? TMP_Settings.defaultFontAsset;
        bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArtFontSetup.BodyFontAsset) ?? labelFont;

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraGo.tag = "MainCamera";
        var camera = cameraGo.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.white;
        camera.orthographic = true;
        cameraGo.transform.position = new Vector3(0f, 0f, -10f);

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var canvasGo = new GameObject("ShopCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;
        Transform canvas = canvasGo.transform;

        // On the canvas, so Lazulite > Apply Fonts finds the shop's reading text under the same root.
        var shop = canvasGo.AddComponent<ShopController>();
        var so = new SerializedObject(shop);

        BuildBackground(canvas);
        so.FindProperty("coinsText").objectReferenceValue = BuildCoinsBanner(canvas);
        BuildCards(canvas, so);
        BuildBagBar(canvas, so, shop);

        RectTransform exit = NewRect("ExitButton", canvas);
        Place(exit, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-15f, 35f), new Vector2(350f, 125f));
        Image exitArt = AddImage(exit, Load("button_exit"), Color.white, true);
        so.FindProperty("exitButton").objectReferenceValue = MakeButton(exit.gameObject, exitArt, shop.Exit);
        TMP_Text exitLabel = Label(exit, "Label", "EXIT", 80, TextAlignmentOptions.Center);
        Place(exitLabel.rectTransform, Vector2.zero, Vector2.one, Center, new Vector2(10f, -5f), Vector2.zero);

        BuildInfoLayer(canvas, so, shop);
        BuildGreeting(canvas, so, shop);
        AddHover(canvasGo);
        AddPurchaseEffects(shop, so);

        so.FindProperty("missingIcon").objectReferenceValue = Load("shop_slot_empty");
        so.FindProperty("panelForTopRow").vector2Value = PanelForTopRow;
        so.FindProperty("panelForBottomRow").vector2Value = PanelForBottomRow;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Pause menu (Esc / the top-right button): the same shared HUD as the map. It draws itself above the shop.
        var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
        if (hudPrefab != null)
        {
            var hud = (RectTransform)((GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, canvas)).transform;
            hud.anchorMin = Vector2.zero;
            hud.anchorMax = Vector2.one;
            hud.offsetMin = hud.offsetMax = Vector2.zero;
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuild();
        EditorSceneManager.OpenScene(ScenePath);
        Debug.Log("Shop scene built: " + ScenePath + ". Start a new run to find the SHOP node in columns 3-5.");
    }

    // Adds the hover and purchase feedback to the existing scene without rebuilding it, so hand edits stay.
    [MenuItem("Lazulite/Add Shop Feedback")]
    static void AddFeedbackToScene()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        ShopController shop = scene.GetRootGameObjects()
            .Select(root => root.GetComponentInChildren<ShopController>(true)).FirstOrDefault(found => found != null);
        if (shop == null) Debug.LogError("No ShopController in " + ScenePath);
        else
        {
            var so = new SerializedObject(shop);
            AddPurchaseEffects(shop, so);
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("Shop hover added to " + AddHover(shop.gameObject) + " buttons.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    // Every shop button except the full-screen "click anywhere" layers and the shared HUD's own buttons.
    // Buttons that already have it keep their Inspector values.
    static int AddHover(GameObject canvas)
    {
        int added = 0;
        foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
        {
            if (button.transition == Selectable.Transition.None || PrefabUtility.IsPartOfPrefabInstance(button) ||
                button.GetComponent<ShopButtonHover>() != null) continue;
            var hover = button.gameObject.AddComponent<ShopButtonHover>();
            if (((RectTransform)button.transform).sizeDelta.x < 100f) hover.hoverScale = 1.15f; // bag slots and arrows
            added++;
        }
        return added;
    }

    static void AddPurchaseEffects(ShopController shop, SerializedObject so)
    {
        if (shop.GetComponent<ShopPurchaseEffects>() != null) return; // keep its Inspector values
        var effects = shop.gameObject.AddComponent<ShopPurchaseEffects>();
        var coins = (TMP_Text)so.FindProperty("coinsText").objectReferenceValue;
        var fx = new SerializedObject(effects);
        fx.FindProperty("purchaseSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(PurchaseSound);
        fx.FindProperty("coinsText").objectReferenceValue = coins;
        fx.FindProperty("coinsBanner").objectReferenceValue = coins != null ? coins.transform.parent : null;
        fx.FindProperty("tileSprite").objectReferenceValue = Load("item_slot_bg");
        fx.FindProperty("drawUnder").objectReferenceValue = ((GameObject)so.FindProperty("infoLayer").objectReferenceValue)?.transform;
        fx.ApplyModifiedPropertiesWithoutUndo();
        so.FindProperty("effects").objectReferenceValue = effects;
    }

    // ---------- Pieces ----------

    // ShopBG.png has the big SHOP word and the bottom fade drawn in.
    static void BuildBackground(Transform canvas)
    {
        AddImage(Stretch(NewRect("Background", canvas)), Load("shop_background"), Color.white, false);
    }

    // Whoever is talking in the greeting, standing behind the panel's left side: the robot helper, or
    // the real Antley (1 in 100). Two objects so each can be sized on its own; ShopController shows one.
    static void BuildMerchant(Transform layer, SerializedObject so)
    {
        so.FindProperty("robotMerchant").objectReferenceValue = MerchantImage(layer, "MerchantRobot", "merchant_robot");
        GameObject girl = MerchantImage(layer, "MerchantGirl", "merchant_girl");
        girl.SetActive(false);
        so.FindProperty("girlMerchant").objectReferenceValue = girl;
    }

    static GameObject MerchantImage(Transform layer, string name, string sprite)
    {
        RectTransform merchant = NewRect(name, layer);
        Place(merchant, Center, Center, new Vector2(0.5f, 0f), new Vector2(-480f, -40f), new Vector2(600f, 600f));
        AddImage(merchant, Load(sprite), Color.white, false).preserveAspect = true;
        return merchant.gameObject;
    }

    static TMP_Text BuildCoinsBanner(Transform canvas)
    {
        RectTransform banner = NewRect("CoinsBanner", canvas);
        Place(banner, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 2f), new Vector2(427f, 103f));
        AddImage(banner, Load("shop_coins_banner"), Color.white, false);
        TMP_Text coins = Label(banner, "Amount", "COINS: 0", 46, TextAlignmentOptions.Left);
        Place(coins.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(300f, 80f));
        AutoSize(coins, 24, 46);
        RectTransform coin = NewRect("CoinIcon", banner);
        Place(coin, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(362f, 2f), new Vector2(62f, 62f));
        AddImage(coin, Load("icon_gold"), Color.white, false).preserveAspect = true;
        return coins;
    }

    static void BuildCards(Transform canvas, SerializedObject so)
    {
        RectTransform grid = Stretch(NewRect("Cards", canvas));
        SerializedProperty cards = so.FindProperty("cards");
        cards.arraySize = ShopStock.Slots;
        for (int i = 0; i < ShopStock.Slots; i++)
        {
            RectTransform card = NewRect("Card" + (i + 1), grid);
            Place(card, Center, Center, Center, new Vector2(CardX[i % 3], CardY[i / 3]), CardSize);
            Image art = AddImage(card, Load("shop_item_card"), Color.white, true);
            Button button = MakeButton(card.gameObject, art, null);
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white; // EMPTY and OUT OF STOCK cards look normal, they just can't be clicked
            button.colors = colors;

            TMP_Text name = CardFace(card, out Image icon, out GameObject price, out TMP_Text priceText);

            RectTransform empty = NewRect("EmptyMark", card);
            Place(empty, Center, Center, Center, EmptyMarkPosition, EmptyMarkSize);
            AddImage(empty, Load("shop_slot_empty"), Color.white, false).preserveAspect = true;

            RectTransform soldOut = NewRect("OutOfStock", card);
            Place(soldOut, Center, Center, Center, new Vector2(9f, -17f), new Vector2(275f, 100f));
            AddImage(soldOut, Load("shop_out_of_stock"), Color.white, false).preserveAspect = true;
            soldOut.gameObject.SetActive(false);

            SerializedProperty entry = cards.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("button").objectReferenceValue = button;
            entry.FindPropertyRelative("nameText").objectReferenceValue = name;
            entry.FindPropertyRelative("icon").objectReferenceValue = icon;
            entry.FindPropertyRelative("priceGroup").objectReferenceValue = price;
            entry.FindPropertyRelative("priceText").objectReferenceValue = priceText;
            entry.FindPropertyRelative("emptyMark").objectReferenceValue = empty.gameObject;
            entry.FindPropertyRelative("soldOut").objectReferenceValue = soldOut.gameObject;
        }
    }

    // Name tag, icon and price on a card (also used for the copy shown with the item info). Returns the tag's text.
    static TMP_Text CardFace(RectTransform card, out Image icon, out GameObject priceGroup, out TMP_Text priceText)
    {
        RectTransform tag = NewRect("NameTag", card);
        Place(tag, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -25f), new Vector2(217f, 49f));
        AddImage(tag, Load("shop_item_name_tag"), Color.white, false);
        TMP_Text name = Label(tag, "Label", "ITEM", 18, TextAlignmentOptions.Left);
        Place(name.rectTransform, Vector2.zero, Vector2.one, Center, new Vector2(4f, 0f), new Vector2(-24f, 0f));
        AutoSize(name, 10, 18);

        RectTransform iconRect = NewRect("Icon", card);
        Place(iconRect, Center, Center, Center, CardIconPosition, CardIconSize);
        icon = AddImage(iconRect, null, Color.white, false);
        icon.preserveAspect = true;

        RectTransform price = NewRect("Price", card);
        Place(price, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), PricePosition, PriceSize);
        priceText = Label(price, "Amount", "0", 34, TextAlignmentOptions.Right);
        float coinSpace = PriceCoinSize + PriceCoinGap; // the digits end where the coins begin
        Place(priceText.rectTransform, Vector2.zero, Vector2.one, Center, new Vector2(-coinSpace / 2f, 0f), new Vector2(-coinSpace, 0f));
        RectTransform coin = NewRect("Coin", price);
        Place(coin, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(PriceCoinSize, PriceCoinSize));
        AddImage(coin, Load("icon_gold"), Color.white, false).preserveAspect = true;
        priceGroup = price.gameObject;
        return name;
    }

    static void BuildBagBar(Transform canvas, SerializedObject so, ShopController shop)
    {
        RectTransform bar = NewRect("ItemsBar", canvas);
        Place(bar, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(28f, 22f), new Vector2(1324f, 114f));
        AddImage(bar, Load("shop_items_bar"), Color.white, false);
        Vector2 left = new Vector2(0f, 0.5f);

        TMP_Text items = Label(bar, "Title", "ITEMS", 96, TextAlignmentOptions.Center);
        Place(items.rectTransform, left, left, Center, new Vector2(255f, 0f), new Vector2(300f, 110f));
        TMP_Text total = Label(bar, "Total", "TOTAL:\n0", 34, TextAlignmentOptions.Center);
        Place(total.rectTransform, left, left, Center, new Vector2(509f, 0f), new Vector2(150f, 100f));
        total.lineSpacing = -12;
        so.FindProperty("bagTotalText").objectReferenceValue = total;

        so.FindProperty("bagLeft").objectReferenceValue = Arrow(bar, "LeftArrow", 656f, false, shop.BagLeft);
        so.FindProperty("bagRight").objectReferenceValue = Arrow(bar, "RightArrow", 1193f, true, shop.BagRight);

        SerializedProperty slots = so.FindProperty("bagSlots");
        slots.arraySize = SlotX.Length;
        for (int i = 0; i < SlotX.Length; i++)
        {
            RectTransform slot = NewRect("Slot" + (i + 1), bar);
            Place(slot, left, left, Center, new Vector2(SlotX[i], 0f), new Vector2(82f, 82f));
            Image art = AddImage(slot, Load("item_slot_bg"), Color.white, true);
            Button button = MakeButton(slot.gameObject, art, null);
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white; // an empty slot is still a plain white square
            button.colors = colors;
            RectTransform iconRect = NewRect("Icon", slot);
            Place(iconRect, Center, Center, Center, new Vector2(4f, 4f), new Vector2(62f, 62f));
            Image icon = AddImage(iconRect, null, Color.white, false);
            icon.preserveAspect = true;
            TMP_Text count = Label(slot, "Count", "", 20, TextAlignmentOptions.BottomRight);
            count.color = new Color32(29, 60, 82, 255);
            Place(count.rectTransform, Vector2.zero, Vector2.one, Center, new Vector2(-2f, 4f), new Vector2(-8f, -8f));

            SerializedProperty entry = slots.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("button").objectReferenceValue = button;
            entry.FindPropertyRelative("icon").objectReferenceValue = icon;
            entry.FindPropertyRelative("count").objectReferenceValue = count;
        }

        // The picked item's name, above its slot (ShopController moves it sideways).
        RectTransform tag = NewRect("SelectedName", bar);
        Place(tag, left, left, Center, new Vector2(SlotX[0], 106f), new Vector2(242f, 54f));
        AddImage(tag, Load("shop_item_name_tag"), Color.white, false);
        TMP_Text tagLabel = Label(tag, "Label", "", 22, TextAlignmentOptions.Center);
        Place(tagLabel.rectTransform, Vector2.zero, Vector2.one, Center, Vector2.zero, new Vector2(-20f, 0f));
        AutoSize(tagLabel, 12, 22);
        so.FindProperty("bagNameTag").objectReferenceValue = tag;
        so.FindProperty("bagNameText").objectReferenceValue = tagLabel;
    }

    static Button Arrow(RectTransform bar, string name, float x, bool pointRight, UnityAction action)
    {
        RectTransform arrow = NewRect(name, bar);
        Place(arrow, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(x, 0f), new Vector2(34f, 39f));
        if (pointRight) arrow.localScale = new Vector3(-1f, 1f, 1f); // the art points left
        Image art = AddImage(arrow, Load("arrow_button"), Color.white, true);
        art.preserveAspect = true;
        return MakeButton(arrow.gameObject, art, action);
    }

    static void BuildInfoLayer(Transform canvas, SerializedObject so, ShopController shop)
    {
        RectTransform info = Stretch(NewRect("ItemInfo", canvas));
        Image dim = AddImage(info, null, Dim, true);
        MakeButton(info.gameObject, dim, shop.CloseInfo).transition = Selectable.Transition.None;

        RectTransform card = NewRect("PickedCard", info);
        Place(card, Center, Center, Center, Vector2.zero, CardSize);
        AddImage(card, Load("shop_item_card"), Color.white, true); // clicks on it don't close the info
        TMP_Text name = CardFace(card, out Image icon, out _, out TMP_Text price);

        RectTransform panel = NewRect("Panel", info);
        Place(panel, Center, Center, Center, PanelForTopRow, new Vector2(924f, 336f));
        AddImage(panel, Load("shop_info_panel"), Color.white, true);
        TMP_Text body = Label(panel, "Body", "", 28, TextAlignmentOptions.Center);
        Place(body.rectTransform, Vector2.zero, Vector2.one, Center, new Vector2(10f, 4f), new Vector2(-300f, -100f));
        body.font = bodyFont;
        body.fontStyle = FontStyles.Normal;
        body.textWrappingMode = TextWrappingModes.Normal;
        AutoSize(body, 16, 28);

        RectTransform purchase = NewRect("PurchaseButton", info);
        Place(purchase, Center, Center, Center, new Vector2(-231f, -421f), new Vector2(310f, 126f));
        Button purchaseButton = MakeButton(purchase.gameObject, AddImage(purchase, Load("button_purchase"), Color.white, true), shop.Purchase);
        TMP_Text purchaseLabel = Label(purchase, "Label", "PURCHASE", 44, TextAlignmentOptions.Center);
        Place(purchaseLabel.rectTransform, Vector2.zero, Vector2.one, Center, Vector2.zero, new Vector2(-40f, -20f));
        AutoSize(purchaseLabel, 20, 44);

        RectTransform cancel = NewRect("CancelButton", info);
        Place(cancel, Center, Center, Center, new Vector2(186f, -421f), new Vector2(310f, 126f));
        MakeButton(cancel.gameObject, AddImage(cancel, Load("button_cancel"), Color.white, true), shop.CloseInfo);
        TMP_Text cancelLabel = Label(cancel, "Label", "CANCEL", 44, TextAlignmentOptions.Center);
        Place(cancelLabel.rectTransform, Vector2.zero, Vector2.one, Center, Vector2.zero, new Vector2(-40f, -20f));

        info.gameObject.SetActive(false);
        so.FindProperty("infoLayer").objectReferenceValue = info.gameObject;
        so.FindProperty("infoCard").objectReferenceValue = card;
        so.FindProperty("infoName").objectReferenceValue = name;
        so.FindProperty("infoIcon").objectReferenceValue = icon;
        so.FindProperty("infoPrice").objectReferenceValue = price;
        so.FindProperty("infoPanel").objectReferenceValue = panel;
        so.FindProperty("infoBody").objectReferenceValue = body;
        so.FindProperty("purchaseButton").objectReferenceValue = purchaseButton;
        so.FindProperty("purchaseLabel").objectReferenceValue = purchaseLabel;
    }

    // Antley's hello on the first shop of a run (and every time the real Antley shows up). Any click closes it.
    static void BuildGreeting(Transform canvas, SerializedObject so, ShopController shop)
    {
        RectTransform layer = Stretch(NewRect("AntleyGreeting", canvas));
        Image dim = AddImage(layer, null, Dim, true);
        MakeButton(layer.gameObject, dim, shop.CloseGreeting).transition = Selectable.Transition.None;
        BuildMerchant(layer, so);

        RectTransform panel = NewRect("Panel", layer);
        Place(panel, Center, Center, Center, new Vector2(0f, -40f), new Vector2(1100f, 400f));
        AddImage(panel, Load("shop_info_panel"), Color.white, false);

        RectTransform tag = NewRect("NameTag", panel);
        Place(tag, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(150f, -6f), new Vector2(300f, 68f));
        AddImage(tag, Load("shop_item_name_tag"), Color.white, false);
        TMP_Text tagLabel = Label(tag, "Label", "ANTLEY", 40, TextAlignmentOptions.Center);
        Place(tagLabel.rectTransform, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);

        TMP_Text body = Label(panel, "Body", "", 32, TextAlignmentOptions.Center);
        Place(body.rectTransform, Vector2.zero, Vector2.one, Center, new Vector2(10f, -4f), new Vector2(-280f, -130f));
        body.font = bodyFont;
        body.fontStyle = FontStyles.Normal;
        body.textWrappingMode = TextWrappingModes.Normal;
        AutoSize(body, 18, 32);

        TMP_Text hint = Label(panel, "Hint", "CLICK TO CONTINUE", 22, TextAlignmentOptions.Right);
        Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-170f, 30f), new Vector2(400f, 36f));
        hint.alpha = 0.7f;

        so.FindProperty("greetingLayer").objectReferenceValue = layer.gameObject;
        so.FindProperty("greetingText").objectReferenceValue = body;
    }

    static void AddToBuild()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == ScenePath)) return;
        int map = scenes.FindIndex(s => s.path == MapScenePath);
        scenes.Insert(map < 0 ? scenes.Count : map + 1, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ---------- Helpers ----------

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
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

    static RectTransform Stretch(RectTransform rt)
    {
        Place(rt, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);
        return rt;
    }

    static Image AddImage(Component target, Sprite sprite, Color color, bool raycast)
    {
        var image = target.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    // White Novecento label (the body text switches to Montserrat where it's created).
    static TMP_Text Label(Transform parent, string name, string value, float size, TextAlignmentOptions alignment)
    {
        RectTransform rt = NewRect(name, parent);
        var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = labelFont;
        text.text = value;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = alignment;
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    static void AutoSize(TMP_Text text, float min, float max)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = min;
        text.fontSizeMax = max;
    }

    static Button MakeButton(GameObject target, Graphic graphic, UnityAction action)
    {
        var button = target.AddComponent<Button>();
        button.targetGraphic = graphic;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.93f, 1f);
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.7f, 0.8f, 0.92f);
        colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.55f);
        button.colors = colors;
        if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    static Sprite Load(string file)
    {
        string path = Art + file + ".png";
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null) throw new System.Exception("No sprite at " + path + ". Is it imported as a Sprite?");
        return sprite;
    }
}
