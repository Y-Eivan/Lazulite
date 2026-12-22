# Title Screen Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A `TitleScene` that opens the game: logo → LAZELITE → whip left with flashes → title art → PRESS ANY KEY → main menu, with the main menu music starting once the word is in.

**Architecture:** A pure C# timeline (`TitleIntro`) turns elapsed time into what each piece shows (alphas, word progress, flash, music cue), so it can be tested outside Unity. `TitleScreenController` advances the time, applies the frame and handles input. `TitleSceneBuilder` (Lazulite → Build Title Scene) builds the scene like the shop builder and puts it first in the build list. `MusicPlayer.PlayMusicFor` starts the main menu track early so the menu keeps it.

**Tech Stack:** Unity 6000.3.7f1, UGUI + TextMesh Pro, Input System. Checks: `dotnet build` of `Assembly-CSharp-Editor.csproj` (outputs in the scratchpad), a scratchpad console test project referencing `UnityEngine.CoreModule.dll`, and Python/PIL for the art.

**Spec:** `docs/superpowers/specs/2026-12-20-title-screen-design.md`

## Global Constraints

- Unity stays open: no batchmode. The user runs the menu item.
- Canvas 1920×1080, scaler matches width (0), like the shop.
- Keep each file's line endings (CRLF for most `.cs`). Hand-made `.meta` files get a random 32-hex GUID.
- No commits unless the user asks; the template's commit steps are skipped.
- The title art is 3840×2160. LAZELITE in it: x 56–855, y 1017–1142 (pixels from top-left).

## Review Focus

1. A key pressed during the intro skips to the title; the same press must not also open the main menu.
2. Skipping before the music cue still starts the music.
3. Mashing keys on the title screen loads the main menu once.
4. A window that isn't 16:9: the word must still land exactly on the art's LAZELITE.
5. Main menu reached later (pause → main menu, game over) doesn't replay the title or restart the music.

---

### Task 1: Title art

**Files:**
- Create: `Tools/cut_title_word.py`, `Assets/Scenes/Assets/UI/Title/` with `title_logo.png` (AlbumCov.png), `title_background.png` (Title Sceen.png), `title_word.png`, and their `.meta` files (Sprite, single, max size 2048)

**Interfaces:**
- Produces: `title_word.png` = the art's pixels x 48–863, y 1009–1150 (word box padded 8 px), white with alpha from how far each pixel is from the local blue background.

- [ ] **Step 1:** Write `cut_title_word.py <title art> <out png>`: background estimate = median of the non-text pixels around each text pixel (text = min channel > 200, dilated 3 px); alpha = clamp((R − bgR) / (255 − bgR)).
- [ ] **Step 2:** Check: compositing `title_word.png` (white × alpha) over a copy of the art with the word region replaced by its background estimate gives a mean error under 4 levels on the word box, and the word's alpha bbox matches x 56–855, y 1017–1142 ±2.
- [ ] **Step 3:** Copy the three PNGs with metas into `UI/Title/` (meta first).

### Task 2: Intro timeline

**Files:**
- Create: `Assets/Scenes/Scripts/TitleIntro.cs`
- Test: scratchpad `titletest/` console project (`TitleTests.csproj` links `TitleIntro.cs`, references `UnityEngine.CoreModule.dll`)

**Interfaces:**
- Produces: `[Serializable] class TitleIntro.Timings` with fields (defaults): `black 0.6, logoIn 0.9, wordDelay 0.2, wordIn 0.6, hold 1.2, logoOut 0.7, preWhip 0.25, whip 0.35, flickers 3, boomHold 0.08, flashOut 0.6, promptDelay 0.3, promptPeriod 2.4, promptMin 0.1`.
  `struct TitleIntro.Frame { float logoAlpha, wordAlpha, wordRise, wordWhip, flashAlpha, shake, promptAlpha; bool titleShown, musicCue, ready; }`.
  `static Frame Evaluate(float t, Timings k)`; `static float MusicCueTime(Timings k)` (= end of word fade-in); `static float BoomTime(Timings k)` (= end of whip); `static float ReadyTime(Timings k)` (= BoomTime + boomHold + flashOut).
  `wordRise` 0→1 eases the word up to the screen's middle during the logo fade-out; `wordWhip` 0→1 is the whip, ease-in (cubic). `ready` = the title is fully in and input may open the menu.

