"""Splits the title art into the pieces the title scene moves on their own: LAZELITE (white on transparent)
and the city without it. The white strip on the right is a plain white image in the scene.

    python Tools/cut_title_word.py [title art] [word png] [city png]

The word slides over a black screen and stops exactly on the one in the art, so it has to be the same pixels.
BOX is where it sits in the 3840x2160 art; TitleSceneBuilder uses the same numbers to place it. If the art
changes, update both. Needs Pillow, numpy and scipy.
"""
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

ART = 'Assets/Scenes/Assets/UI/Title/title_background.png'
OUT = 'Assets/Scenes/Assets/UI/Title/title_word.png'
CITY = 'Assets/Scenes/Assets/UI/Title/title_city.png'
BOX = (48, 1008, 864, 1152)  # left, top, right, bottom
CITY_WIDTH = 3170  # the white strip starts here


def cut(art):
    """Returns the word's alpha (0-1) and the art behind it, both the size of BOX."""
    left, top, right, bottom = BOX
    pad = 40
    region = art[top - pad:bottom + pad, max(0, left - pad):right + pad].astype(float)
    text = ndimage.binary_dilation(region.min(-1) > 200, iterations=4)  # the letters and their soft edge

    # What's behind the letters: the art around them, blurred inwards.
    behind = np.zeros_like(region)
    weight = ndimage.gaussian_filter((~text).astype(float), 12) + 1e-6
    for c in range(3):
        behind[..., c] = ndimage.gaussian_filter(np.where(text, 0, region[..., c]), 12) / weight
    behind = np.where(text[..., None], behind, region)

    # The art is blue, so red tells white letters from the background best.
    alpha = np.clip((region[..., 0] - behind[..., 0]) / np.maximum(1, 255 - behind[..., 0]), 0, 1)
    # Only the letters and the one soft pixel around them: further out it's the art's own light texture,
    # which would show as a grey fringe on black.
    letters = ndimage.binary_dilation(alpha > 0.9, structure=np.ones((3, 3)))
    alpha[~letters] = 0
    crop = np.s_[pad:pad + bottom - top, left - max(0, left - pad):left - max(0, left - pad) + right - left]
    return alpha[crop], behind[crop]


def main():
    art_path = sys.argv[1] if len(sys.argv) > 1 else ART
    out_path = sys.argv[2] if len(sys.argv) > 2 else OUT
    city_path = sys.argv[3] if len(sys.argv) > 3 else CITY
    art = np.asarray(Image.open(art_path).convert('RGB'))
    alpha, behind = cut(art)
    word = np.full(alpha.shape + (4,), 255, np.uint8)
    word[..., 3] = np.round(alpha * 255)
    Image.fromarray(word).save(out_path)
    print(f'{out_path}: {alpha.shape[1]}x{alpha.shape[0]}')

    # The city shows through where the word was only for the instant both are moving: the blurred fill is enough.
    left, top, right, bottom = BOX
    city = art[:, :CITY_WIDTH].copy()
    city[top:bottom, left:right] = np.round(behind)
    Image.fromarray(city).save(city_path)
    print(f'{city_path}: {city.shape[1]}x{city.shape[0]}')


if __name__ == '__main__':
    main()
