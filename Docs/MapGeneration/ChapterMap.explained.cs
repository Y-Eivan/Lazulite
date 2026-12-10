// =====================================================================================================
//  ChapterMap.explained.cs  —  EXPLAINED COPY (for reading only)
// =====================================================================================================
//  This is a copy of Assets/Scenes/Scripts/ChapterMap.cs with a comment on every part.
//  The code is identical to the real file; only the comments were added.
//
//  It lives in Docs/ (outside Assets/) so Unity does NOT compile it. If it were inside Assets/,
//  Unity would see two MapGenerator classes and refuse to compile. Edit the real file, not this.
//  Read RunRandom.explained.cs first if "seed" is new to you.
// =====================================================================================================
//
//  THE BIG PICTURE
//  ---------------
//  A chapter map is a grid. Columns go left to right (the order you travel); rows go top to bottom
//  (the alternative routes). With the default settings: 7 columns x 4 rows, the 7th column is the boss.
//
//        column:  0     1     2     3     4     5     6
//        row 0    .     .     .     .     .     .
//        row 1    .     .     .     .     .     .     B   <- boss, alone in the last column
//        row 2    .     .     .     .     .     .
//        row 3    .     .     .     .     .     .
//
//  The generator works in 3 steps (like Slay the Spire's map):
//
//    STEP 1 - WALK PATHS. Start a "walker" in a random row of column 0. Each step it moves one column
//             right and either stays in its row or moves one row up/down. It may not cross a line
//             another walker already drew. Do this 3 times (3 paths). Every grid cell a walker steps on
//             becomes a NODE; every step becomes a LINE. Walkers share cells, so routes split and merge:
//
//                 F---E---F               (example: seed 4821)
//                   \   /       \
//                     F       F   R
//                            /   \     B
//                 F---L---F---F---E   R
//                   /               \
//                 E                   R
//
//    STEP 2 - NUMBER the nodes (left to right, top to bottom), add the boss, and connect every node in
//             the last normal column to the boss.
//
//    STEP 3 - GIVE EACH NODE A TYPE (Fight / Event / Rest / Loot) by weighted random choice, with rules
//             so maps feel fair: no Rest at the very start, a Rest right before the boss, no two Rests
//             in a row, and branches out of one node try to be different types.
//
//  IMPORTANT: the map only decides the TYPE of each node. WHICH event an Event node is gets decided
//  later, when the player enters it (ExploreController picks from encounters.json using the seed).
//
//  WHO CALLS THIS?
//  GameSession.EnsureMap() calls MapGenerator.Generate(...) the first time the map is needed in a
//  chapter, stores the result in GameSession, and MapView draws it. The seed passed in is
//  RunRandom.Hash(runSeed, chapter, RunRandom.MapSalt), so each chapter gets a different map but the
//  same run seed always gives the same maps.
// =====================================================================================================

using System;                       // for [Serializable]
using System.Collections.Generic;   // for List<> and HashSet<>
using UnityEngine;                  // for Mathf, and the [Min]/[Tooltip]/[Header] Inspector attributes

// Chapter map data and the seeded generator (Slay the Spire style).
// The map only decides each node's TYPE; the specific event is still drawn from that type's
// JSON pool when the player enters the node.

// -----------------------------------------------------------------------------------------------------
//  MapNodeType: the 5 kinds of node. An "enum" is a named list of choices; internally they are numbers
//  (Fight = 0, Event = 1, Rest = 2, Loot = 3, Boss = 4). GameSession.SceneFor() maps each to a scene:
//  Fight -> BattleScene, Event -> ExploreScene, Rest -> RestScene, Loot -> LootScene, Boss -> BossScene.
// -----------------------------------------------------------------------------------------------------
public enum MapNodeType { Fight, Event, Rest, Loot, Boss }

// -----------------------------------------------------------------------------------------------------
//  MapNode: one node (one circle/tile) on the map.
//  [Serializable] lets Unity store it inside GameSession and show it in the Inspector while playing,
//  which is handy for debugging (select the GameSession object > Chapter map > Map > Nodes).
// -----------------------------------------------------------------------------------------------------
[Serializable]
public class MapNode
{
    public int id;            // the node's number; also its position in MapData.nodes (see Get below)
    public int column;        // 0 = first column the player picks from; columns - 1 = the boss
    public int row;           // 0 = top row. Only used for drawing and for the "one row up/down" rule
    public MapNodeType type;  // Fight / Event / Rest / Loot / Boss (filled in by step 3)
    public List<int> next = new List<int>();  // ids of the nodes this one has lines TO (in the next column).
                                              // After finishing this node, the player may enter only these.
}

