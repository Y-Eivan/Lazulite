using UnityEngine;

public enum BossType
{
    Experiment819,
    SludgeCore,
    WastesUnit
}

/// <summary>
/// Controls boss animations (Idle, Attack, Hurt, Die) via Unity Animator
/// and allows switching between the 3 boss presets (Experiment 819, Sludge Core, W.ASTES).
/// </summary>
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class BossAnimator : MonoBehaviour
{
    [System.Serializable]
    public class BossPreset
    {
        public BossType bossType;
        public string displayName;
        public Sprite previewSprite;
        public RuntimeAnimatorController controller;
        public bool flipX = false;
        public Vector3 scale = new Vector3(3f, 3f, 1f);
    }

    [Header("Active Boss")]
    public BossType activeBoss = BossType.Experiment819;
    public BossPreset[] presets;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Unit unit;

    private static readonly int HashAttack = Animator.StringToHash("Attack");
    private static readonly int HashHurt = Animator.StringToHash("Hurt");
    private static readonly int HashDie = Animator.StringToHash("Die");

    void Awake()
    {
        CacheComponents();
        ApplyBossPreset(activeBoss);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        CacheComponents();
        ApplyBossPreset(activeBoss);
    }
#endif

    void CacheComponents()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (unit == null) unit = GetComponent<Unit>();
    }

    public void ApplyBossPreset(BossType bossType)
    {
        CacheComponents();
        activeBoss = bossType;
        if (presets == null) return;

        foreach (var preset in presets)
        {
            if (preset != null && preset.bossType == bossType)
            {
                if (animator != null && preset.controller != null)
                    animator.runtimeAnimatorController = preset.controller;

                if (spriteRenderer != null)
                {
                    if (preset.previewSprite != null)
                        spriteRenderer.sprite = preset.previewSprite;
                    spriteRenderer.flipX = preset.flipX;
                }

                transform.localScale = preset.scale;

                if (unit != null && !string.IsNullOrEmpty(preset.displayName))
                    unit.unitName = preset.displayName;

                break;
            }
        }
    }

    public void PlayAttack()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(HashAttack);
    }

    public void PlayHurt()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(HashHurt);
    }

    public void PlayDie()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(HashDie);
    }

    public void ResetToIdle()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }
    }
}
