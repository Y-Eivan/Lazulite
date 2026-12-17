using UnityEngine;

/// <summary>
/// Plays combat sound effects (attacks, specials, critical hits, boss attacks, heals, buffs, KO, victory/defeat).
/// All AudioClips are exposed in the Inspector so you can swap or customize any sound anytime.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class BattleSFXController : MonoBehaviour
{
    [Header("Volume & Pitch Variation")]
    [Range(0f, 1f)] public float masterVolume = 0.85f;
    [Range(0f, 0.15f)] public float pitchVariation = 0.05f;

    [Header("Combat Sound Effects")]
    public AudioClip attackSlashClip;
    public AudioClip specialBurstClip;
    public AudioClip criticalHitClip;
    public AudioClip bossAttackClip;
    public AudioClip hitHurtClip;
    public AudioClip healClip;
    public AudioClip buffClip;
    public AudioClip downedClip;
    public AudioClip victoryClip;
    public AudioClip defeatClip;

    [Header("UI Navigation Sound Effects")]
    public AudioClip uiSelectCharClip;
    public AudioClip uiConfirmClip;
    public AudioClip uiBackClip;
    public AudioClip uiMoveClip;

    private AudioSource audioSource;
    const float OverallLevel = 0.5f;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D UI/battle sound
    }

    void PlayClip(AudioClip clip, float volumeScale = 1f, bool varyPitch = true)
    {
        if (clip == null) return;
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();

        audioSource.pitch = varyPitch
            ? Random.Range(1f - pitchVariation, 1f + pitchVariation)
            : 1f;
        // OverallLevel: the sounds were too loud next to the music (17 Dec). The Settings SFX slider now applies too.
        audioSource.PlayOneShot(clip, masterVolume * volumeScale * OverallLevel * GameSettings.SfxVolume);
    }

    public void PlayAttack() => PlayClip(attackSlashClip, 0.95f);
    public void PlaySpecial() => PlayClip(specialBurstClip, 1.0f);
    public void PlayCritical() => PlayClip(criticalHitClip, 1.05f, varyPitch: false);
    public void PlayBossAttack() => PlayClip(bossAttackClip, 0.95f);
    public void PlayHurt() => PlayClip(hitHurtClip, 0.85f);
    public void PlayHeal() => PlayClip(healClip, 0.90f, varyPitch: false);
    public void PlayBuff() => PlayClip(buffClip, 0.90f, varyPitch: false);
    public void PlayDowned() => PlayClip(downedClip, 1.0f, varyPitch: false);
    public void PlayVictory() => PlayClip(victoryClip, 0.95f, varyPitch: false);
    public void PlayDefeat() => PlayClip(defeatClip, 0.95f, varyPitch: false);

    public void PlaySelectCharacter() => PlayClip(uiSelectCharClip, 0.85f, varyPitch: true);
    public void PlayUIConfirm() => PlayClip(uiConfirmClip, 0.85f, varyPitch: true);
    public void PlayUIBack() => PlayClip(uiBackClip, 0.80f, varyPitch: false);
    public void PlayUIMove() => PlayClip(uiMoveClip, 0.65f, varyPitch: true);
}
