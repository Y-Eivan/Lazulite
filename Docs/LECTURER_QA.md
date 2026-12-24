# Lazulite: answers for the lecturer's "how did you make this?" questions

Each topic has a short answer to **say out loud**, the **code to show** (file, line and the key lines), and **details** for follow-up questions, each with the script and line it comes from.

How to use the references: `ChapterMap.cs:99` means line 99 of that script. The links open the file; in Visual Studio / Rider, press **Ctrl+G** and type the line number. Opening the script and pointing at the lines is the most convincing answer you can give.

The code blocks are copied from the scripts: `...` marks lines left out, and a few short comments were added to explain a line. Line numbers are as of 17 December 2026. If someone edits a script, they can move a little; search for the method name instead.

**Script folders:** most scripts are in `Assets/Scenes/Scripts/`; the battle scripts are in `Assets/Scripts/`; the menu tools are in `Assets/Scenes/Scripts/Editor/`.

---

## 0. The whole game in one minute (start here if they ask "how does it work?")

> "Lazulite is a roguelite with visual-novel scenes. Each chapter is a branching map. Every node is its own Unity scene: Fight, Event, Rest, Loot, Shop and Boss. One object, `GameSession`, survives scene changes and holds the whole run: the party's HP and SP, gold, the bag, the map and the seed. Every node scene follows the same rules: it starts the stop, does its thing, then finishes the stop, and the game goes back to the map and saves. Heroes, items, enemies and events are JSON files, so content can be added without touching code."

