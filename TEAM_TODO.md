# Lazulite – To-do checklist (10 December 2026)

What's left to build, in priority order. Story/dialogue content, character/enemy data and item data are written separately and aren't listed here, except where code has to read them.

## How the game flows now (read first)

```
Main Menu → New Game → MapScene ──click a node──► node scene ──finished──► back to MapScene
                                    Fight → BattleScene      (the real battle: BattleManager)
                                    Event → ExploreScene     (VN event from encounters.json)
                                    Rest  → RestScene
                                    Loot  → LootScene
                                    Boss  → BossScene        (placeholder: "Win boss (test)")
                       won Fight/Boss → LootScene (battle reward) → back to MapScene
                       Boss reward claimed → next chapter, new map
```

- **`GameSession`** (`Assets/Scenes/Scripts/GameSession.cs`) is the run's memory and survives scene changes. It holds gold, `characterIds`, `itemIds`, chapter, the map, the run seed and which node is active.
- **A node scene must:** call `GameSession.GetOrCreate().BeginStage("<SceneName>")` in `Start`. When it ends, call `CompleteStage(...)` (or `RecordBattleVictory()` for fights) and load `GameSession.MapScene`.
- **The battle hook** is `Assets/Scenes/Scripts/BattleFlowController.cs`. `BattleManager` adds it to itself at Start:
  - `WinBattle()` records the win and opens the Loot reward (called by the win screen's Next Stage button).
  - `AbandonRun()` ends the run and returns to the main menu (called by every "Main Menu" button, including after a defeat).
  - `ReturnWithoutVictory()` cancels the node and goes back to the map (not used by any button yet).
- **Seeded randomness:** use `GameSession.GetOrCreate().NodeRandom(salt)` instead of `UnityEngine.Random` for anything that should stay the same if the player reloads.
- **More detail:** `PROJECT_PROGRESS.md`, and the map generator explained line by line in `Docs/MapGeneration/`.

---

## 1. Connect the real battle to the game ⭐ highest priority

The real battle (scripts in `Assets/Scripts/`) is now `Assets/Scenes/BattleScene.unity` and the map's **Fight** nodes open it.

- [x] **Real battle scene.** The old placeholder BattleScene was deleted. `BattleScene_Work` was renamed to `BattleScene` (same GUID) and is in the build list. `BattleUISetup` now targets the new name.
- [x] **On victory:** the win screen's Next Stage button calls `BattleFlowController.WinBattle()`. That records the win, then opens the Loot reward, then returns to the map. In a run the button always shows; the old "next boss in this scene" logic only runs when there's no run.
- [x] **Main Menu buttons** (win, lose and pause screens) end the run and load MainMenuScene.
- [x] **`BeginStage`** is called at the start of the battle (via `BattleFlowController`). Playing BattleScene directly in the editor still works as a free test fight.
- [ ] **On defeat:** the lose screen currently offers Restart or Main Menu. Replace it with a proper Game Over screen (see section 3).
- [ ] **Decide on the Restart button** (lose screen and pause screen). In a roguelite, retrying a lost fight for free undoes the risk. Remove it, or make it cost something.
- [ ] **Rename "Next Stage"** on the win screen to something like "Continue" / "Claim Reward". It now leads to the reward, not to another boss.
- [ ] **Boss nodes:** replace `BossScene`'s test button with the battle scene. Choose the boss from the chapter (e.g. chapter 1 → `BossType` X) using `BossAnimator.ApplyBossPreset(...)`.
- [ ] **Normal Fight nodes:** the battle is currently party vs. one boss. Decide what a normal fight is (regular enemies, a weaker boss preset, a mini-boss), then add enemy setups for it.
- [ ] *(Optional)* Use `NodeRandom` for crits and enemy choices so reloading a fight doesn't reroll it.

### 1b. Lecturer feedback on the battle (10 December)

- [x] **The boss jumped backwards when it attacked** (fixed 10 Dec). The attack frames had the body drawn 35–90 px right of the idle pose. `Experiment819/AttackLaser_0–4.png` and `WastesUnit/Attack1_0.png` were re-padded with transparent space on the right so their feet sit where Idle's feet are; the art itself is unchanged. SludgeCore was only off by ±20 px and was left alone. **New attack frames need the same treatment:** keep the feet at the same x as `Idle_0`.
- [x] **Attack felt clunky** (improved 10 Dec):
  - Experiment 819's attack clip now holds the wind-up frame and then the beam: 0.8 s instead of 0.5 s. `BattleUISetup` builds it the same way, so a rebuild keeps it.
  - `BossAnimator` adds a code-driven lean back, a lunge toward the party, a hold and a smooth return. Tune it under **Attack motion** on the boss.
- [x] **Attack effects** (added 10 Dec): new `Assets/Scripts/BattleAttackVFX.cs`, which `BattleManager` adds automatically.
  - Party attack: slash streak, impact flash, shockwave ring and sparks on the boss.
  - Special: charge-up glow on the attacker, then a double slash and a big impact.
  - Boss attack: red impact on the party member that gets hit.
  - Crits, finishers and downs: a 0.06 s hit-stop.

  The sprites are generated in code for now; assign real VFX art in its Slash/Glow/Ring slots when available.
- [x] **Win flow** (10 Dec): in a run there's no win screen at all. As soon as the enemy is beaten the game goes back to 1x speed and fades in a tinted black screen reading "FIGHT CLEARED:" plus the enemy's name, holds 3 s, then fades to black and opens the reward dialogue (LootScene). Timings and colours are on `BattleFlowController` (added to the BattleManager object at runtime).
- [x] **Pause menu over choices** (10 Dec): the HUD now moves itself above the dialogue and choices at start, and the pause screen blocks clicks underneath. The "No party members yet" text on the pause screen is gone.
- [x] **Save system** (10 Dec): pause → **SAVE** writes one save slot (`SaveSystem.cs`, JSON in `Application.persistentDataPath`). Main menu **CONTINUE** is enabled when a save exists. Saves resume from the last safe point: the map before the current stop, or a won fight's reward. The map now has the pause menu too (Esc / P), so you can save there. Decided: a defeat keeps the save, so Continue works as a retry from the last save.
- [x] **Battle pause cursor-follow** (10 Dec): `PauseParallax.cs` makes the pause screen layers follow the cursor, like the main menu. "PAUSE" moves most; the buttons and the black slash a little; the blue city barely. The slash was split out of `PausedBG.png` into `PausedBar.png` + `PausedBG_NoBar.png` so it can move on its own. Tune the amounts at the top of `PauseParallax.cs`.
- [ ] **Check the feel in Play mode** and tune `BattleAttackVFX` (colours, size, hit point, hit-stop) and the boss **Attack motion** values to taste.
- [ ] **No music yet** (planned). See *Audio* in section 3: battle and boss tracks should use `GameSettings.MusicVolume`.

## 2. Shared party & item data (battle ↔ run)

Right now the run and the battle each keep their own data.

- [ ] **Party stats:** add party data to `GameSession` (per character: HP, max HP, SP, max SP, attack, downed). Today it only stores `characterIds` (strings). The battle should load units from it at the start and write HP/SP back at the end, so damage carries over between fights.
- [ ] **Item database:** make one place that turns an item id (e.g. `"hp_potion"`) into an `Item` (`Assets/Scripts/Item.cs` already has `itemId`). Event and Loot rewards add ids to `GameSession.itemIds`.
- [ ] **Battle items from the bag:** the battle uses hard-coded `healthPotion`/`spElixir`/`atkBooster` (`BattleManager.OnItemMenuButton`). Show the run's bag instead, and remove items from `GameSession.itemIds` when they're used.
- [ ] **Rest heals the party:** `RestController` should restore HP using the new party data.
- [ ] **Pause screen and Party/Bag panel:** the HP/SP bars in the pause screen's party slots are placeholders, and Party/Bag only lists ids. Show real names, HP/SP and item names (`Assets/Scenes/Scripts/SharedGameHUD.cs`).

## 3. Missing systems

- [ ] **Game Over screen:** shown when the party loses. It should offer Return to Main Menu (and maybe a run summary: chapter, seed, gold).
- [ ] **Audio:**
  - Make `BattleSFXController`'s AudioSource use `GameSettings.SfxVolume`. Listen to `GameSettings.VolumeChanged` so the Settings slider works live.
  - Add a music player (title, map, battle, boss) that uses `GameSettings.MusicVolume`. Master volume already works.
- [ ] **Save / Continue:**
  - Save to disk: `runSeed`, chapter, the map's visited node ids and current node, gold, items and party stats. The seed rebuilds the map, so the map itself doesn't need saving.
  - Turn on the pause screen's Save square and the main menu's Continue button.
- [ ] **Main menu:** turn on Settings (reuse `Assets/Scenes/Prefabs/SettingsPage.prefab`) and Credits.
- [ ] **Map screen extras:**
  - Pause/Settings/Party on the map (the shared HUD only lives in the VN scenes right now).
  - Hidden "?" nodes (planned, not built).
- [ ] **Shop:** decide whether there is one. If yes, it becomes a new node type in `ChapterMap.cs` with its own scene, and it needs item prices (`Item.price` exists).

## 4. Make content data-driven

- [ ] **Data-driven Rest, Loot and Boss text:** these lines are fixed in the scenes/JSON. Make them random pools like `encounters.json`, picked with `NodeRandom`.
- [ ] **Split `loot.json`:** make a **Loot node** pool and a **battle reward** pool. Both currently read the same file.

## 5. Art still missing (art team)

- [ ] The dark **CLEARED** map tile. `Assets/Scenes/Assets/UI/Map/tileCleared.png` is a stand-in; overwrite it with the same name.
- [ ] Exit/Resume icons on the pause screen, party portraits, the CitySplash art.

## 6. Housekeeping

- [ ] Play-test the full loop: New Game → map → every node type → boss → chapter 2 → defeat.
- [ ] Delete the one-off editor scripts once nobody needs them:
  - `Assets/Scenes/Scripts/Editor/` (ChoicePanelPrefabBuilder, SharedHudRebuilder, SettingsPageBuilder, MapSceneBuilder, MapArtApplier)
  - `Assets/Scripts/Editor/BattleUISetup.cs`, if the battle UI is final
- [ ] `ExplorationScene` / `ExplorationUI.cs` (the old hub) are unused now. Delete them, or keep them only for testing.
- [ ] Git: commit small and often. Pull before starting work, and push when done.
