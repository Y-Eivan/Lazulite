using UnityEngine;

// The art presets of the battle's enemy slot: the three chapter bosses first, then the regular
// enemies of event fights and map Fight nodes. enemies.json names one per enemy (bossType).
// Add new ones at the end: scenes store the number.
public enum BossType
{
    Experiment819,
    SludgeCore,
    WastesUnit,
    LoaderBot,
    LazerDrone,
    TzerCrab,
    ToxicSlime
}

/// <summary>
/// Controls boss animations (Idle, Attack, Hurt, Die) via Unity Animator
/// and allows switching between the presets (the 3 bosses, then the regular enemies).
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

    // The last boss in BossType; everything after it is a regular enemy.
    public const BossType LastBoss = BossType.WastesUnit;
    public static bool IsBoss(BossType type) => type <= LastBoss;

    [Header("Active Boss")]
    public BossType activeBoss = BossType.Experiment819;
    public BossPreset[] presets;

    // Code-driven movement layered on top of the sprite animation, so the attack reads as one motion:
    // lean back (wind-up) -> lunge toward the party -> hold while the attack frames play -> ease back.
    [Header("Attack motion")]
    [Tooltip("-1 = the party is to the left of the boss.")]
    public float forwardDirection = -1f;
    public float windUpDistance = 0.25f;
    public float windUpTime = 0.15f;
    public float lungeDistance = 0.6f;
    public float lungeTime = 0.1f;
    public float holdTime = 0.35f;
    public float returnTime = 0.3f;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Unit unit;

    private Vector3 motionOffset;
    private Coroutine attackMotion;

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

    // False when this object has no preset for the type (it then keeps its current art).
    public bool ApplyBossPreset(BossType bossType)
    {
        CacheComponents();
        activeBoss = bossType;
        if (presets == null) return false;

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

                return true;
            }
        }
        return false;
    }

    public void PlayAttack()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(HashAttack);

        if (attackMotion != null) StopCoroutine(attackMotion);
        if (isActiveAndEnabled) attackMotion = StartCoroutine(AttackMotion());
    }

    System.Collections.IEnumerator AttackMotion()
    {
        Vector3 forward = new Vector3(forwardDirection, 0f, 0f);
        Vector3 back = -forward * windUpDistance;
        Vector3 lunge = forward * lungeDistance;

        yield return MoveOffset(Vector3.zero, back, windUpTime, easeOut: true);
        yield return MoveOffset(back, lunge, lungeTime, easeOut: false);
        float t = 0f;
        while (t < holdTime) { t += Time.deltaTime; yield return null; }
        yield return MoveOffset(lunge, Vector3.zero, returnTime, easeOut: true);
        attackMotion = null;
    }

    System.Collections.IEnumerator MoveOffset(Vector3 from, Vector3 to, float duration, bool easeOut)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            p = easeOut ? 1f - (1f - p) * (1f - p) : p * p;
            SetMotionOffset(Vector3.LerpUnclamped(from, to, p));
            yield return null;
        }
        SetMotionOffset(to);
    }

    // Moves by the change in offset only, so other effects that move the boss (hit recoil) still add up.
    void SetMotionOffset(Vector3 offset)
    {
        transform.localPosition += offset - motionOffset;
        motionOffset = offset;
    }

    void StopAttackMotion()
    {
        if (attackMotion != null) StopCoroutine(attackMotion);
        attackMotion = null;
        SetMotionOffset(Vector3.zero);
    }

    public void PlayHurt()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(HashHurt);
    }

    public void PlayDie()
    {
        StopAttackMotion();
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(HashDie);
    }

    public void ResetToIdle()
    {
        StopAttackMotion();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }
    }
}
