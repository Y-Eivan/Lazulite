using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Full-screen chapter map (MapScene). Draws GameSession's map left to right, lets the player enter
// a node connected to the current one, and scrolls with the corner arrows, drag or mouse wheel.
// Placeholder look: swap the sprites/colours in the Node Looks table when the art arrives.
public class MapView : MonoBehaviour
{
    [Serializable]
    public class NodeLook
    {
        public MapNodeType type;
        public string title;
        public string subtitle;
        [Tooltip("Optional. Leave empty to keep the prefab's tile sprite.")]
        public Sprite sprite;
    }

    [Header("Generation")]
    [SerializeField] MapSettings settings = new MapSettings();
    [Tooltip("Testing: if not 0, a new run uses this seed instead of a random one.")]
    [SerializeField] int testSeed;

    [Header("Scene objects")]
    [SerializeField] ScrollRect scroll;
    [SerializeField] RectTransform lineLayer;
    [SerializeField] RectTransform nodeLayer;
    [SerializeField] MapNodeView nodePrefab;
    [SerializeField] RectTransform youAreHere;
    [SerializeField] Button leftArrow;
    [SerializeField] Button rightArrow;
    [SerializeField] TMP_Text infoText;

    [Header("Layout")]
    [SerializeField] Vector2 spacing = new Vector2(340f, 200f);
    [SerializeField] float sidePadding = 280f;
    [Tooltip("Random offset per node so the map doesn't look like a grid (seeded).")]
    [SerializeField] Vector2 jitter = new Vector2(40f, 28f);
    [SerializeField] float youAreHereHeight = 120f;
    [SerializeField] float lineWidth = 6f;
    [SerializeField] Sprite lineSprite;

    [Header("Look")]
    [SerializeField] NodeLook[] looks =
    {
        new NodeLook { type = MapNodeType.Fight, title = "FIGHT", subtitle = "THREAT" },
        new NodeLook { type = MapNodeType.Event, title = "EVENT", subtitle = "ENCOUNTER" },
        new NodeLook { type = MapNodeType.Rest, title = "REST", subtitle = "SAFE ZONE" },
        new NodeLook { type = MapNodeType.Loot, title = "LOOT", subtitle = "SUPPLIES" },
        new NodeLook { type = MapNodeType.Boss, title = "DANGER", subtitle = "EXTREME THREAT" },
        new NodeLook { type = MapNodeType.Shop, title = "SHOP", subtitle = "ANTLEY'S" },
    };
    [Header("Art (from UI/Map; empty = tinted placeholder)")]
    [SerializeField] Sprite tileSprite;
    [SerializeField] Sprite bossTileSprite;
    [SerializeField] Sprite clearedTileSprite;
    [Tooltip("Broken tile with CLEAR baked in, for won fights.")]
    [SerializeField] Sprite defeatedTileSprite;
    [SerializeField] Sprite barSprite;
    [SerializeField] Sprite bossBarSprite;
    [SerializeField] Color titleColor = new Color(0f, 0.42f, 0.78f, 0.75f);
    [SerializeField] Color blue = new Color(0f, 0.584f, 1f);
    [SerializeField] Color darkBlue = new Color(0f, 0.357f, 0.612f);
    [SerializeField] Color ink = new Color(0.173f, 0.173f, 0.173f);
    [SerializeField, Range(0f, 1f)] float lockedAlpha = 0.55f;
    [SerializeField, Range(0f, 1f)] float skippedAlpha = 0.2f;
    [SerializeField] Color lineTravelled = new Color(0.173f, 0.173f, 0.173f, 0.9f);
    [SerializeField] Color lineOpen = new Color(0f, 0.584f, 1f, 1f);
    [SerializeField] Color lineAhead = new Color(0f, 0.584f, 1f, 0.3f);
    [SerializeField] Color linePast = new Color(0.5f, 0.5f, 0.5f, 0.15f);
    [SerializeField] float scrollSpeed = 8f;

    [Header("Loading")]
    [SerializeField] LoadingScreenUI loadingScreenPrefab;

    GameSession session;
    MapData map;
    readonly Dictionary<int, Vector2> positions = new Dictionary<int, Vector2>();
    float contentWidth;
    float? scrollTarget;
    bool entering;

