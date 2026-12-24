# Lazulite progress

## Stage Cleared and Game Over screens - 24 December 2026

- **STAGE CLEARED** replaces "FIGHT CLEARED:" (`Prefabs/StageClearedScreen.prefab`, `StageClearedScreen.cs`). The last enemy goes down, a 0.5 s pause, STAGE slides in from the right, CLEARED follows 0.18 s later, and both keep drifting left (STAGE 26 px/s, CLEARED 15 px/s) for 1.6 s.
- **Bosses get shattered words**, cut from the same art to match the map's broken tile. The enemy's name isn't shown any more (not in the design).
- **ACT / ITEMS / REST and the SELECTED marker stay on screen** behind the words, as in the design. The menu can't be clicked after a win.
- **Then the screen splits open onto the dialogue, with no loading screen** (reward, or the event's result after an event fight). The next scene loads while the words are up.
- **The loading screen now shows when a dialogue ends:** after the reward is picked, after an event, after a rest, when an event starts a fight, and on "Back to the map" at a boss. The Shop's Exit still cuts straight to the map.
- **GAME OVER** replaces the DEFEAT card (`Prefabs/GameOverScreen.prefab`). RETRY restarts the fight and QUIT goes to the main menu, as before. The title and buttons follow the cursor (`MainMenuParallax`, the main menu's script); a hovered button shifts 47 px left and shows the arrow (`GameOverButtonHover`).
- **To tune:** timing and drift on `StageClearedScreen.prefab`; the pause is Pause Before Cleared on BattleManager in `BattleScene`; parallax on `GameOverScreen.prefab`.
- **Menus:** **Lazulite > Build Stage Cleared Screen** and **Build Game Over Screen** rebuild the prefabs from scratch, so they undo hand edits to them.
- **Battle code touched (tell Davin):** `BattleFlowController.WinBattle()` takes no arguments now; the pause screen can't open once a fight is won or lost; **Setup Battle UI** puts in the new Game Over screen instead of the DEFEAT card.
- **Pulled Davin's 23 December update.** It makes Rest in battle free (+15 HP, +30 SP; it was 30 HP for 15 SP) and brings back a Resume button on the pause screen (removed here on 23 December). **Both stay** (decided 24 December). `PauseScreenBuilder` still builds the older pause layout without Resume, so don't run **Rebuild 16 Dec Screens** until it's updated.
- **Checked** in scripted Play runs: normal fight, boss, event fight, Retry, Quit, reward, rest and event back to the map. **Not yet played by hand.**

## Credits page - 24 December 2026

- **CREDITS on the main menu works.** It opens `Prefabs/CreditsPage.prefab`: the LOG window's own strip, blue panel, watermark and X button, with one row per team member (name and role). X or Esc closes it.
- **To change a name or role:** edit the texts under Panel > Rows in the prefab. **Lazulite > Build Credits Page** rebuilds the prefab from the list in `CreditsPageBuilder.cs`, so it undoes hand edits.
- The page is darker behind than the LOG window, because the menu is the same blue as the panel.
- Code: `CreditsPageUI.cs`, `MainMenuController.OpenCredits`.
- **Checked** in a scripted Play run with real clicks: opens, X and Esc close it, the menu behind can't be used, Settings still works.

## Bandages heal 15% again - 24 December 2026

- `items.json` had `"amount": 100` for Bandages since 17 December, so they healed fully. It is **15** now, matching their description.
- Tested in a scripted Play run: 50/100 -> 65, 50/120 -> 68, and 95/100 stops at 100.
- **To decide:** free Rest gives the same 15 HP plus 30 SP, so Bandages (8 gold) are now weaker than Rest for a 100 HP hero.

## Map: broken tile for bosses only - 24 December 2026

- **Won normal fights now show the plain dark CLEAR tile** (CLEARED), like other finished stops. The broken tile (DEFEATED) is only for bosses.
- **The broken tile doesn't show on the map in a normal run:** beating a boss goes straight to the next chapter's new map. Bosses get the shattered look on STAGE CLEARED instead.
- Changed in `MapView.StateOf`.

## Buff fixed - 23 December 2026

- **Every Buff now adds 5 damage to normal attacks** (20, 25, 30...) for the rest of the fight. The first one used to do nothing: heroes had 15 attack, but a hit was always at least 20.
- Heroes now have 20 attack in `characters.json`, so an unbuffed hit is still 20, and the hidden minimum is gone: a hero's `attack` is now exactly their normal hit.
- Special still ignores Buff (it always starts from 45).
- Tested in a scripted Play run, in a run and in the battle played on its own, including Restart.

## Fights with 1 to 3 enemies, lighter stats and chapter scaling - 23 December 2026

- **Real groups:** a fight has 1-3 separate enemies, each with its own HP, effects, turn and death. Until now a group was one sprite with everyone's HP and attack added up. You win when all are down.
- **How many** (chance at the chapter's first fight stage -> its last): chapter 1: two enemies 15 -> 40%, never three; chapter 2: two 45 -> 50%, three 10 -> 25%; chapter 3 on: two 45 -> 35%, three 40 -> 60%. Each enemy is picked at random from the four regular ones. The same node always gives the same enemies.
- **Picking a target:** click an enemy or press Tab. Attack and Special hit the marked one; the top bar shows it. Regular enemies also have a small HP bar.
- **Enemy turn:** each living enemy attacks once, at the hero who just acted.
- **New stats:** Lazer Drone 40 HP / 5, Toxic Slime 45 / 6, Loader Bot 50 / 7, Tzer Crab 50 / 8. The hidden "at least 15 damage a hit" rule is gone.
- **Scaling (HP and damage):** +10% in chapter 2, then +15%, +20%... (a total, it doesn't stack). Bosses keep their own stats in their chapter; from chapter 4 the last boss repeats with the chapter's bonus.
- **Event fights** use separate enemies too. War Potion and Devil's Lottery affect every living enemy.
- **Look:** enemies keep their full size in a group and overlap, front ones drawn over back ones. Positions are `Formations` in `BattleManager.Enemies.cs`.
- **To tune without code:** `enemies.json` (`mapFightEnemies`, `groupChances`, `scaling`, and each enemy's `maxHp`/`attack`).
- **Battle code touched (tell Davin):** new `BattleManager.Enemies.cs`, `EnemyHealthBars.cs` and `EnemyBalance.cs`; changed `BattleManager.cs`, `.Run.cs`, `.Effects.cs` and `UnitVisuals.cs`. `BattleScene` is unchanged: extra enemies are copies made when the fight starts.
- **Checked:** maths tests, a simulation of the numbers (2-3 normal hits per enemy through chapter 4; some need 4 from chapter 5), and a scripted Play run covering targeting, turns, bleed, deflect, defeat, Restart, bosses 1-4 and all 80 pairs and trios. **Not yet played by hand over a whole chapter.**

## Loading screen follows the real loading time, and covers boss fights - 23 December 2026

- **No more minimum time.** The loading screen stays only as long as the scene takes to load: a quick scene splits open almost at once, a slow one fills the bar with its real progress. This applies everywhere it's used (map nodes, New Game, Continue, Return to Main Menu).
- **Boss fights have it too:** choosing "Fight <boss>" after the intro shows the loading screen, then splits open onto the battle.
- **Removed settings:** Minimum Display Seconds (`LoadingCanvas.prefab`) and Loading Seconds (`MapView`). **Bar Fill Speed** only smooths the bar now; it never delays the scene.
- **Not yet play-tested.**

## Pause screen: Resume button removed - 23 December 2026

- **The top-right Resume arrow is gone** from the pause screen and its Team and Backpack pages, and the gold counter moved into the corner, slightly higher so it clears the black line.
- **Closing the pause screen:** the Map button (now in events and fights too, where it used to only show a message), Esc, P or gamepad Start.
- Changed in `SharedGameHUD.prefab` (so every scene) and in `PauseScreenBuilder`, so a rebuild keeps it. Checked in rendered previews of the three screens. **Clicks not yet play-tested.**

## Every item has a sprite, Protein Powder removed - 23 December 2026

- **All 15 items in the item doc have their icon** (`Resources/ItemIcons/`). The art team's latest zip holds the same 15 files that were already in the project.
- **Protein Powder is gone** (no sprite, not in the item doc): from the shop, loot, the battle and the ENC_06 stasis pod. A failed pod roll now only costs 25 HP. A Protein Powder in an older save disappears when the run is loaded.

## Loading screen on map nodes, splitting open - 22 December 2026

- **Clicking a map node shows the loading screen**, then it's cut along a slanted line and the halves slide apart onto the next scene. The split also plays for New Game, Continue and Return to Main Menu, which use the same loading screen.
- **To adjust:** `LoadingCanvas.prefab` > `LoadingScreenSplit` (seconds, lean, edge width and colour).
- The halves are a picture taken of the loading screen, so its design can change freely. If a scene can't load, the player is back on the map and can pick again.
- Going back to the map, and from an event into its fight, still changes scene directly.
- Tested in a short automatic Play run: an event node and a fight node both loaded, split open and started normally, with no errors and no colour shift. New Game, Continue and Return to Main Menu are **not yet play-tested** with the split.

## Characters on the VN screens - 22 December 2026

- **The red box is now a character:** the hero in the party's first slot stands on every VN screen (Explore, Rest, Loot, Boss and the old hub, `ExplorationScene`). It follows changes made on the Team page.
- **To adjust:** open `Prefabs/HeroPortraits.prefab` (or select `HeroPortraits` in a VN canvas and click **Adjust the characters**). `Raven`, `Yves`, `Nero` and `Lumi` each have their own position and size, shared by every VN scene. The Inspector buttons pick who shows while editing; the game picks the right one when it runs.
- In the event scenes the character stays while choices are up; the old hub still hides them then.
- Art: `UI/Heroes/hero_<id>_neutral.png`. Code: `FirstHeroPortrait`. Checked in rendered previews of all five scenes. **Not yet play-tested, and the positions are a first pass.**

## Merged Davin's UI layout update - 22 December 2026

- **Fight scene:** Davin's new layout (smaller party cards, slimmer boss bar, moved menus and characters, new lab background, shared pause screen) together with our four regular enemies and their sizes.
- **Also taken from Davin:** the MAP lettering, the VN name/character/choice positions, screen scaling, and the loading screen layout.
- **Kept ours:** `MainMenuScene`, `ShopScene`, and the day and time on the loading screen (Davin's version had it hidden).
- Compiled in Unity, and all 3 bosses and 4 enemies were checked in a rendered preview. **Not yet play-tested.**

## Shop purchase feedback - 22 December 2026

- **Buying an item** plays a sound, slams the OUT OF STOCK stamp onto the card, counts the coins down with the price floating off, and flies the item to its bag slot, which bounces when it lands.
- The purchase itself is instant; the effects are only for show, so leaving or buying again halfway loses nothing. The bag bar shows an item once it has landed.
- `ShopPurchaseEffects` on `ShopCanvas`; the sound (`SFX_UI_Confirm` until there's a coin sound), sizes and speeds are in its Inspector.
- Tested in a separate copy of the project with scripted purchases: single, two at once, a bag that has to scroll, and not enough coins. Frames checked. **Sound and feel not yet play-tested.**

## Shop hover - 22 December 2026

- **Everything clickable in the shop reacts now** (cards, bag slots, arrows, EXIT, PURCHASE, CANCEL): it grows on hover or keyboard/gamepad selection and dips while pressed. EMPTY, PURCHASED and unaffordable buttons stay still.
- `ShopButtonHover` on each button in `ShopScene`; sizes and speed are in the Inspector. **Lazulite → Add Shop Feedback** adds it (and the purchase feedback) without rebuilding the scene, and **Build Shop Scene** includes it.
- Compiled and added in the open editor. **Not yet play-tested.**

## Lazulite menu builds run by themselves - 22 December 2026

- **No more clicking the Lazulite menu after a change:** with Unity open, `Editor/LazuliteAutoBuild.cs` runs the menu items listed in `Temp/lazulite_build.txt` and writes the result to `Temp/lazulite_build_result.txt`. The menu still works by hand.
- It waits while the game is playing, runs nothing if a scene or prefab has unsaved changes, and doesn't rebuild an existing scene from scratch unless the file says `allow scene rebuild`.
- The builders' pop-ups now go through `LazuliteAutoBuild.Dialog`; new builders should use it too, or an automatic run stops at the pop-up.
- Tested in the open editor: recompile, two builders, and the rebuild guard.

## Team page movement - 22 December 2026

- **Parallax:** the TEAM word, the slots, the hero art inside them and the big numbers follow the cursor by different amounts (the art moves against it, like a scene through a window).
- **Response:** the slot under the cursor lifts, its shadow drops and its art zooms and pans; pressing dips it; the slot being filled stays lifted; a swapped hero slides into place. During a fight the slots can't change, so they only have the parallax.
- **Layout:** the slots sit in the middle of the page until one is clicked, then slide left to make room for the side bar, and back once a hero is picked or the pick is cancelled. The prefab holds the left layout; the middle is worked out from it. During a fight they stay in the middle.
- **Code:** `TeamSlotMotion` on `TeamScreen` in `SharedGameHUD.prefab`; every amount and speed is in its Inspector. **Rebuild 16 Dec Screens** adds it too, with the default values.
- Compiled outside Unity (0 errors); the art covers its frame in every position checked. **Not yet play-tested.**

## Team page splash art - 22 December 2026

- **The 1/2/3 slots show the art team's new splash art**, with each hero's own city behind them as in `team_party.png`. It replaces the standing art on a transparent background in the same files (`UI/Heroes/hero_<id>_tall.png`), so nothing needs rebuilding.
- `Tools/crop_hero_splashes.py` crops the splashes to the slots' framing (head to belt, name text left out) and puts each face where the old art had it. The full splashes (3456 x 4608, 13-17 MB each) aren't in the project: keep them on Drive.
- Checked in a rendered preview. **Not yet play-tested.**

## Dialogue watermark and top bar hover - 22 December 2026

- **DIALOGUE watermark** behind the dialogue text, as in the mockup: `DialogueBox/Watermark` in `VNExploreCanvas.prefab` (Explore, Rest, Loot, Boss) and `VNEventCanvas.prefab` (`ExplorationScene`). The slant is in the text itself (`<i angle=71>`), the width is Character Horizontal Scale.
- **Hide / Log / Auto / Skip** grow and tilt on hover, the text more than the icon: left buttons down to the right, right buttons mirrored (`TopBarButtonHover` on each button in `SharedGameHUD.prefab`; size, tilt and speed are in the Inspector).
- Compiled outside Unity (0 errors) and checked in a rendered preview. **Not yet play-tested.**

## Main menu Settings connected - 22 December 2026

- **SETTINGS on the main menu is connected in the scene** (`MainMenuScene`): the button opens the shared Settings page (`Prefabs/SettingsPage.prefab`). The code was there since 17 Dec, but the page had never been added to the scene, so the button stayed greyed out. **Lazulite → Add Settings Page to Main Menu** does the same thing and is only needed if the connection is lost.
- While Settings is open, the menu buttons behind it are switched off, so the arrow keys and Enter can't start a new game or exit by accident (`MainMenuController`).
- **CREDITS** stays greyed out until its UI is ready.
- Compiled outside Unity (0 errors) and all scene references checked. **Not yet play-tested.**

## Title screen - 22 December 2026

- **The game opens on a new `TitleScene`** (after Unity's own splash in a build), then the main menu. Build it with **Lazulite → Build Title Scene**, which also puts it first in the build list. "Return to main menu" still goes straight to the menu.
- **Intro:** black, the logo fades in, LAZELITE fades in below it and the main menu music starts, the logo fades out, the word moves to the middle, then dashes left with white flickers. A white flash with a small shake reveals the title art, with the word exactly on the one in the art. Then PRESS ANY KEY pulses at the bottom right.
- **Controls:** on the title screen any key, click, tap or gamepad button opens the main menu. The intro (about 6 seconds) can't be skipped: presses before PRESS ANY KEY appears do nothing.
- **Code:** `TitleIntro` is the timeline as plain numbers (no scene needed, so it can be tested), `TitleScreenController` shows it. All timings are on `TitleCanvas` → `TitleScreenController`. 2 flickers plus the flash is 3 flashes in a second, the usual safe limit for photosensitive players: don't raise it.
- **Music:** `MusicPlayer.PlayMusicFor(scene)` is new. `TitleScene` is left out of `music.json` so it starts silent, and the menu keeps the track that's already playing.
- **Art** (`UI/Title/`): the logo is the girl icon (`title_logo.png`, 342×342). If it is moved or resized, move LAZELITE with **Word Under Logo** on `TitleScreenController`. `title_word.png` is cut out of the title art by `Tools/cut_title_word.py`; run it again if the title art changes.
- **Open:** no boom sound yet (empty **Boom Sound** slot on the controller).

## Title screen into the main menu - 22 December 2026

- **The press:** a click (`SFX_UI_Confirm`, at 35%: **Click Volume** on `TitleMenuSwap`), one white flicker and PRESS ANY KEY blinking fast for half a second, while the menu loads.
- **The swap:** each title piece flies out and the menu pieces that replace it fly in: PRESS ANY KEY → the buttons, one by one; the white strip → the big MAIN MENU text; the city → the hero picture; LAZELITE → the slanted logo.
- **Code:** `TitleMenuSwap` on `TitleCanvas` moves the pieces (the title canvas stays over the menu scene until it's done), `TitleSwap` has the timing. The menu scene isn't changed: its pieces are found by name under `MainMenuPanel`. Move them freely; if one is renamed, it just doesn't fly in, and the Console says which.
- **Title art:** the scene now uses `title_city.png` (the art without LAZELITE) and a plain white strip, so they can leave separately. Rebuild the scene with **Lazulite → Build Title Scene** to get this.
- A press now counts from when PRESS ANY KEY appears, which also keeps the flashes to 3 a second.

## Shop background and merchant - 20 December 2026

- **New shop background** (`UI/Shop/shop_background.png`, from ShopBG.png). It has the SHOP word and bottom fade drawn in, so the old `Watermark` label and `BottomGradient` are gone.
- **Merchant:** shown only in the greeting, standing behind the dialogue panel's left side (`AntleyGreeting/MerchantRobot` and `MerchantGirl`, sized separately; the shop turns one on). Usually Antley's robot helper (`merchant_robot.png`), so players see it at the first shop of a run. In 1 shop in 100 it's the real Antley (`merchant_girl.png`), who always greets you with her own line ("this is the real me... the robots are my helpers"). Rolled per node, so the same shop always has the same merchant.
- **Settings** on `ShopController` (ShopCanvas): `Girl Chance` (0.01), her line (`Girl Greeting`), and **Always Show Girl In Editor** to test her (ignored in builds).
- **Build Shop Scene** builds the same thing now.

## Regular enemy sprites - 20 December 2026

- **Four regular enemies have their own art now:** Loader Bot, Lazer Drone (the art team's "security drone"), Tzer Crab and Toxic Slime, each with idle, attack, hurt and death animations. Until now every non-boss fight used Experiment 819's sprite.
- **Where the art came from:** the art team's AI sprite sheets (Drive zip, 20 Dec). `Tools/cut_enemy_sheets.py` cut them into frames: black background removed with the black outline kept, mirrored to face the party, one canvas per enemy with the feet on the same row (on the battle floor, level with the bosses). Frames: `Assets/Scenes/Assets/Sprites/CharacterEnemy/Enemies/Animations/<enemy>/`; the original sheets and the three splash arts are next to them in `Enemies/Sprites` and `Enemies/SplashArts` (the splash arts aren't used yet). The slime's sheet has no death row, so its death is made from its own frames: the barrel sinks into its slime, which splashes and settles.
- **Lazulite → Build Enemy Animations** builds the 4 animators (`Enemies/Animators/`) and adds 4 art presets to the enemy's `BossAnimator` in `BattleScene`, after the 3 boss presets. It doesn't touch anything else in the scene. **Setup Battle UI** also adds them now, so re-running it keeps them.
- **Map Fight nodes fight regular enemies:** a Fight node picks one group from `mapFights` in `enemies.json` (Loader Bot, 2x Lazer Drone, Tzer Crab or Toxic Slime). The pick is seeded by the run and the node, so Restart and Continue give the same fight. Before, every map fight was Experiment 819 (100 HP).
- **Event fights show their enemy:** the first enemy of the fight with art (e.g. Loader Bot in "Loader Bot + Lazer Drone"). Several enemies are still one combined stand-in (one sprite, total HP).
- **Backgrounds:** non-boss fights use the chapter boss's background (chapter 1 junkyard, 2 bio lab, 3 city overpass). Before, they always showed the city overpass.
- **Data:** `bossType` now names the art for regular enemies too (`LoaderBot`, `LazerDrone`, `TzerCrab`, `ToxicSlime`). New `tzer_crab` and `toxic_slime` entries, and the `mapFights` list. Adding a map fight or changing a group needs no code.
- **My calls (change freely):** Tzer Crab 100 HP / 15 ATK and Toxic Slime 100 HP / 13 ATK are guesses. Every fight is at least 15 damage a hit (`BattleManager`), so attack under 15 only matters when enemies are combined. Every chapter draws from the same 4 groups; there's no per-chapter enemy list yet. The art team's name "Security Drone" is kept as **Lazer Drone** because the events already use that name.
- **Battle code touched (tell Davin):** `BossAnimator.cs` (4 new `BossType` values after the bosses; `ApplyBossPreset` returns whether it found the preset), `BattleManager.cs` (Next Stage in a standalone test only steps through the 3 bosses), `BattleManager.Run.cs` (map fights, enemy art, chapter background), `Editor/BattleUISetup.cs` (the enemy builder; auto-run version not bumped). `BattleFlowController` is unchanged.
- Compiled outside Unity (game and editor code, 0 errors) and Unity reloaded the scripts without errors. **Not yet play-tested** in Unity.

## Battle uses the shared pause screen - 17 December 2026

- **One pause screen everywhere:** the battle's pause icon, Esc and P now open the same pause screen as the map and events (`SharedGameHUD`): Exit and Settings, gold, Resume, the 3 party cards, and Backpack / Map / Team. The battle's own pause (Resume / Restart / Main Menu) is deleted. **Lazulite → Use Shared Pause in Battle** (`BattlePauseBuilder.cs`) puts the shared HUD in `BattleScene` and removes the old panel; run it once. Until it has been run, the battle can't be paused (a warning in the Console says so).
- **What's different in a fight:**
  - Time stops while it's open (`Time.timeScale = 0`) and comes back at the fight's speed (1x or 2x).
  - There's no pause over the win or lose screen.
  - The 1/2/3 hero keys don't work behind it.
  - The party cards and the Team page show the fight's live HP and SP, and the Backpack shows the fight's bag (items used this fight are gone). Played on its own in the editor, the battle shows the run's party instead.
  - The Team page can't swap heroes during a fight (clicking a slot does nothing), because the fight keeps the heroes it started with.
  - Exit asks first, then goes to the main menu like anywhere else: the fight isn't saved, so Continue resumes on the map before it.
- **How it's wired:** `SharedGameHUD.IFightPause` is a small interface the HUD calls during a fight. `BattleUIController` implements it (time, no pause on result screens) and asks `BattleManager` for the live party and bag (`LiveLineup` / `LiveItemIds`, in `BattleManager.Run.cs`). The HUD has its own canvas layer above the battle UI, so the battle's comic pop-ups can't draw over it.
- **Restart** is gone from the pause screen only. The lose screen still has it (still to decide, TEAM_TODO section 1).
- **Battle code touched (tell Davin):** `BattleUIController.cs` (the old pause fields, Esc handling and pause panel removed; implements the interface), `BattleManager.cs` (one condition: no hero keys while paused), `BattleManager.Run.cs` (two new methods), and `Editor/BattleUISetup.cs`, which no longer builds the old pause and deletes it if found. Its auto-run version wasn't bumped, so nothing re-runs by itself. `PauseParallax.SetupBattlePause` was removed; the shared pause still uses `PauseParallax`. `BattleFlowController` is unchanged.
- Compiled outside Unity (game and editor code, 0 errors). **Not yet play-tested.**

## Real boss fights - 17 December 2026

- **Boss nodes are real fights now.** The map's BOSS node opens `BossScene` as before, but it now shows a short intro that names the chapter's boss, then **Fight <boss>** loads the real battle (`BattleScene`). "Back to the map" leaves without fighting. The "Win boss (test)" button is gone.
- **Which boss:** chapter 1 W.ASTES Unit (wasteland junkyard background), chapter 2 Sludge Core (bio lab), chapter 3 Experiment 819 (city overpass). Each boss uses its own art, animations and background, which were already set up in the battle scene (`BossAnimator` presets, `BattleBackgroundController.ApplyForBoss`). Chapter 4 and later reuse the chapter 3 boss until more bosses exist.
- **Boss data is in `enemies.json`:** a boss has `isBoss`, a `chapter` number, a `bossType` (Experiment819, SludgeCore or WastesUnit) and an `intro` line. Changing a boss's HP, attack, chapter or intro needs no code. Stats: W.ASTES Unit 140 HP / 15 attack (Raven fights it alone, so it's 40% more HP than a normal fight), Sludge Core 240 / 18 (2 heroes), Experiment 819 360 / 22 (3 heroes). The chapter 3 boss is a separate `experiment_819_boss` entry, so event fights that use `experiment_819` are unchanged. The intro lines are stand-in writing for the writers to replace.
- **How it's wired:** the stop stays `BossScene` for the whole boss (intro and fight; `GameSession.InBossStop`). The battle sees that and loads the chapter's boss (`BattleManager.LoadChapterBoss`, in `BattleManager.Run.cs`). `BattleFlowController.Start` doesn't register a second stop, so a win goes through the existing boss reward unchanged: FIGHT CLEARED, the reward, pick a hero to join, next chapter. Restart replays the boss fight. A boss fight in progress isn't saved (Continue resumes on the map before the boss); a won boss's reward is.
- **Music:** the boss fight plays the `BossScene` line of `music.json` (`music_boss_03`), so the intro's music carries on into the fight instead of switching to the normal fight track.
- **Battle code touched:** `BattleManager.Run.cs` (the boss loader) and `BattleFlowController.cs` (two lines). `BattleManager.cs` is unchanged.
- Compiled outside Unity with the project's own `.csproj` (0 errors). **Not yet play-tested:** check that Sludge Core and W.ASTES stand in the right place and don't jump when they attack (only Experiment 819's attack frames were re-aligned on 10 Dec).
- **Main menu SETTINGS works:** it opens the same Settings page as the pause screen (a copy of `Prefabs/SettingsPage.prefab` placed in the menu by **Lazulite → Add Settings Page to Main Menu**, `MainMenuSettingsBuilder.cs`). The page's X or Esc closes it; every change saves straight away. Until that menu item has been run, the button stays greyed out. CREDITS is still off.
- **Rest refills SP:** SP doesn't come back during fights, so it used to stay low for the whole run. Standard Rest (free) now heals 30% HP **and 50% SP**. Premium Rest (30 gold) heals 60 HP **and refills all SP**. The SP amount is `spRecovery` in `Assets/Data/rest.json` (0.5 = 50%), shown in the result line ("Party SP +50%").

## Shop node + playtest fixes - 17 December 2026

- **Shop node:** every chapter map now has exactly one **SHOP** node (map label SHOP / ANTLEY'S), somewhere in columns 3–5. The generator turns the Fight or Event node there that the most routes pass through into the shop, so it never replaces a Rest or Loot and never sits in the Rest column before the boss (`MapGenerator.PlaceShop`; settings `oneShopPerMap`, `shopFirstColumn`, `shopLastColumn` on the map's settings). `MapNodeType.Shop` was added at the end of the list, so old saves keep their node types.
  - **ShopScene**, built by **Lazulite → Build Shop Scene** (`ShopSceneBuilder.cs`) from the mockup (`ArtReference/shop.png`) and the art in `Scenes/Assets/UI/Shop/`: the big SHOP word, the COINS banner, 6 item cards, the ITEMS bar with your bag along the bottom (arrows, TOTAL, the picked item's name above it) and EXIT. The pause menu works as on the map. Running the menu item again rebuilds the scene.
  - **Stock:** 4–6 different random items, one of each (`ShopStock.Pick`). It uses the node's own seeded random numbers, so a shop always offers the same items, even after Continue. Unused cards say EMPTY with the dashed square.
  - **Buying:** click a card. The screen fades, the card stays bright, and the panel shows what the item does, with PURCHASE and CANCEL. PURCHASE becomes grey "NOT ENOUGH COINS" when gold is short. Buying takes the gold, puts the item in the bag and stamps the card PURCHASED / OUT OF STOCK. EXIT finishes the stop (it counts as visited even if nothing was bought). Leaving through the pause menu instead undoes that visit's purchases, like any unfinished stop.
  - **Prices** are a new `price` on each item in `items.json` (8–25 coins; War Potion 12 and Necro Potion 15 as in the mockup). An item without a price costs 15 (`ShopStock.DefaultPrice`), so a new item is never free by mistake.
  - **Antley:** the first shop of a run opens with Antley's hello (text only, name tag ANTLEY; click to close). `GameSession.metAntley` remembers it, and the save keeps it. Antley's art and the shop tutorial are still to come.
  - Tested outside Unity: a console check runs the real map generator on 5,000 seeds (exactly one shop each, always in columns 3–5) and checks stock picking, prices and affordability.
- **Music and sound quieter:** music plays at 30% of the Music setting (`music.json` "volume", was 70%). Battle sound effects play at half their old level and now follow Settings → SFX (they ignored it before).
- **Dialogue choices, bigger:** the choice frames are 631×132 (90% of the art's own size, up from 474×93) with a 50 px gap. The real cause of the overflow was that one choice's text box was a fixed 561×118 box on the smaller button; all three now fill their frame (margins 56/20/135/45, auto-size 18–40).
- **Loot:** the second choice is now **Take an Item**: a random item from the item list, seeded per node ("You found War Potion. It's in your bag."). It replaces the artifact placeholder. A `loot.json` choice can also name a fixed item (`"kind": "item", "itemId": "..."`).
- **Name tag after a choice:** the speaker tag no longer shows the choice ("TAKE 20 GOLD"). It's blank, and an empty tag hides itself, in Loot and Rest.
- **Bandages:** heal 15% of max HP (was 8%).
- **Pause buttons parallax:** Backpack, Map and Team move more with the cursor, Team the most and Backpack the least, and 1.5× as far when the cursor is on the left (`PauseParallax` layers' new `leftScale`).
- **Main menu hero:** the hero in the dark blue shape crossfades to the next hero every 4 seconds (0.8 s fade; `MainMenuHeroShard`).
- **Team page tall art:** the 1/2/3 slots show each hero's standing art (`Heroes/hero_<id>_tall.png`, from the art team's character sprites) instead of the card cropped to the face. It's 1.25× the slot's height with the face 22% down the slot, as in `team_party.png`. Each hero's face position is in the Team screen's Hero Art list (`face`, 0–1 from the top left), so new art only needs that one setting. The name and HP/SP text on the slots is gone (the mockup has none). The two group pictures that came with the sprites are concept art and weren't imported. Built by **Lazulite → Rebuild 16 Dec Screens**, which now also updates the shop scene's pause menu.

## Art import + new pause screen - 16 December 2026

- **Music:** `MusicPlayer` creates itself at startup and plays music across scenes: the title theme on the menu, map, events, rest and loot (it keeps playing between them), `music_boss_02` in fights and `music_boss_03` in boss fights, with a 1.2 s crossfade. Volume follows Settings → Music (and master). Scene → track lives in `Assets/Resources/GameData/music.json` (a line can also be per chapter, e.g. a different boss theme per act). The tracks moved to `Assets/Resources/Music/`.
- **Fonts (17 Dec):** **Lazulite → Apply Fonts (Novecento labels, Montserrat dialogue)** (`ArtFontSetup.cs`) goes through every scene and prefab in `Assets/Scenes`: labels, buttons, titles and numbers get Novecento Bold (until now only the battle had it; every other screen was on TextMesh Pro's default LiberationSans because its builder never set a font), and reading text (dialogue in both dialogue boxes, choices, the Backpack item descriptions, the loading tip, the old text panels' body) gets **Montserrat SemiBold**. Novecento has no lowercase letters, which is why dialogue in the art team's Novecento DemiBold came out all caps. Montserrat is a free font (SIL Open Font License) from github.com/JulietaUla/Montserrat. The tool also makes Novecento Bold the TextMesh Pro default and deletes the DemiBold/Normal font assets an earlier version made. The pause/Team/Bag and choice panel builders now use these fonts too; run the tool again after rebuilding any other screen.
- **Dialogue choices (17 Dec):** the text box now stays inside the blue choice shape (its right end is cut diagonally and its top and bottom slope), so long choices wrap to two smaller lines instead of spilling out at the bottom right. Made bigger later the same day; see the 17 December section.
- **Battle Items menu (17 Dec):** the art team's item icons are white line art (made for the navy shop cards), so on the menu's white slots they were invisible. They are now drawn in the shop card's navy; the old coloured placeholder icons keep their colours.
- **Battle SP (17 Dec):** Special, Rest and Buff with too little SP now show a NOT ENOUGH SP / NEED n SP popup over the hero instead of silently doing nothing. Rest still costs 15 SP for 30 HP (kept as is), and SP doesn't refill during a fight, so once Specials use it up Rest stays locked for that fight.
- **Art import:** 63 files from the art team, renamed and sorted; the map is in `ArtReference/README.md` (with the Figma screenshots and what's still missing). `ArtImportSettings.cs` makes new PNGs in `Scenes/Assets/UI/` and `Resources/ItemIcons/` UI sprites (no mipmaps, max 2048) and makes music stream. Item icons load by item id (`GameData.ItemIcon`); the battle's Items menu uses them.
- **Pause screen** (map, events, rest, loot), built by **Lazulite → Rebuild 16 Dec Screens (Pause, Team, Bag, Main Menu)** (`PauseScreenBuilder.cs`), from the Figma "Paused" frame:
  - Reuses existing art where it was already in the project: Exit and Settings are the battle's top-bar icons (`Combat/TopBarIcons/totitleScreen.png`, `Settings.png`), Resume is the map's corner arrow (`Map/arrowRight.png`), and the PAUSE title and upside-down city are the battle pause's (`BIGPAUSE.png`, `upsidedown.png`) with the same cursor parallax. No Save button: the game saves itself after each finished stage and each won fight (`GameSession.CheckpointAndSave`). The "Stage 1-2 | Gold 20" line is gone (the gold counter shows the gold).
  - top right: gold counter next to Resume
  - left: the next fight's heroes as their blue cards (300 px wide), with the bar art (`Pause/pause_bar_frame/hp/sp.png`): the blue HP and red SP lines shrink from the right
  - right: Backpack, Map (closes the pause; since 23 Dec in events and fights too), Team.
- **Team page** (`PauseTeamScreen`, from `team_party.png` + TeamParty notes): 3 slanted slots (the middle one upside down), frames with a drop shadow, big 1/2/3 numbers, "EMPTY" frame for an empty slot. Click a slot, then a hero in the side bar (80% opacity, 25% black shadow), to put that hero there. The slots are the party's order, which `BattleLineup()` already uses, so the next fight uses the new order and the save keeps it. Until there is tall hero art, each slot shows the hero's card cropped to the face, with name and HP/SP.
- **Backpack page** (`PauseBagScreen`, from `backpack.png`): scrolling grid of item cards, 4 per row (card, name tag, icon, count). Click a card for what the item does. Items without an icon show the dashed empty square.
- Both pages: white page with the faint word behind, Back (top left; Esc also goes back), gold and Resume (top right).
- **Battle top bar** (BattleScene + `BattleUISetup`): the boss bar now keeps to its own width (its fitter stretched it across the whole top strip, under 1X and pause), and the extra TIME / PAUSE labels are hidden (the button art already has them).
- **Team page fixes:** slot 2 is upside down even when empty, each slot has the mockup's dark grey (#2C2C2C) drop shadow, the numbers draw over all the slots, the side bar uses its art's own 80% blue with a black 25% strip as its shadow, positions re-measured from the mockup.
- **Main menu:** the hero close-ups (`MainMenu/menu_shard_<id>.png`) now fill the dark blue polygon (a Mask on `DarkBluePanel`), a random hero each time the menu opens (`MainMenuHeroShard`). Done by the same menu item (`MainMenuHeroArtBuilder.cs`).
  - The diagonal line and bottom gradient are kept. The menu item can be run again; it replaces what it built.

## Party, items and the 10 events - 16 December 2026

Built from the team's two Google Docs: "Lazelite - Encounters & Random Events" and "Lazelite Items". The rules about heroes came from the user. Compiles cleanly; **not yet play-tested in Unity**.

**Heroes**
- 4 heroes: Raven, Yves, Nero and Lumi. Up to 3 fight at once.
- A run starts with Raven only. After each boss reward, the player picks one missing hero to join (`LootController.AfterReward`).
- Heroes reset every run.
- The pick-3-of-4 selection screen isn't built yet. Until it is, `GameSession.BattleLineup()` sends the first 3 heroes in join order. The selection screen should change that method.

**Run data**
- New files in `Assets/Resources/GameData/`:
  - `characters.json`: heroes and the starting hero
  - `items.json`: 16 items and the starting bag (2 Bandages)
  - `enemies.json`: Experiment 819, Loader Bot, Lazer Drone
- `GameData.cs` loads them.
- `GameSession` (saved in `RunSave`) now holds:
  - `party`: HP, SP and max HP for each hero
  - `buffs`: bonuses that last a number of stops
  - an event fight that's in progress (not saved)
- `characterIds` was replaced by `party`. Older saves load with Raven only.

**Battle** (`BattleManager.Run.cs` and `BattleManager.Effects.cs` are new partial files; changes to `BattleManager.cs` are small hooks)
- Run fights (map Fight nodes and event fights) load:
  - the lineup's HP and SP
  - the bag
  - the event's enemy
  - event buffs
- After a win, HP, SP, max HP and the bag are written back. Downed heroes get back up at 1 HP.
- Restart now resets to the start of the fight, not to full HP.
- Unused party slots and their HUD cards are hidden.
- Playing BattleScene directly in the editor keeps the scene's 3 heroes and gives a test bag with one of every item.
- **Turn effects:** damage up/down, invulnerable, can't act (charging, recovering, frozen), next-attack bonus, stun, bleed, lifesteal, deflect (lower against bosses), Undead and shields. A "turn" is one round (party acts, then the enemy acts). Effects count down at the end of the round.
- All 15 items from the doc work, plus Protein Powder. They use the three old item icons until they get their own.
- The hard-coded Health Potion / SP Cell / Atk Booster are no longer in the menu. The fields stay because their icons are borrowed.
- **One enemy slot:** event fights combine their enemies into one stand-in with the total HP and attack (e.g. "2x Lazer Drone"), using the Experiment 819 sprite. Map Fight nodes are unchanged (Experiment 819). *(20 Dec: they now use the enemies' own sprites, and map fights pick regular enemies; see the top.)*

**Events** (`encounters.json`, `EncounterData.cs`, `ExploreController.cs`)
- ENC_01 to ENC_10 are in. The intro and result lines are placeholders.
- New event features:
  - choices that need a hero
  - gold and item costs
  - "X or Y" rewards: seeded, so a reload gives the same one
  - party and hero HP/SP/max HP changes
  - buffs that last a number of stages
  - gold paid at the next stop
  - `fight` choices: the battle, then the event's win result
- Every hero, item and enemy id is checked when the file loads. `ENCOUNTER_CONTENT_GUIDE.md` documents every field.
- The old `sealed_cache_example` event was removed.

**Elsewhere**
- Rest now heals: 30% for Standard, 60 HP for Premium, which costs 30 Gold.
- Loot's "Hero (Placeholder)" choice was removed, since heroes now join after bosses.
- The pause screen's party slots show who fights next, with HP/SP in the bars. Party/Bag lists heroes with HP/SP, active bonuses, and item names.

**My calls on gaps in the docs** (the team can change any of these):
- Doc names that differed: Bloody Scalpel = Bloody Knife, Pedestal Sword = Stone Sword, Necromancy Potion = Necro Potion, Vampiric Syringe = Vampire Syringe. The item doc's names are used.
- **Protein Powder** isn't in the item doc. Placeholder: +10 max HP for the run and heal 10.
- ENC_06's failed pod roll gives -25 HP plus a Protein Powder. The success gives +20 max HP to every hero.
- **Vampire Syringe** heals 50% of damage dealt (changed 22 Dec): 10 HP for a normal attack, 22 for a special, more on a crit. The doc's 0.5% only gave 1 HP a hit.
- **Eastern Blade** has no duration in the doc: 3 turns.
- Revive items revive the first downed ally.
- Event damage never drops a hero below 1 HP. "-X HP" and "+20 Max HP" apply to the whole party unless a hero is named.
- ENC_09's "share supplies" uses Bandages first, then a Medkit, else 20 HP from every hero. "Spare coins" gives both the +40 Gold at the next stop and +15% DEF.
- The ENC_02 and ENC_04 fights give no reward beyond surviving, as in the doc.
- Loader Bot (80 HP, 14 ATK) and Lazer Drone (45 HP, 9 ATK) stats are guesses.
- Fallen Halo isn't given by any event yet.

**Test in Play mode:**
- New Game → Raven only, 2 Bandages.
- Event nodes: each choice; hero-only choices hidden; can't-afford choices greyed out.
- ENC_04 / ENC_10 fight → battle → win → the event's result.
- Every item in the battle (play BattleScene directly for the test bag).
- Boss (test win) → reward → pick a hero → next chapter.
- Rest heals. Save/Continue keeps HP and buffs.

## Map pause menu + battle pause parallax - 10 December 2026

- **Map pause:** MapScene's MapCanvas now holds a SharedGameHUD prefab instance (also added by `MapSceneBuilder`). In a scene with no VNDialogueUI/ExplorationUI, `SharedGameHUD` hides the Hide/Log/Auto/Skip bar, so the map only gets the pause screen (Esc / P): Party/Bag, Settings, Save, Exit.
- **Battle pause parallax:** `Assets/Scripts/PauseParallax.cs`, added by `BattleUIController.Start` via `SetupBattlePause`. Layers slide toward the cursor in canvas units at the screen edge, on unscaled time:
  - BigPauseTitle 48×28
  - buttons and slash 12×8
  - UpsideDownCity 4×2.5

  The slash was split losslessly from PausedBG.png (recombines with 0 difference) into `PausedBar.png` (rows 232–1242) and `PausedBG_NoBar.png`. At runtime the slash goes in as a SlashBar image at index 0, 1% wider on each side. The sprites are wired on BattleUIController in BattleScene and in BattleUISetup.


- **Pause under choices:** VNExploreCanvas/VNEventCanvas list ChoicePanel after SharedGameHUD, so choices drew over the pause screen and the modal panels. `SharedGameHUD.Awake` now calls `SetAsLastSibling()` and makes the PauseLayer image a raycast blocker.
- **Choices "stuck":** the Editor.log shows a script recompile + domain reload while LootScene was in Play mode (from edits made mid-test). That drops runtime `onClick.AddListener` handlers, so the buttons did nothing. Not a game bug. Avoid it with Preferences → General → Script Changes While Playing → *Recompile After Finished Playing*.
- **Party text:** the pause screen's "No party members yet" is always hidden (and empty in `SharedHudRebuilder`).
- **Saving:**
  - `SaveSystem.cs` has `RunSave`: seed, chapter/stage, gold, party/items, the map itself, current/visited nodes, and a pending reward. One JSON file, written atomically via a temp file.
  - `GameSession` keeps a checkpoint JSON, taken at safe points: map opened (EnsureMap), RecordBattleVictory, CompleteStage, CancelStage. SAVE writes that checkpoint, not the live state, so saving mid-event can't duplicate rewards.
  - Continue sets `GameSession.PendingLoad` and loads `ResumeScene` with resetSession; the new GameSession applies it in Awake.
  - Wiring: `MainMenuController.continueButton` (ContinueButton), `SharedGameHUD.saveButton` (SaveButton, and in the rebuilder).


Feedback: the enemy looks like it moves backwards when attacking and the attack is clunky; attacks have no visual effect; no music yet (planned).
- **Jump back fixed.** Experiment 819's AttackLaser frames had the feet 35–90 px right of Idle; WastesUnit Attack1 was 53 px off. The PNGs were padded on the right with transparent pixels so their centre pivot lands on the same foot position as Idle (`foot` = centre of the bottom rows of opaque pixels). The art pixels are unchanged and nothing in the import settings changed. SludgeCore (±20 px) was left as is.
- **Timing.** The Experiment 819 attack clip goes 0,0,1,2,3,4,4,4 at 10 fps (0.8 s, previously 0.5 s), both in the .anim and in `BattleUISetup.BuildAllBossAnimators`. `BossAnimator.PlayAttack` adds a code-driven lean back → lunge → hold → ease back (Inspector: Attack motion). It moves by offset deltas so hit recoil still adds up.
- **Attack VFX.** New `Assets/Scripts/BattleAttackVFX.cs` (added to BattleManager at Start) uses code-generated sprites with the target's material and sorting layer:
  - player hit: slash + flash + ring + sparks; crits add a hit-stop
  - special: charge glow, then a double slash and a heavy impact
  - boss hit: red impact on the party member; crit/down adds a hit-stop
  - BattleComicVFX's popups, recoil and camera shake still run alongside.
- Music: still to do (see TEAM_TODO §3 Audio).
- **Win flow.** In a run, `BattleManager.ShowVictoryAfterDelay` skips the win screen: `BattleUIController.ResetTimeScale()` (1x, speed button shows 1X), then straight to `BattleFlowController.WinBattle(name, font)`, which records the victory, then builds a runtime overlay canvas: 85% black tint, "FIGHT CLEARED:" plus the enemy name, using the battle UI's font. Fade in 0.35 s, hold 3 s, words fade out as the tint goes fully black, then LootScene loads. It uses unscaled time, so the battle speed toggle doesn't affect it.


- Merged the friend's `battle` branch (battle UI, party/boss animations, comic VFX, SFX; scripts in `Assets/Scripts/`). No file had been changed on both sides.
- The old placeholder `BattleScene` (Win/Leave buttons) was deleted. The friend's `BattleScene_Work.unity` was renamed to `BattleScene.unity`, keeping its GUID, and the build list entry was updated, so **map Fight nodes open the real battle**. `BattleUISetup`'s target scene name was changed to match (it auto-applies its setup to the scene by name when its version is bumped).
- Wiring (small, marked edits in the friend's `BattleManager`/`BattleUIController`, plus `BattleFlowController`):
  - BattleManager adds `BattleFlowController` to itself at Start, which calls `GameSession.BeginStage("BattleScene")`.
  - **Win:** Next Stage → `WinBattle()` → `RecordBattleVictory()` → LootScene (battle reward) → map. `HasNextStage()` is always true in a run.
  - **Main Menu** buttons (win/lose/pause, previously empty) → `AbandonRun()`: clears the run (GameSession + dialogue log) and loads MainMenuScene.
  - Restart (lose and pause screens) still resets the fight for free: a design decision for the team.
- Still separate: **Boss** nodes still use BossScene's "Win boss (test)" placeholder. Normal Fight nodes fight whichever boss preset the battle scene is set to. Battle HP and items are not yet shared with the run. See TEAM_TODO.md.


- New Game now goes to `MapScene`, a full-screen Slay the Spire style map that replaces the ExplorationScene hub's random 2-3 buttons. Every node scene (Explore, Rest, Loot, Battle, Boss) returns to `GameSession.MapScene`. ExplorationScene/ExplorationUI are no longer used but were left in place.
- Built by the one-off menu **Lazulite > Build Map Scene** (`Scripts/Editor/MapSceneBuilder.cs`): creates `MapScene.unity`, `Prefabs/MapNode.prefab`, adds MapScene to the build list after MainMenuScene and points the main menu's New Game at it. Placeholder sprites are in `Assets/Scenes/Assets/UI/Map/Placeholder` (slanted tile, label bar, arrows, bottom fade).
- **Run seed:** `GameSession.runSeed` (random 1-999,999,999 per new run, shown bottom-left on the map). `RunRandom` mixes it with chapter/node/choice numbers, so the same seed gives the same map, the same event in each node (`ExploreController` weighted pick) and the same chance-roll result per choice; reloading can't reroll. To repeat a run, set **Test Seed** on the MapView object.
- **Generator** (`ChapterMap.cs`, settings on MapView): 7 columns including the boss, 4 rows, 3 paths walked from column 1, each step straight or one row up/down, never crossing a line. Rules: 2+ starting nodes; column 1 Fight/Event only; no Loot in column 1; no Rest before column 3; the column before the boss is always Rest (and the one before that can't be); no Rest-Rest or Loot-Loot in a row; nodes branching from the same node try to be different types. Weights Fight 45 / Event 35 / Rest 10 / Loot 10. Tested on 5,000 seeds: no rule failures, 9-19 nodes per map (about 14.5).
- **Map screen** (`MapView`, `MapNodeView`): nodes drawn left to right with seeded jitter and plain lines (dark = travelled, bright blue = open now, faint = ahead/past). States follow the Figma mock: blue = ahead (faded until reachable), enterable nodes grow (x1.12) and tilt 6 degrees right on hover/keyboard select (no idle animation; tune Hover on MapNode.prefab), dark CLEAR/CLEARED for finished nodes (won fights too, since 24 December), broken CLEAR/DEFEATED for beaten bosses only, faded = skipped, glowing DANGER/EXTREME THREAT = boss, YOU'RE HERE above the current node. Corner arrows, drag and mouse wheel scroll the map. Leaving a Rest without resting still uses up the node (fixed 3 December: it used to cancel, and since the column before the boss is always Rest the player could never reach the boss). Only a node that fails to load or has a data error is cancelled, leaving the player at the same spot. A battle reward that couldn't load shows as REWARD/CLAIM on that node.
- **Figma map art (3 December):** imported to `Assets/Scenes/Assets/UI/Map` at 200 pixels per unit, so the 2x exports show at 1x size: `tileBlue`, `tileDanger` (boss pentagon), `tileDefeated` (broken CLE/AR tile, text baked in), `labelBarDark`, `labelBarBlue` (boss), `dangerGlow`, `dangerIcon` + `dangerMark` (white warning shape and blue "!"), `youAreHereArrow`, `arrowLeft`/`arrowRight` (box and underline baked in). Applied by the one-off menu **Lazulite > Apply Map Art** (`Scripts/Editor/MapArtApplier.cs`), which edits MapNode.prefab and MapScene in place.
- `tileCleared.png` was **not exported**: it is a stand-in made from `tileBlue` with the top face recoloured ink (#2C2C2C), matching the mock's dark CLEAR tile. Ask the art team for the real one and overwrite the file with the same name.
- Swapping art later: tile/bar sprites in MapView's Art section (empty = tinted placeholder), per-type tile overrides in Node Looks, the tile/bar/warning layout in MapNode.prefab, `lineSprite` for a patterned line. Node text (EVENT, FIGHT...) is live text, not baked into the tiles.
- Not done yet: hidden "?" nodes; no pause/settings/Party on the map screen (SharedGameHUD lives in the VN canvases); Rest/Loot/Boss content is still fixed text; the map isn't saved to disk (Save/Continue doesn't exist yet - the seed plus visited node list is all it will need).

## Settings page - 3 December 2026

- Settings is now a full-screen page (`Prefabs/SettingsPage.prefab`, script `SettingsPageUI`) opened from the pause screen's Settings square, built from the Figma exports in `Assets/Scenes/Assets/UI/Settings` (row frames with baked ghost names, gear, slider track/knob, dropdown field/arrow, scrollbar track/handle, background).
- Rows: AUDIO (Master, Music, SFX volume, shown as 000-100), VIDEO (Fullscreen: Fullscreen/Borderless/Windowed, Resolution, V-Sync On/Off). Header has a Close (X) button; Esc closes an open dropdown first, then the page. P closes the page and the pause screen.
- Text speed was removed on 3 December (team decision): dialogue always types at the Typewriter default, 40 characters/sec. The open dropdown list keeps its plain white style (approved, though it differs from Figma).
- `GameSettings` (static) saves everything in PlayerPrefs and applies master volume and V-Sync at startup. Music volume is used by `MusicPlayer` (16 Dec). SFX volume is saved but the battle sounds don't read it yet. Fullscreen and resolution only change in a built game, not in the editor.
- The old volume/text-speed sliders inside the shared panel are removed. The main menu's Settings button is still disabled; it can reuse SettingsPage.prefab.
- Built with **Lazulite > Build Settings Page** (`Scripts/Editor/SettingsPageBuilder.cs`). C# compiled with Unity's compiler; not yet run in Unity or play-tested.

## HUD redesign: top bar, pause screen, skinned panel - 2 December 2026

- **Top bar** now shows only icon buttons: Hide + Log at the top left, Skip + Auto at the top right. A small blue mark under Skip/Auto shows when they are on. Party, Bag, the Menu button and the dropdown are removed. Stage/Gold moved to the pause screen.
- **Pause screen** (P, Esc or gamepad Start; Esc/P again closes it): white background with bottom gradient, black diagonal line, large PAUSE title, Exit (top left, asks before returning to the main menu) and Resume (top right). The left side lists up to three party members from GameSession with placeholder portraits and bars. The right side has three squares: Party/Bag (combined panel), Settings and Save (disabled until saving exists).
- **Shared panel** (Log, Party/Bag, Settings, return confirmation) uses the Figma pieces from `Assets/Scenes/Assets/UI/dialogue`: the white strip (Rectangle 53) with two words per panel (DIALOGUE / LOG, PARTY / BAG, GAME / SETTINGS, RETURN / TITLE), a faint watermark (LOGS etc.), top/bottom fades (Rectangle 55/56) and a scrollbar (Line 1 track, Rectangle 50 handle). The plain title only shows when a panel has no strip words.
- Skip can now be switched off even when dialogue cannot advance.
- Built with the editor menu **Lazulite > Rebuild Shared HUD (Top Bar, Pause, Log)** (`Scripts/Editor/SharedHudRebuilder.cs`). It refuses to run twice and can be deleted afterwards, like `ChoicePanelPrefabBuilder.cs`.
- 3 December: top-bar icons added from the Figma exports in `Assets/Scenes/Assets/UI/TopBar` (hide/log/skip/auto icons). Each button has an underline under its icon: `underlineLeft` (Rectangle 46) for Hide/Log, `underlineRight` (Rectangle 47) for Skip/Auto. The small blue ActiveMark under the label still shows when Skip/Auto is on.
- Placeholders to replace: the Icon images on the Exit/Resume buttons, party Portrait images, and the disabled `CitySplash` object behind PAUSE (assign art, then enable). HP/second bars are always full until party stats exist.
- C# compiled with Unity's compiler outside the editor. Not yet run in Unity or play-tested.

## Shared choice panel - 19 November 2026

- `Prefabs/ChoicePanel.prefab` is shared by VNEventCanvas (hub) and VNExploreCanvas (Explore/Rest/Loot/Boss). Choices use `UI/Choice/choiceFrame.png`, a pointer (`choicePointer.png`) that slides in on hover/selection (`ChoiceButtonVisual`), and `Fade.png` behind them.
- Choice1 is the template Explore/Rest/Loot/Boss copy for each choice; keep its text layout the same as Choice2/3.
- Edit the panel in context (open a canvas, then the ChoicePanel inside it) or with the Game view at 1920x1080. Opened alone, Prefab Mode previews at the Game view size, which made the choices look smaller than in game.
- If the panel goes missing from a canvas, run **Lazulite > Re-add Choice Panel to Canvases**.

## To do next - planned 18 November 2026 (chapter map + event content)

Nothing below is built yet. These are the decisions and tasks from the planning discussion.

### Decided
- **Chapter map:** a layered graph, not a strict tree. Each stage is a column of 1-3 nodes, and lines connect nodes in neighbouring stages. Paths can split and merge. It is generated once at chapter start, saved in GameSession, and the main scene offers only the nodes connected to the player's current node, replacing the current 2-3 random buttons.
- **Map rules:** no dead ends; every node after stage 1 has an incoming line; a node connects only straight or one slot up/down; no crossing lines; the last stage is one Boss node; node types are chosen from data weights with limits (for example, no Rest in stage 1 and no repeated type in a row on a path); some nodes are hidden as "?" until the player reaches the stage before them.
- **The map picks only the node type.** The specific event is still drawn from that type's JSON pool when the player enters.
- **Loot is its own node** with no fight. A won Fight/Boss gives a separate battle reward. Both currently read the same `loot.json`, so it must be split into a Loot-node pool and a battle-reward pool.
- **Drawing:** a node is an icon prefab placed at x = stage x spacing, y = slot x spacing. Each type's sprite comes from an Inspector lookup table (NodeLook), and states use separate sprites or tints. A line is a thin Image placed at the midpoint, sized to the distance and rotated to the angle. Use a Tiled image for a pattern line, Sliced for decorated ends, or three pre-drawn sprites (straight/up/down) for hand-drawn lines.

### Tasks
1. Commit and push the current uncommitted work. Add `Assets/_Recovery` to `.gitignore` first.
2. Get the story answer from the team: who the party is, where they are, what they want and what the bosses are. The GDD synopsis is still blank.
3. Write the design doc for event content: random pools for Explore (format exists), Rest, Loot node, battle reward and Boss intro/outro, plus main-scene return lines per type, including Fight variations.
4. Code: make Rest, Loot, Boss and main-scene lines data-driven and random, and split `loot.json` into the Loot-node and battle-reward pools.
5. Write the content-writer guide, a ready-made GPT prompt and templates. Rule: only gold and item effects until party HP/stats exist.
6. Build the map generator and save it in GameSession, then connect the main-scene choices to it.
7. Build the map view: node prefab, NodeLook table, DrawLine, node and line states and hidden nodes. Choose the line method based on the art team's answer.
8. Decide: node type weights, stages per chapter (4 now; the GDD says 3-5), where the map appears (HUD corner or full panel) and when hidden nodes reveal.

### Reference
- Unity example: https://github.com/silverua/slay-the-spire-map-in-unity (its README links demo/explanation videos)
- Algorithm write-up: https://kosgames.com/slay-the-spire-map-generation-guide-26769/
- Video: search YouTube for "I Remade Slay The Spire's Map Generator"

## Visual direction - user reference, 20 October 2026

- The user's latest dialogue mockup is the intended visual style. SharedGameHUD's current dark header, rectangular buttons and plain panels are functional placeholders, not an approved final visual design. The user confirmed the feature works and accepts it temporarily.
- Keep the full-screen illustrated background visible, with compact floating controls in the corners and no opaque full-width header strip. Party/Bag belong at the top left; the Menu/hamburger control belongs at the top right. Preserve the agreed dropdown actions. Chapter/stage/gold should be compact and visually unobtrusive.
- Preserve the illustrated character on the left, overlapping the dialogue area; the bright blue angular dialogue box with its offset white edge; the dark blue character nameplate; and the small white typing-complete indicator. Keep the user's existing artwork and layout as the basis.
- Restyle dropdowns and Party/Bag/Settings/Log panels to the same bright blue/white angular visual language when final artwork is available. The user will supply icons, including the hamburger icon. Do not expand the generic dark rectangular placeholder style into the final interface.
- Apply future visual changes through SharedGameHUD so both VN prefabs stay consistent. This note records the direction; the current working placeholder layout was not changed in this turn.

## UI refinements implemented - 20 October 2026

- Remove the redundant chapter tag. The middle chapter/stage display already communicates the chapter; retain that central information rather than displaying another chapter label.
- Hide UI: replace the visible Show UI button with a footer hint reading "Tap anywhere in the screen to show UI". Show the hint when the UI is hidden, then fade it completely after a few seconds. Tapping anywhere must still restore the UI after the hint disappears. The restoring tap should not also advance dialogue or choose an option.
- Settings: replace the volume and text-speed +/- buttons with sliders, in the style of Ren'Py preferences.
- Remove the fullscreen setting and its control.
- Dialogue logs: visually distinguish the speaker's name from the dialogue using lower opacity or a different colour, while keeping both readable.
- Implemented in SharedGameHUD, VNDialogueHistory, RunStatusUI and SharedGameHUD.prefab. The central display now reads Stage 1-1 / Gold rather than repeating Chapter 1. The hidden-UI footer holds for 2 seconds and fades over 1 second; a full-screen transparent input catcher still restores UI afterward and remains active through release plus one frame to prevent the restoring tap from advancing dialogue/choices.
- Volume uses a 0-100% slider; text speed uses a 5-120 characters/sec slider. Both update immediately and save their preferences when closing the panel or leaving the scene. Fullscreen controls/code were removed. Logs use blue bold speaker names and softer white dialogue at approximately 72% opacity; literal text is preserved when rendering rich-text styling.
- Both VN prefabs inherit these updates through the existing shared HUD. Compilation, prefab/scene references and 37 playback/history checks passed. Settings and footer layout previews were inspected; confirm slider dragging and tap-to-restore in Unity Play mode.
- Added ART_ASSET_CHECKLIST.md for forwarding to the art team: visual direction, prioritized UI assets, backgrounds, character/enemy sprites, equipment/item icons, export sizes/formats, dynamic-text exclusions and already-imported artwork.
- The final blue/white angular visual overhaul remains pending artwork, as described above; these changes refine the existing functional placeholders.

## Shared gameplay HUD - 20 October 2026

- Created Assets/Scenes/Prefabs/SharedGameHUD.prefab and nested the same asset in both VNEventCanvas and VNExploreCanvas. It replaces the old four-button TopBar and separate RunStatus strip. Party/Bag are on the left, chapter/stage/gold in the centre, and a text Menu button on the right. Icons can be added later to this shared prefab.
- The dropdown has Auto, Skip, Logs, Hide UI, Save (disabled), Settings, and Return to Main Menu. The bar stays visible during choices. Clicking outside closes the dropdown; Escape/gamepad Back closes panels or toggles the menu.
- Party and Bag open scrollable panels displaying the current GameSession character/item IDs, duplicate item counts and bag gold, or empty-state messages. Stats, equipment slots/actions and real character/item descriptions are still separate work.
- Auto waits for typing plus a 1.2-second reading delay; it pauses at choices. Skip completes typing and advances at 0.12-second intervals until choices, then switches off. Neither mode selects a choice. Dropdowns, panels and Hide pause playback. Manual dialogue clicks keep their existing advance behaviour.
- Logs retain up to 200 dialogue lines with speakers across scenes; New Game clears them. Hide uses CanvasGroups for dialogue and choices, with a fading footer and tap-anywhere restoration. Original interactability/opacity is restored when showing UI.
- Settings use sliders for volume and typing speed, with local preference persistence. Fullscreen was removed. Return to Main Menu shows an unsaved-run confirmation and uses the loading overlay. Game progress saving/Continue remain unimplemented; Save is deliberately disabled.
- Added SharedGameHUD, VNDialogueHistory and VNPlaybackPacing; Typewriter exposes typing state/reveal completion, and VNDialogueUI/ExplorationUI report shown dialogue lines. Removed VNDialogueUI's old TopBar hiding. ExploreScene had nine obsolete overrides and an obsolete removed-object entry for already-missing prefab objects; these were cleaned up, preserving its current dialogue/choice layout overrides.
- Project C# compilation, local/inherited prefab/scene reference validation, and 31 playback/history checks passed. Rendered dropdown/panel layout previews were inspected. A Unity Play test is still needed for actual input, panel scrolling and nested-prefab rendering.
- Next manual test: Play ExplorationScene; open Party, Bag and Menu; try Auto/Skip through dialogue and ensure they never choose options; check Logs, Hide/Show UI and Settings; enter Explore/Rest/Loot and verify the same bar remains visible during choices.

## Loading overlay - 20 October 2026

- Created Assets/Scenes/Prefabs/LoadingCanvas.prefab, a reusable full-screen overlay using the LoadingBar artwork, a blue gradient, white header, editable tip, globe illustration, large background lettering, white NOW LOADING text, separate animated dots, and a thin white progress bar along the bottom.
- LoadingScreenUI displays the player's device-local day/time as uppercase English ddd HH:mm (24-hour time), updating each second. Dots cycle through empty, one, two, and three dots every 0.35 seconds using unscaled time.
- MainMenuController now instantiates the prefab for New Game -> Loading -> ExplorationScene. No manual scene placement is required. The overlay survives scene activation and is removed after the destination's startup frame. Existing menu artwork and animation settings were preserved.
- Minimum Display Seconds is 1.5 on the prefab root. The progress bar follows asynchronous scene preparation and is paced across the minimum duration; slower loads wait until ready. Scene activation is held until the minimum time passes and the bar is full. Previous menu input is blocked while loading. Invalid/duplicate requests are rejected, and failures restore the menu controls.
- LoadingBackgroundGraphic draws the gradient without adding an image asset. The four LoadingBar PNGs were converted to Single sprites while preserving their original files.
- Project C# compilation and prefab/menu reference checks passed. A rendered layout preview was inspected. Isolated checks of the production loading coroutine passed for instant/slow/stalled loads, low/high frame rates, custom minimum durations, duplicate requests and load failures; these checks use Unity substitutes and do not replace a Unity Play test.
- Next manual test: open MainMenuScene, press Play, select New Game, verify the clock/dots/bar and minimum 1.5-second loading display, then arrival in ExplorationScene. Other gameplay scene transitions still use their existing flow; the prefab can be reused when wiring those later.

## Main menu setup - 20 October 2026

- Created Assets/Scenes/MainMenuScene.unity using the imported MainMenu artwork, separate MovingArtwork and MenuButtons groups, and editable TMP menu labels. Canvas reference size is 1920 x 1080, Match 0.5.
- Converted the eight MainMenu PNG imports to Single sprites so logos remain whole. Original PNG files are unchanged.
- Added MainMenuController and MainMenuButtonVisual. New Game resets an existing in-memory session before opening ExplorationScene; Exit quits a build and displays an explanation in the editor. Enabled buttons have pointer/keyboard selection decorations. Continue, Settings, and Credits are visibly disabled pending their features.
- MainMenuScene is first in the build scene list. Scene references and C# compilation passed; the scene still needs a Unity Play test.
- Added MainMenuParallax on Canvas/MenuController: smooth cursor follow and subtle tilt. Buttons stay fixed. It captures the user's edited transforms at runtime, uses a small runtime zoom for edge coverage, and restores the original transforms when disabled. All existing scene layout settings were preserved. C# compilation and scene reference checks passed; check the motion in Unity Play mode.
- Tuned motion per user preference: BottomText is under StaticArtwork and stays completely still. White LeftShape and RightBorder use gentle group movement (3, 2 canvas units). Logo and LogoBand share Extra Movement (9, 6); DarkBluePanel uses (19, 12); LogoShadow uses (27, 18). Extra Movement adds to group movement. Existing positions, sizes, rotations, and scales were preserved, including BottomText when reparented.
- Motion controls on MenuController: Tilt Degrees (2), Roll Degrees (0.2), Zoom (1.045), Smoothing (8). Higher Smoothing follows the cursor faster. Set Tilt Degrees and Roll Degrees to 0 for movement only. Tune each object's distance under Depth Layers / Extra Movement.
- MainMenuButtonVisual now animates enabled buttons on hover/keyboard selection: 1.06 scale, selection decoration 1.22 horizontal length, smooth color/fade and return, Animation Speed 14. Decoration extends left while its right edge stays fixed relative to the button. Leaving a button releases mouse selection so it shrinks. Disabled options remain inactive. Layout and parallax were preserved; C# compilation passed, with Unity Play testing still required.
- Title panel and saving remain future work. New Game loading is implemented above.

## Main menu design notes - 19 October 2026

- When building the main menu, teach the user step by step how to make it move slightly toward the cursor with smooth motion (cursor parallax), with an optional subtle tilt for a 3D appearance.
- Keep background, angled Lazelite logo/decorative shapes, and foreground decorations on separate layers if they should move at different speeds. Keep the menu buttons stable for easy clicking. Make movement small and ensure the background covers the screen at its furthest offset.
- Figma exports: decorative lettering such as the angled Lazelite logo and faint MAIN MENU can be part of artwork. Export any elements intended for independent movement separately, aligned to the same frame. Recreate Continue, New Game, Settings, Credits, and Exit as Unity buttons with TMP labels. Export the selection decoration separately with transparency. Export the actual menu frame without surrounding empty space.
- Planned screen flow: title panel -> main menu panel in MainMenuScene -> loading overlay -> ExplorationScene. Continue stays disabled until saving exists. Game Over integration follows combat/player death.
- This section records requested work; the menu, cursor effect, and loading transition have not been implemented by this note.

Updated: 14 October 2026

## Current goal

Finish Explore as a visual novel event. The flow is dialogue, choices in the area used for the portrait in `ExplorationScene`, an optional puzzle, then a result. The Explore choice should still hint at possible encounter types before entering the scene.

## Intended game loop

`ExplorationScene` is the VN choice hub. The player chooses an action, plays it, sees its outcome, and returns to the hub:

- **Explore:** Draw a random event, show its dialogue and player choices, apply the positive or negative result, then return.
- **Fight:** Enter a battle, resolve it, then return.
- **Rest:** Heal or use another rest option, then return.
- **Loot:** Choose a reward, then return. The rule for when Loot becomes available is still open.

A boss appears at the end of roughly three or four stages. Defeating the boss awards an item and starts the next chapter. For a four-stage chapter, the intended labels would be `1-1`, `1-2`, `1-3`, `1-4` (boss), then `2-1`. The exact number of stages and which actions advance the stage counter still need a decision. Exploration is menu/VN based, with no WASD movement. Shop exists in the draft spreadsheet and current UI choice list, but its place in this loop is undecided.

## What works now

- The Explore choice opens `ExploreScene`. This was tested in Unity.
- `GameSession` survives the move between scenes. This was tested in Unity. It currently holds gold, character IDs, and item IDs.
- Both exploration scenes have a reference to `Assets/Data/encounters.json`.
- `ExplorationUI` builds an Explore button label from up to three distinct encounter types in the JSON file. The button layout still needs testing with real data.
- `ExploreController` now validates the JSON, uses `weight` to choose an encounter, and creates the dialogue, choice, puzzle, chance, result, and return UI from the data. This compiles but still needs a Unity play test.
- The JSON file contains one placeholder encounter demonstrating direct, puzzle, and chance choices. Its success path is configured to award gold; the artifact ID remains a placeholder and is skipped by reward application.
- A Unity play test showed that relying on missing nested fields to be null rejected the sample choice. Choices now have an explicit `kind`; retest the sample in Unity.

## Encounter data

Each entry in `Assets/Data/encounters.json` starts with an `id`, `type`, `displayName`, `hint`, and `weight`, then includes dialogue, choices, and results. IDs should be unique. Weighted selection uses each encounter's `weight` relative to the total. It needs a Unity test with multiple entries. The complete content format is shown in `Assets/Data/encounters.json` and explained in `ENCOUNTER_CONTENT_GUIDE.md`. Artifact IDs remain placeholders until the item designer provides final IDs.

## Work left for Explore

1. Play-test the placeholder encounter in Unity: direct result, puzzle success and failure, chance result, gold update, and return to `ExplorationScene`.
2. Check the dialogue and button layout at the game's target resolution. Check that the Explore preview fits its hub button.
3. Test weighted selection after adding a second encounter and confirm that item IDs ending in `_TBD` are not added to inventory.
4. Have the friend add real encounter data using `ENCOUNTER_CONTENT_GUIDE.md` after the format is play-tested.
5. Confirm player data persists across repeated trips from the hub to Explore and back.

The Console test already confirmed that `ExploreScene` can read player data from `GameSession`. A resource display is optional UI work.

## Other scenes

- Later, overhaul `ExplorationScene` as the VN choice hub. It should show the player's inventory or backpack, characters, and chapter-stage counter. Keep this separate from the current `ExploreScene` event work.
- `RestScene` and `BattleScene` are in the scene list, but their gameplay is separate work.
- The Loot choice and boss-to-next-chapter transition are not implemented yet.
- `ShopScene` has not been created. The Shop branch in `ExplorationUI` also checks for `Fight` instead of `Shop`, so it cannot open yet.
- The choice list contains two `Explore` entries. This can show two Explore buttons. Decide whether that is intended.
- Battle integration will need an agreement with the friend building it about which player data it reads and what result it writes back.
