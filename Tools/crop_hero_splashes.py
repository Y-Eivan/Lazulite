"""Crops the art team's hero splashes (<Name>Splash_upscaled.png) into the Team page's tall art.

    python Tools/crop_hero_splashes.py <folder with the splashes> [output folder]

Each crop puts the face where the Team page expects it (HeroFaces in PauseScreenBuilder.Pages.cs, the
"face" values in PauseTeamScreen's Hero Art list), so new crops need no change in Unity. The crop also
leaves out the name written at the bottom of the splash. Needs Pillow.
"""
import sys
from pathlib import Path

from PIL import Image

OUT = Path(__file__).resolve().parent.parent / "Assets/Scenes/Assets/UI/Heroes"
SIZE = (1080, 1440)

# hero: (face in the splash, face in the crop, crop size), all 0-1 from the top left.
CROPS = {
    "raven": ((0.517, 0.2265), (0.53, 0.19), 0.545),
    "yves": ((0.523, 0.196), (0.55, 0.18), 0.563),
    "nero": ((0.507, 0.272), (0.52, 0.26), 0.578),
    "lumi": ((0.477, 0.2425), (0.52, 0.20), 0.534),
}


def main():
    source = Path(sys.argv[1])
    out = Path(sys.argv[2]) if len(sys.argv) > 2 else OUT
    for hero, (face, target, scale) in CROPS.items():
        art = Image.open(source / f"{hero.capitalize()}Splash_upscaled.png").convert("RGB")
        w, h = art.size
        left, top = (face[0] - target[0] * scale) * w, (face[1] - target[1] * scale) * h
        box = (left, top, left + scale * w, top + scale * h)
        assert left >= 0 and top >= 0 and box[2] <= w and box[3] <= h, f"{hero}: crop leaves the picture"
        art.resize(SIZE, Image.LANCZOS, box=box).save(out / f"hero_{hero}_tall.png", optimize=True)
        print(hero, [round(v) for v in box])


if __name__ == "__main__":
    main()
