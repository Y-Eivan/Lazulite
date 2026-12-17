using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Cursor-follow depth effect for a full-screen panel (like the main menu's MainMenuParallax): each
/// layer slides toward the cursor by its own amount, so big movers feel close and small movers feel far.
/// Runs on unscaled time, so it works while the game is paused (Time.timeScale = 0).
///
/// Used by the shared pause screen (map, events and the battle), set up by Lazulite > Rebuild 16 Dec Screens.
/// </summary>
public class PauseParallax : MonoBehaviour
{
    [Serializable]
    public class Layer
    {
        public RectTransform target;
        [Tooltip("Movement at the screen edge, in canvas units (1920x1080 reference).")]
        public Vector2 movement = new Vector2(12f, 8f);
        [Tooltip("Sideways movement is multiplied by this while the cursor is left of centre (1 = same both ways).")]
        public float leftScale = 1f;
        [NonSerialized] public Vector2 rest;
    }

    public RectTransform pointerArea;
    [Min(0.1f)] public float smoothing = 6f;
    public List<Layer> layers = new List<Layer>();

    Vector2 cursor;
    Camera uiCamera;
    bool captured;

    public void Add(RectTransform target, Vector2 movement, float leftScale = 1f)
    {
        if (target == null) return;
        var layer = new Layer { target = target, movement = movement, leftScale = leftScale };
        if (captured) layer.rest = target.anchoredPosition;
        layers.Add(layer);
    }

    // ---------- Effect ----------

    void OnEnable()
    {
        // Rest positions are read when first shown, after any layout code has placed things.
        foreach (Layer layer in layers)
            if (layer.target != null) layer.rest = layer.target.anchoredPosition;
        captured = true;
        cursor = ReadCursor(); // start where the cursor already is, no jump on open
        Apply();

        Canvas canvas = pointerArea != null ? pointerArea.GetComponentInParent<Canvas>() : null;
        uiCamera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera : null;
    }

    void LateUpdate()
    {
        Vector2 target = ReadCursor();
        float blend = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
        cursor = Vector2.Lerp(cursor, target, blend);
        Apply();
    }

    void Apply()
    {
        foreach (Layer layer in layers)
            if (layer.target != null)
            {
                Vector2 movement = layer.movement;
                if (cursor.x < 0f) movement.x *= layer.leftScale;
                layer.target.anchoredPosition = layer.rest + Vector2.Scale(cursor, movement);
            }
    }

    void OnDisable()
    {
        foreach (Layer layer in layers)
            if (layer.target != null) layer.target.anchoredPosition = layer.rest;
        captured = false;
    }

    // Cursor position over the panel, -1..1 on each axis (0 = centre).
    Vector2 ReadCursor()
    {
        if (pointerArea == null || !Application.isFocused) return Vector2.zero;
        Vector2 screenPoint;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return Vector2.zero;
        screenPoint = Mouse.current.position.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
        screenPoint = Input.mousePosition;
#else
        return Vector2.zero;
#endif
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pointerArea, screenPoint, uiCamera, out Vector2 local))
            return Vector2.zero;
        Rect area = pointerArea.rect;
        if (area.width <= 0f || area.height <= 0f) return Vector2.zero;
        return new Vector2(
            Mathf.Clamp((local.x - area.center.x) / (area.width * 0.5f), -1f, 1f),
            Mathf.Clamp((local.y - area.center.y) / (area.height * 0.5f), -1f, 1f));
    }
}
