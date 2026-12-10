# Lazulite — art team asset checklist

## Visual direction

Follow the existing VN dialogue mockup: illustrated city backgrounds, a character overlapping the left of the dialogue area, bright blue angular panels, offset white edges, and dark blue accents. Gameplay controls should be compact floating icons in the corners. The current dark rectangular HUD panels are temporary functional placeholders.

Target composition: **1920 × 1080, landscape**. Keep the centre clear for the scene and character artwork. Party/Bag go at the upper left, Menu at the upper right, and stage/gold information stays compact in the middle.

## 1. Needed first — shared gameplay UI

| Asset | What to deliver |
|---|---|
| Party icon | Transparent icon for the character/party panel. |
| Bag icon | Transparent inventory icon. |
| Menu icon | Hamburger icon for the dropdown. |
| Dropdown skin | Blue/white angular panel and button/selection decoration that match the dialogue mockup. |
| Dropdown icons | Auto, Skip, Logs, Hide UI, Save, Settings, Return to Main Menu. Auto needs a clear ON/OFF treatment; this may use runtime tint/text rather than separate images. |
| Common navigation | Close, Back, Confirm/Cancel and selection/hover decoration. Reuse these across panels. |
| Settings slider pieces | Track, filled portion and draggable thumb, reusable for volume and text speed. **No fullscreen control.** |
| Scrollbar pieces | Track and thumb for long dialogue logs and inventory lists. |
| Panel skins | Matching Party, Bag, Settings, Dialogue Log and confirmation-dialogue backgrounds/frames. Share components where possible. |

Supply a base icon that can be tinted in Unity. Provide separate hover/pressed/disabled artwork only when the design changes shape or detail. There is **no asset needed** for the fading “Tap anywhere in the screen to show UI” footer; that is live text.

## 1b. Chapter map (new)

Each chapter has a randomly generated map: columns of 1-3 nodes per stage, connected by lines, ending in one Boss node. Unity places every piece in code, so **do not draw a full map layout**. Draw only the pieces below.

| Asset | What to deliver |
|---|---|
| Node icons | One per type: **Explore, Fight, Rest, Loot, Boss, Hidden ("?")**. Transparent, 256 × 256, same size and padding. Boss may be larger or more decorated. These can double as the signage for each scene. |
| Node states | **"You are here" marker** (required). Visited, available (can pick next) and locked can be tinted in Unity, so draw separate versions only if the shape or detail changes, such as a glow or tick. |
| Map lines | **First tell us the line style.** **Pattern** (dashes, dots, chain): one small seamless segment that repeats, for example 64 × 8, or one dot sprite. **Hand-drawn** (brush strokes, curves): three shapes, *straight*, *going up* and *going down*, drawn to a node spacing we will send you. |
| Line states | Walked, available, unreachable and lines into the Boss. Tinting usually covers this; draw a special Boss line only if it should look different. |
| Map panel | Frame/background in the blue/white angular style. Size depends on whether the map is a corner minimap or a full panel; we will confirm. |
| Map button | HUD icon to open the map, matching the Party/Bag/Menu icons. |



- Character portrait/card frame, selected-card decoration and empty party slot.
- Equipment slot/frame and empty-slot appearance for each equipment category once the categories are agreed.
- Inventory item slot/frame and selected-item decoration.
- Gold/currency icon and any approved stat icons, such as HP, attack and defence.
- HP bar track/fill and optional frame, reusable across party members.
- Character portrait thumbnail for each approved hero.
- One icon per item, equipment piece and artifact in the content team's final list. Use the same IDs/names as the data files. Artifacts and unfinished heroes may remain placeholders until that list is ready.

Names, quantities, stat values, descriptions and rarity labels stay editable text in Unity. Design any rarity colours/frames only after the rarity system is agreed.

## 3. Backgrounds