// -----------------------------------------------------------------------------------------------------
//  MapData: one whole chapter map.
// -----------------------------------------------------------------------------------------------------
[Serializable]
public class MapData
{
    public int seed;      // the seed this map was generated from (MapView also uses it for node offsets)
    public int chapter;   // which chapter this map is for; GameSession makes a new map when this differs
    public int columns;   // total columns, boss column included
    public int rows;      // grid height
    public List<MapNode> nodes = new List<MapNode>();  // every node, boss last

    // Node ids are their index in the list, sorted by column then row. The boss is always last.
    // Get(5) returns nodes[5], or null if the id doesn't exist (e.g. -1 = "no node", used for chapter start).
    // "cond ? a : b" means "if cond then a else b".
    public MapNode Get(int id) => id >= 0 && id < nodes.Count ? nodes[id] : null;

    // The boss node = the last one in the list (or null if the list is empty).
    public MapNode Boss => nodes.Count > 0 ? nodes[nodes.Count - 1] : null;
}

// -----------------------------------------------------------------------------------------------------
//  MapSettings: the tuning knobs. These show up on the MapView object in MapScene under "Generation",
//  so designers can change them in the Inspector without touching code.
//  [Min(x)] stops the Inspector from going below x. [Tooltip] is the hover text. [Header] is a label.
// -----------------------------------------------------------------------------------------------------
[Serializable]
public class MapSettings
{
    [Tooltip("Columns in a chapter, including the boss column.")]
    [Min(3)] public int columns = 7;   // 7 = 6 normal columns + 1 boss column. Bigger = longer chapter.
    [Tooltip("Rows a column can use (the map's height).")]
    [Min(2)] public int rows = 4;      // how many parallel lanes exist. Bigger = wider spread of routes.
    [Tooltip("Paths walked from the first column to the boss. More paths = more nodes and branches.")]
    [Min(1)] public int paths = 3;     // number of walkers in step 1. 1 path = a straight line, no choices.

    // Weights are "tickets in a raffle", not percentages. With 45/35/10/10 there are 100 tickets, so
    // Fight wins 45% of the time, Event 35%, and so on, BEFORE the rules remove some options.
    // Setting a weight to 0 means that type never appears (except Rest forced before the boss).
    [Header("Node type weights")]
    [Min(0)] public int fightWeight = 45;
    [Min(0)] public int eventWeight = 35;
    [Min(0)] public int restWeight = 10;
    [Min(0)] public int lootWeight = 10;

    [Header("Rules")]
    [Tooltip("First column (counting from 1) where Rest can appear.")]
    [Min(1)] public int firstRestColumn = 3;   // human counting: 3 = the third column (code column 2)
    [Tooltip("The column right before the boss is always Rest.")]
    public bool restBeforeBoss = true;         // gives the player a chance to heal before the boss
}

// -----------------------------------------------------------------------------------------------------
//  MapGenerator: the code that builds a MapData. "static" = just functions, no object needed.
// -----------------------------------------------------------------------------------------------------
public static class MapGenerator
{
    // The three ways a walker can step to the next column: one row up (-1), straight (0), one row down (+1).
    // "static readonly" = created once and never replaced.
    static readonly int[] Moves = { -1, 0, 1 };