    void Start()
    {
        session = GameSession.GetOrCreate();
        if (testSeed > 0 && session.Map == null && session.chapter == 1) session.runSeed = testSeed;
        map = session.EnsureMap(settings);

        if (leftArrow != null) leftArrow.onClick.AddListener(() => Page(-1));
        if (rightArrow != null) rightArrow.onClick.AddListener(() => Page(1));

        if (nodePrefab == null || scroll == null || lineLayer == null || nodeLayer == null || youAreHere == null)
        {
            Debug.LogError("MapView is missing a scene reference (Node Prefab, Scroll, layers or You Are Here). Check its Inspector.", this);
            return;
        }

        Canvas.ForceUpdateCanvases();
        Build();
        FocusOn(FocusNode(), instant: true);
    }

    void Build()
    {
        foreach (Transform child in lineLayer) Destroy(child.gameObject);
        foreach (Transform child in nodeLayer)
            if (child != youAreHere) Destroy(child.gameObject);
        positions.Clear();

        float viewport = scroll.viewport.rect.width;
        float mapWidth = sidePadding * 2f + (map.columns - 1) * spacing.x;
        contentWidth = Mathf.Max(viewport, mapWidth);
        float offset = (contentWidth - mapWidth) * 0.5f; // centre a map narrower than the screen
        scroll.content.sizeDelta = new Vector2(contentWidth, scroll.content.sizeDelta.y);

        foreach (MapNode node in map.nodes)
        {
            var rng = RunRandom.Create(map.seed, node.id, RunRandom.LayoutSalt);
            float jx = node.type == MapNodeType.Boss ? 0f : (float)(rng.NextDouble() * 2 - 1) * jitter.x;
            float jy = node.type == MapNodeType.Boss ? 0f : (float)(rng.NextDouble() * 2 - 1) * jitter.y;
            float y = node.type == MapNodeType.Boss ? 0f : ((map.rows - 1) * 0.5f - node.row) * spacing.y;
            positions[node.id] = new Vector2(offset + sidePadding + node.column * spacing.x + jx, y + jy);
        }

        foreach (MapNode node in map.nodes)
            foreach (int next in node.next)
                DrawLine(positions[node.id], positions[next], LineColor(node.id, next));

        foreach (MapNode node in map.nodes) DrawNode(node);

        MapNode current = map.Get(session.CurrentNodeId);
        youAreHere.gameObject.SetActive(current != null);
        if (current != null)
        {
            youAreHere.anchoredPosition = positions[current.id] + new Vector2(0f, youAreHereHeight);
            youAreHere.SetAsLastSibling();
        }

        if (infoText != null)
            infoText.text = $"CHAPTER {session.chapter}   SEED {session.runSeed}";
    }

    void DrawNode(MapNode node)
    {
        MapNodeView view = Instantiate(nodePrefab, nodeLayer);
        view.name = $"Node {node.id} ({node.type})";
        view.Rect.anchorMin = view.Rect.anchorMax = new Vector2(0f, 0.5f);
        view.Rect.anchoredPosition = positions[node.id];

        NodeLook look = LookFor(node.type);
        MapNodeState state = StateOf(node);
        bool resume = node.id == session.ActiveNodeId && session.HasPendingReward;
        bool boss = node.type == MapNodeType.Boss;
        string title = look?.title ?? node.type.ToString().ToUpperInvariant();
        string subtitle = look?.subtitle ?? "";

        bool done = state == MapNodeState.Cleared || state == MapNodeState.Defeated;
        var v = new MapNodeView.Visual
        {
            tile = look?.sprite != null ? look.sprite : boss ? bossTileSprite : tileSprite,
            title = title,
            titleColor = titleColor,
            bar = boss ? bossBarSprite : barSprite,
            subtitle = subtitle,
            alpha = state == MapNodeState.Skipped ? skippedAlpha : state == MapNodeState.Locked ? lockedAlpha : 1f,
            glow = boss && state != MapNodeState.Skipped,
            warning = boss,
            clickable = state == MapNodeState.Available,
        };
        v.tileTint = v.tile != null ? Color.white : blue;
        v.barTint = v.bar != null ? Color.white : boss ? darkBlue : ink;

        if (done)
        {
            bool defeated = state == MapNodeState.Defeated && defeatedTileSprite != null;
            v.tile = defeated ? defeatedTileSprite : clearedTileSprite;
            v.tileTint = v.tile != null ? Color.white : ink;
            v.title = defeated ? "" : "CLEAR";
            v.titleColor = Color.white;
            v.bar = barSprite;
            v.barTint = barSprite != null ? Color.white : ink;
            v.subtitle = state == MapNodeState.Defeated ? "DEFEATED" : "CLEARED";
            v.glow = v.warning = false;
        }

        if (resume) // a battle reward that couldn't load earlier
        {
            v.title = "REWARD";
            v.subtitle = "CLAIM";
            v.alpha = 1f;
            v.clickable = true;
        }

        view.Apply(v);

        int id = node.id;
        view.button.onClick.AddListener(() => Enter(id));
    }

