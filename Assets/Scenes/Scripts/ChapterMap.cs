using System;
using System.Collections.Generic;
using UnityEngine;

// Chapter map data and the seeded generator (Slay the Spire style).
// The map only decides each node's TYPE; the specific event is still drawn from that type's
// JSON pool when the player enters the node.
// New types go at the end: saved maps store node types as numbers.
public enum MapNodeType { Fight, Event, Rest, Loot, Boss, Shop }

[Serializable]
public class MapNode
{
    public int id;
    public int column;
    public int row;
    public MapNodeType type;
    public List<int> next = new List<int>();
}

[Serializable]
public class MapData
{
    public int seed;
    public int chapter;
    public int columns;
    public int rows;
    public List<MapNode> nodes = new List<MapNode>();

    // Node ids are their index in the list, sorted by column then row. The boss is always last.
    public MapNode Get(int id) => id >= 0 && id < nodes.Count ? nodes[id] : null;
    public MapNode Boss => nodes.Count > 0 ? nodes[nodes.Count - 1] : null;
}

[Serializable]
public class MapSettings
{
    [Tooltip("Columns in a chapter, including the boss column.")]
    [Min(3)] public int columns = 7;
    [Tooltip("Rows a column can use (the map's height).")]
    [Min(2)] public int rows = 4;
    [Tooltip("Paths walked from the first column to the boss. More paths = more nodes and branches.")]
    [Min(1)] public int paths = 3;

    [Header("Node type weights")]
    [Min(0)] public int fightWeight = 45;
    [Min(0)] public int eventWeight = 35;
    [Min(0)] public int restWeight = 10;
    [Min(0)] public int lootWeight = 10;

    [Header("Rules")]
    [Tooltip("First column (counting from 1) where Rest can appear.")]
    [Min(1)] public int firstRestColumn = 3;
    [Tooltip("The column right before the boss is always Rest.")]
    public bool restBeforeBoss = true;

    [Header("Shop")]
    [Tooltip("Every map gets exactly one Shop, in the columns below (counting from 1).")]
    public bool oneShopPerMap = true;
    [Min(1)] public int shopFirstColumn = 3;
    [Min(1)] public int shopLastColumn = 5;
}

public static class MapGenerator
{
    static readonly int[] Moves = { -1, 0, 1 };

    public static MapData Generate(int seed, int chapter, MapSettings settings)
    {
        settings ??= new MapSettings();
        int columns = Mathf.Max(3, settings.columns);
        int rows = Mathf.Max(2, settings.rows);
        int paths = Mathf.Max(1, settings.paths);
        int last = columns - 2; // last normal column; columns - 1 is the boss
        var rng = new System.Random(seed);

        // 1. Walk paths through a grid. Each step moves to the next column, straight or one row
        //    up/down, and never crosses a line already drawn. Cells a path visits become nodes.
        var used = new bool[last + 1, rows];
        var edges = new HashSet<(int column, int from, int to)>();
        int firstStart = -1;
        for (int p = 0; p < paths; p++)
        {
            int row = rng.Next(rows);
            if (p == 1) while (row == firstStart) row = rng.Next(rows); // two different starts
            if (p == 0) firstStart = row;
            used[0, row] = true;

            for (int c = 0; c < last; c++)
            {
                int[] moves = (int[])Moves.Clone();
                Shuffle(moves, rng);
                int step = 0;
                foreach (int move in moves)
                {
                    int to = row + move;
                    if (to < 0 || to >= rows) continue;
                    // A diagonal crosses the opposite diagonal between the same two rows.
                    if (move != 0 && edges.Contains((c, to, row))) continue;
                    step = move;
                    break;
                }
                edges.Add((c, row, row + step));
                row += step;
                used[c + 1, row] = true;
            }
        }

        // 2. Number the nodes by column then row, then add the boss.
        var map = new MapData { seed = seed, chapter = chapter, columns = columns, rows = rows };
        var ids = new int[last + 1, rows];
        for (int c = 0; c <= last; c++)
            for (int r = 0; r < rows; r++)
            {
                ids[c, r] = -1;
                if (!used[c, r]) continue;
                ids[c, r] = map.nodes.Count;
                map.nodes.Add(new MapNode { id = map.nodes.Count, column = c, row = r });
            }
        var boss = new MapNode { id = map.nodes.Count, column = columns - 1, row = (rows - 1) / 2, type = MapNodeType.Boss };
        map.nodes.Add(boss);

        foreach ((int column, int from, int to) in edges)
            AddLink(map.nodes[ids[column, from]], ids[column + 1, to]);
        for (int r = 0; r < rows; r++)
            if (ids[last, r] >= 0) AddLink(map.nodes[ids[last, r]], boss.id);
        foreach (MapNode node in map.nodes) node.next.Sort();

        AssignTypes(map, settings, last, rng);
        if (settings.oneShopPerMap) PlaceShop(map, settings, last, rng);
        return map;
    }

