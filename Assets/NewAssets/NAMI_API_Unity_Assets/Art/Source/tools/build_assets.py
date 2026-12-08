#!/usr/bin/env python3
"""
NAMI API -> Unity asset build.

Re-runnable: python3 -I build_assets.py --src <Downloads folder> --work <work folder> --out <output folder>

  --src   folder that contains "Character Animation/", "automation pack/", "background/"
  --work  folder with the Figma downloads made during the export session:
            figraw/      original image fills, named <first 8 hex of image hash>.<ext>
            figexport/   Figma PNG exports of vector UI (text layers hidden only for the export)
            ase/percel/  every Aseprite cel as a full-canvas PNG  (made by ase_export_layers.lua)
            ase/belt/    same, for "conveyor belt.aseprite"
            screens/     1x Figma renders of every prototype frame, named <node id>.png
  --out   output root; NAMI_API_Unity_Assets/ is created inside it

Rules implemented here:
  * Original files win. Figma fills are only used when no original exists.
  * Pixel art is reduced to its native grid by detecting the integer nearest-neighbour block
    size (k x k identical pixels). No resampling, no filtering. If no integer block exists the
    image is written unchanged and flagged pixel_exact=no.
  * Animations: name_00.png ... + name_strip.png (uniform cells, no padding). All frames of one
    animation share one canvas (no trimming), so pivots line up.
  * Duplicates are detected by pixel content (RGBA bytes + size), never by name.
  * 9-slice borders are measured from the pixels (largest uniform centre band), and a small
    9-slice version is built by cutting out the uniform centre (pure cropping).
"""
import argparse, csv, glob, hashlib, json, os, re, shutil, sys
from collections import OrderedDict, defaultdict
import numpy as np
from PIL import Image, ImageSequence, ImageDraw

ap = argparse.ArgumentParser()
ap.add_argument('--src', required=True)
ap.add_argument('--work', required=True)
ap.add_argument('--out', required=True)
A = ap.parse_args()
SRC, WORK = A.src, A.work
ROOT = os.path.join(A.out, 'NAMI_API_Unity_Assets')
if os.path.exists(ROOT):
    shutil.rmtree(ROOT)
os.makedirs(ROOT)
CA = os.path.join(SRC, 'Character Animation')
NA = os.path.join(CA, 'NAMI animations')
AP = os.path.join(SRC, 'automation pack')
BG = os.path.join(SRC, 'background')

MANIFEST = []          # rows
SEEN = {}              # pixel hash -> path (Art only)
DUPS = []              # (source description, duplicate of)
INVENTORY = []         # (asset, source, method)
FLAGS = []             # missing / not pixel exact notes

# ---------------------------------------------------------------- helpers
def rgba(im):
    return im.convert('RGBA')

def phash(im):
    """Content hash of what you SEE: colour under fully transparent pixels is ignored."""
    a = np.array(rgba(im))
    a[a[..., 3] == 0] = 0
    return hashlib.md5(a.tobytes() + repr(a.shape).encode()).hexdigest()

def block_size(a):
    h, w = a.shape[:2]
    for k in range(min(h, w), 1, -1):
        if h % k or w % k:
            continue
        s = a[::k, ::k]
        if np.array_equal(np.repeat(np.repeat(s, k, 0), k, 1), a):
            return k
    return 1

def native(im):
    a = np.asarray(rgba(im))
    k = block_size(a)
    return Image.fromarray(np.ascontiguousarray(a[::k, ::k]), 'RGBA'), k

def frames_of(path):
    im = Image.open(path)
    return [rgba(f.copy()) for f in ImageSequence.Iterator(im)]

def slug(s):
    s = s.lower().replace('→', 'to').replace('—', '-').replace('·', '-').replace('#', 'n')
    s = re.sub(r'[^a-z0-9]+', '_', s).strip('_')
    return re.sub(r'_+', '_', s)

def rel(p):
    return os.path.relpath(p, ROOT).replace(os.sep, '/')

def row(path, **kw):
    im = Image.open(path) if path.endswith('.png') else None
    r = OrderedDict(path=rel(path), type=kw.get('type', ''), source=kw.get('source', ''),
                    width=im.width if im else '', height=im.height if im else '',
                    frames=kw.get('frames', ''), frame_w=kw.get('frame_w', ''), frame_h=kw.get('frame_h', ''),
                    fps_or_durations=kw.get('fps', ''), loop=kw.get('loop', ''), pivot=kw.get('pivot', ''),
                    nine_slice_borders=kw.get('nine', ''), pixel_exact=kw.get('px', 'yes'),
                    used_in=kw.get('used_in', ''), notes=kw.get('notes', ''))
    MANIFEST.append(r)

def save_art(im, relpath, dedupe=True, **meta):
    """Write one Art PNG unless identical pixels were already written. Returns path written or the existing one."""
    im = rgba(im)
    h = phash(im)
    if dedupe and h in SEEN:
        DUPS.append((meta.get('source', relpath), SEEN[h]))
        return SEEN[h], False
    p = os.path.join(ROOT, relpath)
    assert not os.path.exists(p), f'name collision: {relpath}'
    os.makedirs(os.path.dirname(p), exist_ok=True)
    im.save(p, optimize=True)
    SEEN[h] = rel(p)
    row(p, **meta)
    return rel(p), True

def save_anim(frames, folder, name, fps, loop, source, pivot='', used_in='', notes='', px='yes', kind='animation'):
    frames = [rgba(f) for f in frames]
    w, h = frames[0].size
    assert all(f.size == (w, h) for f in frames), name
    seq_hash = hashlib.md5(b''.join(phash(f).encode() for f in frames)).hexdigest()
    if ('anim', seq_hash) in SEEN:
        DUPS.append((source, SEEN[('anim', seq_hash)]))
        return SEEN[('anim', seq_hash)]
    common = dict(source=source, frames=len(frames), frame_w=w, frame_h=h, fps=fps, loop=loop,
                  pivot=pivot, used_in=used_in, notes=notes, px=px)
    if len(frames) == 1:
        p, _ = save_art(frames[0], f'{folder}/{name}.png', dedupe=False, type='sprite', **common)
        SEEN[('anim', seq_hash)] = p
        SEEN.setdefault(phash(frames[0]), p)
        return p
    for i, f in enumerate(frames):
        p = os.path.join(ROOT, folder, f'{name}_{i:02d}.png')
        os.makedirs(os.path.dirname(p), exist_ok=True)
        f.save(p, optimize=True)
        SEEN.setdefault(phash(f), rel(p))
        row(p, type=f'{kind}_frame', **{**common, 'frames': f'{i + 1}/{len(frames)}'})
    strip = Image.new('RGBA', (w * len(frames), h), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        strip.paste(f, (i * w, 0))
    p = os.path.join(ROOT, folder, f'{name}_strip.png')
    strip.save(p, optimize=True)
    row(p, type=f'{kind}_strip', **{**common, 'notes': (notes + f' Sprite Editor: Grid By Cell Size {w}x{h}, offset 0, padding 0.').strip()})
    SEEN[('anim', seq_hash)] = rel(p)
    return rel(p)

def split_strip(path, n):
    im = rgba(Image.open(path))
    w = im.width // n
    assert w * n == im.width, (path, n)
    return [im.crop((i * w, 0, (i + 1) * w, im.height)) for i in range(n)]

def bottom_pivot(frames):
    """Normalised pivot (x centre, lowest opaque row) shared by all frames."""
    w, h = frames[0].size
    low = 0
    for f in frames:
        a = np.asarray(f)[..., 3]
        ys = np.where(a.any(1))[0]
        if len(ys):
            low = max(low, ys.max() + 1)
    return f'{0.5:.3f},{(h - low) / h:.3f}'

def union_bbox(imgs):
    boxes = [i.getbbox() for i in imgs if i.getbbox()]
    return (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))

