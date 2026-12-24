using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// RETRY / QUIT on the Game Over screen: while hovered (or picked with keyboard/gamepad) the word shifts to the
// left and the arrow appears beside it. The button itself doesn't move (only the parallax moves it), so the
// pointer can't fall off a sliding word and flicker. Runs on unscaled time.
[RequireComponent(typeof(Button), typeof(Image))]
public class GameOverButtonHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [Tooltip("Holds the word and the arrow; this is what slides.")]
    [SerializeField] RectTransform content;
    [SerializeField] CanvasGroup arrow;
    [SerializeField] Vector2 hoverShift = new Vector2(-47f, 0f);
    [Min(0.1f)][SerializeField] float animationSpeed = 16f;
    [Tooltip("Empty space on the button's left, where the word and arrow slide to. Only clickable while hovered.")]
    [Min(0f)][SerializeField] float slideRoom = 117f;

    Image clickArea;
    Vector2 restPosition;
    float shown; // 0 = at rest, 1 = fully shifted
    bool hovered, selected;

    void Awake()
    {
        clickArea = GetComponent<Image>();
        restPosition = content.anchoredPosition;
        Apply();
    }

    void OnDisable()
    {
        hovered = selected = false;
        shown = 0f;
        Apply();
    }

    void Update()
    {
        float target = hovered || selected ? 1f : 0f;
        if (shown == target) return;
        shown = Mathf.Lerp(shown, target, 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime));
        if (Mathf.Abs(shown - target) < 0.001f) shown = target;
        Apply();
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        // A clicked button stays selected; let go of it so it slides back when the mouse leaves.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnSelect(BaseEventData eventData) { selected = true; }
    public void OnDeselect(BaseEventData eventData) { selected = false; }

    void Apply()
    {
        content.anchoredPosition = restPosition + hoverShift * shown;
        arrow.alpha = shown;
        clickArea.raycastPadding = new Vector4(hovered || selected ? 0f : slideRoom, 0f, 0f, 0f);
    }
}
