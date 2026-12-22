using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Shop feedback: a card or button grows while hovered (or picked with keyboard/gamepad) and dips while pressed.
// Things that can't be clicked (EMPTY, PURCHASED, NOT ENOUGH COINS) stay still.
// The click area keeps its normal size, so the pointer can't fall off a moving edge and flicker or lose the click.
[RequireComponent(typeof(Button))]
public class ShopButtonHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [Range(1f, 1.4f)] public float hoverScale = 1.06f;
    [Range(0.8f, 1f)] public float pressScale = 0.97f;
    [Min(0.1f)] public float animationSpeed = 16f;

    Button button;
    Graphic clickArea;
    Vector3 restScale;
    float scale = 1f;
    bool hovered, selected, pressed;

    void Awake()
    {
        button = GetComponent<Button>();
        clickArea = GetComponent<Graphic>();
        restScale = transform.localScale; // the right arrow is mirrored with a negative x
    }

    void OnDisable()
    {
        hovered = selected = pressed = false;
        scale = 1f;
        Apply();
    }

    void Update()
    {
        float target = !button.IsInteractable() ? 1f : pressed ? pressScale : hovered || selected ? hoverScale : 1f;
        if (scale == target) return;
        scale = Mathf.Lerp(scale, target, 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime));
        if (Mathf.Abs(scale - target) < 0.0005f) scale = target;
        Apply();
    }

    // Jumps to this size and settles back (the bag slot a new item lands in).
    public void Pop(float size)
    {
        scale = size;
        Apply();
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        // A clicked button stays selected; let go of it so it shrinks back when the mouse leaves.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData) { pressed = false; }
    public void OnSelect(BaseEventData eventData) { selected = true; }
    public void OnDeselect(BaseEventData eventData) { selected = false; }

    void Apply()
    {
        transform.localScale = new Vector3(restScale.x * scale, restScale.y * scale, restScale.z);
        if (clickArea == null) return;
        // Padding (left, bottom, right, top) that undoes the scaling around the pivot.
        Rect rect = ((RectTransform)transform).rect;
        float undo = 1f / scale - 1f;
        clickArea.raycastPadding = new Vector4(rect.xMin * undo, rect.yMin * undo, -rect.xMax * undo, -rect.yMax * undo);
    }
}
