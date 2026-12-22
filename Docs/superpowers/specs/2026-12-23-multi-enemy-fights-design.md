# Multi-enemy fights - design (approved 23 December 2026)

**Why:** fights should feel more varied, and later chapters should be harder. Until now a "group" was one sprite with everyone's HP and attack added together.

## What it does

- **Separate enemies:** a fight has 1-3 real enemies, each with its own HP, statuses, turn and death. The fight is won when all are down.
- **How many:** rolled from the run seed per Fight node, so Restart and Continue give the same fight. The chances move in a straight line from the chapter's first fight stage to its last:

| Chapter | 1 enemy | 2 enemies | 3 enemies |
|---|---|---|---|
| 1 | 85 -> 60% | 15 -> 40% | none (Raven is alone) |
| 2 | 45 -> 25% | 45 -> 50% | 10 -> 25% |
| 3+ | 15 -> 5% | 45 -> 35% | 40 -> 60% |

- **Which:** each one is picked at random from Loader Bot, Lazer Drone, Tzer Crab and Toxic Slime. Repeats are allowed.
- **Targeting:** click an enemy or press Tab to mark it. Attack and Special hit the marked one. If it goes down, the mark moves to another living enemy.
- **Enemy turn:** every living enemy attacks once, at the hero who just acted (so shields and Eastern Blade stay useful), or the first standing hero if that one is down.
- **Bars:** a small HP bar over each regular enemy; the top bar shows the marked one.
- **Stats before scaling:** Lazer Drone 40 HP / 5, Toxic Slime 45 / 6, Loader Bot 50 / 7, Tzer Crab 50 / 8. The old "at least 15 damage a hit" rule is gone.
- **Scaling (HP and damage):** chapter 1 +0%, chapter 2 +10%, then 5 more each chapter (+15%, +20%...). It is the total, it doesn't stack.
- **Bosses:** alone, with their own stats in their own chapter. From chapter 4 the last boss repeats and gets the chapter's bonus.
- **Look (added after approval):** enemies keep their full size in a group and overlap, front ones over back ones.
- **Event fights:** their enemies are separate too.
- **Items:** War Potion and Devil's Lottery affect every living enemy, as their descriptions already said.

## Approaches

1. **Real separate units (picked).** Copies of the scene's enemy object are made when the fight starts. No scene edit, and every enemy keeps its art and animations.
2. Keep one combined enemy and only show more sprites. Cheaper, but there'd be nothing to target and no enemy could die early.
3. Place three enemy slots in the scene by hand. More setup, and re-running Setup Battle UI would have to know about them.

## Constraints and non-goals

- Numbers live in `enemies.json`, so changing them needs no code.
- No new enemy art, attack patterns, area attacks or bigger rewards for bigger groups.
- Heroes don't get stronger over a run, so scaling stays gentle (2-3 normal hits through chapter 4).
