# Explore encounter handoff

The example in `Assets/Data/encounters.json` is a template for the friend writing **Explore** events. Each event is entered from the VN choice hub and returns there after its result. It is placeholder content, not final game writing. Fight, Rest, Loot, and boss rewards are separate systems.

## How to add an event

1. Open `Assets/Data/encounters.json` in a text editor. Keep the outer `{"encounters": [...]}` structure.
2. Copy the complete `sealed_cache_example` object, paste it after the existing object inside the array, and put a comma between them.
3. Change the new `id` to a unique value, then replace its title, hint, dialogue, choices, and results. For each choice, set `kind` to `result`, `puzzle`, or `chance` and keep the matching outcome field.
4. Save the file. Unity will reimport it; the Explore preview and scene read the new entries automatically. Play from `ExplorationScene` and select Explore to check the flow.
5. If the data is incomplete, the Explore scene shows an error and the Unity Console identifies the encounter or choice to fix.

You do not need to add a new Unity scene or change C# for another event in this format. The workbook is a design reference; this JSON file is what the Explore scene reads.

## Using the friend's event rows

Map `event_id` to a stable lowercase encounter `id` (for example, `EVENT_001` becomes `event_001`), and each `option_id` and `option_text` to a choice `id` and `label`. An option with `success_rate` becomes a `chance` choice: copy the rate as `successRate` and write both outcomes as `successResult` and `failureResult`. Add the event's dialogue in `introLines` and the outcome text in each result's `lines`.

The playable effects currently supported are **gold changes** (`goldDelta`) and **item ID rewards** (`itemIds`). `ADD_GOLD` maps to positive `goldDelta`; `ADD_ITEM` maps to an item ID; `NONE` uses `0` and `[]`. Spreadsheet effects such as party damage, healing, or debuffs need the character stat and battle systems before they can work in Explore. Keep those ideas in the source notes for now instead of representing them as a gold change.

## What to make

Write **one complete encounter first** so we can test the full flow. After that works, add more encounters in the same format. For each encounter, provide:

- A unique, stable `id` in lowercase with underscores.
- A short `type` such as `Treasure`, `Character`, or `Danger`. This appears as a possible encounter hint on the Explore button. Use the same spelling for the same category.
- A short `displayName` and one-line `hint` that do not reveal the outcome.
- A positive integer `weight`; `1` is the default. Higher numbers make an encounter more likely.
- Two or three short `introLines` for the dialogue area.
- One to three `choices`, each with a unique `id`, a short button `label`, a `kind`, and the matching outcome.
- For an ordinary choice, a `result` with closing `lines`, `goldDelta`, and `itemIds`.
- For a puzzle choice, a `puzzle` with a `prompt`, two or three `options`, a zero-based `correctOptionIndex`, and both `successResult` and `failureResult`.
- For a chance choice, a `chance` with `successRate` from `0` to `1`, plus `successResult` and `failureResult`. For example, `0.7` means a 70% success chance. This matches the event outcomes in the draft spreadsheet.

Every branch needs a result, including leaving, failing, or declining. Keep button labels short enough to fit in the portrait-area buttons. A result can change gold with a positive or negative `goldDelta`; use `0` when gold does not change. Use an empty `itemIds` array when nothing is awarded.

## Artifact and item placeholders

The example uses `ARTIFACT_ID_TBD` in `itemIds`. Leave this as a placeholder until the item designer gives us the real, stable ID. In your notes, describe only **when the artifact is earned** and any story role it needs to serve. The item designer owns its name, stats, and effect. Placeholder IDs ending in `_TBD` appear in the result but are **not added to inventory**. Replace them before final testing. If an encounter does not award an item, use `"itemIds": []`.

## Scope for the first playable version

Use a multiple-choice puzzle, as shown by the example. It runs with the same choice buttons and needs no separate minigame assets. Write the puzzle answer so a player can understand it from the prompt; avoid relying on unfinished art. Keep encounter text brief enough for the dialogue box. The first test should prove that dialogue advances, either choice resolves, the puzzle can succeed or fail, rewards apply once, and returning to the hub preserves the result.

## Data format notes

Add entries inside the top-level `encounters` array, separated by commas. Keep JSON valid and all IDs unique. Each choice has a `kind` of `result`, `puzzle`, or `chance` and the matching field with the same name. Puzzles and chance choices use `successResult` and `failureResult` instead of a direct `result`. `correctOptionIndex` starts at `0`, so the first option is `0`, the second is `1`, and so on. Positive `goldDelta` gives gold; negative values remove gold, stopping at zero. `weight` is relative to other events: weight `2` is twice as likely as weight `1`.
