# Lazulite – To-do checklist (updated 17 December 2026)

What's left, in priority order. Sections 1–4 are code; section 5 is the game's content (enemies, characters, artifacts, story, events, music); sections 6–7 are art and housekeeping.

## Next up (agreed 16 December 2026)

1. [x] **Shop node (17 Dec):** one SHOP node per map, in columns 3–5. It opens `ShopScene` (**Lazulite → Build Shop Scene**), built from the mockup: 4–6 random items to buy with gold, the bag along the bottom, and Antley's hello on the first shop of a run. Prices are `price` in `items.json`. Details in `PROJECT_PROGRESS.md`.
   - [ ] Antley's art (a portrait for the hello) and the shop tutorial from the story doc.
   - [ ] Icons for the 5 items that have none yet (Necro Potion, Rage Potion, Protein Powder, Broken Shield, Vampire Syringe). The shop and the bag show a dashed square for them.
2. [x] **Dialogue choices:** long choice text spilled out of the blue shape. The text box now sits inside the shape and shrinks to two lines (17 Dec). Choices, dialogue, item descriptions and tips are now Montserrat; every label is Novecento Bold (**Lazulite → Apply Fonts**).
3. **Team page**
   - [x] Tall art in the 1/2/3 slots (17 Dec): `Heroes/hero_<id>_tall.png`, head to belt as in the mockup. The slots no longer show name and HP/SP text (the mockup has none; HP/SP is on the pause screen's cards). Now the new splash art with city backgrounds, with parallax, hover and swap movement (22 Dec).
   - [ ] Mark the slot being picked with an arrow pointing down instead of the bright blue outline (`Map/youAreHereArrow.png` may fit).
4. [x] **Music player:** `MusicPlayer` keeps one track going across scenes and crossfades when the scene's track changes, at the Music volume setting. Scene → track is `Assets/Resources/GameData/music.json`; tracks are in `Assets/Resources/Music/`. Now: title theme on the menu, map, events, rest and loot; `music_boss_02` in fights; `music_boss_03` in boss fights.
   - [ ] Still needs tracks (art/music team): map, events, rest, normal battle, game over, victory, and a chapter 1 boss theme. A new track is a file in `Resources/Music` plus a line in `music.json`.

## How the game flows now (read first)

```
Main Menu ─ New Game / Continue ─► MapScene ──click a node──► node scene ──finished──► back to MapScene
                                     Fight → BattleScene      (real battle: BattleManager)
                                     Event → ExploreScene     (VN event from Assets/Data/encounters.json)
                                     Rest  → RestScene        (Assets/Data/rest.json)
                                     Loot  → LootScene        (Assets/Data/loot.json)
                                     Shop  → ShopScene        (one per map; prices in items.json)
                                     Boss  → BossScene        (boss intro) → BattleScene (the chapter's boss)
                        won Fight → "FIGHT CLEARED:" screen → LootScene (reward) → back to MapScene
                        Boss reward claimed → next chapter, new map
```

- **`GameSession`** (`Assets/Scenes/Scripts/GameSession.cs`) is the run's memory and survives scene changes. It holds gold, the `party` (each hero's HP/SP), `itemIds` (the bag), `buffs`, chapter, the map, the run seed and which node is active. Heroes, items and enemies are defined in `Assets/Resources/GameData/*.json` and looked up with `GameData`.
- **A node scene must:** call `GameSession.GetOrCreate().BeginStage("<SceneName>")` in `Start`. When it ends, call `CompleteStage(...)` (or `RecordBattleVictory()` for fights) and load `GameSession.MapScene`.
- **The battle hook** is `Assets/Scenes/Scripts/BattleFlowController.cs`. `BattleManager` adds it at Start:
  - `WinBattle(name, font)`: records the win, shows the FIGHT CLEARED screen, then opens the reward.
  - `AbandonRun()`: returns to the main menu (lose screen "Main Menu").