    // =================================================================================================
    //  Generate: builds one chapter map. Same seed + same settings = exactly the same map, every time.
    // =================================================================================================
    public static MapData Generate(int seed, int chapter, MapSettings settings)
    {
        // "??=" means: if settings is null (nobody passed any), use the default settings instead.
        settings ??= new MapSettings();

        // Copy the settings into local variables, with safety minimums in case someone typed silly
        // values (e.g. 1 column would leave no room for anything but the boss).
        int columns = Mathf.Max(3, settings.columns);
        int rows = Mathf.Max(2, settings.rows);
        int paths = Mathf.Max(1, settings.paths);

        // "last" = index of the last NORMAL column. Columns are numbered from 0, so with 7 columns:
        // 0..5 are normal (last = 5) and 6 is the boss.
        int last = columns - 2; // last normal column; columns - 1 is the boss

        // The ONE random number generator used for this whole map. Every rng.Next(...) below takes the
        // next number from the seed's fixed list, which is why the same seed always gives the same map.
        var rng = new System.Random(seed);

        // ---------------------------------------------------------------------------------------------
        //  STEP 1: walk the paths
        // ---------------------------------------------------------------------------------------------
        // 1. Walk paths through a grid. Each step moves to the next column, straight or one row
        //    up/down, and never crosses a line already drawn. Cells a path visits become nodes.

        // used[c, r] = true if any walker has stepped on column c, row r. A 2D grid of true/false.
        // (Only normal columns; the boss is added separately in step 2.)
        var used = new bool[last + 1, rows];

        // Every line drawn so far, written as (column it starts in, row it starts in, row it ends in).
        // e.g. (2, 1, 0) = a line from column 2 row 1 up to column 3 row 0.
        // A HashSet is a list that ignores duplicates and can answer "is this in here?" instantly.
        // When two walkers take the same step, the line is stored only once.
        var edges = new HashSet<(int column, int from, int to)>();

        // Remembers which row path #1 started in, so path #2 can start somewhere else.
        int firstStart = -1;

        for (int p = 0; p < paths; p++)   // one loop per walker / path
        {
            // Pick a random starting row in column 0. rng.Next(rows) gives 0, 1, 2 or 3 (for 4 rows).
            int row = rng.Next(rows);

            // Path #2 (p == 1) keeps re-rolling until it starts in a different row from path #1.
            // This guarantees the player always has at least 2 starting nodes to choose from.
            // (Later paths may start anywhere, including on top of earlier ones.)
            if (p == 1) while (row == firstStart) row = rng.Next(rows); // two different starts
            if (p == 0) firstStart = row;

            used[0, row] = true;   // the start cell becomes a node

            // Walk from column 0 to the last normal column, one step at a time.
            for (int c = 0; c < last; c++)
            {
                // Copy the 3 possible moves and shuffle them into a random order, e.g. {0, 1, -1}.
                // We then take the FIRST move in that order that is allowed. Shuffling (instead of
                // always trying "straight" first) is what makes each walker wander randomly.
                int[] moves = (int[])Moves.Clone();
                Shuffle(moves, rng);

                int step = 0;   // fallback: go straight. Straight is always allowed (see below).
                foreach (int move in moves)
                {
                    int to = row + move;   // the row we'd land in

                    // Can't leave the grid (row -1 or row 4 don't exist). "continue" = try the next move.
                    if (to < 0 || to >= rows) continue;

                    // NO CROSSING LINES. Two lines between the same pair of columns only cross when one
                    // goes row r -> r+1 and the other goes row r+1 -> r (an X shape):
                    //
                    //        row 1   o   o          If a line already goes from row 2 up to row 1,
                    //                 \ /           then going from row 1 down to row 2 would cross it.
                    //        row 2   o   o
                    //
                    // So for a diagonal move from "row" to "to", check whether the opposite line
                    // (from "to" back to "row") already exists in this column. Straight moves can never
                    // cross anything, which is why "go straight" is a safe fallback.
                    // A diagonal crosses the opposite diagonal between the same two rows.
                    if (move != 0 && edges.Contains((c, to, row))) continue;

                    step = move;   // this move is fine: take it
                    break;         // stop looking at other moves
                }

                edges.Add((c, row, row + step));   // record the line we just drew
                row += step;                       // the walker is now in the new row...
                used[c + 1, row] = true;           // ...of the next column, and that cell becomes a node
            }
        }

        // ---------------------------------------------------------------------------------------------
        //  STEP 2: turn the grid into numbered nodes, add the boss, connect the lines
        // ---------------------------------------------------------------------------------------------
        // 2. Number the nodes by column then row, then add the boss.

        // The map object we'll fill in and return. "{ seed = seed, ... }" sets its fields right away.
        var map = new MapData { seed = seed, chapter = chapter, columns = columns, rows = rows };

        // ids[c, r] = the node id that sits in that cell, or -1 if the cell is empty.
        // Needed to turn the (column, row) lines from step 1 into "node id -> node id" links.
        var ids = new int[last + 1, rows];

        // Go column by column, top row to bottom row, and create a node for each used cell.
        // Because we go in this order, ids are sorted left-to-right, top-to-bottom: column 0's nodes get
        // the smallest ids. Step 3 relies on that (parents always have smaller ids than children).
        for (int c = 0; c <= last; c++)
            for (int r = 0; r < rows; r++)
            {
                ids[c, r] = -1;                 // assume empty
                if (!used[c, r]) continue;      // no walker came here: no node
                ids[c, r] = map.nodes.Count;    // the new node's id = its position in the list
                map.nodes.Add(new MapNode { id = map.nodes.Count, column = c, row = r });
            }

        // The boss: one node in the final column, put in the middle row (MapView centres it anyway).
        // Its type is set to Boss right away; step 3 skips it.
        var boss = new MapNode { id = map.nodes.Count, column = columns - 1, row = (rows - 1) / 2, type = MapNodeType.Boss };
        map.nodes.Add(boss);   // added last, so it always has the highest id (MapData.Boss relies on this)

        // Turn every recorded line into a link: "the node at (column, from)" -> "the node at (column+1, to)".
        // The ( , , ) in the foreach unpacks each stored line into three variables.
        foreach ((int column, int from, int to) in edges)
            AddLink(map.nodes[ids[column, from]], ids[column + 1, to]);

        // Every node in the last normal column gets a line to the boss, so all routes end there.
        for (int r = 0; r < rows; r++)
            if (ids[last, r] >= 0) AddLink(map.nodes[ids[last, r]], boss.id);

        // Sort each node's "next" list by id. HashSet order isn't guaranteed, so sorting keeps the data
        // tidy and identical between runs (top-most next node first).
        foreach (MapNode node in map.nodes) node.next.Sort();

        // ---------------------------------------------------------------------------------------------
        //  STEP 3: give every node a type
        // ---------------------------------------------------------------------------------------------
        // Uses the SAME rng, continuing from where step 1 left off, so types are seeded too.
        AssignTypes(map, settings, last, rng);
        return map;
    }