    MapNodeState StateOf(MapNode node)
    {
        if (session.IsVisited(node.id))
            return node.type == MapNodeType.Fight || node.type == MapNodeType.Boss
                ? MapNodeState.Defeated : MapNodeState.Cleared;
        if (session.CanEnter(node.id)) return MapNodeState.Available;
        MapNode current = map.Get(session.CurrentNodeId);
        if (current != null && node.column <= current.column) return MapNodeState.Skipped;
        return MapNodeState.Locked;
    }

    Color LineColor(int from, int to)
    {
        IReadOnlyList<int> path = session.VisitedNodeIds;
        for (int i = 0; i + 1 < path.Count; i++)
            if (path[i] == from && path[i + 1] == to) return lineTravelled;
        if (from == session.CurrentNodeId && session.CanEnter(to)) return lineOpen;
        MapNode current = map.Get(session.CurrentNodeId);
        if (current != null && map.Get(from).column < current.column) return linePast;
        return lineAhead;
    }

    void DrawLine(Vector2 a, Vector2 b, Color color)
    {
        var line = new GameObject("Line", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)line.transform;
        rect.SetParent(lineLayer, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        Vector2 delta = b - a;
        rect.anchoredPosition = (a + b) * 0.5f;
        rect.sizeDelta = new Vector2(delta.magnitude, lineWidth);
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        var image = line.GetComponent<Image>();
        image.sprite = lineSprite;
        image.color = color;
        image.raycastTarget = false;
    }

    NodeLook LookFor(MapNodeType type)
    {
        foreach (NodeLook look in looks)
            if (look != null && look.type == type) return look;
        return null;
    }

    void Enter(int nodeId)
    {
        if (entering) return;

        // A battle reward that couldn't load earlier: reopen it.
        if (nodeId == session.ActiveNodeId && !string.IsNullOrEmpty(session.ActiveStageScene))
        {
            Load(session.ActiveStageScene);
            return;
        }

        string scene = session.BeginNode(nodeId);
        if (scene == null) return;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"{scene} is missing from the build scene list.");
            session.CancelStage(scene);
            return;
        }
        Load(scene);
    }

    void Load(string scene)
    {
        entering = true;
        if (!LoadingScreenUI.TryLoadScene(loadingScreenPrefab, scene,
            onFailure: _ => LoadFailed(scene)))
            SceneManager.LoadScene(scene);
    }

    // Back to picking a node.
    void LoadFailed(string scene)
    {
        if (this == null) return;
        session.CancelStage(scene);
        entering = false;
    }

    // ---- Scrolling ----

    int FocusNode()
    {
        if (session.CurrentNodeId >= 0) return session.CurrentNodeId;
        return 0; // chapter start: show the first column
    }

    void FocusOn(int nodeId, bool instant)
    {
        if (!positions.TryGetValue(nodeId, out Vector2 pos)) return;
        float viewport = scroll.viewport.rect.width;
        float range = contentWidth - viewport;
        if (range <= 0f) return;
        // Keep the focused node about a third of the way in, so the way ahead is visible.
        float target = Mathf.Clamp01((pos.x - viewport * 0.33f) / range);
        if (instant) scroll.horizontalNormalizedPosition = target;
        else scrollTarget = target;
    }

    void Page(int direction)
    {
        float viewport = scroll.viewport.rect.width;
        float range = contentWidth - viewport;
        if (range <= 0f) return;
        float from = scrollTarget ?? scroll.horizontalNormalizedPosition;
        scrollTarget = Mathf.Clamp01(from + direction * viewport * 0.6f / range);
    }

    void Update()
    {
        if (scrollTarget.HasValue)
        {
            float pos = Mathf.Lerp(scroll.horizontalNormalizedPosition, scrollTarget.Value,
                1f - Mathf.Exp(-scrollSpeed * Time.unscaledDeltaTime));
            if (Mathf.Abs(pos - scrollTarget.Value) < 0.001f) { pos = scrollTarget.Value; scrollTarget = null; }
            scroll.horizontalNormalizedPosition = pos;
        }

        bool scrollable = contentWidth - scroll.viewport.rect.width > 1f;
        float now = scroll.horizontalNormalizedPosition;
        if (leftArrow != null) leftArrow.interactable = scrollable && now > 0.001f;
        if (rightArrow != null) rightArrow.interactable = scrollable && now < 0.999f;
    }
}
