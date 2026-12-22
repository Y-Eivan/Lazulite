# Title screen: design (approved 20 Dec 2026)

## Intent
The game opens straight into the main menu. A short intro and a title screen give it a proper start: logo, the LAZELITE word whipping into the title art, then "press any key" into the main menu.

## Goals
- New `TitleScene`, the first scene the game opens; the main menu comes after it.
- Intro: black screen → logo (the girl icon) fades in → LAZELITE fades in below it → the main menu music starts → the logo fades out, the word stays → the word whips left fast with white flickers → full white flash ("boom") → the title art (`Title Sceen.png`) is there, the word exactly where the art has it.
- Title screen: "PRESS ANY KEY" bottom right, on the art's white strip, fading slowly in and out.
- On the title screen any key or click opens the main menu. The intro can't be skipped (changed 22 December).
- The music keeps playing into the main menu without restarting.

## Non-goals
- New sounds (none provided): only an empty slot for a boom sound.
- Changing where "return to main menu" goes: it still goes to the main menu, not the title.

## Approaches considered
1. **Editor builder + runtime controller** (picked): `Lazulite → Build Title Scene` makes the scene like the shop builder; a `TitleScreenController` runs the intro in code, timings in the Inspector. Matches the project's other scenes, and every piece is a normal object to move.
2. **Animator / Timeline clips:** tweakable in the Animation window, but hard to build by script and to make skippable. Not picked.

## Design
- **Art** in `Assets/Scenes/Assets/UI/Title/`: `title_logo.png`, `title_background.png`, and `title_word.png`, the LAZELITE word cut out of the title art (white on transparent) so the hand-off lines up exactly.
- **The bottom-right text:** the title art has no text there (the right strip is plain white), so it's a TMP label (Novecento Bold, navy) whose alpha pulses. No white square needed.
- **Music:** `TitleScene` stays out of `music.json`, so it's silent at first. When the word has faded in, the controller calls a new `MusicPlayer.PlayMusicFor("MainMenuScene")`; the main menu then finds the same track already playing and keeps it.
- **Build order:** the builder puts `TitleScene` first in the build list.

## Left to the builder
Exact timings and positions (all adjustable in the Inspector), the flicker pattern, a small shake on the boom.
