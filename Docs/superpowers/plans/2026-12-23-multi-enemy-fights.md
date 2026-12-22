# Multi-enemy fights Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Fights with 1-3 separate enemies, lighter stats and +10/15/20% chapter scaling.

**Architecture:** `EnemyBalance` (pure C#) does the maths from `enemies.json`. `BattleManager.Enemies.cs` owns the list of enemies, the marked target and their layout, cloning the scene's enemy object. `EnemyHealthBars` draws the small bars and marker on the battle canvas.

**Tech Stack:** Unity 6000.3.7f1, UGUI + TextMesh Pro, Input System. Console tests outside Unity, then a scripted Play-mode run in the open editor.

**Spec:** `docs/superpowers/specs/2026-12-23-multi-enemy-fights-design.md`

## Global Constraints

- No commits unless the user asks. Keep CRLF in files that use it. Don't edit `BattleScene.unity`.
- Same seed and node = same enemies.
- A Play-mode test must not change the user's save file.

## Review Focus

1. The marked enemy dies (hit, bleed or deflect): the mark moves to a living one, never a dead one.
2. The last hero goes down halfway through the enemies' turn: the rest don't attack, and the fight is lost once.
3. The last enemy dies on its own turn (deflect) or from bleed: the fight is won once.
4. Restart after some enemies died: the same group comes back at full HP and in place.
5. An unknown enemy id: skipped with a warning; if none are left, the scene's enemy is used.

## Tasks

- [x] **1. Balance.** Create `Assets/Scenes/Scripts/EnemyBalance.cs`; modify `GameData.cs`, `enemies.json`.
  - `float BonusPercent(EnemyFile, int chapter)`; `int Scale(int value, EnemyFile, EnemyDef, int chapter)`; `int GroupSize(EnemyFile, int chapter, int stage, int stagesPerChapter, System.Random)`; `string[] PickGroup(...)`.
  - Tests: bonus 0/10/15/20/25 for chapters 1-5; chapter bosses unscaled in their own chapter, +20% in chapter 4; measured group sizes within 1.5 points of the table at stages 1 and 5; never 3 in chapter 1; same seed gives the same group.
- [x] **2. Battle.** Create `BattleManager.Enemies.cs`; modify `BattleManager.cs`, `.Run.cs`, `.Effects.cs`.
  - `enemies`, `Unit Target`, `SelectEnemy(int)`, `SelectNextEnemy()`, `AllEnemiesDown()`, `EnemyDowned(Unit)`, `FightName()`.
- [x] **3. Bars and marker.** Create `EnemyHealthBars.cs`.
- [x] **4. Verify.** Compile in Unity; scripted Play-mode run covering Review Focus 1-5 plus screenshots of 1, 2 and 3 enemies and a boss.
- [x] **5. Docs.** `PROJECT_PROGRESS.md`, `TEAM_TODO.md`, `ENCOUNTER_CONTENT_GUIDE.md`.
