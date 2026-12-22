# Cuts the art team's enemy sprite sheets into the battle's animation frames.
#
# Each sheet (Assets/Scenes/Assets/Sprites/CharacterEnemy/Enemies/Sprites) is an AI-made grid of poses on
# a black background. This finds every pose, removes the background (keeping the black outline), mirrors
# the enemy to face left at the party, and pads every frame of one enemy to one canvas with the feet on
# the same row, so Unity's centred pivot puts the feet on the battle floor (ENEMIES[...]['ground_y']).
# Output: Enemies/Animations/<BossType>/<Clip>_<n>.png. Then in Unity: Lazulite > Build Enemy Animations.
#
#   pip install numpy scipy pillow
#   python Tools/cut_enemy_sheets.py                    cut every enemy in ENEMIES
#   python Tools/cut_enemy_sheets.py TzerCrab           cut one enemy
#   python Tools/cut_enemy_sheets.py --labels "x.png"   save x_labels.png with every pose numbered row,column
#                                                       (use those numbers in ENEMIES for a new sheet)
#   --preview DIR                                       also save a contact sheet per enemy to check alignment
#
# Frame ids are "row,column" from --labels. "a+b" merges pieces into one frame (a shot that left the
# gun), "!g" puts a flying enemy's frame on the ground (its death). The clip's play order and speed are
# in BattleUISetup.cs (EnemyArts); the Unity scale there must match 'scale' here.
import argparse, os, json
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

ENEMY_DIR = 'Assets/Scenes/Assets/Sprites/CharacterEnemy/Enemies'

def fg_mask(arr, mode):
    if mode == 'alpha':
        return arr[..., 3] > 110
    return arr[..., :3].max(-1) > 22

def find_boxes(path, mode, grow=10, min_area=150):
    arr = np.asarray(Image.open(path).convert('RGBA')).astype(np.int16)
    fg = fg_mask(arr, mode)
    grouped = ndi.binary_dilation(fg, iterations=grow)
    lab, n = ndi.label(grouped)
    boxes = []
    for i, sl in enumerate(ndi.find_objects(lab)):
        ys, xs = sl
        sub = fg[sl] & (lab[sl] == i + 1)
        if sub.sum() < min_area: continue
        yy, xx = np.nonzero(sub)
        boxes.append([int(xs.start + xx.min()), int(ys.start + yy.min()), int(xs.start + xx.max() + 1), int(ys.start + yy.max() + 1), i + 1])
    # rows by vertical centre
    boxes.sort(key=lambda b: (b[1] + b[3]) / 2)
    rows, cur = [], []
    for b in boxes:
        cy = (b[1] + b[3]) / 2
        if cur and cy - np.mean([(c[1] + c[3]) / 2 for c in cur]) > 60:
            rows.append(cur); cur = []
        cur.append(b)
    if cur: rows.append(cur)
    rows = [sorted(r, key=lambda b: b[0]) for r in rows]
    return arr, rows, lab


# Unity places the enemy object at y = 0.25 with a centred pivot; frames are padded so the
# feet land on GROUND_Y in world units. PPU 64 like the bosses.
PPU = 64
OBJECT_Y = 0.25

