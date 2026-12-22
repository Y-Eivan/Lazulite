using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A small name and HP bar over each regular enemy, and the arrow over the marked one. BattleManager
// makes it on the battle's canvas when the fight starts, behind the menus; nothing is placed in the
// scene. Bosses only use the big bar at the top.
public class EnemyHealthBars : MonoBehaviour
{
    static readonly Vector2 BarSize = new Vector2(190f, 14f);
    static readonly Color PlateColor = new Color(0.03f, 0.05f, 0.12f, 0.72f); // keeps the name readable on bright backgrounds
    static readonly Color EmptyColor = new Color(1f, 1f, 1f, 0.28f);
    static readonly Color FillColor = new Color(0.93f, 0.24f, 0.3f);
    const float GapAboveEnemy = 0.15f; // world units
    const float ArrowSize = 88f, ArrowRise = 88f;

    class Bar
    {
        public Unit unit;
        public Vector3 anchor; // over the enemy's head, where it stands (the bar doesn't follow its lunges)
        public RectTransform root, fill;
        public TextMeshProUGUI hp;
    }

    readonly List<Bar> bars = new();
    RectTransform layer, arrow;
    TMP_FontAsset font;
    Bar marked;

    // marker: the arrow over the selected hero. Null when the battle has no canvas.
    public static EnemyHealthBars Create(BattleUIController ui, SpriteRenderer marker)
    {
        Canvas canvas = ui != null && ui.bossNameText != null ? ui.bossNameText.canvas : null;
        if (canvas == null) return null;

        var holder = new GameObject("EnemyHealthBars", typeof(RectTransform));
        var rect = (RectTransform)holder.transform;
        rect.SetParent(canvas.rootCanvas.transform, false);
        rect.SetAsFirstSibling();
        Stretch(rect);

        var created = holder.AddComponent<EnemyHealthBars>();
        created.layer = rect;
        created.font = ui.bossNameText.font;
        if (marker != null && marker.sprite != null)
        {
            Image image = MakeImage("MarkedEnemyArrow", rect, marker.color);
            image.sprite = marker.sprite;
            image.preserveAspect = true;
            created.arrow = image.rectTransform;
            created.arrow.sizeDelta = new Vector2(ArrowSize, ArrowSize);
            created.arrow.gameObject.SetActive(false);
        }
        return created;
    }

    // A new fight (or Restart): one bar per enemy.
    public void Show(List<Unit> enemies, Predicate<Unit> isBoss)
    {
        foreach (Bar bar in bars) Destroy(bar.root.gameObject);
        bars.Clear();
        marked = null;
        foreach (Unit enemy in enemies)
        {
            if (enemy == null || !TryGetVisibleRect(enemy, out Rect rect)) continue;
            bars.Add(MakeBar(enemy, new Vector3(rect.center.x, rect.yMax + GapAboveEnemy, 0f), !isBoss(enemy)));
        }
    }

    // markedEnemy: gets the arrow. Null for none (only one enemy left).
    public void Refresh(Unit markedEnemy)
    {
        marked = null;
        foreach (Bar bar in bars)
        {
            if (bar.unit == null) continue;
            float left = bar.unit.maxHp > 0 ? Mathf.Clamp01(bar.unit.currentHp / (float)bar.unit.maxHp) : 0f;
            bar.fill.anchorMax = new Vector2(left, 1f);
            bar.hp.text = $"{bar.unit.currentHp}/{bar.unit.maxHp}";
            bar.root.gameObject.SetActive(!bar.unit.isDowned);
            if (bar.unit == markedEnemy) marked = bar;
        }
        if (arrow != null) arrow.gameObject.SetActive(marked != null);
        Place();
    }

    void LateUpdate() => Place();

