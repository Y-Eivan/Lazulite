using System.Collections;
using UnityEngine;

/// <summary>
/// Attack effects that show the hit itself: a slash streak across the target, an impact flash,
/// an expanding shockwave ring, flying sparks, a charge-up glow for specials and a short hit-stop.
/// (BattleComicVFX does the damage popups, hit flash, recoil and camera shake; this adds the "strike".)
///
/// No art files needed: the sprites are generated in code. To use real VFX art later, assign
/// Slash / Glow / Ring sprites in the Inspector. BattleManager adds this component at Start if
/// it isn't already on the BattleManager object, so the defaults below are what you get until
/// you add it there yourself to tune it.
/// </summary>
public class BattleAttackVFX : MonoBehaviour
{
    [Header("Optional art (empty = generated)")]
    public Sprite slashSprite;
    public Sprite glowSprite;
    public Sprite ringSprite;

    [Header("Colours")]
    public Color hitColor = new Color(1f, 0.93f, 0.6f);
    public Color critColor = new Color(1f, 0.55f, 0.15f);
    public Color specialColor = new Color(0.25f, 0.75f, 1f);
    public Color enemyHitColor = new Color(1f, 0.3f, 0.3f);

    [Header("Feel")]
    [Tooltip("Where on the target the hit lands, as a fraction of its height below the sprite centre.")]
    public float hitPointDrop = 0.2f;
    [Tooltip("Effect size compared to the target's sprite size.")]
    public float sizeScale = 0.45f;
    public int sparks = 10;
    public int heavySparks = 16;
    [Tooltip("Real-time seconds the game freezes on heavy hits (0 = off).")]
    public float hitStop = 0.06f;
    public int sortingOrderAbove = 50;

    static Sprite generatedSlash, generatedGlow, generatedRing;
    bool hitStopping;

    // ---------- Public API (called from BattleManager) ----------

    /// Normal / critical hit on the boss from a party member.
    public void PlayPlayerHit(Transform target, bool heavy)
    {
        Color c = heavy ? critColor : hitColor;
        PlaySlash(target, c, heavy);
        PlayImpact(target, c, heavy);
        if (heavy) DoHitStop();
    }

    /// Special attack landing on the boss.
    public void PlaySpecialHit(Transform target)
    {
        PlaySlash(target, specialColor, true);
        PlaySlash(target, Color.white, true, mirrored: true);
        PlayImpact(target, specialColor, true);
        DoHitStop();
    }

    /// Glow that builds up on the attacker before a special.
    public void PlayCharge(Transform attacker, float duration)
    {
        if (TryGetFrame(attacker, out Vector3 point, out float size, out SpriteRenderer source))
            StartCoroutine(Charge(point, size, source, specialColor, duration));
    }

    /// Boss attack landing on a party member.
    public void PlayEnemyHit(Transform target, bool heavy)
    {
        PlayImpact(target, enemyHitColor, heavy);
        if (heavy) DoHitStop();
    }

    // ---------- Building blocks ----------

    public void PlaySlash(Transform target, Color color, bool heavy, bool mirrored = false)
    {
        if (!TryGetFrame(target, out Vector3 point, out float size, out SpriteRenderer source)) return;
        SpriteRenderer sr = Spawn("Slash", Slash, point, source, 2);
        float angle = mirrored ? 35f : -35f;
        sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        StartCoroutine(SlashRoutine(sr, size * (heavy ? 1.4f : 1.1f), color, heavy ? 0.22f : 0.16f, mirrored));
    }

    public void PlayImpact(Transform target, Color color, bool heavy)
    {
        if (!TryGetFrame(target, out Vector3 point, out float size, out SpriteRenderer source)) return;

        // Bright flash
        SpriteRenderer flash = Spawn("ImpactFlash", Glow, point, source, 3);
        StartCoroutine(ScaleFade(flash, size * 0.3f, size * (heavy ? 1.1f : 0.8f), Color.Lerp(color, Color.white, 0.6f), 0.14f));

        // Shockwave ring
        SpriteRenderer ring = Spawn("ImpactRing", Ring, point, source, 1);
        StartCoroutine(ScaleFade(ring, size * 0.2f, size * (heavy ? 1.6f : 1.15f), color, heavy ? 0.35f : 0.26f));

        // Sparks flying outward
        int count = heavy ? heavySparks : sparks;
        for (int i = 0; i < count; i++)
        {
            float a = (i + Random.value * 0.6f) / count * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            float speed = size * Random.Range(1.6f, heavy ? 3.4f : 2.6f);
            SpriteRenderer spark = Spawn("Spark", Glow, point, source, 4);
            StartCoroutine(SparkRoutine(spark, dir, speed, size * Random.Range(0.06f, 0.12f), color, Random.Range(0.25f, 0.4f)));
        }
    }

    // ---------- Routines ----------