- **Pause in the battle (17 Dec):** the battle uses the shared pause screen (`SharedGameHUD`, added by **Lazulite → Use Shared Pause in Battle**). `BattleUIController` implements `SharedGameHUD.IFightPause`: it stops time while paused, blocks pausing over the win/lose screens and gives the pause screen the fight's live HP/SP and bag. Don't add a second pause screen to the battle.
- **Saving** (`Assets/Scenes/Scripts/SaveSystem.cs`): automatic, no Save button. `GameSession` writes the save after each finished stage and each won fight. It saves the last safe point: on the map before the current stop, or at a won fight's reward. Main menu → CONTINUE loads it. A defeat keeps the save, so Continue works as a retry. **New data that should survive a reload (artifacts…) must be added to `RunSave` and to `GameSession.Snapshot()/Apply()`.**
- **Seeded randomness:** use `GameSession.GetOrCreate().NodeRandom(salt)` instead of `UnityEngine.Random` for anything that should stay the same on reload.
- **More detail:** `PROJECT_PROGRESS.md`, and the map generator explained line by line in `Docs/MapGeneration/`.
- **Unity tip:** Preferences → General → Script Changes While Playing → **Recompile After Finished Playing**. Otherwise pulling or editing scripts during Play mode breaks the buttons until you restart Play.

---

## Done on 16 December ✅ (details in `PROJECT_PROGRESS.md`; needs a Play-mode test)

- [x] **Heroes:** a run starts with Raven. Each boss reward lets you pick 1 missing hero to join. Up to 3 fight. Heroes reset every run.
- [x] **Party HP/SP carries over between stops**, and is saved. Battles load it and write it back after a win.
- [x] **Item list:** the 15 items from the doc, plus Protein Powder, in `Assets/Resources/GameData/items.json`. The battle's Items menu shows the run's bag, and every item works.
- [x] **Turn effects in battle:** stun, bleed, damage up/down, shields, can't act, revive/Undead, deflect, lifesteal (`BattleManager.Effects.cs`).
- [x] **The 10 events (ENC_01–ENC_10)** are in `encounters.json`, including hero-only choices, costs, "X or Y" rewards, buffs that last a number of stages, and fights started by events.
- [x] Rest heals the party. The pause screen shows real names and HP/SP bars. Party/Bag lists heroes, bonuses and item names.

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
- [x] Battle uses the same pause screen as the map and events; the old battle pause with Restart is deleted (17 Dec).

## 1. Battle ⭐ highest priority

- [ ] **Check the feel in Play mode.** Tune `BattleAttackVFX` (colours, size, hit point, hit-stop), the boss's **Attack motion** values and the `PauseParallax` amounts.
- [x] **Boss nodes (17 Dec):** `BossScene` shows the boss's intro, then the real battle against the chapter's boss: chapter 1 W.ASTES Unit, 2 Sludge Core, 3 Experiment 819, each with its own background. Bosses, stats and intros are in `enemies.json` (`chapter`, `bossType`, `intro`).
  - [ ] Check in Play mode that Sludge Core and W.ASTES stand in the right spot and don't jump when attacking.
  - [ ] Tune the boss HP/attack after play-testing (now 140/15, 240/18, 360/22).
- [ ] **Normal Fight nodes:** since 20 Dec, map Fight nodes fight regular enemies (Loader Bot, 2x Lazer Drone, Tzer Crab or Toxic Slime, from `mapFights` in `enemies.json`), each with its own sprite. The battle code still supports **one** enemy; add support for 2–3 enemies, or decide fights stay 1-vs-party. 2-enemy fights (2x Lazer Drone, Loader Bot + Lazer Drone) are combined into one stand-in with the first enemy's sprite and the total HP (`BattleManager.LoadEnemyGroup`). Item effects that say "all enemies" (War Potion, Devil's Lottery) are ready for more than one.
- [ ] **Character selection screen:** pick 3 of the 4 heroes. It should set the lineup that `GameSession.BattleLineup()` returns (today: the first 3 heroes in join order).
- [x] **Pick the enemy per fight from the run (20 Dec):** `NodeRandom` picks a `mapFights` group, so the same seed gives the same fights. The name shown on "FIGHT CLEARED:" comes from the enemy's `unitName`.
  - [ ] *(Optional)* Per-chapter enemy lists: today every chapter draws from the same 4 groups.