    void Place()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        foreach (Bar bar in bars) bar.root.anchoredPosition = ToCanvas(cam, bar.anchor);
        if (marked != null && arrow != null)
            arrow.anchoredPosition = marked.root.anchoredPosition + new Vector2(0f, ArrowRise + Mathf.Sin(Time.time * 5f) * 5f);
    }

    Vector2 ToCanvas(Camera cam, Vector3 world)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, cam.WorldToScreenPoint(world), null, out Vector2 point);
        return point;
    }

    Bar MakeBar(Unit unit, Vector3 anchor, bool visible)
    {
        var root = (RectTransform)new GameObject(unit.name + "_Bar", typeof(RectTransform)).transform;
        root.SetParent(layer, false);
        root.pivot = new Vector2(0.5f, 0f);
        root.sizeDelta = BarSize;

        // The body is what a boss hides: its place still holds the arrow.
        var body = (RectTransform)new GameObject("Body", typeof(RectTransform)).transform;
        body.SetParent(root, false);
        Stretch(body);
        body.gameObject.SetActive(visible);

        RectTransform plate = MakeImage("Plate", body, PlateColor).rectTransform;
        Stretch(plate);
        plate.offsetMin = new Vector2(-8f, -7f);
        plate.offsetMax = new Vector2(8f, 28f); // behind the name too
        Stretch(MakeImage("Empty", body, EmptyColor).rectTransform);
        RectTransform fill = MakeImage("Fill", body, FillColor).rectTransform;
        Stretch(fill);
        fill.offsetMin = new Vector2(2f, 2f);
        fill.offsetMax = new Vector2(-2f, -2f);

        TextMeshProUGUI label = MakeText("Name", body, 17f, TextAlignmentOptions.BottomLeft);
        label.text = unit.unitName.ToUpper();
        TextMeshProUGUI hp = MakeText("HP", body, 17f, TextAlignmentOptions.BottomRight);

        return new Bar { unit = unit, anchor = anchor, root = root, fill = fill, hp = hp };
    }

    TextMeshProUGUI MakeText(string objectName, Transform parent, float size, TextAlignmentOptions alignment)
    {
        var text = new GameObject(objectName, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchorMin = new Vector2(0f, 1f);
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.pivot = new Vector2(0.5f, 0f);
        text.rectTransform.sizeDelta = new Vector2(0f, 24f);
        text.rectTransform.anchoredPosition = new Vector2(0f, 2f);
        if (font != null) text.font = font;
        text.fontSize = size;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    static Image MakeImage(string objectName, Transform parent, Color color)
    {
        var image = new GameObject(objectName, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false; // clicks go through to the enemies
        return image;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // The part of the world an enemy's art covers. The sprites have wide empty edges, so this uses the
    // outline of the drawing instead of the whole image.
    public static bool TryGetVisibleRect(Unit unit, out Rect rect)
    {
        rect = default;
        if (unit == null || !unit.TryGetComponent(out SpriteRenderer renderer) || renderer.sprite == null) return false;
        Vector2[] outline = renderer.sprite.vertices;
        if (outline.Length == 0) return false;

        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        foreach (Vector2 corner in outline)
        {
            Vector2 world = ToWorld(renderer, corner);
            min = Vector2.Min(min, world);
            max = Vector2.Max(max, world);
        }
        rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    // Whether a point in the world is on the enemy's drawing, following its outline.
    public static bool IsOnDrawing(Unit unit, Vector2 point)
    {
        if (unit == null || !unit.TryGetComponent(out SpriteRenderer renderer) || renderer.sprite == null) return false;
        Vector2[] corners = renderer.sprite.vertices;
        ushort[] triangles = renderer.sprite.triangles;
        for (int i = 0; i + 2 < triangles.Length; i += 3)
        {
            Vector2 a = ToWorld(renderer, corners[triangles[i]]);
            Vector2 b = ToWorld(renderer, corners[triangles[i + 1]]);
            Vector2 c = ToWorld(renderer, corners[triangles[i + 2]]);
            float ab = Side(point, a, b), bc = Side(point, b, c), ca = Side(point, c, a);
            if ((ab >= 0f && bc >= 0f && ca >= 0f) || (ab <= 0f && bc <= 0f && ca <= 0f)) return true;
        }
        return false;
    }

    static Vector2 ToWorld(SpriteRenderer renderer, Vector2 corner) => renderer.transform.TransformPoint(
        new Vector2(renderer.flipX ? -corner.x : corner.x, renderer.flipY ? -corner.y : corner.y));

    // Which side of the line from a to b the point is on.
    static float Side(Vector2 point, Vector2 a, Vector2 b) => (b.x - a.x) * (point.y - a.y) - (b.y - a.y) * (point.x - a.x);
}