    // 3. Pick each node's type from the weights, following the rules:
    //    - column 1 is Fight or Event; no Loot in column 1; no Rest before firstRestColumn
    //    - the column before the boss is Rest (if restBeforeBoss), and the one before it can't be
    //    - no Rest or Loot straight after another Rest or Loot of the same type
    //    - nodes that branch from the same node try to differ, so splits are real choices
    static void AssignTypes(MapData map, MapSettings s, int last, System.Random rng)
    {
        var parents = new List<int>[map.nodes.Count];
        for (int i = 0; i < parents.Length; i++) parents[i] = new List<int>();
        foreach (MapNode node in map.nodes)
            foreach (int child in node.next) parents[child].Add(node.id);

        var options = new List<(MapNodeType type, int weight)>();
        var preferred = new List<(MapNodeType type, int weight)>();
        var allowed = new List<(MapNodeType type, int weight)>();

        foreach (MapNode node in map.nodes)
        {
            if (node.type == MapNodeType.Boss) continue;
            int c = node.column;
            if (c == last && s.restBeforeBoss) { node.type = MapNodeType.Rest; continue; }

            options.Clear();
            options.Add((MapNodeType.Fight, s.fightWeight));
            options.Add((MapNodeType.Event, s.eventWeight));
            if (c > 0) options.Add((MapNodeType.Loot, s.lootWeight));
            if (c >= s.firstRestColumn - 1 && !(s.restBeforeBoss && c == last - 1))
                options.Add((MapNodeType.Rest, s.restWeight));

            var parentTypes = new HashSet<MapNodeType>();
            var siblingTypes = new HashSet<MapNodeType>();
            foreach (int parent in parents[node.id])
            {
                parentTypes.Add(map.nodes[parent].type);
                foreach (int sibling in map.nodes[parent].next)
                    if (sibling < node.id) siblingTypes.Add(map.nodes[sibling].type);
            }

            allowed.Clear();
            preferred.Clear();
            foreach (var option in options)
            {
                bool repeats = (option.type == MapNodeType.Rest || option.type == MapNodeType.Loot) &&
                    parentTypes.Contains(option.type);
                if (repeats) continue;
                allowed.Add(option);
                if (!siblingTypes.Contains(option.type)) preferred.Add(option);
            }

            node.type = PickWeighted(preferred, rng) ?? PickWeighted(allowed, rng) ??
                PickWeighted(options, rng) ?? MapNodeType.Fight;
        }
    }

    // 4. Turn one node in the shop columns into the Shop: a Fight or Event if there is one (so the few Rest
    //    and Loot stops stay), otherwise any node there except the forced Rest. Prefer the node with the most
    //    lines in and out, so most routes can reach it. Never the column before the boss or the boss.
    static void PlaceShop(MapData map, MapSettings s, int last, System.Random rng)
    {
        int first = Mathf.Max(0, s.shopFirstColumn - 1);
        int end = Mathf.Min(s.shopLastColumn - 1, last - 1);
        if (end < first) return;

        var links = new int[map.nodes.Count];
        foreach (MapNode node in map.nodes)
            foreach (int child in node.next)
            {
                links[node.id]++;
                links[child]++;
            }

        MapNode best = null;
        int bestScore = -1;
        foreach (bool fightOrEventOnly in new[] { true, false })
        {
            foreach (MapNode node in map.nodes)
            {
                if (node.column < first || node.column > end || node.type == MapNodeType.Boss) continue;
                bool fightOrEvent = node.type == MapNodeType.Fight || node.type == MapNodeType.Event;
                if (fightOrEventOnly && !fightOrEvent) continue;
                int score = links[node.id] * 1000 + rng.Next(1000); // ties broken at random
                if (score > bestScore) { best = node; bestScore = score; }
            }
            if (best != null) break;
        }
        if (best != null) best.type = MapNodeType.Shop;
    }

    static MapNodeType? PickWeighted(List<(MapNodeType type, int weight)> options, System.Random rng)
    {
        int total = 0;
        foreach (var option in options) total += Mathf.Max(0, option.weight);
        if (total <= 0) return null;
        int roll = rng.Next(total);
        foreach (var option in options)
        {
            roll -= Mathf.Max(0, option.weight);
            if (roll < 0) return option.type;
        }
        return null;
    }

    static void AddLink(MapNode from, int to)
    {
        if (!from.next.Contains(to)) from.next.Add(to);
    }

    static void Shuffle(int[] values, System.Random rng)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }
}
