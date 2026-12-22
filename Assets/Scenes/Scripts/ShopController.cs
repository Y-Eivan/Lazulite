using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The Shop node (ArtReference/shop.png). Antley sells 4-6 different items, one of each, for gold.
// Click a card to see what it does, then PURCHASE or CANCEL. EXIT goes back to the map.
// Built by Lazulite > Build Shop Scene.
public class ShopController : MonoBehaviour
{
    const string SceneName = "ShopScene";
    // The item icons are white line art: on the white bag slots they're drawn in the cards' navy.
    static readonly Color LineArtIconColor = new Color32(29, 60, 82, 255);

    [Serializable]
    public class ShopCard
    {
        public Button button;
        public TMP_Text nameText;  // the tag: item name, PURCHASED or EMPTY
        public Image icon;
        public GameObject priceGroup;
        public TMP_Text priceText;
        public GameObject emptyMark; // dashed square
        public GameObject soldOut;   // OUT OF STOCK stamp
    }

    [Serializable]
    public class BagSlot
    {
        public Button button;
        public Image icon;
        public TMP_Text count;
    }

    [SerializeField] ShopCard[] cards = new ShopCard[ShopStock.Slots];
    [SerializeField] TMP_Text coinsText;
    [Tooltip("Shown for items that have no icon in Resources/ItemIcons yet.")]
    [SerializeField] Sprite missingIcon;
    [SerializeField] Button exitButton;
    [Tooltip("Sound and movement after buying. Without it the shop just updates.")]
    [SerializeField] ShopPurchaseEffects effects;

    [Header("Item info")]
    [SerializeField] GameObject infoLayer;
    [Tooltip("A copy of the clicked card, drawn above the dimmed screen.")]
    [SerializeField] RectTransform infoCard;
    [SerializeField] TMP_Text infoName;
    [SerializeField] Image infoIcon;
    [SerializeField] TMP_Text infoPrice;
    [SerializeField] RectTransform infoPanel;
    [SerializeField] TMP_Text infoBody;
    [Tooltip("Where the description panel sits when a top-row card is open (under the cards).")]
    [SerializeField] Vector2 panelForTopRow = new Vector2(30f, -150f);
    [Tooltip("Where the description panel sits when a bottom-row card is open (over the top row).")]
    [SerializeField] Vector2 panelForBottomRow = new Vector2(30f, 250f);
    [SerializeField] Button purchaseButton;
    [SerializeField] TMP_Text purchaseLabel;

    [Header("Bag bar")]
    [SerializeField] TMP_Text bagTotalText;
    [SerializeField] BagSlot[] bagSlots = new BagSlot[4];
    [SerializeField] RectTransform bagNameTag;
    [SerializeField] TMP_Text bagNameText;
    [SerializeField] Button bagLeft;
    [SerializeField] Button bagRight;

    [Header("Antley's greeting (first shop of a run)")]
    [SerializeField] GameObject greetingLayer;
    [SerializeField] TMP_Text greetingText;
    [TextArea(2, 5)]
    [SerializeField] string greeting =
        "Welcome, welcome! Antley's the name, trading's the game. Coins for supplies: no refunds, no haggling.";

    [Header("Merchant (shown in the greeting)")]
    [Tooltip("Antley's robot helper, who usually minds the shop.")]
    [SerializeField] GameObject robotMerchant;
    [Tooltip("The real Antley, shown instead of the robot on a rare visit.")]
    [SerializeField] GameObject girlMerchant;
    [Tooltip("Chance a Shop node has the real Antley (0.01 = 1 in 100). Same node, same answer.")]
    [Range(0f, 1f)]
    [SerializeField] float girlChance = 0.01f;
    [Tooltip("Editor only: always show the real Antley, to test her. Ignored in builds.")]
    [SerializeField] bool alwaysShowGirlInEditor;
    [Tooltip("What the real Antley says. She always says it when she shows up.")]
    [TextArea(2, 5)]
    [SerializeField] string girlGreeting =
        "Oh! You caught me! Hi, this is the real me: Antley! Those robots? Just my little helpers. " +
        "They mind the shop while I'm out scavenging. Don't tell anyone, okay?";

    List<string> stock = new List<string>();
    readonly HashSet<int> bought = new HashSet<int>();
    int selected = -1;
    bool leaving;

    readonly List<string> bagKinds = new List<string>();
    readonly Dictionary<string, int> bagCounts = new Dictionary<string, int>();
    int bagSelected;
    int bagFirst;
    readonly List<string> flying = new List<string>(); // bought, still on the way to the bag bar