def nine_slice(im):
    """Measure borders: the largest band of identical columns/rows around the centre."""
    a = np.asarray(rgba(im)).astype(np.int16)
    h, w = a.shape[:2]
    def band(axis):
        n = w if axis == 1 else h
        c = n // 2
        ref = a[:, c] if axis == 1 else a[c, :]
        same = lambda i: np.array_equal(a[:, i] if axis == 1 else a[i, :], ref)
        lo = c
        while lo - 1 >= 0 and same(lo - 1):
            lo -= 1
        hi = c
        while hi + 1 < n and same(hi + 1):
            hi += 1
        return lo, n - 1 - hi, hi - lo + 1
    l, r, bw = band(1)
    t, b, bh = band(0)
    return l, r, t, b, bw, bh

def small_nine(im, l, r, t, b, keep=2):
    """Cut the uniform centre down to `keep` px. Pure cropping/pasting, no scaling."""
    im = rgba(im)
    w, h = im.size
    cols = list(range(0, l)) + list(range(l, l + keep)) + list(range(w - r, w))
    rows = list(range(0, t)) + list(range(t, t + keep)) + list(range(h - b, h))
    a = np.asarray(im)[np.ix_(rows, cols)]
    return Image.fromarray(np.ascontiguousarray(a), 'RGBA')

def ui(im, folder, name, source, used_in='', notes='', stretch=False, px='yes'):
    p, new = save_art(im, f'Art/UI/{folder}/{name}.png', type='ui', source=source, used_in=used_in,
                      notes=notes, px=px, pivot='0.5,0.5')
    if not new or not stretch:
        return p
    l, r, t, b, bw, bh = nine_slice(im)
    MANIFEST[-1]['nine_slice_borders'] = f'{l},{r},{t},{b}'
    if bw > 2 and bh > 2:
        sm = small_nine(im, l, r, t, b)
        save_art(sm, f'Art/UI/{folder}/{name}_9slice.png', type='ui_9slice', source=source + ' (centre cropped)',
                 nine=f'{l},{r},{t},{b}', used_in=used_in, pivot='0.5,0.5', px=px,
                 notes='Small 9-slice version: corners/edges untouched, uniform centre cropped to 2 px. Set Mesh Type Full Rect + borders L,R,T,B as listed.')
    return p

SET_BG = (30, 30, 30, 255)   # Figma component-set canvas colour #1E1E1E (not part of the NAMI palette)
def crop_region(img, x, y, w, h):
    """Crop one variant out of a component-set export at its exact box (+ shadow rows passed in h),
    make the set's own background colour transparent, then trim empty rows/cols (UI only)."""
    a = np.array(img.crop((x, y, x + w, y + h)))
    bg = np.all(a == np.array(SET_BG, dtype=a.dtype), axis=-1)
    a[bg] = 0
    region = Image.fromarray(a, 'RGBA')
    return region.crop(region.getbbox())

FIG = lambda h: [p for p in glob.glob(os.path.join(WORK, 'figraw', h + '.*'))][0]
MATTE_LOG = {}
def FX(n):
    """Figma UI export with true transparency.
    The export tool flattens nodes onto the page canvas. Components-page nodes were exported twice
    (canvas #1E1E1E and canvas #FFFFFF): identical pixels are opaque and exact; where they differ,
    alpha and colour are solved from C = a*F + (1-a)*B for the two known backgrounds.
    Prototype-page nodes were re-exported with Figma exportAsync (real alpha) into figexport_alpha/,
    or are frames with an opaque fill (no transparency possible), or (Dim) one solid fill."""
    alpha_p = os.path.join(WORK, 'figexport_alpha', n)
    if os.path.exists(alpha_p):
        MATTE_LOG[n] = 'exportAsync (real alpha)'
        return rgba(Image.open(alpha_p))
    if n == 'p15_111_dim.png':
        MATTE_LOG[n] = 'single solid fill #1E1A22 @ 80% (node has no children)'
        return Image.new('RGBA', (917, 388), (30, 26, 34, 204))
    dark = np.asarray(rgba(Image.open(os.path.join(WORK, 'figexport', n)))).astype(np.float64)
    wp = os.path.join(WORK, 'figexport_white', n)
    if not os.path.exists(wp):
        MATTE_LOG[n] = 'opaque frame (opaque fill, no transparent children) - export is exact'
        return Image.fromarray(dark.astype(np.uint8), 'RGBA')
    white = np.asarray(rgba(Image.open(wp))).astype(np.float64)
    B1, B2 = 30.0, 255.0
    diff = (white[..., :3] - dark[..., :3]).max(axis=-1)          # = (1-a)*(B2-B1)
    a = np.clip(1.0 - diff / (B2 - B1), 0, 1)
    same = np.all(white == dark, axis=-1)
    a[same] = 1.0
    F = np.zeros_like(dark[..., :3])
    nz = a > 0
    F[nz] = (dark[..., :3][nz] - (1 - a[nz])[:, None] * B1) / a[nz][:, None]
    out = np.dstack([np.clip(np.round(F), 0, 255), np.round(a * 255)]).astype(np.uint8)
    out[~nz] = 0
    MATTE_LOG[n] = f'two-background matte: {int(same.sum())} px exact opaque, {int((~same & nz).sum())} px partial alpha, {int((~nz).sum())} px transparent'
    return Image.fromarray(out, 'RGBA')

# ============================================================ CHARACTERS
CHARS = [('nami', 'Nami', 'Sporty Ponytail User', 'Nami'),
         ('npc_blonde', 'NPC_Blonde', 'Blonde office Worker User', 'Blonde'),
         ('npc_pinkshorthair', 'NPC_PinkShortHair', 'Cute Short Hair User', 'Pink')]
