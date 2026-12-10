using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemUIController : MonoBehaviour
{
    [System.Serializable]
    public class ItemSlotUI
    {
        public Button button;
        public RectTransform rectTransform;
        public TextMeshProUGUI itemText;
        public Item itemData;
        [HideInInspector] public Vector2 originalPosition;
        [HideInInspector] public Coroutine currentAnimCoroutine;
    }

    [Header("Item Slots")]
    public List<ItemSlotUI> itemSlots;

    [Header("Description UI")]
    public GameObject descPanel;
    public TextMeshProUGUI descText;

    [Header("Slide Settings")]
    [SerializeField] private float slideOffset = -40f; // Distance popped out to the left
    [SerializeField] private float animSpeed = 10f;

    private int selectedIndex = -1;
    private BattleManager battleManager;

    private void Awake()
    {
        battleManager = FindFirstObjectByType<BattleManager>();

        foreach (var slot in itemSlots)
        {
            if (slot.rectTransform != null)
            {
                slot.originalPosition = slot.rectTransform.anchoredPosition;
            }
        }

        if (descPanel != null)
            descPanel.SetActive(false);
    }

    public void OpenItemMenu(List<Item> currentInventory)
    {
        gameObject.SetActive(true);
        if (descPanel != null) descPanel.SetActive(true);

        for (int i = 0; i < itemSlots.Count; i++)
        {
            int index = i; // Captured safely for the lambda listener
            if (i < currentInventory.Count)
            {
                itemSlots[i].itemData = currentInventory[i];
                itemSlots[i].button.gameObject.SetActive(true);
                if (itemSlots[i].itemText != null)
                {
                    itemSlots[i].itemText.text = $"{currentInventory[i].name} (x{currentInventory[i].count})";
                }

                // Automatically bind button click to select this slot
                itemSlots[i].button.onClick.RemoveAllListeners();
                itemSlots[i].button.onClick.AddListener(() => SelectSlot(index));
            }
            else
            {
                itemSlots[i].button.gameObject.SetActive(false);
            }
        }

        SelectSlot(0); // Select first slot by default
    }

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= itemSlots.Count || !itemSlots[index].button.gameObject.activeSelf) return;

        // Clicking the currently popped-out slot again confirms and uses the item!
        if (selectedIndex == index)
        {
            ConfirmUseSelectedItem();
            return;
        }

        selectedIndex = index;

        // Update Description Text
        if (descText != null && itemSlots[selectedIndex].itemData != null)
        {
            // Change this line in ItemUIController.cs:
descText.text = $"<b>{itemSlots[selectedIndex].itemData.name}</b>\n<size=60%>{itemSlots[selectedIndex].itemData.description}</size>";
        }

        // Animate pop-out offset (slide left for selected slot, return others)
        for (int i = 0; i < itemSlots.Count; i++)
        {
            Vector2 targetPos = itemSlots[i].originalPosition;
            if (i == selectedIndex)
            {
                targetPos.x += slideOffset;
            }

            // Safely stop only this slot's previous animation coroutine
            if (itemSlots[i].currentAnimCoroutine != null)
            {
                StopCoroutine(itemSlots[i].currentAnimCoroutine);
            }
            itemSlots[i].currentAnimCoroutine = StartCoroutine(AnimateSlotPosition(itemSlots[i], targetPos));
        }
    }

    public void ConfirmUseSelectedItem()
    {
        if (selectedIndex >= 0 && selectedIndex < itemSlots.Count)
        {
            Item itemToUse = itemSlots[selectedIndex].itemData;
            if (itemToUse != null && itemToUse.count > 0 && battleManager != null)
            {
                battleManager.UseSelectedItem(itemToUse);
                CloseItemMenu();
            }
        }
    }

    public void CloseItemMenu()
    {
        if (descPanel != null) descPanel.SetActive(false);
        gameObject.SetActive(false);
    }

    private IEnumerator AnimateSlotPosition(ItemSlotUI slot, Vector2 targetPos)
    {
        RectTransform slotRect = slot.rectTransform;
        if (slotRect == null) yield break;

        while (Vector2.Distance(slotRect.anchoredPosition, targetPos) > 0.5f)
        {
            slotRect.anchoredPosition = Vector2.Lerp(slotRect.anchoredPosition, targetPos, Time.deltaTime * animSpeed);
            yield return null;
        }
        slotRect.anchoredPosition = targetPos;
        slot.currentAnimCoroutine = null;
    }
}