ENEMIES = {
    'LoaderBot': dict(
        sheet='loader bot.png', mode='rgb', flip=True, prescale=1.0, scale=1.6, ground_y=-2.9,
        band=(0.8, 1.0), anims={
            'Idle': ['0,0', '0,1', '0,2', '0,3'],
            'Attack': ['2,0', '2,1', '2,2', '2,3', '2,4', '2,5'],
            'Hurt': ['4,2', '4,3'],
            'Die': ['5,0', '5,1', '5,2', '5,3', '5,4', '5,5', '5,6'],
        }),
    'LazerDrone': dict(
        sheet='security drone(1).png', mode='rgb', flip=False, prescale=1.0, scale=1.35, ground_y=-2.9,
        hover=48, band=(0.0, 0.3), anims={
            'Idle': ['0,0', '0,1', '0,2', '0,3', '0,4', '0,5', '0,6'],
            'Attack': ['2,0', '2,1', '2,2', '2,3', '2,4+2,5', '2,6', '2,7'],
            'Hurt': ['4,0', '4,1'],
            'Die': ['4,2', '4,3', '4,4', '5,1!g', '5,2!g', '5,3!g', '5,4!g'],
        }),
    'TzerCrab': dict(
        sheet='tzer crab(1).png', mode='rgb', flip=False, prescale=1.0, scale=1.25, ground_y=-2.9,
        band=(0.7, 1.0), anims={
            'Idle': ['0,0', '0,1', '0,2', '0,3', '0,4', '0,5'],
            'Attack': ['1,0', '1,1', '1,2', '1,3', '1,4', '1,5'],
            'Hurt': ['3,0', '3,1'],
            'Die': ['3,2', '3,3', '3,4', '3,5'],
        }),
    'ToxicSlime': dict(
        sheet='toxic slime.png', mode='alpha', flip=True, prescale=0.5, scale=1.5, ground_y=-2.9,
        band=(0.3, 1.0), gray_anchor=True, anims={
            'Idle': ['1,0', '1,1', '3,1'],
            'Attack': ['1,0', '1,2+0,0', '1,3', '1,4'],
            'Hurt': ['3,0'],
            'Die': ['3,0'],
            '_Puddle': ['2,4+2,5+2,6'],
        }),
}


def frame_mask(arr, mode, boxes, lab):
    """Opaque pixels of one frame: the sprite plus a ring that restores its black outline.
    Only this frame's own pieces count, so a neighbour's leg inside the box is left out."""
    inside = np.isin(lab, [b[4] for b in boxes])
    if mode == 'alpha':
        fg = (arr[..., 3] > 110) & inside
        return fg, fg
    fg = (arr[..., :3].max(-1) > 22) & inside
    # small enclosed gaps (dark interior details) stay solid
    filled = ndi.binary_fill_holes(fg)
    holes, n = ndi.label(filled & ~fg)
    if n:
        sizes = ndi.sum(np.ones_like(holes), holes, range(1, n + 1))
        big = np.isin(holes, [i + 1 for i, s in enumerate(sizes) if s >= 400])
        filled &= ~big
    ring = ndi.binary_dilation(filled, structure=np.ones((3, 3), bool), iterations=3)
    return fg, ring


def anchor(fg, band, gray_mask=None):
    lab, n = ndi.label(ndi.binary_dilation(fg, iterations=2))
    if n == 0:
        raise ValueError('empty frame')
    sizes = ndi.sum(fg, lab, range(1, n + 1))
    main = (lab == (int(np.argmax(sizes)) + 1)) & fg
    ys, xs = np.nonzero(main)
    rows = np.bincount(ys - ys.min())
    bottom = ys.min() + max(i for i, c in enumerate(rows) if c >= 3)
    top = ys.min()
    hgt = bottom - top
    b0, b1 = top + band[0] * hgt, top + band[1] * hgt
    sel = main.copy()
    if gray_mask is not None:
        sel &= gray_mask
    yy, xx = np.nonzero(sel)
    keep = (yy >= b0) & (yy <= b1)
    if keep.sum() < 10:
        yy, xx = ys, xs
        keep = (yy >= b0) & (yy <= b1)
    return float(np.median(xx[keep])), int(bottom)


def compose(parts):
    """parts: (img, ax, ay, dx, dy) placed with their anchor at (dx, dy). Returns [img, ax, ay]."""
    big = 2000
    canvas = Image.new('RGBA', (big, big), (0, 0, 0, 0))
    cx, cy = big // 2, big // 2
    for img, ax, ay, dx, dy in parts:
        canvas.alpha_composite(img, (int(round(cx + dx - ax)), int(round(cy + dy - ay))))
    l, t, r, b = canvas.getbbox()
    return [canvas.crop((l, t, r, b)), cx - l, cy - t]


def clip_below(img, ay, sink):
    """The frame moved down by `sink` px with everything under the ground row cut off."""
    a = np.asarray(img).copy()
    cut_row = int(round(ay - sink))
    a[max(0, cut_row):] = 0
    return Image.fromarray(a, 'RGBA')


