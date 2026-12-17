using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The pause screen's Backpack page (ArtReference/backpack.png): one card per kind of item the run holds,
// with its icon, name and how many. Clicking a card shows what the item does.
// Opened during a fight, it shows the fight's bag, so items used in this fight are already gone.
// Built by Lazulite > Rebuild 16 Dec Screens.
public class PauseBagScreen : MonoBehaviour
{
    [SerializeField] RectTransform grid;
    [Tooltip("Inactive card inside the grid; one copy is made per kind of item.")]
    [SerializeField] GameObject cardTemplate;
    [SerializeField] GameObject emptyText;
    [SerializeField] ScrollRect scroll;
    [SerializeField] TMP_Text goldText;
    [Tooltip("Shown for items that have no icon in Resources/ItemIcons yet.")]
    [SerializeField] Sprite missingIcon;

    [Header("Item info")]
    [SerializeField] GameObject infoLayer;
    [SerializeField] TMP_Text infoName;
    [SerializeField] TMP_Text infoBody;

    readonly List<GameObject> cards = new List<GameObject>();
    Action closed;

    public bool IsOpen => gameObject.activeSelf;

    public void Open(Action onClosed)
    {
        closed = onClosed;
        gameObject.SetActive(true);
        HideInfo();
        Refresh();
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    // The Back arrow: first closes the item info, then returns to the pause screen.
    public void Back()
    {
        if (infoLayer != null && infoLayer.activeSelf)
        {
            HideInfo();
            return;
        }
        Hide();
        closed?.Invoke();
    }

    public void Hide()
    {
        HideInfo();
        gameObject.SetActive(false);
    }

    public void HideInfo()
    {
        if (infoLayer != null) infoLayer.SetActive(false);
    }

    void Refresh()
    {
        GameSession session = GameSession.GetOrCreate();
        if (goldText != null) goldText.text = session.gold.ToString();

        foreach (GameObject card in cards)
        {
            card.SetActive(false); // out of the grid now; Destroy only happens at the end of the frame
            Destroy(card);
        }
        cards.Clear();

        // Count each kind of item, keeping the order they were picked up in.
        var order = new List<string>();
        var counts = new Dictionary<string, int>();
        var hud = GetComponentInParent<SharedGameHUD>(true);
        List<string> itemIds = (hud != null ? hud.Fight?.LiveItemIds() : null) ?? session.itemIds;
        foreach (string id in itemIds)
        {
            if (string.IsNullOrWhiteSpace(id)) continue;
            if (counts.TryGetValue(id, out int count)) counts[id] = count + 1;
            else { counts[id] = 1; order.Add(id); }
        }

        if (emptyText != null) emptyText.SetActive(order.Count == 0);
        if (cardTemplate == null || grid == null) return;
        foreach (string id in order) cards.Add(MakeCard(id, counts[id]));
    }

    GameObject MakeCard(string id, int count)
    {
        GameObject card = Instantiate(cardTemplate, grid);
        card.name = "Item " + id;
        card.SetActive(true);

        var name = card.transform.Find("NameTag/Label")?.GetComponent<TMP_Text>();
        if (name != null) name.text = GameData.ItemName(id).ToUpperInvariant();
        var amount = card.transform.Find("Count")?.GetComponent<TMP_Text>();
        if (amount != null) amount.text = "x" + count;
        var icon = card.transform.Find("Icon")?.GetComponent<Image>();
        if (icon != null) icon.sprite = GameData.ItemIcon(id) ?? missingIcon;

        var button = card.GetComponent<Button>();
        if (button != null) button.onClick.AddListener(() => ShowInfo(id));
        return card;
    }

    void ShowInfo(string id)
    {
        if (infoLayer == null) return;
        ItemDef def = GameData.Item(id);
        if (infoName != null) infoName.text = GameData.ItemName(id).ToUpperInvariant();
        if (infoBody != null)
            infoBody.text = (def != null && !string.IsNullOrWhiteSpace(def.description) ? def.description : "No description yet.") +
                "\n\nItems are used during a fight, from the Items menu.";
        infoLayer.SetActive(true);
    }
}
