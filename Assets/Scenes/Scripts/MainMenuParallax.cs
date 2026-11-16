using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MainMenuParallax : MonoBehaviour
{
    [Serializable]
    public class DepthLayer
    {
        public RectTransform target;
        [Tooltip("Extra movement on top of the movement of the artwork group.")]
        public Vector2 extraMovement = new Vector2(5f, 3f);
        [NonSerialized] public Vector3 restPosition;
    }

    [Header("Scene references")]
    [SerializeField] RectTransform movingArtwork;
    [SerializeField] RectTransform pointerArea;

    [Header("Movement")]
    [Tooltip("Maximum horizontal and vertical movement, in canvas units.")]
    [SerializeField] Vector2 movement = new Vector2(14f, 9f);
    [Range(0f, 6f)][SerializeField] float tiltDegrees = 2f;
    [Range(0f, 1f)][SerializeField] float rollDegrees = 0.2f;
    [Tooltip("A small enlargement keeps the artwork covering the edges as it moves.")]
    [Range(1f, 1.2f)][SerializeField] float zoom = 1.045f;
    [Min(0.1f)][SerializeField] float smoothing = 8f;
    [Tooltip("Once the cursor value is this close to its target, snap to it and stop touching the UI.")]
    [Min(0f)][SerializeField] float settleThreshold = 0.0005f;
    [SerializeField] DepthLayer[] depthLayers = Array.Empty<DepthLayer>();

    // Validated once in Awake, so LateUpdate never walks the hierarchy.
    readonly List<DepthLayer> activeLayers = new List<DepthLayer>();
    Vector3 restPosition;
    Vector3 restScale;
    Quaternion restRotation;
    Vector2 cursor;
    Vector2 applied;   // last cursor value actually written to the transforms
    Camera uiCamera;
    bool initialized;

    void Awake()
    {
        if (movingArtwork == null || pointerArea == null)
        {
            Debug.LogWarning("Main menu parallax needs its artwork and pointer area assigned.", this);
            enabled = false;
            return;
        }

        Canvas canvas = pointerArea.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCamera = canvas.rootCanvas.worldCamera;

        restPosition = movingArtwork.anchoredPosition3D;
        restRotation = movingArtwork.localRotation;
        restScale = movingArtwork.localScale;

        foreach (DepthLayer layer in depthLayers)
            if (layer != null && layer.target != null && layer.target != movingArtwork &&
                layer.target.IsChildOf(movingArtwork))
            {
                layer.restPosition = layer.target.anchoredPosition3D;
                activeLayers.Add(layer);
            }
        initialized = true;
    }

    void OnEnable()
    {
        // The zoom never changes, so it is applied once here instead of every frame.
        if (initialized) movingArtwork.localScale = restScale * Mathf.Max(1f, zoom);
    }

    void LateUpdate()
    {
        if (!initialized) return;

        Vector2 target = ReadCursor();
        // Exponential smoothing gives the same feel at different frame rates.
        float blend = 1f - Mathf.Exp(-Mathf.Max(0.1f, smoothing) * Time.unscaledDeltaTime);
        cursor = Vector2.Lerp(cursor, target, blend);
        if ((target - cursor).sqrMagnitude < settleThreshold * settleThreshold) cursor = target;

        // Idle early-out: no writes means no canvas rebuild.
        if (cursor == applied) return;
        applied = cursor;
        Apply(cursor);
    }

    void Apply(Vector2 c)
    {
        movingArtwork.anchoredPosition3D = restPosition + new Vector3(c.x * movement.x, c.y * movement.y, 0f);
        movingArtwork.localRotation = restRotation * Quaternion.Euler(
            -c.y * tiltDegrees, c.x * tiltDegrees, -c.x * rollDegrees);

        for (int i = 0; i < activeLayers.Count; i++)
        {
            DepthLayer layer = activeLayers[i];
            layer.target.anchoredPosition3D = layer.restPosition +
                new Vector3(c.x * layer.extraMovement.x, c.y * layer.extraMovement.y, 0f);
        }
    }

    Vector2 ReadCursor()
    {
        if (!Application.isFocused) return Vector2.zero;
        Vector2 screenPoint;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return Vector2.zero;
        screenPoint = Mouse.current.position.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (!Input.mousePresent) return Vector2.zero;
        screenPoint = Input.mousePosition;
#else
        return Vector2.zero;
#endif
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            pointerArea, screenPoint, uiCamera, out Vector2 local)) return Vector2.zero;
        Rect area = pointerArea.rect;
        if (area.width <= 0f || area.height <= 0f || !area.Contains(local)) return Vector2.zero;
        return new Vector2(
            Mathf.Clamp((local.x - area.center.x) / (area.width * 0.5f), -1f, 1f),
            Mathf.Clamp((local.y - area.center.y) / (area.height * 0.5f), -1f, 1f));
    }

    void OnDisable()
    {
        if (!initialized) return;
        movingArtwork.anchoredPosition3D = restPosition;
        movingArtwork.localRotation = restRotation;
        movingArtwork.localScale = restScale;
        foreach (DepthLayer layer in activeLayers)
            layer.target.anchoredPosition3D = layer.restPosition;
        cursor = Vector2.zero;
        applied = Vector2.zero;
    }
}