all_char_frames = []
walks = {}
for pre, folder, src, tag in CHARS:
    for d in ['Down', 'Up', 'Left', 'Right']:
        fr = []
        for i in range(1, 7):
            p = os.path.join(CA, src, d, f'Walk_{d}_{i}.png')
            n, k = native(Image.open(p))
            assert k == 7 and n.size == (64, 64), (p, k, n.size)
            fr.append(n)
        walks[(pre, d)] = fr
        all_char_frames += fr
CHAR_PIVOT = bottom_pivot(all_char_frames)
USED_WALK = {'Nami': 'Character Sprite Walk a-i (all gameplay frames)', 'Blonde': 'NPC customer walk in/out', 'Pink': 'NPC customer walk in/out'}
for pre, folder, src, tag in CHARS:
    for d in ['Down', 'Up', 'Left', 'Right']:
        fr = walks[(pre, d)]
        # cross-check with the animation pass strip (same art, 1x)
        sp = os.path.join(NA, 'strips', f'WALK_{tag}_{d}.png')
        same = all(phash(a) == phash(b) for a, b in zip(fr, split_strip(sp, 6)))
        save_anim(fr, f'Art/Characters/{folder}', f'{pre}_walk_{d.lower()}', 8, 'loop',
                  f'Character Animation/{src}/{d}/Walk_{d}_1..6.png (7x nearest -> 1x)', pivot=CHAR_PIVOT,
                  used_in=USED_WALK[tag], notes='' if same else 'NOTE: differs from NAMI animations strip')
        INVENTORY.append((f'{pre} walk {d.lower()}', f'{src}/{d}/Walk_{d}_1-6.png', 'copy original (7x -> 1x exact)'))

STRIP_ANIMS = [  # file, n, folder, name, fps, loop, used
    ('IDLE_Nami_Down', 2, 'Nami', 'nami_idle_down', 3, 'loop', 'Character Sprite Idle Down'),
    ('IDLE_Nami_Right', 2, 'Nami', 'nami_idle_right', 3, 'loop', 'Character Sprite Idle Right'),
    ('IDLE_Nami_Carry_Right_Prompt', 2, 'Nami', 'nami_idle_carry_right_prompt', 3, 'loop', 'HANDS FULL frames'),
    ('IDLE_Nami_Carry_Left_Result', 2, 'Nami', 'nami_idle_carry_left_result', 3, 'loop', 'Deliver via Dispatch frames'),
    ('SITIDLE_Blonde_Left', 2, 'NPC_Blonde', 'npc_blonde_sit_idle_left', 2.5, 'loop', 'seated customer'),
    ('SITIDLE_Pink_Left', 2, 'NPC_PinkShortHair', 'npc_pinkshorthair_sit_idle_left', 2.5, 'loop', 'seated customer'),
]
for f, n, folder, name, fps, loop, used in STRIP_ANIMS:
    fr = split_strip(os.path.join(NA, 'strips', f + '.png'), n)
    save_anim(fr, f'Art/Characters/{folder}', name, fps, loop, f'NAMI animations/strips/{f}.png', pivot=CHAR_PIVOT, used_in=used,
              notes='2nd frame = 1 px breathing shift (animation pass).')
    INVENTORY.append((name, f'NAMI animations/strips/{f}.png', 'copy original strip, split into frames'))

GEN_POSES = {  # figma hash -> (folder, name, figma layer)
    'c74bdaf6': ('Nami', 'nami_carry_right_prompt', 'GEN_Carry_Right_Prompt_Nami'),
    '820d4584': ('Nami', 'nami_carry_right_result', 'GEN_Carry_Right_Result_Nami'),
    '4f1d2c7d': ('Nami', 'nami_carry_up_prompt', 'GEN_Carry_Up_Prompt_Nami'),
    '32569572': ('Nami', 'nami_carry_up_result', 'GEN_Carry_Up_Result_Nami'),
    'de3f57a6': ('Nami', 'nami_carry_left_result', 'GEN_Carry_Left_Result_Nami'),
    '55333039': ('NPC_Blonde', 'npc_blonde_sit_down', 'GEN_Sit_Down_Blonde'),
    '1963ee42': ('NPC_Blonde', 'npc_blonde_sit_left', 'GEN_Sit_Left_Blonde'),
    '3a74074b': ('NPC_Blonde', 'npc_blonde_sit_right', 'GEN_Sit_Right_Blonde'),
    '4e4450aa': ('NPC_Blonde', 'npc_blonde_sit_up', 'GEN_Sit_Up_Blonde'),
    '5803c46b': ('NPC_PinkShortHair', 'npc_pinkshorthair_sit_down', 'GEN_Sit_Down_Pink'),
    'd267c635': ('NPC_PinkShortHair', 'npc_pinkshorthair_sit_left', 'GEN_Sit_Left_Pink'),
    'fa4d187d': ('NPC_PinkShortHair', 'npc_pinkshorthair_sit_right', 'GEN_Sit_Right_Pink'),
    'd16cdc23': ('NPC_PinkShortHair', 'npc_pinkshorthair_sit_up', 'GEN_Sit_Up_Pink'),
}
for h, (folder, name, layer) in GEN_POSES.items():
    n, k = native(Image.open(FIG(h)))
    assert n.size == (64, 64) and k == 5
    p, new = save_art(n, f'Art/Characters/{folder}/{name}.png', type='sprite', source=f'Figma image fill {h}… ({layer}, Components page), 5x -> 1x exact',
                      pivot=CHAR_PIVOT, frames=1, frame_w=64, frame_h=64, notes='Only exists in Figma (round-2 GEN pose).')
    INVENTORY.append((name, f'Figma {layer} (5x fill)', 'export from Figma, reduced 5x -> 1x' if new else f'duplicate of {p}'))

# ============================================================ VFX: emotes
for f, name in [('EMOTE_spring_reaction', 'vfx_emote_spring_reaction'), ('EMOTE_tidal_reaction', 'vfx_emote_tidal_reaction')]:
    save_anim(split_strip(os.path.join(NA, 'strips', f + '.png'), 8), 'Art/VFX', name, 8, 'loop',
              f'NAMI animations/strips/{f}.png (emote sheet already in Figma)', pivot='0.5,0', used_in='Customer reaction overlays (Face)')
    INVENTORY.append((name, f'NAMI animations/strips/{f}.png', 'copy original strip'))