    // =================================================================================================
    //  AssignTypes (step 3)
    // =================================================================================================
    // 3. Pick each node's type from the weights, following the rules:
    //    - column 1 is Fight or Event; no Loot in column 1; no Rest before firstRestColumn
    //    - the column before the boss is Rest (if restBeforeBoss), and the one before it can't be
    //    - no Rest or Loot straight after another Rest or Loot of the same type
    //    - nodes that branch from the same node try to differ, so splits are real choices
    //
    //  (In these comments "column 1" means the first column as a player would count it = code column 0.)
    //
    //  Vocabulary used below, for a node N:
    //    PARENT  = a node with a line INTO N (the node(s) you could come from)
    //    SIBLING = another node that the same parent also leads to (the other option at a split)
    static void AssignTypes(MapData map, MapSettings s, int last, System.Random rng)
    {
        // Build the reverse of "next": parents[id] = list of node ids that have a line into node id.
        // MapNode only stores where lines GO, so we work out where they COME FROM once, here.
        var parents = new List<int>[map.nodes.Count];
        for (int i = 0; i < parents.Length; i++) parents[i] = new List<int>();
        foreach (MapNode node in map.nodes)
            foreach (int child in node.next) parents[child].Add(node.id);

        // Three reusable "raffle" lists of (type, weight) pairs. Made once and cleared per node, instead of
        // creating new lists for every node.
        //   options   = every type this column may have at all
        //   allowed   = options minus "Rest/Loot repeated straight after itself"
        //   preferred = allowed minus types a sibling already got
        var options = new List<(MapNodeType type, int weight)>();
        var preferred = new List<(MapNodeType type, int weight)>();
        var allowed = new List<(MapNodeType type, int weight)>();

        // Nodes are in id order = left to right, so a node's parents and earlier siblings already have
        // their types by the time we reach it.
        foreach (MapNode node in map.nodes)
        {
            if (node.type == MapNodeType.Boss) continue;   // the boss already has its type
            int c = node.column;

            // RULE: the column right before the boss is always Rest (when the setting is on).
            if (c == last && s.restBeforeBoss) { node.type = MapNodeType.Rest; continue; }

            // ---- Which types may this COLUMN have? ----
            options.Clear();
            options.Add((MapNodeType.Fight, s.fightWeight));   // Fight: allowed everywhere
            options.Add((MapNodeType.Event, s.eventWeight));   // Event: allowed everywhere
            // RULE: no Loot in the first column (c == 0), so the run doesn't open with free stuff.
            if (c > 0) options.Add((MapNodeType.Loot, s.lootWeight));
            // RULE: Rest only from firstRestColumn on (setting is counted from 1, c from 0, hence "- 1"),
            // and NOT in the column just before the forced-Rest column, to avoid Rest -> Rest before the boss.
            if (c >= s.firstRestColumn - 1 && !(s.restBeforeBoss && c == last - 1))
                options.Add((MapNodeType.Rest, s.restWeight));

            // ---- Look at the neighbours ----
            var parentTypes = new HashSet<MapNodeType>();    // types of the nodes leading INTO this one
            var siblingTypes = new HashSet<MapNodeType>();   // types already given to the other branches
            foreach (int parent in parents[node.id])
            {
                parentTypes.Add(map.nodes[parent].type);
                // Siblings = the parent's other "next" nodes. Only count ones with a SMALLER id: those
                // already have a type. Larger ids haven't been decided yet (they still read as Fight,
                // the enum's default value, which would be misleading).
                foreach (int sibling in map.nodes[parent].next)
                    if (sibling < node.id) siblingTypes.Add(map.nodes[sibling].type);
            }

            // ---- Filter the options ----
            allowed.Clear();
            preferred.Clear();
            foreach (var option in options)
            {
                // RULE: no Rest straight after a Rest, no Loot straight after a Loot.
                // (Fight -> Fight and Event -> Event are fine; that's normal in this genre.)
                bool repeats = (option.type == MapNodeType.Rest || option.type == MapNodeType.Loot) &&
                    parentTypes.Contains(option.type);
                if (repeats) continue;
                allowed.Add(option);
                // PREFERENCE: differ from siblings, so a split offers two DIFFERENT choices
                // (e.g. Fight or Event, rather than Fight or Fight).
                if (!siblingTypes.Contains(option.type)) preferred.Add(option);
            }

            // ---- Draw the raffle ----
            // Try the strictest list first. If it's empty (every type got filtered out), PickWeighted
            // returns null and "??" falls through to the next, looser list:
            //   preferred  ->  allowed  ->  options  ->  Fight as the last resort.
            // So a preference is broken only when there's no other way, and a node always gets a type.
            node.type = PickWeighted(preferred, rng) ?? PickWeighted(allowed, rng) ??
                PickWeighted(options, rng) ?? MapNodeType.Fight;
        }
    }

