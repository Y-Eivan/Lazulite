# Lazulite – To-do checklist (updated 16 December 2026)

What's left, in priority order. Sections 1–4 are code; section 5 is the game's content (enemies, characters, artifacts, story, events, music); sections 6–7 are art and housekeeping.

## Next up (agreed 16 December 2026)

1. [ ] **Shop node:** a new map node type with its own scene, built from the Shop mockups (`ArtReference/shop.png`; art in `Scenes/Assets/UI/Shop/`). Items have prices (`Item.price`). The story has Antley running it, with a shop tutorial; no Antley art yet.
2. [ ] **Dialogue choices:** long choice text overflows its button. The labels already auto-size (22–38, `ChoicePanelPrefabBuilder.cs`), so the button needs to grow or the text to wrap. Needs a screenshot of a case that overflows.
3. [ ] **Team page:** put the tall character art in the 1/2/3 slots (replacing the face crop), and mark the slot being picked with an arrow pointing down instead of the bright blue outline (`Map/youAreHereArrow.png` may fit). Needs the tall art for Raven, Yves, Nero and Lumi.
4. [ ] **Music:** a player that keeps one track going across scenes and switches per scene, using the Music volume setting. Imported so far: `music_title`, `music_boss_02`, `music_boss_03` (`Assets/Audio/Music/`). The map, events, rest, battle and game over still need tracks.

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

- **`GameSession`** (`Assets/Scenes/Scripts/GameSession.cs`) is the run's memory and survives scene changes. It holds gold, the `party` (each hero's HP/SP), `itemIds` (the bag), `buffs`, chapter, the map, the run seed and which node is active. Heroes, items and enemies are defined in `Assets/Resources/GameData/*.json` and looked up with `GameData`.
- **A node scene must:** call `GameSession.GetOrCreate().BeginStage("<SceneName>")` in `Start`. When it ends, call `CompleteStage(...)` (or `RecordBattleVictory()` for fights) and load `GameSession.MapScene`.
- **The battle hook** is `Assets/Scenes/Scripts/BattleFlowController.cs`. `BattleManager` adds it at Start:
  - `WinBattle(name, font)`: records the win, shows the FIGHT CLEARED screen, then opens the reward.
  - `AbandonRun()`: returns to the main menu (lose screen, battle pause "Main Menu").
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

## 1. Battle ⭐ highest priority

- [ ] **Check the feel in Play mode.** Tune `BattleAttackVFX` (colours, size, hit point, hit-stop), the boss's **Attack motion** values and the `PauseParallax` amounts.
- [ ] **Boss nodes:** replace `BossScene`'s test button with the real battle. Choose the boss from the chapter (e.g. chapter 1 → `BossType.WastesUnit`) with `BossAnimator.ApplyBossPreset(...)`.
- [ ] **Normal Fight nodes:** today every fight is the party vs. one boss (Experiment 819). Normal fights need regular enemies. The battle code supports **one** enemy; add support for 2–3 enemies, or decide fights stay 1-vs-party. Events already ask for 2-enemy fights (2x Lazer Drone, Loader Bot + Lazer Drone). For now these are combined into one stand-in enemy with the Experiment 819 sprite (`BattleManager.LoadRunEnemy`). Item effects that say "all enemies" (War Potion, Devil's Lottery) are ready for more than one.
- [ ] **Character selection screen:** pick 3 of the 4 heroes. It should set the lineup that `GameSession.BattleLineup()` returns (today: the first 3 heroes in join order).
- [ ] **Pick the enemy per fight from the run:** chapter + `NodeRandom`, so the same seed gives the same fights. The name shown on "FIGHT CLEARED:" comes from the enemy's `unitName`.
- [ ] **On defeat:** replace the lose screen (Restart / Main Menu) with a proper Game Over screen (section 3).
- [ ] **Decide on Restart** (lose and battle pause screens). A free retry undoes a roguelite's risk. Remove it, or make it cost something.
- [ ] *(Optional)* Use `NodeRandom` for crits and enemy AI so reloading doesn't reroll a fight.
- [ ] New boss attack frames: keep the feet at the same x as the boss's `Idle_0`, or the boss will look like it jumps.

## 2. Shared party & item data (battle ↔ run)

- [x] Party stats in the run and the save (`GameSession.party`); the battle loads and writes them back.
- [x] Item database (`items.json` + `GameData.cs`); event rewards add ids to `GameSession.itemIds`.
- [x] Battle items come from the bag and are used up.
- [x] Rest heals the party.
- [ ] **Pause screen party portraits:** the names and HP/SP bars are real now. The portrait and card art is waiting on the art team (section 6).
- [ ] **Decide the item-doc gaps** listed under "My calls" in `PROJECT_PROGRESS.md` (16 Dec). Examples: Protein Powder's effect, Vampire Syringe's 0.5%, Eastern Blade's duration.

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

The systems work, but there's almost no variety yet. Right now there are **10 events**, **16 items**, **1 loot table**, **1 rest text**, **3 bosses** (only Experiment 819 is used), **4 party characters** (Raven, Yves, Nero, Lumi; 3 fight at once) and **no music**.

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
- [ ] Artifact and item icons. The 16 items borrow the old potion/elixir/booster icons; name them `item_<id>_icon.png` (ids in `items.json`).
- [ ] Loader Bot and Lazer Drone sprites and animations. Event fights use Experiment 819 as a stand-in.
- [x] Pause screen art imported; the new pause screen, its Team and Backpack pages, and the main menu's hero art built (see `ArtReference/README.md` for what's still missing: 5 item icons, tall hero art for the team slots, Antley, the Guardian Mech).

## 7. Housekeeping

- [ ] Play-test the full loop: New Game → map → every node type → boss → chapter 2 → defeat → Continue.
- [ ] Delete the one-off editor scripts once nobody needs them:
  - `Assets/Scenes/Scripts/Editor/` (ChoicePanelPrefabBuilder, SharedHudRebuilder, SettingsPageBuilder, MapSceneBuilder, MapArtApplier)
  - `Assets/Scripts/Editor/BattleUISetup.cs`, if the battle UI is final
- [ ] `ExplorationScene` / `ExplorationUI.cs` (the old hub) are unused. Delete them, or keep them only for testing.
- [ ] Git: pull before starting work, commit small and often, push when done.
