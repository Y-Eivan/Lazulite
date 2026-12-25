using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hover look for the dialogue screen's Hide / Log / Auto / Skip buttons: the button grows and its text moves down a
// little. It can also tilt (off for now): buttons on the left of the bar tilt down to the right, the others mirror them.
// Only the button's children move. The button itself is the click area and stays still, so the pointer can't
// fall off a moving edge and make the button flicker. The fight's buttons use TopBarSpriteHover for the same look.
[RequireComponent(typeof(Button))]
public class TopBarButtonHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] RectTransform label;
    [Range(1f, 1.4f)] [SerializeField] float hoverScale = 1.15f;
    [Tooltip("How far the text moves down, on top of the growing.")]
    [Range(0f, 20f)] [SerializeField] float labelDrop = 5f;
    [Tooltip("Degrees the whole button tilts.")]
    [Range(0f, 30f)] [SerializeField] float tilt = 0f;
    [Tooltip("Extra degrees the text tilts, on top of the button's tilt.")]
    [Range(0f, 30f)] [SerializeField] float labelExtraTilt = 0f;
    [Min(0.1f)] [SerializeField] float animationSpeed = 14f;

    Button button;
    RectTransform[] parts;
    Vector2[] restPositions;
    Vector2[] offsets; // each part's pivot, measured from the button's centre
    float direction;   // -1 = clockwise (right end goes down), 1 = mirrored
    float highlight;
    bool hovered, selected;

    void Awake()
    {
        button = GetComponent<Button>();
        var rect = (RectTransform)transform;
        direction = rect.anchorMin.x > 0.5f ? 1f : -1f;

        parts = new RectTransform[rect.childCount];
        restPositions = new Vector2[parts.Length];
        offsets = new Vector2[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i] = (RectTransform)rect.GetChild(i);
            restPositions[i] = parts[i].anchoredPosition;
            Vector2 anchor = rect.rect.min + Vector2.Scale(rect.rect.size, parts[i].anchorMin);
            offsets[i] = anchor + restPositions[i] - rect.rect.center;
        }
    }

    void OnDisable()
    {
        hovered = selected = false;
        highlight = 0f;
        Apply();
    }

    void Update()
    {
        float target = button.IsInteractable() && (hovered || selected) ? 1f : 0f;
        if (highlight == target) return;
        highlight = Mathf.Lerp(highlight, target, 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime));
        if (Mathf.Abs(highlight - target) < 0.001f) highlight = target;
        Apply();
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        // A clicked button stays selected; let go of it so it settles back when the mouse leaves.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnSelect(BaseEventData eventData) { selected = true; }
    public void OnDeselect(BaseEventData eventData) { selected = false; }

    void Apply()
    {
        float scale = Mathf.Lerp(1f, hoverScale, highlight);
        float angle = direction * tilt * highlight;
        Quaternion turn = Quaternion.Euler(0f, 0f, angle);
        for (int i = 0; i < parts.Length; i++)
        {
            Vector2 moved = turn * (offsets[i] * scale);
            parts[i].anchoredPosition = restPositions[i] + moved - offsets[i];
            parts[i].localScale = new Vector3(scale, scale, 1f);
            if (parts[i] == label) parts[i].anchoredPosition += Vector2.down * (labelDrop * highlight);
            float extra = parts[i] == label ? direction * labelExtraTilt * highlight : 0f;
            parts[i].localRotation = Quaternion.Euler(0f, 0f, angle + extra);
        }
    }
}
