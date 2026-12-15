using UnityEngine;
using UnityEngine.UI;

// Shows one hero's close-up inside the main menu's dark blue polygon, picked at random each time
// the menu opens. The polygon (DarkBluePanel) has a Mask, so the art is cut to its shape.
// Built by Lazulite > Rebuild 16 Dec Screens.
public class MainMenuHeroShard : MonoBehaviour
{
    [SerializeField] Image target;
    [SerializeField] Sprite[] shards = System.Array.Empty<Sprite>();

    void Awake()
    {
        if (target == null) target = GetComponent<Image>();
        if (target == null || shards.Length == 0) return;
        Sprite pick = shards[Random.Range(0, shards.Length)];
        if (pick != null) target.sprite = pick;
    }
}
