using System;
using UnityEngine;

// The character standing on the VN screens: the hero in the party's first slot. Every hero has their own
// object under this one, so each keeps its own position and size. Prefabs/HeroPortraits.prefab is shared by
// VNEventCanvas and VNExploreCanvas: adjust the heroes there and every VN scene follows. The buttons in its
// Inspector pick who is showing; the game picks again when it runs.
public class FirstHeroPortrait : MonoBehaviour
{
    [Serializable]
    public struct HeroPortrait
    {
        [Tooltip("The hero's id in characters.json.")]
        public string heroId;
        public GameObject art;
    }

    [SerializeField] HeroPortrait[] portraits = Array.Empty<HeroPortrait>();

    string shown; // null = not picked yet

    public HeroPortrait[] Portraits => portraits;

    void OnEnable()
    {
        shown = null;
        Refresh();
    }

    // The first slot can change while this is on screen (pause screen > Team).
    void Update() => Refresh();

    void Refresh()
    {
        string heroId = FirstHeroId();
        if (heroId != shown) Show(heroId);
    }

    // Shows this hero and hides the others. A hero without art shows nobody.
    public void Show(string heroId)
    {
        shown = heroId;
        foreach (HeroPortrait portrait in portraits)
            if (portrait.art != null) portrait.art.SetActive(portrait.heroId == heroId);
    }

    static string FirstHeroId()
    {
        foreach (HeroState hero in GameSession.GetOrCreate().party)
            if (hero != null) return hero.id ?? "";
        return "";
    }
}