def scaled(frame, k):
    img, ax, ay = frame
    w, h = max(1, round(img.width * k)), max(1, round(img.height * k))
    return [img.resize((w, h), Image.NEAREST), ax * k, ay * k]


def melt_into_puddle(barrel, puddle):
    """No death row on the sheet: the barrel sinks into its own slime, which splashes and settles."""
    bimg, bax, bay = barrel
    pimg, pax, pay = puddle
    a = np.asarray(pimg).copy()
    settle_row = int(pimg.height * 0.6)
    a[:settle_row] = 0
    settled = Image.fromarray(a, 'RGBA')
    frames = [[bimg, bax, bay]]
    for sink_part, puddle_k in ((0.3, 0.55), (0.65, 0.8)):
        sink = bay * sink_part
        p = scaled(puddle, puddle_k)
        frames.append(compose([
            (clip_below(bimg, bay, sink), bax, bay - sink, 0, 0),
            (p[0], p[1], p[2], 0, 0),
        ]))
    frames.append([pimg, pax, pay])
    frames.append(compose([(settled, pax, pay, 0, 0)]))
    return frames


def cut_enemy(name, cfg, SHEET_DIR, OUT_DIR):
    arr, rows, lab = find_boxes(os.path.join(SHEET_DIR, cfg['sheet']), cfg['mode'])
    boxes = {f'{r},{c}': b for r, row in enumerate(rows) for c, b in enumerate(row)}
    src = arr.astype(np.uint8)
    hover = cfg.get('hover', 0)

    gray = None
    if cfg.get('gray_anchor'):
        rgb = arr[..., :3]
        gray = ((rgb.max(-1) - rgb.min(-1)) < 30) & (rgb.max(-1) > 35)

    cut = {}  # anim -> list of (rgba image, ax, ay) in prescaled pixels, ay = ground row
    for anim, specs in cfg['anims'].items():
        frames = []
        for spec in specs:
            on_ground = spec.endswith('!g')
            ids = spec.replace('!g', '').split('+')
            bxs = [boxes[i] for i in ids]
            fg, ring = frame_mask(arr, cfg['mode'], bxs, lab)
            ax, ay = anchor(fg, cfg['band'], gray)
            ys, xs = np.nonzero(ring)
            x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
            rgba = src[y0:y1, x0:x1].copy()
            rgba[..., 3] = np.where(ring[y0:y1, x0:x1], 255, 0)
            rgba[rgba[..., 3] == 0] = 0
            img = Image.fromarray(rgba, 'RGBA')
            ax, ay = ax - x0, ay - y0
            if not on_ground:
                ay += hover  # flying units hover above the ground line
            frames.append([img, ax, ay])
        cut[anim] = frames

    if '_Puddle' in cut:
        cut['Die'] = melt_into_puddle(cut['Die'][0], cut.pop('_Puddle')[0])

    # optional shrink (big sheets), then mirror so every enemy faces left toward the party
    p = cfg['prescale']
    for frames in cut.values():
        for f in frames:
            img, ax, ay = f
            if p != 1.0:
                nw, nh = max(1, round(img.width * p)), max(1, round(img.height * p))
                img = img.resize((nw, nh), Image.BOX)
                a = np.asarray(img).copy()
                a[..., 3] = np.where(a[..., 3] >= 128, 255, 0)
                a[a[..., 3] == 0] = 0
                img = Image.fromarray(a, 'RGBA')
                ax, ay = ax * p, ay * p
            if cfg['flip']:
                img = img.transpose(Image.FLIP_LEFT_RIGHT)
                ax = img.width - ax
            f[:] = [img, ax, ay]

    # one canvas for every frame of this enemy: anchor x at the centre, ground row placed so the
    # feet land on ground_y in the world (pivot is the canvas centre, object at OBJECT_Y).
    left = max(f[1] for fr in cut.values() for f in fr)
    right = max(f[0].width - f[1] for fr in cut.values() for f in fr)
    up = max(f[2] for fr in cut.values() for f in fr)
    down = max(max(0, f[0].height - f[2]) for fr in cut.values() for f in fr)
    margin = 4
    half_w = int(np.ceil(max(left, right))) + margin
    W = 2 * half_w
    D = (OBJECT_Y - cfg['ground_y']) * PPU / cfg['scale']  # ground row below canvas centre, px
    half_h = int(np.ceil(max(up - D, down + D))) + margin
    H = 2 * half_h
    ground_row = half_h + D

    out = os.path.join(OUT_DIR, name)
    os.makedirs(out, exist_ok=True)
    for anim, frames in cut.items():
        for i, (img, ax, ay) in enumerate(frames):
            canvas = Image.new('RGBA', (W, H), (0, 0, 0, 0))
            canvas.alpha_composite(img, (int(round(half_w - ax)), int(round(ground_row - ay))))
            canvas.save(os.path.join(out, f'{anim}_{i}.png'))
    return dict(W=W, H=H, ground_row=ground_row, counts={a: len(f) for a, f in cut.items()})


