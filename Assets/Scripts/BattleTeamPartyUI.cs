using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controls the official Figma TeamParty & TeamPartySelect screens opened from
/// the 3rd tilted blue button on the Pause screen.
/// Shows the 3 active battle party members in slanted tall cards (1, 2, 3).
/// Clicking any slot opens the right-side hero picker sidebar to swap characters live!
/// </summary>
public class BattleTeamPartyUI : MonoBehaviour
{
    [Serializable]
    public struct HeroVisualEntry
    {
        public PartyCharacterType characterType;
        public string displayName;
        public Sprite tallPortrait;
        public Sprite listRowSprite;
        public Vector2 facePivot;
    }

    [Header("References")]
    public BattleManager battleManager;
    public BattleUIController uiController;

    [Header("Top Bar Buttons")]
    public Button btnBack;
    public Button btnResume;

    [Header("3 Slanted Party Slots")]
    public Button[] slotButtons;
    public Image[] slotPortraits;
    public GameObject[] slotSelectedHighlights;
    public TextMeshProUGUI[] slotStatLabels;

    [Header("TeamPartySelect Right Sidebar")]
    public GameObject sideBarPanel;
    public TextMeshProUGUI sideBarHintText;
    public Button[] heroRowButtons;
    public TextMeshProUGUI[] heroRowStatusTags;

    [Header("Hero Art Library (Official Figma Assets)")]
    public HeroVisualEntry[] heroEntries;

