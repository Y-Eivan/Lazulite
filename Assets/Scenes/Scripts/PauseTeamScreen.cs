using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The pause screen's Team page (ArtReference/team_party.png). It shows the 3 slots of the next fight
// and, after a slot is clicked, a side bar listing the whole party: click a hero to put them in that slot.
// BattleLineup() takes the first 3 heroes of the party, so the slots are simply the party's order.
// Opened during a fight, it shows the fight's HP and SP, and the slots can't be changed: the fight
// keeps the heroes it started with.
// Built by Lazulite > Rebuild 16 Dec Screens.
public class PauseTeamScreen : MonoBehaviour
{
    [Serializable]
    public struct HeroArt
    {
        public string heroId;
        [Tooltip("The tall art shown in the 1/2/3 slots (UI/Heroes/hero_<id>_tall.png).")]
        public Sprite portrait;
        [Tooltip("Where the face is in the portrait, 0-1 from its top left. The slot lines this point up near its top.")]
        public Vector2 face;
        public Sprite listRow;
    }

    // Where a slot puts the hero's face when HeroArt.face isn't set.
    static readonly Vector2 DefaultFace = new Vector2(0.5f, 0.2f);

    [SerializeField] Button[] slotButtons;
    [SerializeField] GameObject[] slotFilled;     // frame, portrait, name and stats
    [SerializeField] GameObject[] slotEmpty;      // the "EMPTY" frame
    [SerializeField] GameObject[] slotSelected;   // outline on the slot being filled
    [SerializeField] Image[] slotPortraits;
    [SerializeField] TMP_Text[] slotNames;
    [SerializeField] TMP_Text[] slotStats;
    [SerializeField] GameObject sideBar;
    [SerializeField] TMP_Text sideBarHint;
    [SerializeField] Button[] heroRows;
    [SerializeField] Image[] heroRowArt;
    [SerializeField] TMP_Text[] heroRowTags;
    [SerializeField] TMP_Text goldText;
    [SerializeField] TeamSlotMotion motion; // parallax, hover and swap movement (optional)
    [SerializeField] HeroArt[] heroArt = Array.Empty<HeroArt>();

    int pickingSlot = -1;
    Action closed;
    bool wired;

    public bool IsOpen => gameObject.activeSelf;

    public void Open(Action onClosed)
    {
        closed = onClosed;
        pickingSlot = -1;
        gameObject.SetActive(true);
        Wire();
        Refresh();
    }

    // The Back arrow: first cancels picking a hero, then returns to the pause screen.
    public void Back()
    {
        if (pickingSlot >= 0)
        {
            pickingSlot = -1;
            Refresh();
            return;
        }
        Hide();
        closed?.Invoke();
    }

    public void Hide()
    {
        pickingSlot = -1;
        gameObject.SetActive(false);
    }

    void Wire()
    {
        if (wired) return;
        wired = true;
        for (int i = 0; i < slotButtons.Length; i++)
        {
            int slot = i;
            if (slotButtons[i] != null) slotButtons[i].onClick.AddListener(() => PickSlot(slot));
        }
        for (int i = 0; i < heroRows.Length; i++)
        {
            int row = i;
            if (heroRows[i] != null) heroRows[i].onClick.AddListener(() => PickHero(row));
        }
    }

    void PickSlot(int slot)
    {
        if (Fight != null) return;
        pickingSlot = pickingSlot == slot ? -1 : slot;
        Refresh();
    }

    // Swaps the clicked hero with whoever is in the chosen slot (a hero sitting out takes their place).
    void PickHero(int partyIndex)
    {
        List<HeroState> party = GameSession.GetOrCreate().party;
        if (pickingSlot < 0 || partyIndex >= party.Count) return;
        int target = Mathf.Min(pickingSlot, party.Count - 1);
        if (partyIndex != target)
        {
            (party[partyIndex], party[target]) = (party[target], party[partyIndex]);
            if (motion != null)
            {
                motion.Pop(target);
                motion.Pop(partyIndex); // the hero they traded places with, if that's a slot too
            }
        }
        pickingSlot = -1;
        Refresh();
    }

