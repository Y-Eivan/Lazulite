# Lazulite – To-do checklist (updated 10 December 2026)

What's left, in priority order. Sections 1–4 are code; section 5 is the game's content (enemies, characters, artifacts, story, events, music); sections 6–7 are art and housekeeping.

## How the game flows now (read first)

```
Main Menu ─ New Game / Continue ─► MapScene ──click a node──► node scene ──finished──► back to MapScene
                                     Fight → BattleScene      (real battle: BattleManager)
                                     Event → ExploreScene     (VN event from Assets/Data/encounters.json)
                                     Rest  → RestScene        (Assets/Data/rest.json)
                                     Loot  → LootScene        (Assets/Data/loot.json)
                                     Boss  → BossScene        (placeholder: "Win boss (test)")
                        won Fight → "FIGHT CLEARED:" screen → LootScene (reward) → back to MapScene
                        Boss reward claimed → next chapter, new map
```

- **`GameSession`** (`Assets/Scenes/Scripts/GameSession.cs`) is the run's memory and survives scene changes. It holds gold, `characterIds`, `itemIds`, chapter, the map, the run seed and which node is active.
- **A node scene must:** call `GameSession.GetOrCreate().BeginStage("<SceneName>")` in `Start`. When it ends, call `CompleteStage(...)` (or `RecordBattleVictory()` for fights) and load `GameSession.MapScene`.
- **The battle hook** is `Assets/Scenes/Scripts/BattleFlowController.cs`. `BattleManager` adds it at Start:
  - `WinBattle(name, font)`: records the win, shows the FIGHT CLEARED screen, then opens the reward.
  - `AbandonRun()`: returns to the main menu (lose screen, battle pause "Main Menu").
- **Saving** (`Assets/Scenes/Scripts/SaveSystem.cs`): pause → SAVE (map and dialogue scenes, Esc / P). It saves the last safe point: on the map before the current stop, or at a won fight's reward. Main menu → CONTINUE loads it. A defeat keeps the save, so Continue works as a retry. **New data that should survive a reload (party stats, artifacts…) must be added to `RunSave` and to `GameSession.Snapshot()/Apply()`.**
- **Seeded randomness:** use `GameSession.GetOrCreate().NodeRandom(salt)` instead of `UnityEngine.Random` for anything that should stay the same on reload.
- **More detail:** `PROJECT_PROGRESS.md`, and the map generator explained line by line in `Docs/MapGeneration/`.
- **Unity tip:** Preferences → General → Script Changes While Playing → **Recompile After Finished Playing**. Otherwise pulling or editing scripts during Play mode breaks the buttons until you restart Play.

---

## Done on 10 December ✅

- [x] Real battle connected: Fight nodes open `BattleScene`. The old placeholder was deleted.
- [x] Lecturer feedback:
  - the boss no longer jumps back when attacking (attack frames re-aligned)
  - smoother attack: wind-up, lunge, hold, return
  - attack VFX: slash, impact, sparks, hit-stop (`BattleAttackVFX.cs`)
- [x] Win flow: no win screen in a run. The game goes back to 1x, shows "FIGHT CLEARED:" + the enemy name for 3 s, then the reward dialogue.
- [x] Pause screen draws above dialogue choices; "No party members yet" removed.
- [x] Save / Continue (one slot).
- [x] Pause menu on the map.
- [x] Battle pause screen follows the cursor (`PauseParallax.cs`).

## 1. Battle ⭐ highest priority

- [ ] **Check the feel in Play mode.** Tune `BattleAttackVFX` (colours, size, hit point, hit-stop), the boss's **Attack motion** values and the `PauseParallax` amounts.
- [ ] **Boss nodes:** replace `BossScene`'s test button with the real battle. Choose the boss from the chapter (e.g. chapter 1 → `BossType.WastesUnit`) with `BossAnimator.ApplyBossPreset(...)`.
- [ ] **Normal Fight nodes:** today every fight is the party vs. one boss (Experiment 819). Normal fights need regular enemies. The battle code supports **one** enemy; add support for 2–3 enemies, or decide fights stay 1-vs-party.
- [ ] **Pick the enemy per fight from the run:** chapter + `NodeRandom`, so the same seed gives the same fights. The name shown on "FIGHT CLEARED:" comes from the enemy's `unitName`.
- [ ] **On defeat:** replace the lose screen (Restart / Main Menu) with a proper Game Over screen (section 3).
- [ ] **Decide on Restart** (lose and battle pause screens). A free retry undoes a roguelite's risk. Remove it, or make it cost something.
- [ ] *(Optional)* Use `NodeRandom` for crits and enemy AI so reloading doesn't reroll a fight.
- [ ] New boss attack frames: keep the feet at the same x as the boss's `Idle_0`, or the boss will look like it jumps.

## 2. Shared party & item data (battle ↔ run)

Right now the run and the battle each keep their own data.

- [ ] **Party stats in the run:** add per-character data to `GameSession` (HP, max HP, SP, max SP, attack, downed) and to the save. Today it only stores `characterIds`. The battle should load its units from it and write HP/SP back afterwards, so damage carries over between fights.
- [ ] **Item database:** one place that turns an item id (e.g. `"hp_potion"`) into an `Item` (`Assets/Scripts/Item.cs` has `itemId`). Event and Loot rewards add ids to `GameSession.itemIds`.
- [ ] **Battle items from the bag:** the battle uses hard-coded `healthPotion` / `spElixir` / `atkBooster` (`BattleManager.OnItemMenuButton`). Show the run's bag instead and remove items when they're used.
- [ ] **Rest heals the party** using the new party data (`RestController`).
- [ ] **Pause screen party slots and Party/Bag panel:** show real names, portraits, HP/SP and item names (`SharedGameHUD.cs`). The bars are placeholders.

