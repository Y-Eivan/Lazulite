using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hover/selection look for a VN choice: the pointer slides in beside the frame and the
// choice grows slightly. Used by the shared ChoicePanel prefab (hub and event scenes).
[RequireComponent(typeof(Button))]
public class ChoiceButtonVisual : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] RectTransform pointer;
    [Range(1f, 1.15f)] [SerializeField] float hoverScale = 1.04f;
    [Tooltip("How far (in pixels) the pointer slides in from the left when highlighted.")]
    [SerializeField] float pointerSlide = 18f;
    [Min(0.1f)] [SerializeField] float animationSpeed = 14f;

    Button button;
    Graphic pointerGraphic;
    Vector2 pointerRest;
    Color pointerColor;
    Vector3 restScale;
    float highlight;
    bool hovered, selected, initialized;

    void Awake()
    {
        button = GetComponent<Button>();
        restScale = transform.localScale;
        if (pointer != null)
        {
            pointerRest = pointer.anchoredPosition;
            pointerGraphic = pointer.GetComponent<Graphic>();
            if (pointerGraphic != null) pointerColor = pointerGraphic.color;
        }
        initialized = true;
    }

    void OnEnable()
    {
        if (!initialized) return;
        selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        ApplyVisuals();
    }

    void OnDisable()
    {
        hovered = false;
        selected = false;
        highlight = 0f;
        if (initialized) ApplyVisuals();
    }

    void Update()
    {
        float target = button.IsInteractable() && (hovered || selected) ? 1f : 0f;
        if (highlight == target) return;
        highlight = Mathf.Lerp(highlight, target,
            1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime));
        if (Mathf.Abs(highlight - target) < 0.001f) highlight = target;
        ApplyVisuals();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (button.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnSelect(BaseEventData eventData) { selected = true; }
    public void OnDeselect(BaseEventData eventData) { selected = false; }

    void ApplyVisuals()
    {
        transform.localScale = restScale * Mathf.Lerp(1f, hoverScale, highlight);
        if (pointer == null) return;
        pointer.gameObject.SetActive(highlight > 0f);
        pointer.anchoredPosition = pointerRest - new Vector2(pointerSlide * (1f - highlight), 0f);
        if (pointerGraphic != null)
        {
            Color color = pointerColor;
            color.a *= highlight;
            pointerGraphic.color = color;
        }
    }
}
