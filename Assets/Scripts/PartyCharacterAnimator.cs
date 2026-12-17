using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum PartyCharacterType
{
    ShadowReaper,   // Raven
    SilverStriker,  // Yves
    CatRogue,       // Nero
    CrimsonMage     // Lumi
}

/// <summary>
/// Controls playable party character animations (Idle, Attack, Special, Hurt, Downed)
/// and automatically syncs the character's world sprite, Animator, HUD portrait icon,
/// and display name whenever Active Character is changed in the Inspector or at runtime.
/// </summary>
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class PartyCharacterAnimator : MonoBehaviour
{
    [System.Serializable]
    public class CharacterPreset
    {
        public PartyCharacterType characterType;
        public string displayName;
        public Sprite previewSprite;
        public Sprite portraitIcon;
        public RuntimeAnimatorController controller;
        public bool flipX = false;
        public Vector3 scale = new Vector3(1.5f, 1.5f, 1f);
    }

    [Header("Character Selection (Adjustable in Inspector)")]
    public PartyCharacterType activeCharacter = PartyCharacterType.ShadowReaper;
    public CharacterPreset[] presets;

    [Header("HUD Icon & Name Sync")]
    public Image hudPortraitImage;
    public TextMeshProUGUI hudNameText;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Unit unit;

    private static readonly int HashAttack = Animator.StringToHash("Attack");
    private static readonly int HashSpecial = Animator.StringToHash("Special");
    private static readonly int HashHurt = Animator.StringToHash("Hurt");
    private static readonly int HashIsDowned = Animator.StringToHash("IsDowned");
    private static readonly int HashIsWalking = Animator.StringToHash("IsWalking");

    void Awake()
    {
        CacheComponents();
        ApplyCharacterPreset(activeCharacter);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        CacheComponents();
        ApplyCharacterPreset(activeCharacter);
    }
#endif

    void CacheComponents()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (unit == null) unit = GetComponent<Unit>();
    }

    public void ApplyCharacterPreset(PartyCharacterType characterType)
    {
        CacheComponents();
        activeCharacter = characterType;
        if (presets == null) return;

        foreach (var preset in presets)
        {
            if (preset != null && preset.characterType == characterType)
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

                if (hudPortraitImage != null && preset.portraitIcon != null)
                    hudPortraitImage.sprite = preset.portraitIcon;

                if (hudNameText != null && !string.IsNullOrEmpty(preset.displayName))
                    hudNameText.text = preset.displayName.ToUpper();

                break;
            }
        }
    }

    public void PlayAttack()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(HashAttack);
    }

    public void PlaySpecial()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(HashSpecial);
    }

    public void PlayHurt()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger(HashHurt);
    }

    public void SetDowned(bool downed)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetBool(HashIsDowned, downed);
    }

    public void SetWalking(bool walking)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        foreach (var p in animator.parameters)
        {
            if (p.nameHash == HashIsWalking)
            {
                animator.SetBool(HashIsWalking, walking);
                return;
            }
        }
    }
}