def preview(name, info, OUT_DIR, PREVIEW_DIR):
    folder = os.path.join(OUT_DIR, name)
    W, H, g = info['W'], info['H'], info['ground_row']
    anims = list(info['counts'].items())
    cols = max(c for _, c in anims)
    sheet = Image.new('RGB', (cols * W, len(anims) * H), (60, 70, 90))
    d = ImageDraw.Draw(sheet)
    for r, (anim, count) in enumerate(anims):
        for i in range(count):
            img = Image.open(os.path.join(folder, f'{anim}_{i}.png'))
            x, y = i * W, r * H
            d.rectangle([x, y, x + W - 1, y + H - 1], outline=(90, 100, 120))
            d.line([x, y + g, x + W, y + g], fill=(255, 80, 80))
            d.line([x + W // 2, y, x + W // 2, y + H], fill=(80, 255, 80))
            sheet.paste(img, (x, y), img)
            d.text((x + 3, y + 3), f'{anim} {i}', fill=(255, 255, 0))
    sheet.save(os.path.join(PREVIEW_DIR, f'cut_{name}.png'))


def save_labels(path):
    mode = 'alpha' if Image.open(path).mode == 'RGBA' else 'rgb'
    _, rows, _ = find_boxes(path, mode)
    im = Image.open(path).convert('RGB')
    d = ImageDraw.Draw(im)
    for r, row in enumerate(rows):
        for c, b in enumerate(row):
            d.rectangle(b[:4], outline=(255, 0, 255))
            d.text((b[0] + 2, b[1] + 2), f'{r},{c}', fill=(255, 255, 0))
    out = os.path.splitext(path)[0] + '_labels.png'
    im.save(out)
    print('saved', out)


if __name__ == '__main__':
    ap = argparse.ArgumentParser(description='Cut enemy sprite sheets into Unity animation frames.')
    ap.add_argument('enemies', nargs='*', help='BossType names to cut (default: all in ENEMIES)')
    ap.add_argument('--sheets', default=os.path.join(ENEMY_DIR, 'Sprites'))
    ap.add_argument('--out', default=os.path.join(ENEMY_DIR, 'Animations'))
    ap.add_argument('--preview', help='folder for alignment contact sheets')
    ap.add_argument('--labels', help='number the poses of this sheet instead of cutting')
    args = ap.parse_args()
    if args.labels:
        save_labels(args.labels)
    else:
        report = {}
        for name in args.enemies or list(ENEMIES):
            folder = os.path.join(args.out, name)
            if os.path.isdir(folder):  # drop frames from an older cut (keep Unity's .meta files)
                for f in os.listdir(folder):
                    if f.endswith('.png'):
                        os.remove(os.path.join(folder, f))
            info = cut_enemy(name, ENEMIES[name], args.sheets, args.out)
            if args.preview:
                os.makedirs(args.preview, exist_ok=True)
                preview(name, info, args.out, args.preview)
            report[name] = info['counts']
        print(json.dumps(report, indent=1))