    private int pickingSlot = -1;
    private bool listenersWired = false;
    private Action onClosedCallback;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        if (battleManager == null) battleManager = FindFirstObjectByType<BattleManager>();
        if (uiController == null) uiController = FindFirstObjectByType<BattleUIController>();
        WireListeners();
    }

    void WireListeners()
    {
        if (listenersWired) return;
        listenersWired = true;

        if (btnBack != null)
            btnBack.onClick.AddListener(HandleBack);

        if (btnResume != null)
            btnResume.onClick.AddListener(HandleResumeBattle);

        if (slotButtons != null)
        {
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int slotIdx = i;
                if (slotButtons[i] != null)
                    slotButtons[i].onClick.AddListener(() => OnSlotClicked(slotIdx));
            }
        }

        if (heroRowButtons != null && heroEntries != null)
        {
            for (int i = 0; i < heroRowButtons.Length && i < heroEntries.Length; i++)
            {
                int heroIdx = i;
                if (heroRowButtons[i] != null)
                    heroRowButtons[i].onClick.AddListener(() => OnHeroPicked(heroEntries[heroIdx].characterType));
            }
        }
    }

    public void Open(Action onClosed)
    {
        onClosedCallback = onClosed;
        pickingSlot = -1;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        WireListeners();
        RefreshUI();
    }

    public void CloseImmediate()
    {
        pickingSlot = -1;
        gameObject.SetActive(false);
    }

    public void HandleBack()
    {
        PlayBackSFX();
        if (pickingSlot >= 0)
        {
            // Close TeamPartySelect sidebar first, returning to TeamParty view
            pickingSlot = -1;
            RefreshUI();
            return;
        }

        CloseImmediate();
        onClosedCallback?.Invoke();
    }

    void HandleResumeBattle()
    {
        CloseImmediate();
        if (uiController != null)
            uiController.ResumeFromSubScreen();
    }

    void OnSlotClicked(int slotIndex)
    {
        PlayConfirmSFX();
        if (pickingSlot == slotIndex)
        {
            pickingSlot = -1;
        }
        else
        {
            pickingSlot = slotIndex;
        }
        RefreshUI();
    }

    void OnHeroPicked(PartyCharacterType chosenType)
    {
        if (pickingSlot < 0 || battleManager == null || battleManager.partyMembers == null)
            return;

        if (pickingSlot >= battleManager.partyMembers.Count)
            return;

        Unit targetUnit = battleManager.partyMembers[pickingSlot];
        if (targetUnit == null) return;

        PartyCharacterAnimator targetAnim = targetUnit.GetComponent<PartyCharacterAnimator>();
        if (targetAnim == null) return;

        PartyCharacterType previousType = targetAnim.activeCharacter;
        if (previousType == chosenType)
        {
            PlayBackSFX();
            pickingSlot = -1;
            RefreshUI();
            return;
        }

        // If another slot already has chosenType, swap them cleanly so all 3 slots stay unique!
        for (int i = 0; i < battleManager.partyMembers.Count; i++)
        {
            if (i == pickingSlot || battleManager.partyMembers[i] == null) continue;
            PartyCharacterAnimator otherAnim = battleManager.partyMembers[i].GetComponent<PartyCharacterAnimator>();
            if (otherAnim != null && otherAnim.activeCharacter == chosenType)
            {
                otherAnim.ApplyCharacterPreset(previousType);
                battleManager.partyMembers[i].GetComponent<UnitVisuals>()?.UpdateVisuals(true);
                break;
            }
        }

        targetAnim.ApplyCharacterPreset(chosenType);
        targetUnit.GetComponent<UnitVisuals>()?.UpdateVisuals(true);

        PlayConfirmSFX();
        pickingSlot = -1;
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (battleManager == null)
            battleManager = FindFirstObjectByType<BattleManager>();

        // 1. Update the 3 slanted hero slot cards
        int slotCount = slotPortraits != null ? slotPortraits.Length : 0;
        for (int i = 0; i < slotCount; i++)
        {
            PartyCharacterType slotType = GetSlotCharacterType(i);
            HeroVisualEntry entry = FindEntry(slotType);

            if (slotPortraits[i] != null && entry.tallPortrait != null)
            {
                slotPortraits[i].sprite = entry.tallPortrait;
                slotPortraits[i].color = Color.white;
                RectTransform prt = slotPortraits[i].rectTransform;
                float aspect = entry.tallPortrait.rect.width / Mathf.Max(1f, entry.tallPortrait.rect.height);
                float h = prt.sizeDelta.y > 10f ? prt.sizeDelta.y : 800f;
                prt.sizeDelta = new Vector2(h * aspect, h);
                prt.pivot = new Vector2(entry.facePivot.x > 0.01f ? entry.facePivot.x : 0.52f,
                                        1f - (entry.facePivot.y > 0.01f ? entry.facePivot.y : 0.20f));
            }

            if (slotSelectedHighlights != null && i < slotSelectedHighlights.Length && slotSelectedHighlights[i] != null)
            {
                slotSelectedHighlights[i].SetActive(pickingSlot == i);
            }

            if (slotStatLabels != null && i < slotStatLabels.Length && slotStatLabels[i] != null)
            {
                Unit u = (battleManager != null && battleManager.partyMembers != null && i < battleManager.partyMembers.Count)
                    ? battleManager.partyMembers[i]
                    : null;
                slotStatLabels[i].text = u != null
                    ? $"{u.unitName.ToUpper()}  HP {u.currentHp}/{u.maxHp}"
                    : entry.displayName.ToUpper();
            }
        }

        // 2. Show/hide the TeamPartySelect right sidebar
        if (sideBarPanel != null)
            sideBarPanel.SetActive(pickingSlot >= 0);

        if (sideBarHintText != null && pickingSlot >= 0)
            sideBarHintText.text = $"SELECT CHARACTER FOR SLOT {pickingSlot + 1}";

        // 3. Tag which heroes are currently in Slot 1/2/3 inside the sidebar
        if (heroRowStatusTags != null && heroEntries != null)
        {
            for (int h = 0; h < heroRowStatusTags.Length && h < heroEntries.Length; h++)
            {
                if (heroRowStatusTags[h] == null) continue;
                int inSlot = FindHeroSlotIndex(heroEntries[h].characterType);
                heroRowStatusTags[h].text = inSlot >= 0 ? $"SLOT {inSlot + 1}" : "BENCH";
                heroRowStatusTags[h].color = inSlot >= 0
                    ? new Color(1f, 0.94f, 0.42f, 1f)
                    : new Color(0.82f, 0.93f, 1f, 0.85f);
            }
        }
    }

    PartyCharacterType GetSlotCharacterType(int slotIndex)
    {
        if (battleManager != null && battleManager.partyMembers != null &&
            slotIndex >= 0 && slotIndex < battleManager.partyMembers.Count &&
            battleManager.partyMembers[slotIndex] != null)
        {
            var anim = battleManager.partyMembers[slotIndex].GetComponent<PartyCharacterAnimator>();
            if (anim != null) return anim.activeCharacter;
        }
        if (slotIndex == 1) return PartyCharacterType.SilverStriker;
        if (slotIndex == 2) return PartyCharacterType.CrimsonMage;
        return PartyCharacterType.ShadowReaper;
    }

    int FindHeroSlotIndex(PartyCharacterType type)
    {
        if (battleManager == null || battleManager.partyMembers == null) return -1;
        for (int i = 0; i < battleManager.partyMembers.Count; i++)
        {
            if (battleManager.partyMembers[i] == null) continue;
            var anim = battleManager.partyMembers[i].GetComponent<PartyCharacterAnimator>();
            if (anim != null && anim.activeCharacter == type) return i;
        }
        return -1;
    }

    HeroVisualEntry FindEntry(PartyCharacterType type)
    {
        if (heroEntries != null)
        {
            for (int i = 0; i < heroEntries.Length; i++)
            {
                if (heroEntries[i].characterType == type)
                    return heroEntries[i];
            }
            if (heroEntries.Length > 0) return heroEntries[0];
        }
        return new HeroVisualEntry { characterType = type, displayName = type.ToString(), facePivot = new Vector2(0.52f, 0.20f) };
    }

    void PlayConfirmSFX()
    {
        if (battleManager != null && battleManager.sfxController != null)
            battleManager.sfxController.PlayUIConfirm();
    }

    void PlayBackSFX()
    {
        if (battleManager != null && battleManager.sfxController != null)
            battleManager.sfxController.PlayUIBack();
    }
}
