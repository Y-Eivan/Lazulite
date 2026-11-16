using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MainMenuButtonVisual : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] TMP_Text label;
    [SerializeField] GameObject selectionDecoration;
    [SerializeField] Color normalColor = new Color(0.08f, 0.12f, 0.16f, 1f);
    [SerializeField] Color selectedColor = Color.white;
    [SerializeField] Color disabledColor = new Color(0.05f, 0.19f, 0.28f, 0.55f);

    [Header("Hover animation")]
    [Range(1f, 1.2f)] [SerializeField] float hoverScale = 1.06f;
    [Tooltip("Extra horizontal stretch of the selection decoration when highlighted.")]
    [Range(1f, 1.6f)] [SerializeField] float decorationLength = 1.22f;
    [Min(0.1f)] [SerializeField] float animationSpeed = 14f;

    Button button;
    RectTransform decorationRect;
    Graphic decorationGraphic;
    Vector3 restScale;
    Vector3 decorationPosition;
    Vector2 decorationSize;
    float decorationWidth;
    Color decorationColor;
    float highlight;
    bool hovered;
    bool selected;
    bool initialized;
    bool wasInteractable;

    void Awake()
    {
        button = GetComponent<Button>();
        restScale = transform.localScale;
        if (selectionDecoration != null)
        {
            decorationRect = selectionDecoration.GetComponent<RectTransform>();
            decorationGraphic = selectionDecoration.GetComponent<Graphic>();
            if (decorationRect != null)
            {
                decorationPosition = decorationRect.anchoredPosition3D;
                decorationSize = decorationRect.sizeDelta;
                decorationWidth = decorationRect.rect.width;
            }
            if (decorationGraphic != null) decorationColor = decorationGraphic.color;
        }
        initialized = true;
    }

    void OnEnable()
    {
        if (!initialized) return;
        selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        wasInteractable = button.IsInteractable();
        ApplyVisuals();
    }

    void Update()
    {
        bool interactable = button.IsInteractable();
        float target = interactable && (hovered || selected) ? 1f : 0f;
        float next = Mathf.Lerp(highlight, target,
            1f - Mathf.Exp(-Mathf.Max(0.1f, animationSpeed) * Time.unscaledDeltaTime));
        if (Mathf.Abs(next - target) < 0.001f) next = target;
        if (next == highlight && interactable == wasInteractable) return;
        highlight = next;
        wasInteractable = interactable;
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
        // Release pointer selection so the button also shrinks when the mouse leaves.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnSelect(BaseEventData eventData) { selected = true; }
    public void OnDeselect(BaseEventData eventData) { selected = false; }

    void ApplyVisuals()
    {
        transform.localScale = restScale * Mathf.Lerp(1f, hoverScale, highlight);
        if (label != null)
            label.color = button.IsInteractable()
                ? Color.Lerp(normalColor, selectedColor, highlight) : disabledColor;

        if (decorationRect != null)
        {
            float extraWidth = decorationWidth * (decorationLength - 1f) * highlight;
            decorationRect.sizeDelta = decorationSize + new Vector2(extraWidth, 0f);
            // Grow towards the left, keeping the right edge inside the screen.
            decorationRect.anchoredPosition3D = decorationPosition -
                new Vector3(extraWidth * (1f - decorationRect.pivot.x), 0f, 0f);
        }
        if (decorationGraphic != null)
        {
            Color color = decorationColor;
            color.a *= highlight;
            decorationGraphic.color = color;
        }
        if (selectionDecoration != null) selectionDecoration.SetActive(highlight > 0f);
    }

    void OnDisable()
    {
        hovered = false;
        selected = false;
        highlight = 0f;
        if (initialized) ApplyVisuals();
    }
}
