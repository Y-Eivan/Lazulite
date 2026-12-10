using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum MapNodeState { Locked, Available, Cleared, Defeated, Skipped }

// One node on the chapter map (Prefabs/MapNode.prefab). MapView decides the look; this only applies it.
public class MapNodeView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    // Everything MapView chooses for one node.
    public struct Visual
    {
        public Sprite tile;
        public Color tileTint;     // white when the sprite carries its own colours
        public string title;       // empty = no text (e.g. the DEFEATED tile has CLEAR baked in)
        public Color titleColor;
        public Sprite bar;
        public Color barTint;
        public string subtitle;
        public float alpha;
        public bool glow;
        public bool warning;
        public bool clickable;
    }

    public Button button;
    public CanvasGroup group;
    public Image tile;
    public Image glow;
    public GameObject warning;
    public TMP_Text title;
    public Image labelBar;
    public TMP_Text subtitle;

    [Header("Hover (enterable nodes only)")]
    public float hoverScale = 1.12f;
    [Tooltip("Degrees; negative tilts to the right (clockwise).")]
    public float hoverTilt = -6f;
    public float hoverSpeed = 14f;

    bool clickable;
    bool hovered;
    bool selected;

    public RectTransform Rect => (RectTransform)transform;

    public void Apply(Visual v)
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = v.alpha;

        if (v.tile != null && tile.sprite != v.tile)
        {
            tile.sprite = v.tile;
            tile.SetNativeSize(); // map art is imported at 200 pixels per unit, so 2x exports show at 1x
        }
        tile.color = v.tileTint;

        title.gameObject.SetActive(!string.IsNullOrEmpty(v.title));
        title.text = v.title;
        title.color = v.titleColor;

        if (labelBar != null)
        {
            if (v.bar != null && labelBar.sprite != v.bar)
            {
                labelBar.sprite = v.bar;
                labelBar.SetNativeSize();
            }
            labelBar.color = v.barTint;
        }
        subtitle.text = v.subtitle;

        if (glow != null) glow.gameObject.SetActive(v.glow);
        if (warning != null) warning.SetActive(v.warning);

        button.interactable = v.clickable;
        clickable = v.clickable;
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData) => hovered = false;
    public void OnSelect(BaseEventData eventData) => selected = true;
    public void OnDeselect(BaseEventData eventData) => selected = false;

    // Grows and tilts to the right while hovered (mouse) or selected (keyboard/gamepad).
    void Update()
    {
        bool on = clickable && (hovered || selected);
        float k = 1f - Mathf.Exp(-hoverSpeed * Time.unscaledDeltaTime);
        float scale = Mathf.Lerp(transform.localScale.x, on ? hoverScale : 1f, k);
        float tilt = Mathf.LerpAngle(transform.localEulerAngles.z, on ? hoverTilt : 0f, k);
        transform.localScale = new Vector3(scale, scale, 1f);
        transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
    }
}