- [ ] **On defeat:** replace the lose screen (Restart / Main Menu) with a proper Game Over screen (section 3).
- [ ] **Decide on Restart** (lose screen; it's gone from the pause screen since 17 Dec). A free retry undoes a roguelite's risk. Remove it, or make it cost something.
- [ ] *(Optional)* Use `NodeRandom` for crits and enemy AI so reloading doesn't reroll a fight.
- [ ] New boss attack frames: keep the feet at the same x as the boss's `Idle_0`, or the boss will look like it jumps.

## 2. Shared party & item data (battle ↔ run)

- [x] Party stats in the run and the save (`GameSession.party`); the battle loads and writes them back.
- [x] Item database (`items.json` + `GameData.cs`); event rewards add ids to `GameSession.itemIds`.
- [x] Battle items come from the bag and are used up.
- [x] Rest heals the party.
- [ ] **Pause screen party portraits:** the names and HP/SP bars are real now. The portrait and card art is waiting on the art team (section 6).
- [ ] **Decide the item-doc gaps** listed under "My calls" in `PROJECT_PROGRESS.md` (16 Dec). Examples: Protein Powder's effect, Eastern Blade's duration. (Vampire Syringe: decided 22 Dec, 50%.)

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
- [x] **Recruiting heroes:** decided and built. A run starts with Raven, and each boss adds one hero. The Loot "Hero (Placeholder)" choice was removed.
- [x] **Main menu Settings (17 Dec):** opens the pause screen's Settings page (**Lazulite → Add Settings Page to Main Menu**).
- [ ] **Main menu Credits:** the UI is still being made (22 Dec). The button stays greyed out until then.
- [x] **Rest refills SP (17 Dec):** Standard +50% SP, Premium full SP (`spRecovery` in `rest.json`).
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

The systems work, but there's almost no variety yet. Right now there are **10 events**, **16 items**, **1 loot table**, **1 rest text**, **3 bosses** (one per chapter; Experiment 819 also stands in for every normal fight), **4 party characters** (Raven, Yves, Nero, Lumi; 3 fight at once) and **3 music tracks** (title, 2 boss themes).

### Story
- [ ] **Main story outline:** what happens per chapter, and how the run starts and ends.
- [ ] **Opening scene** after New Game (before the first map) and an **ending** after the last boss.
- [ ] **Chapter intro / outro** dialogue, played before chapter 1, 2, 3… and after each boss.
- [ ] **Character backstories and lines:** each party member's personality, plus lines for events and for joining the party.

### Events (`Assets/Data/encounters.json`)
- [x] ENC_01–ENC_10 are in the game (see `ENCOUNTER_CONTENT_GUIDE.md` for the format).
- [ ] **Replace the placeholder intro/result lines** of ENC_01–ENC_10 with real writing.
- [ ] **At least 10–15 events per chapter** so runs don't repeat. Mix good, risky (chance rolls) and story events.
- [ ] Events that give or cost gold, items, artifacts, HP, or a hero.
- [ ] Chapter-specific events (needs "Event conditions" in section 4).

### Enemies
- [ ] **Normal enemies:** 3–5 per chapter, each with a name, stats, an attack pattern and idle/attack/hurt/die animations.
- [x] **Bosses per chapter:** W.ASTES Unit (1), Sludge Core (2), Experiment 819 (3). Add more if there are more chapters (later chapters reuse the last boss).
- [ ] **Boss intro lines** in `enemies.json` (`intro`) are stand-in writing; replace them with the story's.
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
- [ ] Artifact and item icons. The 16 items borrow the old potion/elixir/booster icons; name them `item_<id>_icon.png` (ids in `items.json`).
- [x] Loader Bot and Lazer Drone sprites and animations (20 Dec), plus Tzer Crab and Toxic Slime. Re-cut updated sheets with `Tools/cut_enemy_sheets.py`, then **Lazulite → Build Enemy Animations**.
- [ ] Toxic Slime death animation: its sheet had none, so it's made from its other frames (sinks into a puddle). A drawn one would look better.
- [ ] Use the enemy splash arts (Security Drone, Toxic Slime, Tzer Crab, in `Enemies/SplashArts`), e.g. in the event that starts the fight.
- [x] Pause screen art imported; the new pause screen, its Team and Backpack pages, and the main menu's hero art built (see `ArtReference/README.md` for what's still missing: 5 item icons, Antley, the Guardian Mech).

## 7. Housekeeping

- [ ] Play-test the full loop: New Game → map → every node type → boss → chapter 2 → defeat → Continue.
- [ ] Delete the one-off editor scripts once nobody needs them:
  - `Assets/Scenes/Scripts/Editor/` (ChoicePanelPrefabBuilder, SharedHudRebuilder, SettingsPageBuilder, MapSceneBuilder, MapArtApplier)
  - `Assets/Scripts/Editor/BattleUISetup.cs`, if the battle UI is final
- [ ] `ExplorationScene` / `ExplorationUI.cs` (the old hub) are unused. Delete them, or keep them only for testing.
- [ ] Git: pull before starting work, commit small and often, push when done.