# ============================================================ ENVIRONMENT
for f, name in [('environment_day.png', 'bg_office_day'), ('environment_evening.png', 'bg_office_evening')]:
    save_art(Image.open(os.path.join(BG, f)), f'Art/Environment/Office/{name}.png', type='background', source=f'background.zip/{f}',
             pivot='0.5,0.5', used_in='all gameplay frames (Day 1-5 day, Day 6-7 evening)', notes='288x288 native. Opaque by design.')
    INVENTORY.append((name, f'background/{f}', 'copy original'))
for f, name, h in [('ROOM_ambience_day', 'bg_office_ambience_day', 236), ('ROOM_ambience_evening', 'bg_office_ambience_evening', 251)]:
    save_anim(split_strip(os.path.join(NA, 'strips', f + '.png'), 8), 'Art/Environment/Office', name, 4, 'loop',
              f'NAMI animations/strips/{f}.png', pivot='0,1', used_in='Room Ambience component (41 gameplay frames)',
              notes='Overlay over the painting: only the painting pixels that flicker. Align top-left with the office art (see animations.md).')
    INVENTORY.append((name, f'NAMI animations/strips/{f}.png', 'copy original strip'))
FLAGS.append('Office foreground layers (desk fronts / chairs in front of a seated NPC) do not exist anywhere: the office is one flattened painting (Figma "Office painting" + background.zip). Needs redraw/cut-out if you want sorting.')

RIVERS = [('630bdadb', 'Art/Environment/River/env_river_01_healthy', 'Main menu, Briefing Day 1, all Day 1 gameplay (Environment panel)'),
          ('9738709b', 'Art/Environment/River/env_river_02_drying', 'Briefing Day 6/7 (Environment snapshot)'),
          ('1dd2d9ec', 'Art/Environment/River/env_river_03_drought', 'Day 6 live environment, EARLY ENDING: Drought'),
          ('baac04b5', 'Art/Environment/Endings/ending_final_environment', 'Ending frames ("Final environment art")')]
for h, path, used in RIVERS:
    im = rgba(Image.open(FIG(h)))
    save_art(im, path + '.png', type='painting', source=f'Figma image fill {h}… (JPEG 800x1334)', px='no', pivot='0.5,0.5', used_in=used,
             notes='Only exists in Figma as a JPEG: compression artefacts, no transparency, no integer pixel grid. Exported 1:1 (no resampling). A 200x334 JPEG copy also exists in Figma (skipped, lower-res duplicate).')
    INVENTORY.append((os.path.basename(path), f'Figma {h} (800x1334 JPEG)', 'export from Figma 1:1, flagged not pixel-exact'))
    FLAGS.append(f'{os.path.basename(path)}.png: JPEG-only painting in Figma (not pixel-exact, no original file).')
for small, big in [('0927c3bf', '1dd2d9ec'), ('4632abe5', '9738709b'), ('618af38f', 'baac04b5'), ('b0aa8e98', '630bdadb')]:
    DUPS.append((f'Figma image fill {small}… (200x334 JPEG)', f'lower-res copy of {big}…'))
for f, name, used in [('RIVER_shimmer_healthy', 'env_river_fx_shimmer_healthy', 'River FX Healthy (33 frames)'),
                      ('RIVER_dust_drying', 'env_river_fx_dust_drying', 'River FX Drying (8 Day-6 frames)')]:
    save_anim(split_strip(os.path.join(NA, 'strips', f + '.png'), 8), 'Art/Environment/River', name, 4, 'loop',
              f'NAMI animations/strips/{f}.png', pivot='0.5,0.5', used_in=used, notes='Overlay drawn over the river painting.')
    INVENTORY.append((name, f'NAMI animations/strips/{f}.png', 'copy original strip'))

# ============================================================ MACHINES
MACH = [('SPRING_idle_day', 4, 'Spring', 'machine_spring_idle_day', 4, 'loop (ping-pong baked: 3,4,5,4)', 'Machine Spring Idle/Highlight, Day'),
        ('SPRING_idle_evening', 4, 'Spring', 'machine_spring_idle_evening', 4, 'loop (ping-pong baked)', 'Machine Spring Idle/Highlight, Evening'),
        ('SPRING_processing_day', 6, 'Spring', 'machine_spring_processing_day', 4, 'loop', '18 Machine processes - SPRING'),
        ('SPRING_processing_evening', 6, 'Spring', 'machine_spring_processing_evening', 4, 'loop', '18 Machine processes - SPRING (Day 6)'),
        ('SPRING_ready_day', 1, 'Spring', 'machine_spring_ready_day', '', 'static', '19 Collect - SPRING ready'),
        ('SPRING_ready_evening', 1, 'Spring', 'machine_spring_ready_evening', '', 'static', '19 Collect - SPRING ready (Day 6)'),
        ('TIDAL_idle_panel_day', 9, 'Tidal', 'machine_tidal_idle_panel_day', 4, 'loop', 'Machine Tidal Idle/Highlight, Day (rainbow panel only)'),
        ('TIDAL_idle_panel_evening', 9, 'Tidal', 'machine_tidal_idle_panel_evening', 4, 'loop', 'Machine Tidal Idle/Highlight, Evening'),
        ('TIDAL_idle_windows_day', 4, 'Tidal', 'machine_tidal_idle_windows_day', 4, 'loop (ping-pong baked: 5,6,7,6)', 'export-only alternative idle'),
        ('TIDAL_idle_windows_evening', 4, 'Tidal', 'machine_tidal_idle_windows_evening', 4, 'loop (ping-pong baked)', 'export-only alternative idle'),
        ('TIDAL_processing_day', 9, 'Tidal', 'machine_tidal_processing_day', 4, 'loop', '18 Machine processes - TIDAL'),
        ('TIDAL_processing_evening', 9, 'Tidal', 'machine_tidal_processing_evening', 4, 'loop', '(evening variant, no frame uses it yet)'),
        ('TIDAL_ready_day', 1, 'Tidal', 'machine_tidal_ready_day', '', 'static', '19 Collect - TIDAL ready'),
        ('TIDAL_ready_evening', 1, 'Tidal', 'machine_tidal_ready_evening', '', 'static', '(evening variant)'),
        ('FAB_fabricating_day', 15, 'ConveyorMachine', 'machine_conveyor_fabricating_day', 10, 'one-shot', '12 Customer arrives (4 frames)'),
        ('FAB_fabricating_evening', 15, 'ConveyorMachine', 'machine_conveyor_fabricating_evening', 10, 'one-shot', '12 Customer arrives, Day 6'),
        ('BELT_loop_day', 4, 'ConveyorBelt', 'conveyor_belt_loop_day', 10, 'loop', 'Conveyor Belt, all 41 gameplay frames'),
        ('BELT_loop_evening', 4, 'ConveyorBelt', 'conveyor_belt_loop_evening', 10, 'loop', 'Conveyor Belt, Day 6')]