    // =================================================================================================
    //  PickWeighted: a weighted raffle
    // =================================================================================================
    //  Example with Fight 45, Event 35, Loot 10 (total 90):
    //    roll a number 0..89.   0-44 -> Fight,  45-79 -> Event,  80-89 -> Loot.
    //  Done by subtracting each weight from the roll until it drops below 0.
    //  Returns null if the list is empty or all weights are 0 ("MapNodeType?" = a type OR null).
    static MapNodeType? PickWeighted(List<(MapNodeType type, int weight)> options, System.Random rng)
    {
        int total = 0;
        foreach (var option in options) total += Mathf.Max(0, option.weight);   // ignore negative weights
        if (total <= 0) return null;          // nothing to pick from

        int roll = rng.Next(total);           // 0 .. total-1
        foreach (var option in options)
        {
            roll -= Mathf.Max(0, option.weight);
            if (roll < 0) return option.type; // the roll landed inside this option's range
        }
        return null;                          // can't actually happen; keeps the compiler happy
    }

    // Adds a line from one node to another, unless that line already exists
    // (two paths can take the same step, but the player should see one line, not two).
    static void AddLink(MapNode from, int to)
    {
        if (!from.next.Contains(to)) from.next.Add(to);
    }

    // Fisher–Yates shuffle: puts the array in a random order, every order equally likely.
    // Walks from the end to the start, swapping each item with a random item at or before it.
    // Uses the seeded rng, so the "random" order is the same for the same seed.
    static void Shuffle(int[] values, System.Random rng)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);                              // random index 0..i
            (values[i], values[j]) = (values[j], values[i]);      // swap the two items
        }
    }
}