## 3. Missing systems

- [ ] **Game Over screen** when the party loses: Return to Main Menu, maybe a run summary (chapter, seed, gold).
- [ ] **Music player:** one persistent object that plays a track per scene (title, map, event, battle, boss, game over). It crossfades between tracks and uses `GameSettings.MusicVolume`.
- [ ] **SFX volume:** make `BattleSFXController`'s AudioSource use `GameSettings.SfxVolume` and listen to `GameSettings.VolumeChanged` so the Settings slider works live.
- [ ] **Artifacts system** (passive bonuses for the whole run, like relics):
  - an artifact database (id, name, description, icon, effect)
  - stored in `GameSession` + the save
  - effects hooked into battle (e.g. +attack, heal after a fight, more crit)
  - shown in Party/Bag
  - The Loot choice "Artifact (Placeholder)" should give a real one.
- [ ] **Recruiting heroes:** the Loot choice "Hero (Placeholder)" should add a character to the party (up to the battle's 3 slots, or let the player choose who fights).
- [ ] **Main menu:** turn on Settings (reuse `Assets/Scenes/Prefabs/SettingsPage.prefab`) and Credits.
- [ ] **Map extras:** hidden "?" nodes (planned, not built). Maybe an on-screen pause button (today only Esc / P).
- [ ] **Shop** (decide): if yes, it's a new node type in `ChapterMap.cs` with its own scene and item prices (`Item.price` exists).

## 4. Make content data-driven

So writers and designers can add content without touching code.

- [ ] **Rest, Loot and Boss text as random pools** like `encounters.json`, picked with `NodeRandom`.
- [ ] **Split `loot.json`** into a **Loot node** pool and a **battle reward** pool (both read the same file now).
- [ ] **Enemy data file** (JSON or ScriptableObjects): name, HP, attack, sprites/animator, which chapters it appears in, boss or normal.
- [ ] **Character data file:** name, stats, special move, portrait, animator.
- [ ] **Event conditions:** let events require or exclude things (chapter, a party member, an item or artifact, a story flag), so the story can branch.

## 5. Content to make 🎨✍️🎵 (writers, designers, art, audio)

The systems work, but there's almost no variety yet. Right now there's **1 event**, **1 loot table**, **1 rest text**, **3 bosses** (only Experiment 819 is used), **4 party characters** (Raven, Yves, Nero, Lumi; 3 fight at once) and **no music**.

### Story
- [ ] **Main story outline:** what happens per chapter, and how the run starts and ends.
- [ ] **Opening scene** after New Game (before the first map) and an **ending** after the last boss.
- [ ] **Chapter intro / outro** dialogue, played before chapter 1, 2, 3… and after each boss.
- [ ] **Character backstories and lines:** each party member's personality, plus lines for events and for joining the party.

### Events (`Assets/Data/encounters.json`)
- [ ] **At least 10–15 events per chapter** so runs don't repeat. Mix good, risky (chance rolls) and story events.
- [ ] Events that give or cost gold, items, artifacts, HP, or a hero.
- [ ] Chapter-specific events (needs "Event conditions" in section 4).

### Enemies
- [ ] **Normal enemies:** 3–5 per chapter, each with a name, stats, an attack pattern and idle/attack/hurt/die animations.
- [ ] **Bosses per chapter:** assign Experiment 819, Sludge Core and Wastes Unit to chapters, and add more if there are more chapters.
- [ ] **Variety in fights:** different attacks (single target, hit everyone, buffs/debuffs) so fights don't all play the same.

### Characters
- [ ] **Balance the 4 heroes** so each plays differently (stats, special move).
- [ ] **Recruitable heroes:** decide who can join, when, and how (Loot reward, event, story).
- [ ] Portraits and pause-screen art for each hero.

### Artifacts & items
- [ ] **Artifact list:** 15–20+ artifacts with names, icons and effects (common / rare / boss rewards).
- [ ] **Item list:** consumables (heal, SP, buffs) with names, icons, prices and effects.
- [ ] Loot tables: which items and artifacts can drop where.

### Music & sound
- [ ] **Music tracks:** title, map, event/dialogue, rest, battle, boss, game over and victory (*lecturer feedback: no music yet*).
- [ ] **SFX:** UI clicks, map node select, dialogue advance, pickups, and per-enemy attack sounds. The battle has basic SFX already in `Assets/Audio/SFX/`.

## 6. Art still missing (art team)

- [ ] The dark **CLEARED** map tile. `Assets/Scenes/Assets/UI/Map/tileCleared.png` is a stand-in; overwrite it with the same name.
- [ ] Exit/Resume icons on the VN pause screen, party portraits, the CitySplash art.
- [ ] Real attack VFX sprites, optional. `BattleAttackVFX` has Slash / Glow / Ring slots; it draws simple shapes in code until then.
- [ ] Sprites and animations for new enemies and any new heroes (section 5).
- [ ] Artifact and item icons.

## 7. Housekeeping

- [ ] Play-test the full loop: New Game → map → every node type → boss → chapter 2 → defeat → Continue.
- [ ] Delete the one-off editor scripts once nobody needs them:
  - `Assets/Scenes/Scripts/Editor/` (ChoicePanelPrefabBuilder, SharedHudRebuilder, SettingsPageBuilder, MapSceneBuilder, MapArtApplier)
  - `Assets/Scripts/Editor/BattleUISetup.cs`, if the battle UI is final
- [ ] `ExplorationScene` / `ExplorationUI.cs` (the old hub) are unused. Delete them, or keep them only for testing.
- [ ] Git: pull before starting work, commit small and often, push when done.
