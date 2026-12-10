using UnityEngine;

public enum BattleBackgroundType
{
    CityOverpass,
    BioLab,
    WastelandJunkyard
}

/// <summary>
/// Manages the 2D battle arena background SpriteRenderer, allowing instant background
/// switching in the Inspector and optional automatic matching with the active boss stage.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BattleBackgroundController : MonoBehaviour
{
    [System.Serializable]
    public class BackgroundPreset
    {
        public BattleBackgroundType backgroundType;
        public Sprite sprite;
    }

    [Header("Background Selection (Adjustable in Inspector)")]
    public BattleBackgroundType activeBackground = BattleBackgroundType.CityOverpass;
    [Tooltip("When enabled, automatically switches background to match the active boss stage.")]
    public bool autoMatchBoss = true;
    public BackgroundPreset[] presets;

    private SpriteRenderer spriteRenderer;

    void Awake()
    {
        CacheComponents();
        ApplyBackground(activeBackground);
    }

    void Start()
    {
        FitToCamera();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        CacheComponents();
        ApplyBackground(activeBackground);
    }
#endif

    void CacheComponents()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void ApplyBackground(BattleBackgroundType type)
    {
        CacheComponents();
        activeBackground = type;
        if (presets == null || spriteRenderer == null) return;

        foreach (var preset in presets)
        {
            if (preset != null && preset.backgroundType == type && preset.sprite != null)
            {
                spriteRenderer.sprite = preset.sprite;
                FitToCamera();
                break;
            }
        }
    }

    public void ApplyForBoss(BossType bossType)
    {
        if (!autoMatchBoss) return;

        switch (bossType)
        {
            case BossType.Experiment819:
                ApplyBackground(BattleBackgroundType.CityOverpass);
                break;
            case BossType.SludgeCore:
                ApplyBackground(BattleBackgroundType.BioLab);
                break;
            case BossType.WastesUnit:
                ApplyBackground(BattleBackgroundType.WastelandJunkyard);
                break;
        }
    }

    public void FitToCamera()
    {
        CacheComponents();
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;

        Camera cam = Camera.main;
        float worldHeight = cam != null && cam.orthographic ? cam.orthographicSize * 2f : 10f;
        float aspect = cam != null ? Mathf.Max(cam.aspect, 16f / 9f) : 16f / 9f;
        float worldWidth = worldHeight * aspect;

        Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
        if (spriteSize.x <= 0.001f || spriteSize.y <= 0.001f) return;

        float scale = Mathf.Max(worldWidth / spriteSize.x, worldHeight / spriteSize.y);
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
