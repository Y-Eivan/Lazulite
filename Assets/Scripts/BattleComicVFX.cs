using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ComicEffectType
{
    NormalHit,
    CriticalHit,
    SpecialHit,
    BossHit,
    Heal,
    SpRestore,
    Buff,
    Downed,
    Finisher
}

/// <summary>
/// Spawns stylized Persona-style impact text popups ("CRITICAL DAMAGE!", "SLASH!",
/// "SPECIAL BREAK!", "DOWNED!!", "RESTORED!", etc.) using crisp slanted bold text
/// with a hard solid-black silhouette directly behind the text (no bubble), plus sprite
/// hit-flash, knockback recoil, and subtle camera micro-shake on heavy impacts.
/// </summary>
public class BattleComicVFX : MonoBehaviour
{
    [Header("Canvas & Typography")]
    public Canvas targetCanvas;
    public RectTransform popupLayer;
    public TMP_FontAsset comicFont;

    [Header("Persona Silhouette Style")]
    [Tooltip("When enabled (default), renders clean Persona-style slanted text with a hard offset silhouette behind it and no bubble.")]
    public bool usePersonaTextOnlyStyle = true;
    public Vector2 silhouetteOffset = new Vector2(7f, -6f);
    public Color silhouetteColor = new Color(0.04f, 0.04f, 0.07f, 1f);

    [Header("Optional Starburst Sprites (used only if Persona Text-Only is unchecked)")]
    public Sprite burstHitSprite;
    public Sprite burstCritSprite;
    public Sprite burstSpecialSprite;
    public Sprite burstHealSprite;
    public Sprite burstDownedSprite;

    [Header("Juice Tuning")]
    public float popupDuration = 1.05f;
    public float riseDistance = 64f;
    public float cameraShakeIntensity = 0.14f;

    private Coroutine cameraShakeCoroutine;
    private Vector3 cameraOriginalPos;
    private bool hasSavedCameraPos = false;

    private static readonly string[] NormalAttackCallouts = { "" };
    private static readonly string[] CriticalCallouts = { "CRITICAL!" };
    private static readonly string[] SpecialCallouts = { "SPECIAL!" };
    private static readonly string[] BossHitCallouts = { "" };
    private static readonly string[] FinisherCallouts = { "FINISHER!" };

    void Awake()
    {
        EnsurePopupLayer();
    }

    void EnsurePopupLayer()
    {
        if (targetCanvas == null)
            targetCanvas = FindFirstObjectByType<Canvas>();

        if (targetCanvas != null && popupLayer == null)
        {
            Transform existing = targetCanvas.transform.Find("ComicPopupLayer");
            if (existing != null)
            {
                popupLayer = existing.GetComponent<RectTransform>();
            }
            else
            {
                GameObject layerObj = new GameObject("ComicPopupLayer", typeof(RectTransform));
                layerObj.transform.SetParent(targetCanvas.transform, false);
                popupLayer = layerObj.GetComponent<RectTransform>();
                popupLayer.anchorMin = Vector2.zero;
                popupLayer.anchorMax = Vector2.one;
                popupLayer.offsetMin = Vector2.zero;
                popupLayer.offsetMax = Vector2.zero;
            }
        }
    }

    public void ShowComicPopup(Transform target, ComicEffectType effectType, string valueText, string customCallout = null)
    {
        EnsurePopupLayer();
        if (popupLayer == null || target == null) return;

        string callout = !string.IsNullOrEmpty(customCallout) ? customCallout : PickCallout(effectType);
        Color calloutColor = PickCalloutColor(effectType);
        Color valueColor = PickValueColor(effectType);
        float scaleMultiplier = PickScale(effectType);
        bool heavy = effectType == ComicEffectType.CriticalHit
                  || effectType == ComicEffectType.Finisher
                  || effectType == ComicEffectType.Downed
                  || effectType == ComicEffectType.SpecialHit;

        // World position above struck unit + slight scatter so consecutive popups never overlap
        Vector3 worldPos = target.position + new Vector3(Random.Range(-0.32f, 0.32f), 1.05f + Random.Range(-0.12f, 0.22f), 0f);
        Vector2 anchoredPos = WorldToCanvasPosition(worldPos);

        GameObject popupObj = new GameObject("PersonaPopup", typeof(RectTransform), typeof(CanvasGroup));
        popupObj.transform.SetParent(popupLayer, false);
        RectTransform rootRt = popupObj.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.5f, 0.5f);
        rootRt.anchorMax = new Vector2(0.5f, 0.5f);
        rootRt.pivot = new Vector2(0.5f, 0.5f);
        rootRt.anchoredPosition = anchoredPos;
        rootRt.sizeDelta = new Vector2(460f, 150f) * scaleMultiplier;