| Background | Requirement |
|---|---|
| Exploration locations | Final backgrounds for the approved chapter locations. The game is VN/menu based; no WASD exploration map is required. |
| Event variants | Additional location/event views only where the encounter needs them. Explore, Rest and Loot can share a background when the location is the same. |
| Rest location | Camp/safe-area artwork if the story/design uses a distinct rest location. |
| Battle and boss locations | Coordinate the required views and character placement with the combat developer. |
| Main menu | Existing layers are imported; supply revisions or extra foreground/background layers if needed for cursor parallax. |
| Game Over | Background/decorations matching the approved design; Retry and Quit remain live UI labels. |
| Title screen — later | Lower priority for now; the title screen has been deferred. |

Export backgrounds at **1920 × 1080 minimum**, or **3840 × 2160** for a higher-resolution master. For parallax layers, use aligned full-frame exports with transparency and artwork extending beyond the visible edges to allow movement.

## 4. Character and enemy sprites

- **VN character sprites:** transparent standing/waist-up or bust compositions matching the approved reference, one set per speaking character. Provide a neutral expression first, then the expressions required by the script.
- Keep the same canvas, character size, foot/body alignment and anchor position across a character's expression variants so swapping sprites does not make them jump.
- Export VN sprites with enough resolution for the intended on-screen size; around **1500–2000 pixels tall** is a useful source target for a large foreground character. Keep uncropped source artwork.
- **Portraits:** square head/face crops for party cards, around **512 × 512**.
- **Combat sprites and enemies:** coordinate pose, facing, animation format and required states with the combat developer before producing the set. These may differ from the VN sprites.
- **Later effects:** damage, healing, buffs/debuffs, block/dodge/stagger and skill effects according to the final combat requirements.

## 5. Already imported — reuse unless revisions are requested

| Group | Current files |
|---|---|
| Dialogue UI | `dialogueBox.png`, `nameBox.png`, `finishedTextIndicator.png` |
| Main menu | `BgTopLeft.png`, `BgTopLeft2.png`, `lazelite.png`, `lazeeliteBG.png`, `lazeliteBG2.png`, `pictureMask.png`, `Main menu2 1.png`, `buttonSelect.png` |
| Loading screen | `Group 12.png` (globe illustration), `recplayer.png`, `Now Loading....png` (large background lettering), `bars.png` |
| Working backgrounds | `BG_mainmenu.png`, `BG_placeholder.png`; confirm which backgrounds are final and which need replacements. |

The loading screen's day/time, foreground loading text/dots, progress fill and tip are live Unity UI. **Do not bake the clock, animated dots, tips or progress into the artwork.**

## 6. Export and handoff

- **PNG with transparency** for icons, character sprites and individual UI pieces. Backgrounds can be opaque PNGs.
- Export icons at **256 × 256**; item icons at **256 × 256 or 512 × 512**. Keep consistent padding and stroke weight within each icon family.
- Deliver panels at their intended size in a 1920 × 1080 composition, plus a screenshot showing placement. Separate borders, fills and decorations where they need independent resizing or animation. Preserve angled corners when planning resizable panels.
- Include the editable Figma/source files, font names/files as applicable, colour palette and any export notes.
- Keep functional text separate: button labels, dialogue, speaker names, chapter/stage/gold, item descriptions and values. Decorative background lettering and the logo can remain artwork.
- Use consistent filenames tied to the content IDs, for example `hero_<id>_portrait.png`, `hero_<id>_neutral.png`, `item_<id>_icon.png`, `bg_<location>.png` and `ui_<name>.png`.
- Suggested folders: `UI/Icons`, `UI/Panels`, `UI/Controls`, `Backgrounds`, `Characters/<id>`, `Enemies/<id>`, `Items`, `Effects`.
- Prioritize **shared HUD icons + panel/slider skins**, then the first playable chapter's backgrounds, characters and item icons. Remaining chapters and combat-specific animation/effects follow the approved content list.