    IEnumerator SlashRoutine(SpriteRenderer sr, float length, Color color, float duration, bool mirrored)
    {
        // The streak sweeps across the hit point while it grows and fades.
        Vector3 centre = sr.transform.position;
        Vector3 along = sr.transform.right * length * 0.35f * (mirrored ? -1f : 1f);
        float t = 0f;
        while (t < duration && sr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            sr.transform.position = centre + Vector3.Lerp(-along, along, p);
            // The slash sprite is 4:1, so a y scale of 0.72 x length gives a streak about 0.18 x length thick.
            sr.transform.localScale = new Vector3(length * Mathf.Lerp(0.4f, 1f, p), length * 0.72f * (1f - p * 0.6f), 1f);
            sr.color = new Color(color.r, color.g, color.b, 1f - p * p);
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
    }

    IEnumerator ScaleFade(SpriteRenderer sr, float fromSize, float toSize, Color color, float duration)
    {
        float t = 0f;
        while (t < duration && sr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            float eased = 1f - (1f - p) * (1f - p);
            float s = Mathf.Lerp(fromSize, toSize, eased);
            sr.transform.localScale = new Vector3(s, s, 1f);
            sr.color = new Color(color.r, color.g, color.b, 1f - p);
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
    }

    IEnumerator SparkRoutine(SpriteRenderer sr, Vector3 dir, float speed, float size, Color color, float duration)
    {
        float t = 0f;
        sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        while (t < duration && sr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            sr.transform.position += dir * speed * (1f - p) * Time.deltaTime;
            sr.transform.localScale = new Vector3(size * 2.5f * (1f - p * 0.5f), size * (1f - p), 1f); // stretched streak
            sr.color = new Color(color.r, color.g, color.b, 1f - p);
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
    }

    IEnumerator Charge(Vector3 point, float size, SpriteRenderer source, Color color, float duration)
    {
        SpriteRenderer glow = Spawn("ChargeGlow", Glow, point, source, -1);
        float t = 0f;
        while (t < duration && glow != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            float pulse = 1f + Mathf.Sin(p * Mathf.PI * 6f) * 0.08f;
            float s = size * Mathf.Lerp(0.4f, 1.2f, p) * pulse;
            glow.transform.localScale = new Vector3(s, s, 1f);
            glow.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.2f, 0.85f, p));
            yield return null;
        }
        if (glow != null) StartCoroutine(ScaleFade(glow, size * 1.2f, size * 1.8f, color, 0.15f));
    }

    void DoHitStop()
    {
        if (hitStop > 0f && !hitStopping && Time.timeScale > 0f) StartCoroutine(HitStopRoutine());
    }

    IEnumerator HitStopRoutine()
    {
        hitStopping = true;
        float previous = Time.timeScale;
        const float frozen = 0.05f;
        Time.timeScale = frozen;
        yield return new WaitForSecondsRealtime(hitStop);
        // Only restore if nothing else (pause, speed toggle) changed the time scale meanwhile.
        if (Mathf.Approximately(Time.timeScale, frozen)) Time.timeScale = previous;
        hitStopping = false;
    }

    // ---------- Helpers ----------

    // Hit point and size from the target's sprite, so effects fit both the big boss and party members.
    bool TryGetFrame(Transform target, out Vector3 point, out float size, out SpriteRenderer source)
    {
        point = Vector3.zero; size = 1f; source = null;
        if (target == null) return false;
        source = target.GetComponentInChildren<SpriteRenderer>();
        if (source == null || source.sprite == null)
        {
            point = target.position;
            return true;
        }
        Bounds b = source.bounds;
        point = b.center + Vector3.down * b.extents.y * hitPointDrop;
        size = Mathf.Min(b.size.x, b.size.y) * sizeScale;
        return true;
    }

    SpriteRenderer Spawn(string name, Sprite sprite, Vector3 position, SpriteRenderer source, int orderOffset)
    {
        var go = new GameObject("VFX_" + name);
        go.transform.position = new Vector3(position.x, position.y, source != null ? source.transform.position.z : position.z);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (source != null)
        {
            sr.sharedMaterial = source.sharedMaterial; // same material/lighting as the characters
            sr.sortingLayerID = source.sortingLayerID;
            sr.sortingOrder = source.sortingOrder + sortingOrderAbove + orderOffset;
        }
        else sr.sortingOrder = sortingOrderAbove + orderOffset;
        return sr;
    }

    // "== null" (not ??=) so a generated sprite Unity unloaded between scenes is rebuilt.
    Sprite Slash { get { if (slashSprite != null) return slashSprite; if (generatedSlash == null) generatedSlash = MakeSlash(); return generatedSlash; } }
    Sprite Glow { get { if (glowSprite != null) return glowSprite; if (generatedGlow == null) generatedGlow = MakeGlow(); return generatedGlow; } }
    Sprite Ring { get { if (ringSprite != null) return ringSprite; if (generatedRing == null) generatedRing = MakeRing(); return generatedRing; } }

    // All generated sprites are 1 unit wide, so localScale = size in world units.
    static Sprite MakeGlow()
    {
        const int n = 64;
        var tex = NewTexture(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        return Finish(tex, n);
    }

    static Sprite MakeRing()
    {
        const int n = 128;
        var tex = NewTexture(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.12f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return Finish(tex, n);
    }

    // A tapered streak: thick in the middle, pointed at both ends, soft edges.
    static Sprite MakeSlash()
    {
        const int w = 256, h = 64;
        var tex = NewTexture(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;                    // 0..1 along
                float v = Mathf.Abs((y + 0.5f) / h - 0.5f) * 2f; // 0 centre .. 1 edge
                float thickness = Mathf.Sin(u * Mathf.PI);     // pointed ends
                float a = Mathf.Clamp01((thickness - v) / 0.25f);
                float core = Mathf.Clamp01((thickness * 0.45f - v) / 0.15f); // white-hot centre line
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(a * 0.85f, core)));
            }
        return Finish(tex, w);
    }

    static Texture2D NewTexture(int w, int h) =>
        new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

    static Sprite Finish(Texture2D tex, int pixelsPerUnit)
    {
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }
}