for f, n, folder, name, fps, loop, used in MACH:
    fr = split_strip(os.path.join(NA, 'strips', f + '.png'), n)
    note = 'In-game version: pack frames colour-matched to the office painting (animations.md). Draw at the painted position.'
    if f.startswith('FAB'):
        note += ' Only the arm + card-box columns animate (painted body is narrower than the pack sprite).'
    if f.startswith('BELT'):
        note += ' Built from the painted belt: 4 px downward shift per frame, 16 px period.'
    save_anim(fr, f'Art/Machines/{folder}', name, fps, loop, f'NAMI animations/strips/{f}.png', pivot='0.5,0', used_in=used, notes=note)
    INVENTORY.append((name, f'NAMI animations/strips/{f}.png', 'copy original strip, split'))

# raw pack layers from machines on conveyor.aseprite
PERCEL = os.path.join(WORK, 'ase', 'percel')
cels = defaultdict(dict)  # layer -> frame -> (img, dur)
for p in glob.glob(os.path.join(PERCEL, '*.png')):
    layer, fr, dur = os.path.basename(p)[:-4].split('__')
    cels[layer][int(fr)] = (rgba(Image.open(p)), int(dur))
def layer_seq(layer, frames):
    blank = Image.new('RGBA', (160, 160), (0, 0, 0, 0))
    return [cels[layer][f][0] if f in cels[layer] else blank for f in frames]
SPRING_FRONT = ['cool_on_off', 'cool', 'cool_particles']
TIDAL_FRONT = ['electrifier_on_off', 'elec_electrify', 'elec_particles']
def raw_group(layers_spec, folder, box_layers, src_note):
    box = union_bbox([im for l in box_layers for im, _ in cels[l].values()])
    for layer, frames, name, loop, used, kind in layers_spec:
        seq = [f.crop(box) for f in layer_seq(layer, frames)]
        durs = sorted({cels[layer][f][1] for f in frames if f in cels[layer]})
        save_anim(seq, f'Art/Machines/{folder}', name, f'{1000 / durs[0]:g} ({durs[0]} ms/frame)', loop,
                  f'automation pack/machines on conveyor.aseprite layer "{layer}" frames {frames[0]}-{frames[-1]}', pivot='0.5,0',
                  used_in=used, notes=f'Raw pack colours (not graded to the painting). Shares one {box[2]-box[0]}x{box[3]-box[1]} canvas with the other {src_note} layers so they overlay exactly.',
                  kind=kind)
        INVENTORY.append((name, f'machines on conveyor.aseprite / {layer}', 'export Aseprite layer per frame (Lua), crop to shared box'))
raw_group([('cool_on_off', list(range(6)), 'machine_spring_raw_power_on', 'one-shot (tag "cool on/off")', 'not used in prototype (power-up)', 'animation'),
           ('cool', list(range(6)), 'machine_spring_raw_processing', 'loop (tag "cooling")', 'source of machine_spring_processing_*', 'animation'),
           ('cool_particles', list(range(6)), 'machine_spring_frost_particles', 'loop (tag "cooling")', 'frost particles over SPRING while processing', 'particles')],
          'Spring', SPRING_FRONT, 'SPRING')
raw_group([('electrifier_on_off', list(range(11)), 'machine_tidal_raw_power_on', 'one-shot (tag "elec on/off")', 'not used in prototype (power-up)', 'animation'),
           ('elec_electrify', list(range(9)), 'machine_tidal_raw_processing', 'loop (tag "electrify")', 'source of machine_tidal_processing_*', 'animation'),
           ('elec_particles', list(range(9)), 'machine_tidal_spark_particles', 'loop (tag "electrify")', 'spark particles over TIDAL while processing', 'particles')],
          'Tidal', TIDAL_FRONT, 'TIDAL')

# teal conveyor machine: 17 frames in the spritesheet, 96 x 64 grid, sprite box 39x40 at (28,1431)
sheet = rgba(Image.open(os.path.join(AP, 'automation spritesheet.png')))
teal = []
for i in range(17):
    r, c = divmod(i, 3)
    x, y = 28 + 96 * c, 1431 + 64 * r
    teal.append(sheet.crop((x, y, x + 39, y + 40)))
save_anim(teal, 'Art/Machines/ConveyorMachine', 'machine_conveyor_raw_fabricating', '10 (assumed: spritesheet has no timing)', 'one-shot',
          'automation pack/automation spritesheet.png rows y=1431..1791, x=28/124/220 (17 frames)', pivot='0.5,0',
          used_in='source of machine_conveyor_fabricating_*', notes='Full teal machine, raw pack colours. Same body also appears in the .aseprite as the "randomizing" layers (kept in _Unused).')
INVENTORY.append(('machine_conveyor_raw_fabricating', 'automation spritesheet.png (17 cells)', 'slice from spritesheet'))

# everything else in the .aseprite -> _Unused (front + side views, other machines)
USED_LAYERS = set(SPRING_FRONT + TIDAL_FRONT)
SKIP = {'text': 'baked "SIERRASSETS" credit text', 'background': None}
TEAL_HASHES = {phash(f) for f in teal}
for layer in sorted(cels):
    if layer in USED_LAYERS or layer == 'text':
        continue
    if layer in ('randomizing', 'randomizer_on_off'):
        # every frame of these two layers is pixel-identical to a frame of machine_conveyor_raw_fabricating
        sub = [cels[layer][f][0] for f in sorted(cels[layer])]
        boxc = union_bbox(sub)
        if all(phash(s.crop(boxc)) in TEAL_HASHES for s in sub):
            DUPS.append((f'machines on conveyor.aseprite layer "{layer}" ({len(sub)} frames, 250 ms)', 'every frame identical to Art/Machines/ConveyorMachine/machine_conveyor_raw_fabricating (same teal machine) - not exported twice'))
            continue
    frames = sorted(cels[layer])
    seq = [cels[layer][f][0] for f in frames]
    box = union_bbox(seq)
    seq = [s.crop(box) for s in seq]
    save_anim(seq, 'Art/Machines/_Unused', f'pack_{slug(layer)}', f'4 (250 ms/frame)', 'as authored',
              f'automation pack/machines on conveyor.aseprite layer "{layer}" frames {frames}', pivot='0.5,0',
              used_in='unused', notes='Unused by the game (furnace / recycler / randomizer / orange fabricator / side views / pack demo). Exported untouched, raw colours.')
