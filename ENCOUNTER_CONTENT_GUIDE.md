# Explore encounter handoff

`Assets/Data/encounters.json` holds the **Event** node's random events. The 10 events from the team's "Lazelite - Encounters & Random Events" doc (ENC_01 to ENC_10) are in it. Their intro and result lines are placeholder writing; replace them freely. Each event is entered from an Event node on the map and returns to the map after its result.

Heroes, items and enemies that events refer to live in `Assets/Resources/GameData/`: `characters.json`, `items.json` and `enemies.json`. Use the ids from those files. Regular enemies with their own sprites: `loader_bot`, `lazer_drone`, `tzer_crab`, `toxic_slime`.

## How to add an event

1. Open `Assets/Data/encounters.json` in a text editor. Keep the outer `{"encounters": [...]}` structure.
2. Copy a whole event that looks like the one you want (for example `enc_07` for a simple one, `enc_04` for one with fights), paste it after the last event inside the array, and put a comma between them.
3. Change the new `id` to a unique value, then replace its title, hint, dialogue, choices and results.
4. Save the file. Unity reimports it and the Explore scene reads it automatically.
5. If the data is incomplete or an id is misspelled, the Explore scene shows an error and the Unity Console names the event and choice to fix.

You don't need a new Unity scene or any C# for a new event in this format.

## An event

- `id`: unique, lowercase with underscores (`enc_11`).
- `type`: a short category (`Risk & Reward`, `Combat Ambush`...).
- `displayName`: the title shown as the speaker name. `hint`: one line that doesn't give away the outcome.
- `weight`: how likely it is compared with other events. All 10 use `10`; `20` would be twice as likely.
- `requiresHero` (optional): the event only appears when this hero is in the party. `enc_05` (Lumi's memory) uses `"lumi"`.
- `introLines`: two or three short lines.
- `choices`: one to three.

## A choice

- `id` (unique inside the event), `label` (the button text) and `kind`: `result`, `chance`, `puzzle` or `fight`.
- `requiresHero` (optional): the button is hidden unless that hero is in the party. Use it for every option that names a hero, like "Destroy it from afar (Nero)". The run starts with Raven only, so every event needs at least one choice without a hero requirement.
- `goldCost` (optional): paid when the choice is picked. The button is greyed out when the party can't afford it. Write the price in the label too.
- `costItemIds` + `costPartyHp` (optional): pays one of the first item in the list that the party has; with none of them, every hero loses `costPartyHp` HP instead (`enc_09`).

What each kind needs:

- `result`: a `result`.
- `chance`: a `chance` with `successRate` from `0` to `1` (`0.5` = 50%), plus `successResult` and `failureResult`.
- `puzzle`: a `puzzle` with a `prompt`, two or three `options`, `correctOptionIndex` (the first option is `0`), plus `successResult` and `failureResult`.
- `fight`: a `fight` (below). An optional `result` with `lines` is shown just before the battle.

## A result

Every result needs `lines`. Everything else is optional; leave out what doesn't change.

| Field | What it does | Example |
|---|---|---|
| `goldDelta` | Gold up or down (never below 0). | `50`, `-15` |
| `itemIds` | Gives all of these items. | `["adrenaline_shot"]` |
| `randomItems` | Gives **one** of these bundles, picked at random. Used for "X or Y" rewards. | `[{"itemIds": ["medkit"]}, {"itemIds": ["bandages", "bandages"]}]` |
| `partyHpDelta` | HP change for every hero. Events never drop anyone below 1 HP. | `-15` |
| `partyHealPercent` | Heals every hero by this % of their max HP. | `20` |
| `partySpPercent` | Restores this % of every hero's max SP. | `25` |
| `partyMaxHpDelta` | Permanent max HP change for every hero. | `20` |
| `heroId` + `heroHpDelta` | HP change for one hero. | `"raven"`, `-20` |
| `buffs` | Bonuses that last a number of stops: `stat` is `atk` (% damage), `skill` (% special damage) or `def` (% less damage taken). Leave out `heroId` for the whole party. | `[{"heroId": "raven", "stat": "atk", "amount": 30, "stages": 2}]` |
| `nextStageGold` | Gold paid when the next stop is finished. | `40` |

A "stage" is one stop on the map. A buff from an event starts counting at the next stop, so `"stages": 1` covers the next fight or event.

## A fight

| Field | What it does |
|---|---|
| `enemyIds` | Enemies from `enemies.json`. Repeat an id for two of the same: `["lazer_drone", "lazer_drone"]`. |
| `enemyHpPercent` | The enemies start with this % of their HP (`80` = "start at -20% HP"). Leave out for full HP. |
| `shieldHeroId` + `shieldAmount` | That hero starts the fight with a shield that absorbs this much damage. |
| `winResult` | The result shown back in the event after winning. Its rewards are the fight's reward. |

Losing an event fight ends the run, like any other fight. **For now the battle has one enemy slot**, so several enemies are combined into one stand-in with their total HP and attack, shown with the Experiment 819 sprite. It will use the real enemies once fights support more than one.

## Placeholders

Item ids ending in `_TBD` are allowed: the result says a reward is pending, and nothing is added. Every other item id must be in `items.json`.
