using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Movement on the pause screen's Team page.
//  - Parallax: everything follows the cursor by its own amount. The big numbers move most (closest), then the
//    slots, then the TEAM word. The art moves the other way inside its frame, like a scene seen through a window.
//  - Hover: the slot under the cursor lifts off the page, its shadow drops away and its art zooms in and pans
//    as the cursor crosses it. The slot being filled stays lifted. Pressing dips it.
//  - Swap: a hero put in a slot slides into place (PauseTeamScreen calls Pop).
//  - Layout: the slots sit in the middle of the page until one is clicked, then slide to where the prefab has
//    them, on the left, to make room for the side bar. They slide back once a hero is picked.
// The slot itself is the click area and only moves for the layout; the rest moves what's inside it. Runs on unscaled time, as the
// game is paused here. Built by Lazulite > Rebuild 16 Dec Screens.
public class TeamSlotMotion : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        public Button button;
        public RectTransform filled, filledShadow, portrait, empty, emptyShadow, selected, number, numberShadow;
        [Tooltip("How close the slot feels: its parallax is multiplied by this.")]
        public float depth = 1f;

        [NonSerialized] public float lift, press, pop, artX;
        [NonSerialized] public bool hovered;
    }

    [SerializeField] RectTransform pointerArea;
    [Tooltip("Slots under this don't react to the cursor while it's open.")]
    [SerializeField] RectTransform sideBar;
    [SerializeField] RectTransform watermark;
    [SerializeField] Slot[] slots = Array.Empty<Slot>();

    [Header("Parallax (canvas units, cursor at the screen edge)")]
    [SerializeField] Vector2 watermarkMovement = new Vector2(-14f, -8f);
    [SerializeField] Vector2 slotMovement = new Vector2(14f, 8f);
    [Tooltip("The art inside the frame, against the cursor.")]
    [SerializeField] Vector2 artMovement = new Vector2(24f, 7f);
    [SerializeField] Vector2 numberMovement = new Vector2(26f, 14f);
    [Tooltip("Always applied, so the art has something to spare at the frame's edges when it moves.")]
    [Range(1f, 1.3f)] [SerializeField] float artZoom = 1.06f;
    [Min(0.1f)] [SerializeField] float cursorSpeed = 7f;

    [Header("Hover and press")]
    [Range(1f, 1.2f)] [SerializeField] float hoverScale = 1.05f;
    [SerializeField] float hoverLift = 14f;
    [SerializeField] Vector2 hoverShadowDrop = new Vector2(-12f, -16f);
    [Range(0f, 0.3f)] [SerializeField] float hoverArtZoom = 0.06f;
    [Tooltip("How far the art pans as the cursor crosses its own slot.")]
    [SerializeField] float hoverArtMovement = 22f;
    [Range(0f, 0.1f)] [SerializeField] float pressShrink = 0.04f;
    [Min(0.1f)] [SerializeField] float hoverSpeed = 12f;

    [Header("Swap")]
    [SerializeField] float popSlide = 70f;
    [Range(0f, 0.3f)] [SerializeField] float popZoom = 0.12f;
    [Min(0.05f)] [SerializeField] float popSeconds = 0.4f;

    [Header("Layout")]
    [Tooltip("How fast the slots slide between the middle and the left.")]
    [Min(0.1f)] [SerializeField] float layoutSpeed = 10f;

    readonly Dictionary<RectTransform, Vector2> rest = new Dictionary<RectTransform, Vector2>();
    Camera uiCamera;
    Vector2 cursor;
    float aside; // 0 = slots in the middle, 1 = moved left for the side bar

    // The slot being filled, which stays lifted, or -1.
    public int Picked { get; set; } = -1;

    // Plays the "new hero" move on a slot.
    public void Pop(int slot)
    {
        if (slot >= 0 && slot < slots.Length) slots[slot].pop = 1f;
    }

    void Awake()
    {
        Remember(watermark);
        foreach (Slot slot in slots)
        {
            if (slot.button != null) Remember((RectTransform)slot.button.transform);
            foreach (RectTransform part in new[] { slot.filled, slot.filledShadow, slot.portrait, slot.empty,
                         slot.emptyShadow, slot.selected, slot.number, slot.numberShadow })
                Remember(part);
        }
    }

    void Remember(RectTransform part)
    {
        if (part != null) rest[part] = part.anchoredPosition;
    }

    void OnEnable()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        uiCamera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera : null;
        cursor = TryReadPointer(out Vector2 point, out _) ? Within(pointerArea, point) : Vector2.zero; // no jump on open
        aside = Picked >= 0 ? 1f : 0f;
        Apply();
    }

    void OnDisable()
    {
        Picked = -1; // the page always opens with nothing picked
        foreach (Slot slot in slots)
        {
            slot.lift = slot.press = slot.pop = slot.artX = 0f;
            slot.hovered = false;
        }
        foreach (KeyValuePair<RectTransform, Vector2> part in rest)
        {
            if (part.Key == null) continue;
            part.Key.anchoredPosition = part.Value;
            part.Key.localScale = Vector3.one;
        }
    }

    void LateUpdate()
    {
        float time = Mathf.Min(Time.unscaledDeltaTime, 0.05f); // a slow frame shouldn't skip the movement
        float cursorBlend = 1f - Mathf.Exp(-cursorSpeed * time);
        float hoverBlend = 1f - Mathf.Exp(-hoverSpeed * time);

        bool hasPointer = TryReadPointer(out Vector2 point, out bool pressed);
        cursor = Vector2.Lerp(cursor, hasPointer ? Within(pointerArea, point) : Vector2.zero, cursorBlend);
        bool covered = hasPointer && sideBar != null && sideBar.gameObject.activeInHierarchy && Over(sideBar, point);

        for (int i = 0; i < slots.Length; i++)
        {
            Slot slot = slots[i];
            if (slot.button == null) continue;
            var area = (RectTransform)slot.button.transform;
            bool usable = slot.button.IsInteractable();
            bool hovered = usable && hasPointer && !covered && Over(area, point);
            // A clicked button stays selected; let go of it so the slot settles back when the mouse leaves.
            if (slot.hovered && !hovered && IsSelected(slot.button)) EventSystem.current.SetSelectedGameObject(null);
            slot.hovered = hovered;

            bool lifted = hovered || i == Picked || (usable && IsSelected(slot.button));
            slot.lift = Mathf.Lerp(slot.lift, lifted ? 1f : 0f, hoverBlend);
            slot.press = Mathf.Lerp(slot.press, hovered && pressed ? 1f : 0f, 1f - Mathf.Exp(-2f * hoverSpeed * time));
            slot.artX = Mathf.Lerp(slot.artX, hovered ? Within(area, point).x : 0f, hoverBlend);
            slot.pop = Mathf.MoveTowards(slot.pop, 0f, time / popSeconds);
        }
        aside = Mathf.Lerp(aside, Picked >= 0 ? 1f : 0f, 1f - Mathf.Exp(-layoutSpeed * time));
        Apply();
    }

    // How far right the slots must move, from their place in the prefab, for the row to be in the middle.
    float ToMiddle()
    {
        if (pointerArea == null) return 0f;
        float left = float.MaxValue, right = float.MinValue;
        foreach (Slot slot in slots)
        {
            if (slot.button == null) continue;
            var area = (RectTransform)slot.button.transform;
            float centre = rest[area].x; // the slots are anchored to the page's left edge
            left = Mathf.Min(left, centre - area.rect.width * 0.5f);
            right = Mathf.Max(right, centre + area.rect.width * 0.5f);
        }
        return left > right ? 0f : (pointerArea.rect.width - left - right) * 0.5f;
    }

    void Apply()
    {
        var layout = new Vector2(ToMiddle() * (1f - aside), 0f);
        Move(watermark, Vector2.Scale(cursor, watermarkMovement), 1f);
        foreach (Slot slot in slots)
        {
            if (slot.button != null) Move((RectTransform)slot.button.transform, layout, 1f);
            Vector2 near = cursor * slot.depth;
            float pop = slot.pop * slot.pop * slot.pop; // fast at first, then settles

            Vector2 body = Vector2.Scale(near, slotMovement) + new Vector2(0f, hoverLift * slot.lift);
            float scale = 1f + (hoverScale - 1f) * slot.lift - pressShrink * slot.press;
            Move(slot.filled, body, scale);
            Move(slot.empty, body, scale);
            Move(slot.selected, body, scale);
            Vector2 drop = hoverShadowDrop * (slot.lift * (1f - 0.6f * slot.press));
            Move(slot.filledShadow, drop, 1f);
            Move(slot.emptyShadow, drop, 1f);

            Vector2 art = -Vector2.Scale(near, artMovement);
            art.x += popSlide * pop - hoverArtMovement * slot.artX;
            Move(slot.portrait, art, artZoom + hoverArtZoom * slot.lift + popZoom * pop);

            Vector2 number = layout + Vector2.Scale(near, numberMovement) + new Vector2(0f, hoverLift * slot.lift);
            Move(slot.number, number, scale);
            Move(slot.numberShadow, number + drop * 0.5f, scale);
        }
    }

    // Moves a part from its own place. The offset is in screen directions: slot 2's EMPTY frame is upside down,
    // so what's inside it needs the offset turned.
    void Move(RectTransform part, Vector2 offset, float scale)
    {
        if (part == null || !rest.TryGetValue(part, out Vector2 place)) return;
        if (InFlippedParent(part)) offset = -offset;
        part.anchoredPosition = place + offset;
        part.localScale = new Vector3(scale, scale, 1f);
    }

    // The portrait's holder is turned back upright, so what counts is which way up the direct parent is on screen.
    bool InFlippedParent(RectTransform part) => Vector3.Dot(part.parent.up, transform.up) < 0f;

    static bool IsSelected(Button button) =>
        EventSystem.current != null && EventSystem.current.currentSelectedGameObject == button.gameObject;

    bool Over(RectTransform area, Vector2 point) =>
        RectTransformUtility.RectangleContainsScreenPoint(area, point, uiCamera);

    // Where the point is in the area, -1..1 on each axis (0 = centre).
    Vector2 Within(RectTransform area, Vector2 point)
    {
        if (area == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(area, point, uiCamera, out Vector2 local))
            return Vector2.zero;
        Rect rect = area.rect;
        if (rect.width <= 0f || rect.height <= 0f) return Vector2.zero;
        return new Vector2(
            Mathf.Clamp((local.x - rect.center.x) / (rect.width * 0.5f), -1f, 1f),
            Mathf.Clamp((local.y - rect.center.y) / (rect.height * 0.5f), -1f, 1f));
    }

    static bool TryReadPointer(out Vector2 point, out bool pressed)
    {
        point = Vector2.zero;
        pressed = false;
        if (!Application.isFocused) return false;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return false;
        point = Mouse.current.position.ReadValue();
        pressed = Mouse.current.leftButton.isPressed;
        return true;
#elif ENABLE_LEGACY_INPUT_MANAGER
        point = Input.mousePosition;
        pressed = Input.GetMouseButton(0);
        return Input.mousePresent;
#else
        return false;
#endif
    }
}