INVENTORY.append(('_Unused pack layers (36)', 'machines on conveyor.aseprite (all non-SPRING/TIDAL front layers)', 'export per layer, untouched'))
FLAGS.append('The "text" layer of machines on conveyor.aseprite ("SIERRASSETS" credit) was not exported (baked text).')
belt = [rgba(Image.open(p)) for p in sorted(glob.glob(os.path.join(WORK, 'ase', 'belt', '*.png')))]
save_anim(belt, 'Art/Machines/_Unused', 'pack_conveyor_belt_tiles', '10 (100 ms/frame)', 'loop',
          'automation pack/conveyor belt.aseprite (4 frames, 256x224)', pivot='0,0', used_in='unused',
          notes='Pack belt tile set; does not match the painted belt, so the game uses conveyor_belt_loop_* instead.')
INVENTORY.append(('pack_conveyor_belt_tiles', 'conveyor belt.aseprite', 'export frames, untouched'))

# machine overlays (Figma vectors, text + GIF hidden for the export, 2x so .5 px positions land on pixels)
for st in ['idle', 'highlight', 'highlight_b', 'processing', 'ready', 'ready_b']:
    for m in ['spring', 'tidal']:
        im = FX(f'm_{m}_{st}.png')
        p, new = save_art(im, f'Art/Machines/{m.capitalize()}/machine_{m}_overlay_{st}.png', type='overlay',
                          source=f'Figma Machine set, Machine={m.capitalize()}, State={st.replace("_b", " B").title()}, Light=Day (text + GIF hidden), exported 2x',
                          px='no', pivot='0.5,0.5', used_in='Machine component states',
                          notes='Vector UI drawn at the prototype 1.5x gameplay scale and exported at 2x (= 1.333 px per art px). Contains the outline glow, empty label chip and (processing) progress bar. Rebuild as UI if you need crisp 1x; Evening variants are identical.')
        INVENTORY.append((f'machine_{m}_overlay_{st}', 'Figma Machine variant (vector)', 'export from Figma 2x, text hidden' if new else f'duplicate of {p}'))
FLAGS.append('Machine highlight/processing/ready overlays are Figma vectors at a non-integer scale (exported 2x): not pixel-exact.')

# ============================================================ PROPS
ticket = FX('p63_2412_ticket.png')
save_art(ticket.crop(ticket.getbbox()), 'Art/Props/prop_prompt_ticket_on_belt.png', type='prop', source='Figma frame "Ticket #2 (belt)" 63:2412 (Paper + Customer colour rects)',
         pivot='0.5,0.5', used_in='gameplay: ticket riding the belt', notes='Vector, 1x.')
dl = FX('n9_150_deliver.png')
save_art(dl, 'Art/Props/prop_deliver_highlight.png', type='prop', source='Figma Deliver Hotspot (customer) 9:150, hidden highlight + label shown for export, text hidden',
         pivot='0.5,0.5', used_in='Deliver via Dispatch frames', notes='Highlight rectangle + empty "DELIVER" chip. Vector, 1x.')
dc = FX('n9_144_discard.png')
save_art(dc, 'Art/Props/prop_discard_label_chip.png', type='prop', source='Figma Discard Bin Hotspot 9:144 (text hidden)', pivot='0.5,0.5',
         used_in='gameplay DISCARD label', notes='Empty label chip only; the bin itself is painted into the office art.')
INVENTORY += [('prop_prompt_ticket_on_belt', 'Figma 63:2412', 'export from Figma 1x'),
              ('prop_deliver_highlight', 'Figma 9:150', 'export from Figma 1x, text hidden'),
              ('prop_discard_label_chip', 'Figma 9:144', 'export from Figma 1x, text hidden')]
FLAGS.append('Discard bin, dispatch door and prompt-card-on-belt "result item" have no separate art: they are painted into the office background. A standalone result item sprite does not exist (only inside the carry poses).')

# ============================================================ VFX (toast, dim)
toast = FX('n196_2713_toast.png')
ui_variants_toast = [('shown', 16, 16, 224, 86), ('enter', 264, 16, 224, 86)]
for name, x, y, w, h in ui_variants_toast:
    im = crop_region(toast, x, y, w, h + 4)
    p, new = save_art(im, f'Art/VFX/vfx_toast_{name}.png', type='ui', source=f'Figma Toast State={name.title()} (text hidden)', pivot='0.5,0.5',
                      used_in='"Water deducted" toast on processing frames')
    if new:
        l, r, t, b, *_ = nine_slice(im)
        MANIFEST[-1]['nine_slice_borders'] = f'{l},{r},{t},{b}'
save_art(FX('p15_111_dim.png'), 'Art/VFX/vfx_dim_overlay.png', type='ui', source='Figma "Dim" 15:111', pivot='0.5,0.5',
         used_in='Shift briefing / dialogs', notes='Semi-transparent scrim; stretch to screen.')
INVENTORY += [('vfx_toast_*', 'Figma Toast set', 'export from Figma 1x, text hidden'), ('vfx_dim_overlay', 'Figma 15:111', 'export 1x')]

# ============================================================ UI
B = FX('n8_37_buttons.png')
for vid, name, x, y, w, h in [('8:27', 'primary_default', 16, 16, 105, 54), ('8:29', 'accept_default', 137, 16, 105, 54),
                             ('8:31', 'danger_default', 258, 16, 105, 54), ('8:33', 'secondary_default', 379, 16, 105, 54),
                             ('8:35', 'ghost_default', 500, 16, 99, 48), ('196:2715', 'primary_pressed', 615, 16, 105, 54),
                             ('196:2718', 'accept_pressed', 736, 16, 105, 54), ('196:2721', 'danger_pressed', 857, 16, 105, 54),
                             ('196:2724', 'secondary_pressed', 978, 16, 105, 54), ('196:2727', 'ghost_pressed', 1099, 16, 99, 48)]:
    im = crop_region(B, x, y, w, h + 4)
    if im.getbbox() is None:
        continue
    ui(im, 'Buttons', f'ui_button_{name}', f'Figma Button {vid} (text hidden)', used_in='all menus/dialogs', stretch=True,
       notes='Includes the hard 4 px drop shadow (part of the pixel style).' if 'default' in name else 'Pressed: shadow removed, as designed.')
INVENTORY.append(('ui_button_* (10)', 'Figma Button set', 'export 1x, text hidden, slice variants, 9-slice'))
FLAGS.append('No disabled button state exists in Figma (only Default / Pressed).')
IB = FX('n8_48_iconbuttons.png')
for vid, name, x in [('8:38', 'pause', 16), ('8:40', 'close', 80), ('8:42', 'back', 144), ('8:44', 'sound', 208), ('8:46', 'next', 272)]:
    ui(crop_region(IB, x, 16, 48, 52), 'Buttons', 'ui_button_icon_default', f'Figma Icon Button {vid} Icon={name} (glyph text hidden)',
       used_in='pause / close / back / sound / next', stretch=True, notes='Empty square icon button; all 5 variants are identical without their glyph.')