    void Start()
    {
        GameSession session = GameSession.GetOrCreate();
        if (!session.BeginStage(SceneName))
        {
            SceneManager.LoadScene(GameSession.MapScene);
            return;
        }

        // Same node = same stock, even after quitting to the menu and coming back.
        stock = ShopStock.Pick(GameData.Items, session.NodeRandom(RunRandom.ShopSalt));

        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            if (cards[i]?.button != null) cards[i].button.onClick.AddListener(() => ShowInfo(index));
        }
        for (int i = 0; i < bagSlots.Length; i++)
        {
            int index = i;
            if (bagSlots[i]?.button != null) bagSlots[i].button.onClick.AddListener(() => SelectBagSlot(index));
        }

        CloseInfo();
        Refresh();

        // Rolled per node, so leaving and coming back to the same shop shows the same merchant.
        bool girl = girlMerchant != null &&
            ((alwaysShowGirlInEditor && Application.isEditor) ||
             session.NodeRandom(RunRandom.MerchantSalt).NextDouble() < girlChance);
        if (robotMerchant != null) robotMerchant.SetActive(!girl);
        if (girlMerchant != null) girlMerchant.SetActive(girl);

        if (greetingLayer != null)
        {
            if (greetingText != null) greetingText.text = girl ? girlGreeting : greeting;
            greetingLayer.SetActive(girl || !session.metAntley);
        }
    }

    public void CloseGreeting()
    {
        GameSession.GetOrCreate().metAntley = true;
        if (greetingLayer != null) greetingLayer.SetActive(false);
    }

    void Refresh()
    {
        ShowCoins();
        for (int i = 0; i < cards.Length; i++) ShowCard(i);
        RefreshBag();
    }

    void ShowCoins()
    {
        int gold = GameSession.GetOrCreate().gold;
        if (effects != null) effects.SetCoins(gold);
        else if (coinsText != null) coinsText.text = "COINS: " + gold;
    }

    void ShowCard(int index)
    {
        ShopCard card = cards[index];
        if (card == null) return;
        bool inRange = index < stock.Count;
        bool soldOut = inRange && bought.Contains(index);
        bool forSale = inRange && !soldOut;

        if (card.nameText != null)
            card.nameText.text = forSale ? GameData.ItemName(stock[index]).ToUpperInvariant() : soldOut ? "PURCHASED" : "EMPTY";
        if (card.icon != null)
        {
            card.icon.gameObject.SetActive(forSale);
            if (forSale) card.icon.sprite = GameData.ItemIcon(stock[index]) ?? missingIcon;
        }
        if (card.priceGroup != null) card.priceGroup.SetActive(forSale);
        if (forSale && card.priceText != null) card.priceText.text = Price(stock[index]).ToString();
        if (card.emptyMark != null) card.emptyMark.SetActive(!inRange);
        if (card.soldOut != null) card.soldOut.SetActive(soldOut);
        if (card.button != null) card.button.interactable = forSale;
    }

    static int Price(string id) => ShopStock.PriceOf(GameData.Item(id));

    // ---------- Item info ----------

    void ShowInfo(int index)
    {
        if (leaving || index >= stock.Count || bought.Contains(index) || infoLayer == null) return;
        selected = index;
        string id = stock[index];
        ItemDef def = GameData.Item(id);
        int price = Price(id);

        if (infoName != null) infoName.text = GameData.ItemName(id).ToUpperInvariant();
        if (infoIcon != null) infoIcon.sprite = GameData.ItemIcon(id) ?? missingIcon;
        if (infoPrice != null) infoPrice.text = price.ToString();
        if (infoBody != null)
            infoBody.text = def != null && !string.IsNullOrWhiteSpace(def.description) ? def.description : "No description yet.";

        // The copy sits exactly over the clicked card; the description goes where it doesn't cover it.
        if (infoCard != null && cards[index]?.button != null) infoCard.position = cards[index].button.transform.position;
        if (infoPanel != null) infoPanel.anchoredPosition = index < 3 ? panelForTopRow : panelForBottomRow;

        bool canPay = ShopStock.CanAfford(GameSession.GetOrCreate().gold, price);
        if (purchaseButton != null) purchaseButton.interactable = canPay;
        if (purchaseLabel != null) purchaseLabel.text = canPay ? "PURCHASE" : "NOT ENOUGH COINS";
        infoLayer.SetActive(true);
    }

    public void CloseInfo()
    {
        selected = -1;
        if (infoLayer != null) infoLayer.SetActive(false);
    }

    public void Purchase()
    {
        // A second click on the same frame finds the card already bought.
        if (leaving || selected < 0 || selected >= stock.Count || bought.Contains(selected)) return;
        GameSession session = GameSession.GetOrCreate();
        string id = stock[selected];
        int price = Price(id);
        if (!ShopStock.CanAfford(session.gold, price)) return;

        ShopCard card = cards[selected];
        int index = selected;
        bought.Add(index);
        session.gold -= price;
        session.AddItem(id);
        CloseInfo();
        ShowCard(index);
        if (effects == null || card?.button == null)
        {
            ShowCoins();
            ItemLanded(id);
            return;
        }

        // The item is already in the bag; the bag bar shows it once it has flown there.
        flying.Add(id);
        var cardRect = (RectTransform)card.button.transform;
        Button slot = bagSlots.Length > 0 ? bagSlots[LandingSlot(id)]?.button : null;
        effects.Play(cardRect, card.soldOut, card.icon != null ? card.icon.transform.position : cardRect.position,
            GameData.ItemIcon(id) ?? missingIcon, slot != null ? (RectTransform)slot.transform : null,
            price, session.gold, () => ItemLanded(id));
    }

    // The bag slot a bought item will end up in. Scrolls to it if the bag already has one.
    int LandingSlot(string id)
    {
        int kind = bagKinds.IndexOf(id);
        if (kind >= 0)
        {
            bagSelected = kind;
            RefreshBag();
        }
        else kind = bagKinds.Count + flying.Distinct().Except(bagKinds).ToList().IndexOf(id); // new kinds go at the end
        return Mathf.Clamp(kind - bagFirst, 0, bagSlots.Length - 1);
    }

    void ItemLanded(string id)
    {
        flying.Remove(id);
        RefreshBag();
        int kind = bagKinds.IndexOf(id);
        if (kind < 0) return;
        bagSelected = kind;
        RefreshBag();
        int slot = kind - bagFirst;
        if (effects != null && slot < bagSlots.Length) effects.PopSlot(bagSlots[slot]?.button);
    }

    public void Exit()
    {
        if (leaving) return;
        leaving = true;
        GameSession.GetOrCreate().CompleteStage(SceneName); // visited even if nothing was bought
        SceneManager.LoadScene(GameSession.MapScene);
    }

    // ---------- Bag bar: what the party already carries ----------

    void RefreshBag()
    {
        GameSession session = GameSession.GetOrCreate();
        bagKinds.Clear();
        bagCounts.Clear();
        foreach (string id in session.itemIds)
        {
            if (string.IsNullOrWhiteSpace(id)) continue;
            if (bagCounts.TryGetValue(id, out int count)) bagCounts[id] = count + 1;
            else { bagCounts[id] = 1; bagKinds.Add(id); }
        }
        foreach (string id in flying)
        {
            if (!bagCounts.TryGetValue(id, out int count)) continue;
            if (count > 1) bagCounts[id] = count - 1;
            else { bagCounts.Remove(id); bagKinds.Remove(id); }
        }
        if (bagTotalText != null) bagTotalText.text = "TOTAL:\n" + (session.itemIds.Count - flying.Count);

        int slots = bagSlots.Length;
        bagSelected = Mathf.Clamp(bagSelected, 0, Mathf.Max(0, bagKinds.Count - 1));
        if (bagSelected < bagFirst) bagFirst = bagSelected;
        if (bagSelected >= bagFirst + slots) bagFirst = bagSelected - slots + 1;
        bagFirst = Mathf.Clamp(bagFirst, 0, Mathf.Max(0, bagKinds.Count - slots));

        for (int i = 0; i < slots; i++)
        {
            BagSlot slot = bagSlots[i];
            if (slot == null) continue;
            int kind = bagFirst + i;
            bool has = kind < bagKinds.Count;
            if (slot.icon != null)
            {
                slot.icon.gameObject.SetActive(has);
                if (has)
                {
                    // Both the item art and the no-art square are white line art: navy shows on the white slot.
                    slot.icon.sprite = GameData.ItemIcon(bagKinds[kind]) ?? missingIcon;
                    slot.icon.color = LineArtIconColor;
                }
            }
            if (slot.count != null) slot.count.text = has && bagCounts[bagKinds[kind]] > 1 ? "x" + bagCounts[bagKinds[kind]] : "";
            if (slot.button != null) slot.button.interactable = has;
        }

        bool any = bagKinds.Count > 0 && slots > 0;
        if (bagNameTag != null)
        {
            bagNameTag.gameObject.SetActive(any);
            BagSlot over = any ? bagSlots[bagSelected - bagFirst] : null;
            if (over?.button != null)
            {
                Vector3 position = bagNameTag.position;
                position.x = over.button.transform.position.x;
                bagNameTag.position = position;
            }
        }
        if (bagNameText != null) bagNameText.text = any ? GameData.ItemName(bagKinds[bagSelected]).ToUpperInvariant() : "";
        if (bagLeft != null) bagLeft.interactable = any && bagSelected > 0;
        if (bagRight != null) bagRight.interactable = any && bagSelected < bagKinds.Count - 1;
    }

    public void BagLeft()
    {
        bagSelected--;
        RefreshBag();
    }

    public void BagRight()
    {
        bagSelected++;
        RefreshBag();
    }

    void SelectBagSlot(int slot)
    {
        bagSelected = bagFirst + slot;
        RefreshBag();
    }
}
