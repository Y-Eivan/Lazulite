using UnityEngine;
using UnityEngine.UI;

// Shows the heroes' close-ups inside the main menu's dark blue polygon: starts on a random one, then every
// few seconds fades to the next (Raven, Yves, Nero, Lumi, in turn). The polygon (DarkBluePanel) has a Mask,
// so the art is cut to its shape. Built by Lazulite > Rebuild 16 Dec Screens.
public class MainMenuHeroShard : MonoBehaviour
{
    [SerializeField] Image target;
    [SerializeField] Sprite[] shards = System.Array.Empty<Sprite>();
    [Tooltip("Seconds from one hero to the next, fade included.")]
    [SerializeField, Min(0.5f)] float interval = 4f;
    [SerializeField, Min(0f)] float fadeSeconds = 0.8f;

    Image overlay;   // the next hero fades in on this copy laid over the current one, then takes its place
    int current;
    float timer;
    float fade = -1f; // 0..1 while fading, -1 between fades

    void Awake()
    {
        if (target == null) target = GetComponent<Image>();
        if (target == null || shards.Length == 0) return;
        current = Random.Range(0, shards.Length);
        if (shards[current] != null) target.sprite = shards[current];

        var copy = new GameObject("NextHero", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)copy.transform;
        rect.SetParent(target.transform, false); // a child, so it follows the parallax and stays inside the mask
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        overlay = copy.GetComponent<Image>();
        overlay.preserveAspect = target.preserveAspect;
        overlay.raycastTarget = false;
        if (target.material != target.defaultMaterial) overlay.material = target.material;
        overlay.enabled = false;
    }

    void Update()
    {
        if (overlay == null || shards.Length < 2) return;
        timer += Time.unscaledDeltaTime;

        if (fade < 0f)
        {
            if (timer < interval) return;
            int next = NextShard();
            if (next == current) return;
            timer = 0f;
            current = next;
            overlay.sprite = shards[next];
            overlay.enabled = true;
            fade = 0f;
        }

        fade = fadeSeconds > 0f ? Mathf.Min(1f, fade + Time.unscaledDeltaTime / fadeSeconds) : 1f;
        Color color = target.color;
        color.a *= fade;
        overlay.color = color;
        if (fade < 1f) return;

        target.sprite = overlay.sprite;
        overlay.enabled = false;
        fade = -1f;
    }

    // The next hero with art, in list order.
    int NextShard()
    {
        for (int step = 1; step <= shards.Length; step++)
        {
            int index = (current + step) % shards.Length;
            if (shards[index] != null) return index;
        }
        return current;
    }
}