FLAGS.append('Icons pause, close, back, sound, next and arrows do not exist as art: in Figma they are text glyphs (Pixelify Sans characters like "II", "X", "<", ">") on the Icon Button. Use font glyphs in Unity or draw icons.')
TG = FX('n8_53_toggle.png')
for name, x in [('on', 16), ('off', 88)]:
    ui(crop_region(TG, x, 16, 56, 32), 'Toggles', f'ui_toggle_{name}', f'Figma Toggle State={name.title()}', used_in='Pause menu, Settings')
LS = FX('n41_2431_lang.png')
for name, x in [('en_selected', 16), ('id_selected', 219)]:
    ui(crop_region(LS, x, 16, 187, 46), 'Toggles', f'ui_language_switch_{name}', 'Figma Language Switch (text hidden)', used_in='Settings')
ui(FX('n8_62_panel.png'), 'Panels', 'ui_panel', 'Figma Panel 8:62', used_in='every dialog / menu panel', stretch=True,
   notes='8 px border + 4 px hard shadow.')
PC = FX('n9_74_promptcard.png')
for name, x in [('default', 16), ('selected', 156), ('urgent', 296), ('default_draining', 436), ('urgent_draining', 576)]:
    ui(crop_region(PC, x, 16, 124, 90), 'Cards', f'ui_prompt_card_{name}', f'Figma Prompt Card State={name} (text + portrait hidden)',
       used_in='conveyor tickets', notes='Portrait slot left empty: use the 64x64 character sprite.')
for kind, track, fill in [('water', 'track_water.png', 'fill_water.png'), ('happiness', 'track_happiness.png', 'fill_happiness.png'), ('social', 'track_social.png', 'fill_social.png')]:
    ui(FX(track), 'Bars', f'ui_bar_{kind}_background', f'Figma Stat Row Kind={kind.title()} Level=0 Track', used_in='HUD / briefing stat rows', stretch=True)
    ui(FX(fill), 'Bars', f'ui_bar_{kind}_fill', f'Figma Stat Row Kind={kind.title()} Level=100 Fill', used_in='HUD / briefing stat rows', stretch=True,
       notes='Scale horizontally (Image Type Filled, Horizontal) for 0-100%.')
ui(FX('p15_455_patience.png'), 'Bars', 'ui_bar_patience', 'Figma Prompt Detail "Patience" 15:455', used_in='prompt detail', stretch=True)
for f, name, used in [('p15_836_chip_happiness.png', 'ui_chip_happiness', 'customer reaction'), ('p15_838_chip_social.png', 'ui_chip_social', 'customer reaction'),
                      ('p15_840_chip_water.png', 'ui_chip_water', 'customer reaction'), ('p15_556_option_spring.png', 'ui_dialog_option_card', 'machine select'),
                      ('p15_568_option_tidal.png', 'ui_dialog_option_card', 'machine select'), ('p15_238_hint.png', 'ui_dialog_hint_banner', 'hint overlays'),
                      ('p15_442_prompt_sheet.png', 'ui_dialog_prompt_sheet', 'prompt detail'), ('p15_449_customer_info.png', 'ui_dialog_customer_info', 'prompt detail')]:
    st = name not in ('ui_dialog_prompt_sheet', 'ui_dialog_customer_info')
    ui(FX(f), 'Dialogs', name, f'Figma prototype {f.split("_")[0][1:]}:{f.split("_")[1]} (text/buttons/art hidden)', used_in=used, stretch=st,
       notes='' if st else 'Composite layout (handle, avatar box, patience bar inside); not 9-sliceable — rebuild from ui_panel / bars if you need other sizes.')
for f, name, used, st in [('n9_27_hud.png', 'ui_hud_stats_panel', 'Stats HUD', True), ('n8_56_statusbar.png', 'ui_hud_android_status_bar', 'top of every screen', True),
                          ('p15_1164_river_status.png', 'ui_hud_river_status_pill', 'Environment panel', True), ('p15_1192_nami_status.png', 'ui_hud_nami_status_panel', 'right column', True),
                          ('p15_1112_conveyor_panel.png', 'ui_hud_conveyor_panel', 'left conveyor column (with empty belt slats)', False), ('p14_87_page_dots.png', 'ui_hud_tutorial_page_dots', 'tutorial', False)]:
    ui(FX(f), 'HUD', name, f'Figma {f} (text and child instances hidden)', used_in=used, stretch=st)
INVENTORY.append(('UI panels, cards, bars, dialogs, HUD', 'Figma components/frames', 'export 1x with text hidden, 9-slice measured'))

# icons from the original sheets (native grid)
stat_sheet, k1 = native(Image.open(FIG('4454260c')))
soc_sheet, k2 = native(Image.open(FIG('5587177a')))
save_art(stat_sheet, 'Art/UI/Icons/icon_sheet_stats.png', type='icon_sheet', source='Figma image fill 4454260c… (Stat_Icon, 448x448 = 7x of 64x64)', pivot='0.5,0.5',
         notes='Original stat icon sheet at 1x.')
save_art(soc_sheet, 'Art/UI/Icons/icon_sheet_social.png', type='icon_sheet', source='Figma image fill 5587177a… (People_HoldingHands_Icon, 700x700 = 7x of 100x100)', pivot='0.5,0.5',
         notes='Original people/social icon sheet at 1x.')
DUPS.append(('Figma image fill 607ed2c9… (350x350, people sheet at 3.5x, non-integer)', 'Art/UI/Icons/icon_sheet_social.png'))
from scipy import ndimage
lab, n = ndimage.label(np.asarray(stat_sheet)[..., 3] > 0, structure=np.ones((3, 3)))
# the sheet holds 6 separate sprites; identified visually (see contact sheet) by their top-left cell
STAT_ICONS = {(15, 15): ('icon_stat_happiness_laugh', 'Happiness high'), (32, 16): ('icon_stat_happiness_smile', 'Happiness row icon in Figma (all levels)'),
              (18, 32): ('icon_stat_water', 'Water row icon + logo icon'), (32, 33): ('icon_stat_happiness_meh', 'Happiness low (orange)'),
              (21, 48): ('icon_stat_water_empty', 'Water empty (outline)'), (48, 48): ('icon_stat_happiness_angry', 'Happiness very low (red)')}
found = {(s[1].start, s[0].start): s for s in ndimage.find_objects(lab)}
assert set(found) == set(STAT_ICONS), found.keys()
for key, (nm, used) in STAT_ICONS.items():
    s = found[key]
    save_art(stat_sheet.crop((s[1].start, s[0].start, s[1].stop, s[0].stop)), f'Art/UI/Icons/{nm}.png', type='icon',
             source=f'sliced from icon_sheet_stats.png at {key[0]},{key[1]}', pivot='0.5,0.5', used_in=used)