- [ ] **Step 1: Write the failing tests** (`Program.cs`, exit code 1 on failure):
  `Black_AtStart`: t=0 → logoAlpha 0, wordAlpha 0, titleShown false.
  `LogoThenWord`: at t = black + logoIn → logoAlpha 1, wordAlpha 0; at MusicCueTime → wordAlpha 1, musicCue true; just before → musicCue false.
  `LogoFadesWordStays`: after logo fade-out → logoAlpha 0, wordAlpha 1, wordRise 1, wordWhip 0.
  `WhipFlickers`: during the whip, flashAlpha has exactly `flickers` peaks above 0.4 and wordWhip rises monotonically to 1.
  `Boom`: at BoomTime → flashAlpha 1, titleShown true, shake > 0; at ReadyTime → flashAlpha 0, ready true; shake 0 by then.
  `PromptPulses`: before ReadyTime + promptDelay → promptAlpha 0; afterwards it stays within [promptMin, 1] after its first fade-in and reaches both ends over one period.
- [ ] **Step 2:** Run `dotnet run --project titletest` → fails (no `TitleIntro`).
- [ ] **Step 3:** Implement `TitleIntro.cs` (System.Math only; `[Tooltip]` on timings).
- [ ] **Step 4:** Run → all pass.

### Task 3: Music hand-off

**Files:**
- Modify: `Assets/Scenes/Scripts/MusicPlayer.cs`, `Assets/Resources/GameData/music.json` (`_readme` only)

**Interfaces:**
- Produces: `public static void PlayMusicFor(string sceneName)`: plays the track `music.json` lists for that scene (same crossfade as a scene change). No-op if the player or the entry is missing.

- [ ] **Step 1:** Add `PlayMusicFor` (uses `TryFindTrack` + `Switch`). `TitleScene` stays unlisted so it starts silent; say so in `_readme`.
- [ ] **Step 2:** `dotnet build` → succeeds; `music.json` still parses.

### Task 4: Title screen controller

**Files:**
- Create: `Assets/Scenes/Scripts/TitleScreenController.cs`

**Interfaces:**
- Consumes: Task 2 `TitleIntro`, Task 3 `MusicPlayer.PlayMusicFor`.
- Produces: serialized fields `TitleIntro.Timings timings; CanvasGroup black; Graphic logo; RectTransform word; Vector2 wordStart (732,-225), wordMiddle (732,0); RectTransform shakeTarget; float shakePixels 14; Graphic flash; TMP_Text prompt; AudioClip boomSound; string nextScene "MainMenuScene"`.

- [ ] **Step 1:** Update: `t += Time.unscaledDeltaTime`, apply `Evaluate` (word anchoredPosition = lerp wordStart→wordMiddle by wordRise, then →(0,0) by wordWhip; black hidden once titleShown; shake = random offset × shakePixels × shake). Music: call `PlayMusicFor(nextScene)` once when `musicCue` first turns true. Boom sound once at BoomTime (volume `GameSettings.SfxVolume`).
- [ ] **Step 2:** Input (keyboard any key, mouse buttons, gamepad any button, touch): before BoomTime → `t = BoomTime` and return (Review 1, 2); when `ready` → load `nextScene` once (Review 3).
- [ ] **Step 3:** `dotnet build` → succeeds.

### Task 5: Scene builder

**Files:**
- Create: `Assets/Scenes/Scripts/Editor/TitleSceneBuilder.cs`
- Modify: `PROJECT_PROGRESS.md`

**Interfaces:**
- Consumes: Task 1 sprites, Task 4 fields.
- Produces: `Lazulite/Build Title Scene` → `Assets/Scenes/TitleScene.unity`, inserted at build index 0.

- [ ] **Step 1:** Build, in draw order: Camera (black), `TitleCanvas` (+controller), `Background` (stretched art), `Black` (stretched, CanvasGroup), `Logo` (420×420 at (0, 275)), `WordFrame` (stretched) → `Word` (anchors = word box ÷ art size: min (0.0125, 0.4676), max (0.2248, 0.5329), offsets 0, so it scales with the art: Review 4), `Prompt` ("PRESS ANY KEY", Novecento Bold, navy, bottom-right, right-aligned, autosize 20–34, in the white strip x > 1585), `Flash` (white, alpha 0). `shakeTarget` = Background + WordFrame parent (`Stage`).
- [ ] **Step 2:** Insert the scene first in `EditorBuildSettings.scenes` (no duplicate), keep the rest in order. Nothing else loads by index (checked), and return-to-menu loads `MainMenuScene` by name (Review 5).
- [ ] **Step 3:** `dotnet build` → succeeds. Render PIL mock frames (logo + word, mid-whip, title + prompt) from the same positions and look at them.
- [ ] **Step 4:** `PROJECT_PROGRESS.md` entry.
