# Lazulite progress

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