lab2, n2 = ndimage.label(np.asarray(soc_sheet)[..., 3] > 0, structure=np.ones((3, 3)))
# 4 rows of people (1..4), each = head band + body band, rows start every 17 px
merged = []
for r0 in range(0, 68, 17):
    ss = [s for s in ndimage.find_objects(lab2) if r0 <= s[0].start < r0 + 17]
    merged.append((min(s[1].start for s in ss), min(s[0].start for s in ss), max(s[1].stop for s in ss), max(s[0].stop for s in ss)))
for i, g in enumerate(merged, 1):
    save_art(soc_sheet.crop(g), f'Art/UI/Icons/icon_stat_social_{i}.png', type='icon', source=f'sliced from icon_sheet_social.png box {g}', pivot='0.5,0.5',
             used_in='Social stat row (Figma uses the 1-person crop)', notes=f'{i} person(s).')
INVENTORY.append(('icon_stat_* ', 'Figma icon sheets 4454260c / 5587177a (7x)', 'reduce 7x -> 1x, slice per icon'))
save_art(FX('n9_155_logo.png'), 'Art/UI/Logo/ui_logo_nami_api.png', type='logo', source='Figma GEN_Logo 9:155', pivot='0.5,0.5',
         used_in='Main menu, splash', px='no', notes='Exception to "no text": the logo wordmark "NAMI API" is Pixelify Sans text and is part of the logo. Icon = icon_stat_water (cropped from the sheet in Figma).')
INVENTORY.append(('ui_logo_nami_api', 'Figma GEN_Logo', 'export 1x WITH wordmark (logo)'))

# ============================================================ check remaining Figma fills are covered
covered = set(GEN_POSES) | {'630bdadb', '9738709b', '1dd2d9ec', 'baac04b5', '0927c3bf', '4632abe5', '618af38f', 'b0aa8e98',
                             '4454260c', '5587177a', '607ed2c9'}
def known_frames():
    return {h for h in SEEN if isinstance(h, str)}
LOCAL_GIF = {hashlib.md5(open(p, 'rb').read()).hexdigest(): os.path.basename(p) for p in glob.glob(os.path.join(NA, 'gif', '*'))}
for p in sorted(glob.glob(os.path.join(WORK, 'figraw', '*'))):
    h = os.path.basename(p).split('.')[0]
    if h in covered:
        continue
    md5 = hashlib.md5(open(p, 'rb').read()).hexdigest()
    if md5 in LOCAL_GIF:
        DUPS.append((f'Figma image fill {h}…', f'byte-identical to NAMI animations/gif/{LOCAL_GIF[md5]} -> exported from the 1x strip'))
        continue
    fr = frames_of(p)
    nat = [native(f)[0] for f in fr]
    ok = all(phash(f) in SEEN for f in nat)
    # environment 5x copies
    if not ok and nat[0].size == (288, 288):
        ok = phash(nat[0]) in SEEN
    if ok:
        DUPS.append((f'Figma image fill {h}… ({fr[0].size[0]}x{fr[0].size[1]}, {len(fr)} fr)', 'all frames already exported from originals'))
    else:
        # keep anything not matched, flagged, so nothing silently disappears
        uniq = []
        for f in nat:
            if not uniq or phash(f) != phash(uniq[-1]):
                uniq.append(f)
        unmatched = [phash(f) not in SEEN for f in nat]
        DUPS.append((f'Figma image fill {h}…', f'NOT fully matched ({sum(unmatched)}/{len(nat)} frames new)'))
        save_anim(uniq, 'Art/_Review', f'figma_fill_{h}', '', '', f'Figma image fill {h}…', notes='Did not match any original exactly; review.')

# ============================================================ SOURCE (untouched originals)
SRCDIR = os.path.join(ROOT, 'Art', 'Source')
def copy_src(src, dst_rel, note):
    d = os.path.join(SRCDIR, dst_rel)
    os.makedirs(os.path.dirname(d), exist_ok=True)
    shutil.copy2(src, d)
    row(d, type='source', source=os.path.relpath(src, SRC), notes=note, px='yes' if d.endswith('.png') else '')
for f in ['automation spritesheet.png', 'automation spritesheet.aseprite', 'machines on conveyor.aseprite', 'conveyor belt.aseprite']:
    copy_src(os.path.join(AP, f), 'automation_pack/' + f, 'Untouched original (automation pack.zip).')
for f in ['environment_day.png', 'environment_evening.png']:
    copy_src(os.path.join(BG, f), 'background/' + f, 'Untouched original (background.zip). Pixel-identical to Art/Environment/Office.')
for pre, folder, src, tag in CHARS:
    for p in sorted(glob.glob(os.path.join(CA, src, '*', '*.png'))):
        copy_src(p, f'character_sprites/{src}/' + os.path.relpath(p, os.path.join(CA, src)), 'Untouched original sprite (7x scale; Art/Characters has the 1x version).')
for p in sorted(glob.glob(os.path.join(NA, '*', '*'))) + [os.path.join(NA, 'animations.md')]:
    copy_src(p, 'nami_animations/' + os.path.relpath(p, NA), 'Untouched animation-pass file (gif/ = 5x/2x/8x GIFs used in Figma, strips/ = 1x).')
TOOLS = os.path.join(SRCDIR, 'tools')
os.makedirs(TOOLS, exist_ok=True)
for t in glob.glob(os.path.join(os.path.dirname(os.path.abspath(__file__)), '*')):
    if os.path.isfile(t):
        shutil.copy2(t, os.path.join(TOOLS, os.path.basename(t)))

# ============================================================ REFERENCE SCREENS
FRAMES = json.load(open(os.path.join(WORK, 'frames.json')))
for nid, name in FRAMES:
    p = os.path.join(WORK, 'screens', nid.replace(':', '_') + '.png')
    d = os.path.join(ROOT, 'Reference', 'Screens', slug(name) + '.png')
    os.makedirs(os.path.dirname(d), exist_ok=True)
    rgba(Image.open(p)).save(d, optimize=True)
    row(d, type='reference_screen', source=f'Figma frame {nid} "{name}"', px='yes', notes='Mockup WITH text, 1x render. Not a game asset.')

json.dump({'inventory': INVENTORY, 'dups': DUPS, 'flags': FLAGS, 'matte': MATTE_LOG}, open(os.path.join(WORK, 'build_report.json'), 'w'), indent=1)
json.dump(MANIFEST, open(os.path.join(WORK, 'manifest_rows.json'), 'w'))
print('files written:', len(MANIFEST), 'dups:', len(DUPS))
