# Art handoff (16 December 2026)

The PNGs here are the Figma screens the art team sent, kept as references (outside `Assets`, so Unity ignores them). The art itself was renamed and copied into the project:

| Folder | What's in it |
|---|---|
| `Assets/Scenes/Assets/UI/Heroes/` | For each hero: `hero_<id>_card_blue.png` and `_card_white.png` (portrait + angular shape + name), `hero_<id>_list_row.png` (hexagon head + name, for the team-select side bar), `hero_<id>_tall.png` (standing art, 864×1152, for the Team page's 1/2/3 slots) |
| `Assets/Scenes/Assets/UI/MainMenu/` | `menu_shard_<id>.png`: the diagonal hero shard behind the main menu, one per hero |
| `Assets/Scenes/Assets/UI/Pause/` | The 3 big buttons (`pause_button_face` + `pause_button_shadow`), their icons (backpack, map, team) and `gold_counter_tag` |
| `Assets/Scenes/Assets/UI/TeamParty/` | Slot frame, side bar background, numbers 1–3, the "EMPTY" slot |
| `Assets/Scenes/Assets/UI/Shop/` | Item card, name tag, empty slot, "OUT OF STOCK", coins banner, info panel, items bar, Purchase/Cancel/Exit buttons, gold icon, arrow, bag slot |
| `Assets/Resources/ItemIcons/` | Item icons named by item id. The battle's Items menu uses them automatically; items without one keep a placeholder |
| `Assets/Resources/Music/` | `music_title`, `music_boss_02`, `music_boss_03` (in Resources so `MusicPlayer` can load them by name; which scene plays which is `Resources/GameData/music.json`) |
| `Assets/Fonts/` | Novecento DemiBold and Normal (not used: Novecento has no lowercase, so dialogue in it is all caps), next to the Bold used for labels. Reading text uses Montserrat SemiBold instead (free, SIL Open Font License, github.com/JulietaUla/Montserrat; the licence is inside the .ttf) |

New images get sprite import settings automatically (`ArtImportSettings.cs`).

**Not imported** (left in the art team's folder, not game-ready yet): boss concept art and sprite sheets (Experiment 819, Sludge Core, W.ASTES and binlets, a miniboss idea), and the hero battle sprite sheets (JPGs on a black background: they need cutting into frames with a transparent background).

## Still needed from the art team

- Item icons for **Broken Shield, Necro Potion, Rage Potion, Vampire Syringe, Protein Powder** (the Backpack mockup shows Necro, Rage and Vampire Syringe icons, but they weren't exported).
- **Antley** (the shop robot) and the **Guardian Mech** (the final boss in the story).
- Notes for the Pause and Shop screens: their `Notes.txt` files are copies of the Team Party notes.
- Music for the map, events and normal fights (only the title and two boss tracks so far).
- Fonts: **Lazulite → Apply Fonts (Novecento labels, Montserrat dialogue)** puts Novecento Bold on every label and Montserrat SemiBold on dialogue, choices, item descriptions and tips.