    void Refresh()
    {
        GameSession session = GameSession.GetOrCreate();
        List<HeroState> party = session.party;
        if (goldText != null) goldText.text = session.gold.ToString();

        if (motion != null) motion.Picked = pickingSlot;
        for (int i = 0; i < slotButtons.Length; i++)
        {
            if (slotButtons[i] != null) slotButtons[i].interactable = Fight == null; // no hover on slots that can't change
            HeroState hero = i < party.Count ? party[i] : null;
            SetActive(slotFilled, i, hero != null);
            SetActive(slotEmpty, i, hero == null);
            SetActive(slotSelected, i, i == pickingSlot);
            if (hero == null) continue;
            if (i < slotPortraits.Length && slotPortraits[i] != null)
            {
                HeroArt art = Art(hero.id);
                Image image = slotPortraits[i];
                image.sprite = art.portrait;
                image.enabled = art.portrait != null;
                if (art.portrait != null)
                {
                    // The builder fixes the height and where the face goes; the width follows the picture, and the
                    // pivot sits on the face so every hero's face lands on the same spot whatever the picture.
                    RectTransform rt = image.rectTransform;
                    Rect size = art.portrait.rect;
                    rt.sizeDelta = new Vector2(rt.sizeDelta.y * size.width / size.height, rt.sizeDelta.y);
                    Vector2 face = art.face == Vector2.zero ? DefaultFace : art.face;
                    rt.pivot = new Vector2(face.x, 1f - face.y);
                }
            }
            if (i < slotNames.Length && slotNames[i] != null)
                slotNames[i].text = GameData.HeroName(hero.id).ToUpperInvariant();
            if (i < slotStats.Length && slotStats[i] != null)
            {
                HeroState shown = InFight(hero.id) ?? hero;
                slotStats[i].text = $"HP {shown.hp}/{shown.maxHp}\nSP {shown.sp}/{shown.maxSp}";
            }
        }

        if (sideBar != null) sideBar.SetActive(pickingSlot >= 0);
        if (sideBarHint != null && pickingSlot >= 0)
            sideBarHint.text = $"PICK A HERO FOR SLOT {pickingSlot + 1}";
        for (int i = 0; i < heroRows.Length; i++)
        {
            HeroState hero = i < party.Count ? party[i] : null;
            if (heroRows[i] != null) heroRows[i].gameObject.SetActive(hero != null);
            if (hero == null) continue;
            if (i < heroRowArt.Length && heroRowArt[i] != null) heroRowArt[i].sprite = Art(hero.id).listRow;
            if (i < heroRowTags.Length && heroRowTags[i] != null)
                heroRowTags[i].text = i < GameSession.BattleSlots ? "SLOT " + (i + 1) : "SITS OUT";
        }
    }

    // The pause was opened during a fight (SharedGameHUD.Fight), or null.
    SharedGameHUD.IFightPause Fight => (hud != null ? hud : hud = GetComponentInParent<SharedGameHUD>(true))?.Fight;
    SharedGameHUD hud;

    // The hero as they are in the fight right now, or null outside a fight or if they aren't fighting.
    HeroState InFight(string heroId)
    {
        List<HeroState> lineup = Fight?.LiveLineup();
        if (lineup == null) return null;
        foreach (HeroState hero in lineup)
            if (hero.id == heroId) return hero;
        return null;
    }

    HeroArt Art(string heroId)
    {
        foreach (HeroArt art in heroArt)
            if (art.heroId == heroId) return art;
        return default;
    }

    static void SetActive(GameObject[] objects, int index, bool active)
    {
        if (objects != null && index < objects.Length && objects[index] != null) objects[index].SetActive(active);
    }
}