        // Signature Persona slight upward-right or dramatic tilt
        float tilt = Random.Range(5f, 10f) * (Random.value > 0.35f ? 1f : -1f);
        rootRt.localEulerAngles = new Vector3(0f, 0f, tilt);

        if (!usePersonaTextOnlyStyle)
        {
            Sprite burstSprite = PickBurstSprite(effectType);
            if (burstSprite != null)
            {
                GameObject bgObj = new GameObject("BurstBG", typeof(RectTransform), typeof(Image));
                bgObj.transform.SetParent(popupObj.transform, false);
                Image bgImg = bgObj.GetComponent<Image>();
                bgImg.sprite = burstSprite;
                bgImg.preserveAspect = true;
                bgImg.raycastTarget = false;
                RectTransform bgRt = bgObj.GetComponent<RectTransform>();
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = Vector2.zero;
                bgRt.offsetMax = Vector2.zero;
            }
        }

        // Accent color back-silhouette ONLY on dramatic hits (Crit / Special / Finisher / Downed)
        Color accentSilColor = Color.clear;
        bool hasAccentSilhouette = heavy && TryGetAccentSilhouetteColor(effectType, out accentSilColor);

        float calloutSize = heavy ? 36f : 30f;
        float valueSize = heavy ? 56f : 48f;
        bool hasCallout = !string.IsNullOrEmpty(callout);

        // Top Callout Text ("CRITICAL!", "SPECIAL!", etc.) only when non-empty (normal hits show clean damage only)
        if (hasCallout)
        {
            CreatePersonaTextWithSilhouette(
                popupObj.transform,
                "Callout",
                callout,
                calloutSize,
                calloutColor,
                new Vector2(0f, 0.54f),
                new Vector2(1f, 1.0f),
                hasAccentSilhouette,
                accentSilColor);
        }

        // Value Text ("-30!", "+25 SP", etc.) with crisp hard Persona silhouette behind it
        if (!string.IsNullOrEmpty(valueText))
        {
            CreatePersonaTextWithSilhouette(
                popupObj.transform,
                "Value",
                valueText,
                valueSize,
                valueColor,
                hasCallout ? new Vector2(0f, 0.0f) : new Vector2(0f, 0.16f),
                hasCallout ? new Vector2(1f, 0.58f) : new Vector2(1f, 0.84f),
                hasAccentSilhouette,
                accentSilColor);
        }

