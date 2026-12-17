# Shop node: design (approved 17 Dec 2026)

## Intent
The run earns gold (events +20 to +80, Loot +20) but has almost nothing to spend it on. A Shop node lets the player turn gold into items, using the art team's Shop mockup (`ArtReference/shop.png`) and art (`Assets/Scenes/Assets/UI/Shop/`). The story has Antley, a robot, running it.

## Goals
- A new map node type, **Shop**, with its own scene.
- Exactly **one Shop per chapter map**, in columns 3 to 5.
- The shop screen from the mockup: 6 card slots, a COINS banner, the player's bag along the bottom, EXIT, and an info panel with PURCHASE / CANCEL.
- A text-only **Antley greeting** the first time the player enters a shop in a run.

## Non-goals
- Selling items, restocking, discounts, Antley's portrait and full tutorial (no art yet).

## Approaches considered
1. **Placement:** one guaranteed Shop mid-map (picked); a random weight like Loot (some maps would get none); guaranteed plus random extras. The user picked one guaranteed, so every chapter has a place to spend gold.
2. **Screen:** a VN-style dialogue scene with choices (cheap, but nothing like the mockup), or a dedicated screen built by an editor builder like the map (picked: matches the mockup and the project's builder pattern).

## Design
- **Map:** `MapNodeType.Shop` is added at the end of the enum, so saved maps keep their meaning. After types are assigned, the generator turns one Fight or Event node in columns 3–5 into the Shop. It prefers the node most paths pass through, so most routes can reach it. Settings live on `MapSettings` (`oneShopPerMap`, `shopFirstColumn`, `shopLastColumn`). The map shows it as **SHOP / ANTLEY'S**.
- **Scene:** `ShopScene`, built by **Lazulite → Build Shop Scene** and added to the build list. Node scene name `"ShopScene"` goes in `GameSession.SceneFor`, `BeginStage` and the stage rules. EXIT calls `CompleteStage("ShopScene")` (visited even when nothing was bought) and loads the map.
- **Stock:** 4–6 different random items, picked by `NodeRandom(RunRandom.ShopSalt)`, so the same node always offers the same stock. Each is in stock once. Empty slots show the empty-slot art.
- **Prices:** a new `price` on each item in `items.json`, from 8 to 30 coins: War Potion 12 and Necro Potion 15 as in the mockup, the rest by strength.
- **Buying:** tapping a card dims the screen and shows the item's name, description and price, with PURCHASE and CANCEL. PURCHASE is greyed with "NOT ENOUGH COINS" when gold is short. Buying takes the gold, adds the item to the bag, stamps OUT OF STOCK on the card, and updates COINS and the bag bar.
- **Bag bar:** ITEMS, TOTAL n, and the bag's items as icons (navy on white slots) with left/right arrows. The selected item's name sits in a tag above it.
- **Pause:** the shared pause HUD, as on the map.
- **Antley greeting:** shown once per run, on the first shop visit, in a simple text panel (name ANTLEY, no portrait) that closes on click. A saved run flag `metAntley` (added to `RunSave`) remembers it.
- **Fonts:** labels in Novecento Bold, the description in Montserrat SemiBold (as `ArtFontSetup` does).

## Left to the builder
- Exact positions are measured from the mockup at 1920×1080. Card size follows `shop_item_card.png`'s aspect.
- Price numbers for the items the mockup doesn't show.