**Show:** the node-type → scene table, [GameSession.cs:126](../Assets/Scenes/Scripts/GameSession.cs#L126)
```csharp
public static string SceneFor(MapNodeType type) => type switch
{
    MapNodeType.Fight => "BattleScene",
    MapNodeType.Event => "ExploreScene",
    MapNodeType.Rest => "RestScene",
    MapNodeType.Loot => "LootScene",
    MapNodeType.Boss => "BossScene",
    MapNodeType.Shop => "ShopScene",
    _ => null
};
```

**The rules every node scene follows:**
- The map starts the node: `BeginNode`, [GameSession.cs:168](../Assets/Scenes/Scripts/GameSession.cs#L168).
- The scene confirms it in `Start`: `BeginStage`, [GameSession.cs:180](../Assets/Scenes/Scripts/GameSession.cs#L180).
- It finishes with `CompleteStage`, [GameSession.cs:207](../Assets/Scenes/Scripts/GameSession.cs#L207) (fights use `RecordBattleVictory`, [GameSession.cs:197](../Assets/Scenes/Scripts/GameSession.cs#L197)).
- Leaving without finishing: `CancelStage`, [GameSession.cs:241](../Assets/Scenes/Scripts/GameSession.cs#L241).

---

## 1. The map

> "The map is generated from a seed, so every run is different, but the same seed always gives the same map. I walk 3 paths from left to right through a grid of 7 columns and 4 rows. Each step goes straight or one row up or down, and never crosses a line that's already drawn. Every cell a path touches becomes a node, and the last column connects to the boss. Then each node gets a type from weights, with rules on top."

**Show:** the path walk, [ChapterMap.cs:82–107](../Assets/Scenes/Scripts/ChapterMap.cs#L82)
```csharp
for (int p = 0; p < paths; p++)
{
    int row = rng.Next(rows);
    ...
    for (int c = 0; c < last; c++)
    {
        int[] moves = (int[])Moves.Clone();   // -1, 0, +1 = up, straight, down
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
```

**If they dig deeper:**
- **Start of the generator:** `MapGenerator.Generate`, [ChapterMap.cs:68](../Assets/Scenes/Scripts/ChapterMap.cs#L68). The steps are numbered in comments: 1. walk paths ([:77](../Assets/Scenes/Scripts/ChapterMap.cs#L77)), 2. number the nodes and add the boss ([:109](../Assets/Scenes/Scripts/ChapterMap.cs#L109)), 3. types ([:129](../Assets/Scenes/Scripts/ChapterMap.cs#L129)), 4. shop ([:130](../Assets/Scenes/Scripts/ChapterMap.cs#L130)).
- **No crossing lines:** going from row A to row B crosses an existing line from B to A between the same two columns. That's the check on [ChapterMap.cs:99](../Assets/Scenes/Scripts/ChapterMap.cs#L99).
- **Settings:** 7 columns, 4 rows, 3 paths; weights Fight 45, Event 35, Rest 10, Loot 10 (`MapSettings`, [ChapterMap.cs:36](../Assets/Scenes/Scripts/ChapterMap.cs#L36); our values are set on MapView in MapScene's Inspector).
- **Type rules** (comment on [ChapterMap.cs:134–138](../Assets/Scenes/Scripts/ChapterMap.cs#L134), code in `AssignTypes`, [:139](../Assets/Scenes/Scripts/ChapterMap.cs#L139)): column 1 is Fight or Event; no Rest before column 3; the column before the boss is always Rest; no two Rests or two Loots in a row; branches from the same node try to differ.
- **Shop:** exactly one per map, columns 3–5, on the node the most routes pass through. `PlaceShop`, [ChapterMap.cs:191](../Assets/Scenes/Scripts/ChapterMap.cs#L191).
- **Drawing the nodes:** column → x, row → y, plus a small seeded offset so it doesn't look like a grid. [MapView.cs:117–124](../Assets/Scenes/Scripts/MapView.cs#L117)
  ```csharp
  var rng = RunRandom.Create(map.seed, node.id, RunRandom.LayoutSalt);
  float jx = ... (float)(rng.NextDouble() * 2 - 1) * jitter.x;
  positions[node.id] = new Vector2(offset + sidePadding + node.column * spacing.x + jx, y + jy);
  ```
- **Drawing a line** between two nodes is one stretched UI Image: placed at the midpoint, as wide as the distance, rotated by `Atan2`. [MapView.cs:223–237](../Assets/Scenes/Scripts/MapView.cs#L223)
  ```csharp
  Vector2 delta = b - a;
  rect.anchoredPosition = (a + b) * 0.5f;
  rect.sizeDelta = new Vector2(delta.magnitude, lineWidth);
  rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
  ```
- **Line colours** (taken, open now, ahead, behind): `LineColor`, [MapView.cs:212](../Assets/Scenes/Scripts/MapView.cs#L212).
- **Where you can go:** only nodes linked from the one you finished. `CanEnter`, [GameSession.cs:159](../Assets/Scenes/Scripts/GameSession.cs#L159); clicking a node calls `BeginNode` at [MapView.cs:257](../Assets/Scenes/Scripts/MapView.cs#L257).
- **Inspiration:** the branching maps of roguelites like *Slay the Spire*; the generator is our own. A line-by-line explanation is in [Docs/MapGeneration/ChapterMap.explained.cs](MapGeneration/ChapterMap.explained.cs).

---

## 2. Seeds and randomness (often asked right after the map)

> "One run seed drives everything random: the map, which event you get, chance rolls, shop stock, loot. Each use mixes the seed with its own numbers, like the chapter, the node and a 'salt' for that kind of roll. So results don't depend on the order things happened, and reloading a save can't reroll an outcome."

**Show:** the mixing function, [RunRandom.cs:16–33](../Assets/Scenes/Scripts/RunRandom.cs#L16)
```csharp
public static System.Random Create(params int[] parts) => new System.Random(Hash(parts));

public static int Hash(params int[] parts)
{
    unchecked
    {
        uint h = 2166136261u;
        foreach (int part in parts)
        {
            h ^= (uint)part;
            h *= 16777619u;
            ...
        }
        return (int)(h & 0x7FFFFFFF);
    }
}
```
…and how a node uses it, [GameSession.cs:194](../Assets/Scenes/Scripts/GameSession.cs#L194):
```csharp
public System.Random NodeRandom(int salt, int extra = 0) =>
    RunRandom.Create(runSeed, chapter, activeNodeId, salt, extra);
```

**If they dig deeper:**
- **The salts** (one per kind of roll: map, event pick, chance, rewards, loot, shop) are on [RunRandom.cs:8–14](../Assets/Scenes/Scripts/RunRandom.cs#L8).
- **The map's seed** is `Hash(runSeed, chapter, MapSalt)`, [GameSession.cs:142](../Assets/Scenes/Scripts/GameSession.cs#L142) (in `EnsureMap`, [:138](../Assets/Scenes/Scripts/GameSession.cs#L138)).
- **Why `System.Random`, not `UnityEngine.Random`:** it can be created from a seed for one roll without changing anything else's random numbers.

---

## 3. The visual-novel style

> "There's one shared dialogue box, `VNDialogueUI`, that every story scene uses. A scene tells it: show this line and call me back when the player clicks, or show these choices and run this function when one is picked. The text types out letter by letter. There's also Auto, Skip, a dialogue log, and a name tag that hides itself for narration."

**Show:** a line with a callback, [VNDialogueUI.cs:22–32](../Assets/Scenes/Scripts/VNDialogueUI.cs#L22)
```csharp
public void ShowDialogue(string text, UnityAction next)
{
    choicePanel.SetActive(false);
    ClearChoices();
    RefreshSpeakerTag();
    typewriter.ShowLine(text);
    dialogueClickArea.onClick.RemoveAllListeners();
    dialogueClickArea.onClick.AddListener(next);   // clicking runs the scene's next step
    dialogueClickArea.interactable = true;
    ...
}
```
…and a choice, [VNDialogueUI.cs:53–60](../Assets/Scenes/Scripts/VNDialogueUI.cs#L53):
```csharp
public Button AddChoice(string label, UnityAction action)
{
    Button button = Instantiate(choiceTemplate, choiceList);
    button.gameObject.SetActive(true);
    button.GetComponentInChildren<TMP_Text>(true).text = label;
    button.onClick.RemoveAllListeners();
    button.onClick.AddListener(action);
    return button;
}
```
A real use: the boss intro, [BossController.cs:33–38](../Assets/Scenes/Scripts/BossController.cs#L33).

**If they dig deeper:**
- **Typewriter:** the whole line goes into the TextMeshPro label at once, then `maxVisibleCharacters` goes up by 40 characters a second. The text is laid out in full from the start, so words don't jump to the next line while typing. [Typewriter.cs:27–62](../Assets/Scenes/Scripts/Typewriter.cs#L27)
  ```csharp
  textlabel.text = text;
  textlabel.maxVisibleCharacters = 0;
  ...
  shown += Time.unscaledDeltaTime * cps;   // cps = 40 (VNEventCanvas prefab)
  textlabel.maxVisibleCharacters = Mathf.Min(count, Mathf.FloorToInt(shown));
  ```
- **Clicking** moves to the next line; **Skip** finishes the typing instantly, then moves on ([SharedGameHUD.cs:217](../Assets/Scenes/Scripts/SharedGameHUD.cs#L217)).
- **Choices:** any number, each a copy of a template button (`Instantiate`, [VNDialogueUI.cs:55](../Assets/Scenes/Scripts/VNDialogueUI.cs#L55)). A choice can be greyed out, e.g. Premium Rest without enough gold ([RestController.cs:90](../Assets/Scenes/Scripts/RestController.cs#L90)).
- **Auto / Skip** timing is its own class, separate from the UI, so opening a menu can't pile up skipped lines, and it can never pick a choice for you. `VNPlaybackPacing.Tick`, [VNPlaybackPacing.cs:28–45](../Assets/Scenes/Scripts/VNPlaybackPacing.cs#L28): on [:31–32](../Assets/Scenes/Scripts/VNPlaybackPacing.cs#L31), choices on screen turn Skip off and stop advancing. The buttons are at [SharedGameHUD.cs:247–248](../Assets/Scenes/Scripts/SharedGameHUD.cs#L247).
- **Dialogue log:** every line is recorded (`VNDialogueHistory.Add`, [VNDialogueHistory.cs:13](../Assets/Scenes/Scripts/VNDialogueHistory.cs#L13), called from [SharedGameHUD.cs:176](../Assets/Scenes/Scripts/SharedGameHUD.cs#L176)) and LOG shows it ([SharedGameHUD.cs:401](../Assets/Scenes/Scripts/SharedGameHUD.cs#L401)).
- **Name tag hides for narration:** `RefreshSpeakerTag`, [VNDialogueUI.cs:44](../Assets/Scenes/Scripts/VNDialogueUI.cs#L44).
- **Same look everywhere:** the dialogue box, choices and top bar are shared prefabs (`SharedGameHUD`, `ChoicePanel`, `VNEventCanvas` in `Assets/Scenes/Prefabs/`), so a fix applies to every VN scene.

---

## 4. Parallax (main menu and pause screens)

> "The mouse position is turned into a number from −1 to 1 across the screen, 0 being the centre. Each layer has its own movement amount and is moved by cursor × amount from where it rests. Layers that move more feel closer and layers that move less feel far away. That's the depth effect."

**Show:** the whole effect in three parts, [PauseParallax.cs](../Assets/Scripts/PauseParallax.cs)
```csharp
// 1. Cursor → -1..1 (ReadCursor, line 87; the maths on lines 103–105)
Mathf.Clamp((local.x - area.center.x) / (area.width * 0.5f), -1f, 1f)

// 2. Ease toward it, the same at any frame rate (LateUpdate, lines 60–66)
float blend = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
cursor = Vector2.Lerp(cursor, target, blend);

// 3. Move each layer by its own amount (Apply, lines 68–77)
layer.target.anchoredPosition = layer.rest + Vector2.Scale(cursor, movement);
```
Links: [ReadCursor :87](../Assets/Scripts/PauseParallax.cs#L87), [LateUpdate :60](../Assets/Scripts/PauseParallax.cs#L60), [Apply :68](../Assets/Scripts/PauseParallax.cs#L68).

**If they dig deeper:**
- **Why `1 − e^(−smoothing × dt)`:** a plain `Lerp(a, b, 0.1f)` every frame moves faster on a 144 fps PC than on a 30 fps one. This formula gives the same feel at any frame rate ([PauseParallax.cs:63](../Assets/Scripts/PauseParallax.cs#L63)).
- **Works while paused:** it uses `Time.unscaledDeltaTime`, because pausing a fight sets `Time.timeScale = 0` to stop it ([BattleUIController.cs](../Assets/Scripts/BattleUIController.cs), `OnPauseChanged`).
- **Each layer's amount:** `movement` ([PauseParallax.cs:22](../Assets/Scripts/PauseParallax.cs#L22)); `leftScale` moves it further when the cursor is on the left ([:24](../Assets/Scripts/PauseParallax.cs#L24), used on [:74](../Assets/Scripts/PauseParallax.cs#L74)). On the pause screen Team moves the most, Backpack the least.
- **Main menu version:** [MainMenuParallax.cs:78–98](../Assets/Scenes/Scripts/MainMenuParallax.cs#L78). Same smoothing ([:84](../Assets/Scenes/Scripts/MainMenuParallax.cs#L84)). The artwork also tilts 2° and rolls 0.2° with the cursor for a 3D feel ([:97–98](../Assets/Scenes/Scripts/MainMenuParallax.cs#L97)).
- **Performance:** once the cursor stops and everything has settled, it stops writing positions, so Unity doesn't redraw the UI for nothing ([MainMenuParallax.cs:88–89](../Assets/Scenes/Scripts/MainMenuParallax.cs#L88)).

---

## 5. The shop

> "Every map has one Shop node. When you enter it, the shop picks 4 to 6 different items using that node's seeded random numbers, so it always sells the same things, even if you reload. Prices come from the item data. You click a card to see what it does, then buy it if you have enough gold. The gold goes down, the item goes into the bag, and the card is stamped PURCHASED."

**Show:** picking the stock, [ShopStock.cs:10–26](../Assets/Scenes/Scripts/ShopStock.cs#L10)
```csharp
int count = System.Math.Min(rng.Next(min, max + 1), ids.Count);
// Partial Fisher-Yates: the first `count` entries end up a random selection.
for (int i = 0; i < count; i++)
{
    int swap = rng.Next(i, ids.Count);
    (ids[i], ids[swap]) = (ids[swap], ids[i]);
}
ids.RemoveRange(count, ids.Count - count);
```
…called with the node's seed, [ShopController.cs:94](../Assets/Scenes/Scripts/ShopController.cs#L94):
```csharp
stock = ShopStock.Pick(GameData.Items, session.NodeRandom(RunRandom.ShopSalt));
```
…and buying, [ShopController.cs:186–207](../Assets/Scenes/Scripts/ShopController.cs#L186):
```csharp
if (!ShopStock.CanAfford(session.gold, price)) return;
bought.Add(selected);
session.gold -= price;
session.AddItem(id);
```

**If they dig deeper:**
- **Why partial Fisher–Yates:** every item has an equal chance, no duplicates, and it only shuffles as many items as it needs.
- **Prices:** `price` in `items.json`; an item without one costs 15, so it's never free by mistake. `PriceOf` / `DefaultPrice`, [ShopStock.cs:31–33](../Assets/Scenes/Scripts/ShopStock.cs#L31).
- **Can't afford it:** PURCHASE turns grey "NOT ENOUGH COINS", [ShopController.cs:174](../Assets/Scenes/Scripts/ShopController.cs#L174).
- **Leaving:** EXIT finishes the stop even if nothing was bought, [ShopController.cs:213](../Assets/Scenes/Scripts/ShopController.cs#L213). Quitting through the pause menu instead counts as an unfinished stop, so those purchases are undone.
- **Testable:** `ShopStock` is plain C# with no Unity calls, so we tested it outside Unity: 5,000 random seeds, exactly one shop per map in columns 3–5, 4–6 different items.
- **One shop per map:** `PlaceShop`, [ChapterMap.cs:191](../Assets/Scenes/Scripts/ChapterMap.cs#L191).
- **Antley's hello** only on the first shop of a run: [ShopController.cs:112](../Assets/Scenes/Scripts/ShopController.cs#L112) and [:118](../Assets/Scenes/Scripts/ShopController.cs#L118) (`metAntley`, saved).

---

## 6. Moving data between scenes

> "Unity destroys every object when it loads a new scene. So the run lives in one object, `GameSession`, marked `DontDestroyOnLoad`, so it survives scene changes. There's only ever one (a singleton). Any scene gets it with `GameSession.GetOrCreate()`, reads the party, gold and bag, and writes changes back."

**Show:** the singleton, [GameSession.cs:119–124](../Assets/Scenes/Scripts/GameSession.cs#L119) and [:410–433](../Assets/Scenes/Scripts/GameSession.cs#L410)
```csharp
public static GameSession GetOrCreate()
{
    if (Instance == null)
        new GameObject("GameSession").AddComponent<GameSession>();
    return Instance;
}

void Awake()
{
    if (Instance != null && Instance != this) { Destroy(gameObject); return; }  // only ever one
    Instance = this;
    ...
    DontDestroyOnLoad(gameObject);   // survives scene changes
}
```

**If they dig deeper:**
- **What it holds:** gold, the party, the bag, buffs, chapter, the map, visited nodes, the seed and the node being played: the fields at the top of [GameSession.cs:15–39](../Assets/Scenes/Scripts/GameSession.cs#L15).
- **Why one object and not static variables:** it needs Unity's `Awake` to load a save, it shows in the Inspector for debugging, and ending a run is just destroying it (`AbandonRun`, [BattleFlowController.cs:155](../Assets/Scenes/Scripts/BattleFlowController.cs#L155)).
- **Fixed data vs run data:** what never changes (a hero's name and attack, an item's effect) is in JSON, loaded once and looked up by id in `GameData` ([GameData.cs:95–97](../Assets/Scenes/Scripts/GameData.cs#L95); loading via `Resources.Load<TextAsset>`, [:186](../Assets/Scenes/Scripts/GameData.cs#L186)). What changes during a run is in `GameSession`.
- **The battle hand-off:** at the start of a fight, the battle copies the lineup's HP/SP and the bag into its units (`LoadRunParty`, [BattleManager.Run.cs:51](../Assets/Scripts/BattleManager.Run.cs#L51); `LoadRunBag`, [:126](../Assets/Scripts/BattleManager.Run.cs#L126)). After a win it writes them back (`SaveRunParty`, [:193](../Assets/Scripts/BattleManager.Run.cs#L193)). That one link means the battle didn't have to know about the map.

---

## 7. Keeping track of each character

> "Each hero in the run has a small record, a `HeroState`: its id, HP, max HP, SP and max SP. The party is a list of those, in the order they joined. Fixed stats like name and attack stay in `characters.json`. So the save only stores what actually changes."

**Show:** the record, [RunParty.cs:8–12](../Assets/Scenes/Scripts/RunParty.cs#L8)
```csharp
public class HeroState
{
    public string id;
    public int hp, maxHp, sp, maxSp;
}
```
…who fights, [GameSession.cs:284–293](../Assets/Scenes/Scripts/GameSession.cs#L284):
```csharp
public List<HeroState> BattleLineup()
{
    var lineup = new List<HeroState>();
    foreach (HeroState hero in party)
    {
        if (lineup.Count >= BattleSlots) break;   // BattleSlots = 3
        if (hero != null) lineup.Add(hero);
    }
    return lineup;
}
```
…and writing back after a win, [BattleManager.Run.cs:203–206](../Assets/Scripts/BattleManager.Run.cs#L203):
```csharp
hero.maxHp = Mathf.Max(1, unit.maxHp);
hero.hp = unit.isDowned || unit.currentHp <= 0 ? 1 : Mathf.Min(unit.currentHp, hero.maxHp);  // downed → 1 HP
hero.maxSp = unit.maxSp;
hero.sp = Mathf.Clamp(unit.currentSp, 0, unit.maxSp);
```

**If they dig deeper:**
- **The Team page** reorders the party list, which changes who fights and in which slot. The save keeps the order.
- **HP and SP carry over** between stops; nothing refills by itself.
- **Recovering:** Rest heals HP **and** SP (Standard: 30% HP + 50% SP, free; Premium: 60 HP + all SP, 30 gold). `ApplyRecovery`, [RestController.cs:106](../Assets/Scenes/Scripts/RestController.cs#L106), using `HealPartyPercent` / `RestorePartySpPercent`, [GameSession.cs:309–319](../Assets/Scenes/Scripts/GameSession.cs#L309). The amounts are in `Assets/Data/rest.json`.
- **Buffs from events** ("Raven +30% ATK for 2 stages") are separate records (`RunBuff`, [RunParty.cs:19](../Assets/Scenes/Scripts/RunParty.cs#L19)) with a counter that goes down each time a stop finishes (`TickBuffs`, [GameSession.cs:356](../Assets/Scenes/Scripts/GameSession.cs#L356)).
- **Recruiting:** a run starts with Raven (`StartParty`, [GameSession.cs:403](../Assets/Scenes/Scripts/GameSession.cs#L403)). After each boss you pick a missing hero to join (`MissingHeroes`, [GameSession.cs:275](../Assets/Scenes/Scripts/GameSession.cs#L275); `AfterReward`, [LootController.cs:137](../Assets/Scenes/Scripts/LootController.cs#L137), hero added on [:156](../Assets/Scenes/Scripts/LootController.cs#L156)).

---

## 8. Saving and Continue

> "The game saves itself, so there's no Save button. After each finished stop and each won fight, `GameSession` turns the run into a plain data object and writes it as JSON to the player's save folder. Continue reads it back and rebuilds the run."

**Show:** writing the file safely, [SaveSystem.cs:50–72](../Assets/Scenes/Scripts/SaveSystem.cs#L50)
```csharp
saved = session.CheckpointCopy();
string temp = FilePath + ".tmp";
// Write to a temporary file first so a crash mid-write can't corrupt the existing save.
File.WriteAllText(temp, JsonUtility.ToJson(saved, true));
if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
else File.Move(temp, FilePath);
```
…and the rule that a stop in progress isn't saved, [GameSession.cs:73–95](../Assets/Scenes/Scripts/GameSession.cs#L73):
```csharp
// A stop that's in progress isn't saved: resume on the map before it. A won fight's reward is.
bool rewardWaiting = battleRewardPending && activeStageScene == "LootScene";
...
activeStageScene = rewardWaiting ? activeStageScene : null,
```

**If they dig deeper:**
- **What's saved:** the `RunSave` class, [SaveSystem.cs:11](../Assets/Scenes/Scripts/SaveSystem.cs#L11): seed, chapter, gold, party, bag, buffs, map, visited nodes.
- **Where:** `Application.persistentDataPath` ([SaveSystem.cs:46](../Assets/Scenes/Scripts/SaveSystem.cs#L46)); on Windows that's `AppData/LocalLow/...`.
- **When:** `CheckpointAndSave`, [GameSession.cs:67](../Assets/Scenes/Scripts/GameSession.cs#L67), called after each finished stop and won fight.
- **Loading:** `SaveSystem.Load`, [SaveSystem.cs:76](../Assets/Scenes/Scripts/SaveSystem.cs#L76), then `GameSession.Apply`, [GameSession.cs:98](../Assets/Scenes/Scripts/GameSession.cs#L98).
- **No save scumming:** a half-finished event or shop is never saved, and every roll is seeded, so quitting and reloading can't get a better result.
- **Losing keeps the save,** so Continue works as a retry from the last safe point.

---

## 9. Events

> "Events are written in a JSON file, not in code. Each event has intro lines, choices and results. A choice can cost gold or HP, need a certain hero, roll a chance, give items or buffs, or start a fight. The event for a node is picked by weight with that node's seed."

**Show:** the weighted, seeded pick, [ExploreController.cs:64–75](../Assets/Scenes/Scripts/ExploreController.cs#L64)
```csharp
long totalWeight = 0;
foreach (EncounterData encounter in encounters) totalWeight += encounter.weight;

// Seeded: the same run seed and node always pick the same event.
double roll = GameSession.GetOrCreate().NodeRandom(RunRandom.EventPickSalt).NextDouble() * totalWeight;
foreach (EncounterData encounter in encounters)
{
    roll -= encounter.weight;
    if (roll < 0) return encounter;
}
```

**If they dig deeper:**
- **Chance choices:** [ExploreController.cs:121](../Assets/Scenes/Scripts/ExploreController.cs#L121); the roll is seeded by node and choice (`ChanceRoll`, [:133](../Assets/Scenes/Scripts/ExploreController.cs#L133)).
- **Rewards and costs:** `ApplyResult`, [ExploreController.cs:266](../Assets/Scenes/Scripts/ExploreController.cs#L266); "X or Y" item rewards are seeded too ([:285](../Assets/Scenes/Scripts/ExploreController.cs#L285)).
- **Event fights** open the battle ([ExploreController.cs:170](../Assets/Scenes/Scripts/ExploreController.cs#L170)) and come back to the event for the result.
- **The data:** `Assets/Data/encounters.json` (ENC_01–ENC_10 from the team's doc), format in `EncounterData.cs`, explained for writers in `ENCOUNTER_CONTENT_GUIDE.md`.

---

## 10. The battle (Davin's part, but you may get asked)

> "It's turn-based, with a state machine: START, PLAYERTURN, ENEMYTURN, WON, LOST. On the player's turn you pick an action for the active hero: Attack, Special, Rest, Buff or an item. A fight has one to three enemies: you click one to target it, and on their turn each living enemy attacks the hero who just acted. Coroutines handle the timing, so animations, hits and pop-ups play in order."

**Show:** the states, [BattleManager.cs:10](../Assets/Scripts/BattleManager.cs#L10)
```csharp
public enum BattleState { START, PLAYERTURN, ENEMYTURN, WON, LOST }
```

**If they dig deeper:**
- **Numbers:**
  - Attack: 20 damage ([BattleManager.cs:391](../Assets/Scripts/BattleManager.cs#L391)).
  - Special: 45 damage for 20 SP ([:445](../Assets/Scripts/BattleManager.cs#L445), [:457](../Assets/Scripts/BattleManager.cs#L457)).
  - Rest (battle action): free, gives 15 HP and 30 SP ([:517](../Assets/Scripts/BattleManager.cs#L517)).
  - Crits: heroes 28%, enemies 15%, crits do ×1.5 ([:34–36](../Assets/Scripts/BattleManager.cs#L34)).
- **Player attack:** `PlayerAttack`, [BattleManager.cs:387](../Assets/Scripts/BattleManager.cs#L387). **Enemy turn:** `EnemyTurn`, [:807](../Assets/Scripts/BattleManager.cs#L807). **End of round** (effects count down): `FinishEnemyTurn`, [:931](../Assets/Scripts/BattleManager.cs#L931).
- **Several enemies:** `LoadEnemies` ([BattleManager.Enemies.cs:67](../Assets/Scripts/BattleManager.Enemies.cs#L67)) copies the scene's enemy object for the 2nd and 3rd. How many appear and how much stronger they get per chapter (+10%, +15%, +20%...) is worked out in `EnemyBalance` from `enemies.json`.
- **Status effects** are entries with a turn counter: the list is `StatusType` ([BattleManager.Effects.cs:12–30](../Assets/Scripts/BattleManager.Effects.cs#L12)), each one is a `StatusEffect` ([:32](../Assets/Scripts/BattleManager.Effects.cs#L32)), added by `AddStatus` ([:56](../Assets/Scripts/BattleManager.Effects.cs#L56)). Damage goes through `ModifyOutgoingDamage` ([:129](../Assets/Scripts/BattleManager.Effects.cs#L129)) and `ModifyIncomingDamage` ([:181](../Assets/Scripts/BattleManager.Effects.cs#L181)).
- **Game feel:** the boss winds up, lunges, holds and returns (`AttackMotion`, [BossAnimator.cs:116–128](../Assets/Scripts/BossAnimator.cs#L116)); heavy hits freeze the game for 0.06 s (hit-stop, [BattleAttackVFX.cs:35](../Assets/Scripts/BattleAttackVFX.cs#L35)).

---

## 11. Boss fights

> "The Boss node shows a short intro naming the chapter's boss, then opens the same battle scene with that boss loaded. Which boss guards which chapter, with its HP, attack and intro line, is in `enemies.json`. Chapter 1 is W.ASTES Unit, 2 is Sludge Core, 3 is Experiment 819, each with its own art and background. Beating it gives the boss reward: a new hero joins and the next chapter's map is generated."

**Show:** loading the chapter's boss, [BattleManager.Run.cs:95–101](../Assets/Scripts/BattleManager.Run.cs#L95). `LoadEnemies` then gives it its art, HP and attack, the same way as any other enemy.
```csharp
if (session.InBossStop)
{
    EnemyDef boss = GameData.ChapterBoss(session.chapter);
    ...
    LoadEnemies(new[] { boss }, session.chapter, 100f);
    return;
}
```

**If they dig deeper:**
- **The intro scene:** `BossController`, [BossController.cs:25](../Assets/Scenes/Scripts/BossController.cs#L25) (finds the boss) and [:41](../Assets/Scenes/Scripts/BossController.cs#L41) (opens the battle).
- **Which boss for which chapter:** `GameData.ChapterBoss`, [GameData.cs:107](../Assets/Scenes/Scripts/GameData.cs#L107).
- **One battle scene for every fight:** the stop stays marked "BossScene" during the fight (`InBossStop`, [GameSession.cs:43](../Assets/Scenes/Scripts/GameSession.cs#L43)). The battle sees that ([BattleManager.Run.cs:95](../Assets/Scripts/BattleManager.Run.cs#L95)), and the win gives the boss reward ([GameSession.cs:197–205](../Assets/Scenes/Scripts/GameSession.cs#L197)).
- **Difficulty follows the party:** chapter 1 you only have Raven (boss 140 HP), chapter 2 two heroes (240 HP), chapter 3 three heroes (360 HP).

---

## 12. Items

> "Items are defined in `items.json`: name, description, price and numbers for the effect. The bag is just a list of item ids in `GameSession`. The battle's Items menu groups them by id with a count, and using one removes it from the bag."

- **Grouping the bag:** `LoadRunBag`, [BattleManager.Run.cs:126](../Assets/Scripts/BattleManager.Run.cs#L126). Written back after a win: [:210–214](../Assets/Scripts/BattleManager.Run.cs#L210).
- **Adding an item:** `AddItem`, [GameSession.cs:333](../Assets/Scenes/Scripts/GameSession.cs#L333).
- **Icons** load by item id from `Resources/ItemIcons/<id>.png` (`GameData.ItemIcon`, [GameData.cs:124](../Assets/Scenes/Scripts/GameData.cs#L124)); missing ones show a dashed square.
- **Effects** (revive, shield, stun, lifesteal…) use the status effects from topic 10.

---

## 13. Music

> "One music player creates itself when the game starts and is never destroyed. When the scene changes, it looks the scene up in `music.json` to find its track. Same track: it keeps playing. Different track: it crossfades between two audio sources over 1.2 seconds. The volume follows the Settings slider."

**Show:** it creates itself, [MusicPlayer.cs:36–43](../Assets/Scenes/Scripts/MusicPlayer.cs#L36)
```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
static void Create()
{
    if (instance != null) return;
    var player = new GameObject("MusicPlayer");
    DontDestroyOnLoad(player);
    instance = player.AddComponent<MusicPlayer>();
}
```

**If they dig deeper:**
- **Scene change detected:** [MusicPlayer.cs:74](../Assets/Scenes/Scripts/MusicPlayer.cs#L74). **Track lookup:** `TryFindTrack`, [:100](../Assets/Scenes/Scripts/MusicPlayer.cs#L100). **Crossfade:** `Switch`, [:118](../Assets/Scenes/Scripts/MusicPlayer.cs#L118), with the fade on [:78](../Assets/Scenes/Scripts/MusicPlayer.cs#L78).
- **Volume** = Settings music volume × the file's volume, [MusicPlayer.cs:77](../Assets/Scenes/Scripts/MusicPlayer.cs#L77).
- **Boss intro and boss fight share a track**, so it doesn't restart when the fight starts (`MusicKey`, [:94](../Assets/Scenes/Scripts/MusicPlayer.cs#L94)).

---

## 14. How the UI screens were built

> "Most screens are built by editor scripts. A menu item under **Lazulite** creates the objects, positions and art from code, measured against the art team's Figma mockups. If the design changes, we change the numbers and rebuild instead of dragging things by hand. It's also safer with Git: two people editing the same Unity scene file get merge conflicts, but code merges cleanly."

**Show:** one of the menu items, e.g. [ShopSceneBuilder.cs:39](../Assets/Scenes/Scripts/Editor/ShopSceneBuilder.cs#L39)
```csharp
[MenuItem("Lazulite/Build Shop Scene")]
```

**Other menu items:**
- [PauseScreenBuilder.cs:54](../Assets/Scenes/Scripts/Editor/PauseScreenBuilder.cs#L54): Rebuild 16 Dec Screens (Pause, Team, Bag, Main Menu)
- [MapSceneBuilder.cs:27](../Assets/Scenes/Scripts/Editor/MapSceneBuilder.cs#L27): Build Map Scene
- [ArtFontSetup.cs:40](../Assets/Scenes/Scripts/Editor/ArtFontSetup.cs#L40): Apply Fonts
- [SettingsPageBuilder.cs:31](../Assets/Scenes/Scripts/Editor/SettingsPageBuilder.cs#L31): Build Settings Page
- [MainMenuSettingsBuilder.cs:16](../Assets/Scenes/Scripts/Editor/MainMenuSettingsBuilder.cs#L16): Add Settings Page to Main Menu
- [BattlePauseBuilder.cs:20](../Assets/Scenes/Scripts/Editor/BattlePauseBuilder.cs#L20): Use Shared Pause in Battle

The Settings page is one prefab used on both the pause screen and the main menu, so changing it once changes both. The pause screen is shared the same way: one prefab (`SharedGameHUD`) on the map, in events and in the battle.

---

## 15. Harder questions you might get

**"Why JSON files instead of ScriptableObjects?"**
Writers and designers can edit text files without opening Unity; changes are easy to see and merge in Git; Unity's `JsonUtility` is built in ([GameData.cs:184](../Assets/Scenes/Scripts/GameData.cs#L184)). The trade-off: a typo in an id is only found when the game runs, so the code logs a warning for unknown ids instead of crashing (e.g. [BattleManager.Run.cs:112](../Assets/Scripts/BattleManager.Run.cs#L112)).

**"Isn't a singleton bad practice?"**
It's global state, so it can get messy. We kept it under control: all run data is in one place, and stops only change through a few methods (`BeginNode`, `BeginStage`, `CompleteStage`, `RecordBattleVictory`; topic 0). For a game this size that's simpler than passing data between scenes another way.

**"What was the hardest part?"**
Pick what was true for you. Candidates:
- Letting the battle and the run share data without rewriting the battle: one link, `BattleFlowController`.
- Deciding when it's safe to save, so rewards can't be claimed twice ([GameSession.cs:76](../Assets/Scenes/Scripts/GameSession.cs#L76)).
- Making the map generator never draw crossing lines ([ChapterMap.cs:99](../Assets/Scenes/Scripts/ChapterMap.cs#L99)).

**"What would you add next?"**
- More normal enemies per chapter, with their own attack patterns.
- Artifacts: passive bonuses for the whole run.
- A Game Over screen.
- The real story writing for events and boss intros.
- More music.

**"What was your role?" / "How did you split the work?"**
> "I was the main programmer and the one who put the game together in Unity. Davin built the battle scene, and the art team made the art in Figma. Everything around the battle is mine: the map, the visual-novel scenes, the menus, the run data, saving, the shop, events, items and the party. I also connected Davin's battle to the run and added hit effects to it."

- **Yours (git name `neku`):**
  - **Scenes:** every scene except BattleScene: main menu, map, the two exploration scenes, Rest, Loot, Boss intro and Shop, plus the loading screen and shared HUD that run on top of them.
  - **Run systems:** the map generator, run data and seeds, saving, party and items, the shop, events (data from the team's encounter doc), music.
  - **Screens:** pause, Team, Bag and Settings, plus 11 of the 14 tools under the **Lazulite** menu, which build these from the Figma mockups (Davin wrote the other 3, for the battle). The battle uses your pause screen too.
  - **Battle connection:** `BattleFlowController` and `BattleManager.Run.cs` give the battle the run's party, enemy and boss, and report the result back; `BattleManager.Effects.cs` and `BattleAttackVFX.cs` add hit feel and effects.
- **Davin:** the battle itself: turns, actions, battle UI, animation, sound and comic effects (`BattleManager`, `BattleUIController`, `BossAnimator`, `BattleComicVFX` and the rest of `Assets/Scripts/`).
- **Art team:** characters, backgrounds and UI art, designed in Figma.
- **Evidence if asked:** 10 of the 12 commits are yours, and Git counts about two-thirds of the game's C# (about 10,000 of 14,900 lines) as yours. Davin's branch `battle` was merged into `main` on 10 December. `TEAM_TODO.md` is the shared task list.

**"Did you use AI tools?"**
Answer honestly about how you used them. What lecturers usually check is that you understand the code and can explain it, which is what this sheet is for: open the script and walk through it.