        StartCoroutine(AnimatePersonaPopup(popupObj, rootRt, anchoredPos, tilt, heavy));
    }

    void CreatePersonaTextWithSilhouette(
        Transform parent,
        string baseName,
        string content,
        float fontSize,
        Color mainColor,
        Vector2 anchorMin,
        Vector2 anchorMax,
        bool addAccentBackLayer,
        Color accentBackColor)
    {
        // Optional subtle Persona accent silhouette shifted slightly opposite (e.g., red/blue behind black)
        if (addAccentBackLayer)
        {
            SpawnTextLayer(parent, baseName + "_AccentSil", content, fontSize, accentBackColor,
                anchorMin, anchorMax, new Vector2(-silhouetteOffset.x * 0.55f, -silhouetteOffset.y * 0.55f), 0.14f);
        }

        // Crisp hard-offset solid-black Persona silhouette directly behind the text
        SpawnTextLayer(parent, baseName + "_Silhouette", content, fontSize, silhouetteColor,
            anchorMin, anchorMax, silhouetteOffset, 0.24f);

        // Sharp high-contrast foreground text with thin dark edge
        SpawnTextLayer(parent, baseName + "_Main", content, fontSize, mainColor,
            anchorMin, anchorMax, Vector2.zero, 0.18f);
    }

    TextMeshProUGUI SpawnTextLayer(
        Transform parent,
        string objName,
        string content,
        float fontSize,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offset,
        float outlineWidth)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        tmp.characterSpacing = 2.5f;
        if (comicFont != null) tmp.font = comicFont;
        tmp.outlineColor = new Color32(10, 10, 16, 255);
        tmp.outlineWidth = outlineWidth;

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = offset;
        return tmp;
    }

    public void PlayHitReaction(Transform target, bool heavyImpact, bool isAllyHit)
    {
        if (target != null)
            StartCoroutine(FlashAndRecoilCoroutine(target, heavyImpact, isAllyHit));

        TriggerCameraShake(heavyImpact ? cameraShakeIntensity : cameraShakeIntensity * 0.45f, heavyImpact ? 0.18f : 0.10f);
        StartCoroutine(HitstopCoroutine(heavyImpact ? 0.060f : 0.032f));
    }

    IEnumerator HitstopCoroutine(float realtimeDuration)
    {
        if (Time.timeScale <= 0.01f) yield break; // Don't interfere if game is paused
        float prevScale = Time.timeScale;
        Time.timeScale = 0.08f;
        yield return new WaitForSecondsRealtime(realtimeDuration);
        if (Time.timeScale > 0.01f) // Still unpaused
            Time.timeScale = prevScale;
    }

    public void TriggerCameraShake(float intensity, float duration)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        if (!hasSavedCameraPos)
        {
            cameraOriginalPos = cam.transform.position;
            hasSavedCameraPos = true;
        }

        if (cameraShakeCoroutine != null)
            StopCoroutine(cameraShakeCoroutine);
        cameraShakeCoroutine = StartCoroutine(CameraShakeCoroutine(cam.transform, intensity, duration));
    }

    IEnumerator AnimatePersonaPopup(GameObject obj, RectTransform rt, Vector2 startPos, float baseTilt, bool heavy)
    {
        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        float slamTime = 0.11f;
        float holdTime = heavy ? 0.48f : 0.36f;
        float fadeTime = Mathf.Max(0.24f, popupDuration - slamTime - holdTime);

        // 1. Snappy Persona Slam-In (oversized -> snap to crisp 1.0)
        float elapsed = 0f;
        while (elapsed < slamTime)
        {
            if (obj == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / slamTime);
            float s = t < 0.7f
                ? Mathf.Lerp(1.85f, 0.93f, t / 0.7f)
                : Mathf.Lerp(0.93f, 1.0f, (t - 0.7f) / 0.3f);
            rt.localScale = new Vector3(s, s, 1f);
            if (cg != null) cg.alpha = Mathf.Clamp01(t * 3f);
            yield return null;
        }
        rt.localScale = Vector3.one;
        if (cg != null) cg.alpha = 1f;

        // 2. Impact Hold (with crisp micro-vibration on heavy hits)
        float holdElapsed = 0f;
        while (holdElapsed < holdTime)
        {
            if (obj == null) yield break;
            holdElapsed += Time.deltaTime;
            if (heavy)
            {
                Vector2 jitter = new Vector2(Random.Range(-4.5f, 4.5f), Random.Range(-3.5f, 3.5f)) * (1f - holdElapsed / holdTime);
                rt.anchoredPosition = startPos + jitter;
            }
            yield return null;
        }

        // 3. Stylish Slanted Drift Up & Fade Out
        float fadeElapsed = 0f;
        while (fadeElapsed < fadeTime)
        {
            if (obj == null) yield break;
            fadeElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(fadeElapsed / fadeTime);
            float ease = t * t;
            rt.anchoredPosition = startPos + new Vector2(18f * ease, riseDistance * t);
            if (cg != null) cg.alpha = 1f - t;
            yield return null;
        }

        if (obj != null)
            Destroy(obj);
    }

    IEnumerator FlashAndRecoilCoroutine(Transform target, bool heavyImpact, bool isAllyHit)
    {
        SpriteRenderer sr = target.GetComponent<SpriteRenderer>();
        Color origColor = sr != null ? sr.color : Color.white;
        Vector3 origPos = target.localPosition;

        float dir = isAllyHit ? -1f : 1f;
        float recoilDist = heavyImpact ? 0.35f : 0.18f;

        if (sr != null)
            sr.color = isAllyHit ? new Color(1f, 0.35f, 0.35f, 1f) : new Color(1f, 0.85f, 0.55f, 1f);

        float dur = heavyImpact ? 0.22f : 0.14f;
        float t = 0f;
        while (t < dur)
        {
            if (target == null) yield break;
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float offset = Mathf.Sin(p * Mathf.PI) * recoilDist * dir;
            target.localPosition = origPos + new Vector3(offset, 0f, 0f);
            yield return null;
        }

        if (target != null) target.localPosition = origPos;
        if (sr != null) sr.color = origColor;
    }

    IEnumerator CameraShakeCoroutine(Transform camT, float intensity, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float damp = 1f - Mathf.Clamp01(t / duration);
            camT.position = cameraOriginalPos + new Vector3(
                Random.Range(-intensity, intensity) * damp,
                Random.Range(-intensity, intensity) * damp,
                0f);
            yield return null;
        }
        camT.position = cameraOriginalPos;
        cameraShakeCoroutine = null;
    }

    Vector2 WorldToCanvasPosition(Vector3 worldPos)
    {
        Camera cam = Camera.main;
        if (cam == null || popupLayer == null) return Vector2.zero;

        Vector2 screenPoint = cam.WorldToScreenPoint(worldPos);
        Camera uiCam = (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? targetCanvas.worldCamera
            : null;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(popupLayer, screenPoint, uiCam, out Vector2 localPoint);
        return localPoint;
    }

    string PickCallout(ComicEffectType type)
    {
        switch (type)
        {
            case ComicEffectType.CriticalHit: return CriticalCallouts[Random.Range(0, CriticalCallouts.Length)];
            case ComicEffectType.SpecialHit: return SpecialCallouts[Random.Range(0, SpecialCallouts.Length)];
            case ComicEffectType.BossHit: return BossHitCallouts[Random.Range(0, BossHitCallouts.Length)];
            case ComicEffectType.Heal: return "RESTORED!";
            case ComicEffectType.SpRestore: return "SP CHARGED!";
            case ComicEffectType.Buff: return "ATK UP!!";
            case ComicEffectType.Downed: return "DOWNED!!";
            case ComicEffectType.Finisher: return FinisherCallouts[Random.Range(0, FinisherCallouts.Length)];
            default: return NormalAttackCallouts[Random.Range(0, NormalAttackCallouts.Length)];
        }
    }

    Sprite PickBurstSprite(ComicEffectType type)
    {
        switch (type)
        {
            case ComicEffectType.CriticalHit:
            case ComicEffectType.Finisher:
                return burstCritSprite != null ? burstCritSprite : burstHitSprite;
            case ComicEffectType.SpecialHit:
            case ComicEffectType.SpRestore:
                return burstSpecialSprite != null ? burstSpecialSprite : burstHitSprite;
            case ComicEffectType.Heal:
                return burstHealSprite != null ? burstHealSprite : burstHitSprite;
            case ComicEffectType.Downed:
                return burstDownedSprite != null ? burstDownedSprite : burstCritSprite;
            default:
                return burstHitSprite;
        }
    }

    bool TryGetAccentSilhouetteColor(ComicEffectType type, out Color color)
    {
        switch (type)
        {
            case ComicEffectType.CriticalHit:
            case ComicEffectType.Finisher:
            case ComicEffectType.Downed:
                color = new Color(0.92f, 0.10f, 0.18f, 1f); // Persona crimson accent
                return true;
            case ComicEffectType.SpecialHit:
                color = new Color(0.05f, 0.56f, 0.98f, 1f); // Lazulite electric blue accent
                return true;
            default:
                color = Color.clear;
                return false;
        }
    }

    Color PickCalloutColor(ComicEffectType type)
    {
        switch (type)
        {
            case ComicEffectType.CriticalHit:
            case ComicEffectType.Finisher:
                return new Color(1f, 0.93f, 0.24f, 1f); // Bold gold-yellow
            case ComicEffectType.SpecialHit:
                return new Color(0.75f, 0.95f, 1f, 1f); // Crisp ice-cyan white
            case ComicEffectType.Heal:
                return new Color(0.42f, 1f, 0.68f, 1f); // Bright emerald
            case ComicEffectType.SpRestore:
                return new Color(0.40f, 0.86f, 1f, 1f); // Bright cyan
            case ComicEffectType.Buff:
                return new Color(1f, 0.72f, 0.22f, 1f); // Bright amber-orange
            case ComicEffectType.Downed:
                return new Color(1f, 0.30f, 0.34f, 1f); // Bold crimson
            default:
                return Color.white; // Classic Persona pure white over black silhouette!
        }
    }

    Color PickValueColor(ComicEffectType type)
    {
        switch (type)
        {
            case ComicEffectType.CriticalHit:
            case ComicEffectType.Finisher:
                return Color.white;
            case ComicEffectType.SpecialHit:
                return Color.white;
            case ComicEffectType.BossHit:
            case ComicEffectType.Downed:
                return new Color(1f, 0.36f, 0.38f, 1f);
            case ComicEffectType.Heal:
                return Color.white;
            case ComicEffectType.SpRestore:
                return Color.white;
            case ComicEffectType.Buff:
                return Color.white;
            default:
                return Color.white;
        }
    }

    float PickScale(ComicEffectType type)
    {
        switch (type)
        {
            case ComicEffectType.CriticalHit: return 1.18f;
            case ComicEffectType.Finisher: return 1.26f;
            case ComicEffectType.SpecialHit: return 1.10f;
            case ComicEffectType.Downed: return 1.15f;
            default: return 0.95f;
        }
    }
}
