#!/usr/bin/env python3
"""Second step after build_assets.py: docs, contact sheets, asset_manifest.csv, verification.
python3 -I finalize.py --work <work folder> --out <output folder>"""
import argparse, csv, glob, hashlib, json, os, re, shutil
from collections import defaultdict
import numpy as np
from PIL import Image, ImageDraw

ap = argparse.ArgumentParser(); ap.add_argument('--work', required=True); ap.add_argument('--out', required=True)
A = ap.parse_args()
ROOT = os.path.join(A.out, 'NAMI_API_Unity_Assets')
rows = json.load(open(os.path.join(A.work, 'manifest_rows.json')))
rel = lambda p: os.path.relpath(p, ROOT).replace(os.sep, '/')

def add(path, **kw):
    im = Image.open(path) if path.endswith('.png') else None
    r = dict.fromkeys(rows[0].keys(), '')
    r.update(path=rel(path), width=im.width if im else '', height=im.height if im else '', **kw)
    rows.append(r)

# ---- docs
shutil.copy2(os.path.join(A.work, 'docs', 'README.md'), os.path.join(ROOT, 'README.md'))
add(os.path.join(ROOT, 'README.md'), type='doc', notes='Import settings, layout, palette, fonts, animations, missing list.')
shutil.copy2(os.path.join(A.work, 'docs', 'Fonts.md'), os.path.join(ROOT, 'Reference', 'Fonts.md'))
add(os.path.join(ROOT, 'Reference', 'Fonts.md'), type='doc', notes='Text styles, sizes and colours from Figma.')
for t in glob.glob(os.path.join(ROOT, 'Art', 'Source', 'tools', '*')):
    if not any(r['path'] == rel(t) for r in rows):
        add(t, type='tool', notes='Build script (re-runnable).')

# ---- contact sheets (preview only): strips + single sprites, mid-grey bg, integer nearest scaling
CS = os.path.join(ROOT, 'Reference', 'ContactSheets'); os.makedirs(CS, exist_ok=True)
def contact(name, files):
    tiles = []
    for f in files:
        im = Image.open(f).convert('RGBA')
        big = max(im.size)
        s = 4 if big <= 64 else 3 if big <= 128 else 2 if big <= 320 else 1
        im = im.resize((im.width * s, im.height * s), Image.NEAREST)
        if im.width > 1200:  # very wide strips / screens: show at half by dropping every 2nd pixel (preview only)
            im = im.resize((im.width // 2, im.height // 2), Image.NEAREST)
        tiles.append((os.path.basename(f), im))
    W = 1600; x = y = rh = 0; pos = []
    for n, im in tiles:
        w = max(im.width, 150)
        if x + w > W: x, y, rh = 0, y + rh + 22, 0
        pos.append((x, y, n, im)); x += w + 12; rh = max(rh, im.height + 14)
    sheet = Image.new('RGBA', (W, y + rh + 22), (128, 128, 128, 255)); d = ImageDraw.Draw(sheet)
    for x, y, n, im in pos:
        sheet.alpha_composite(im, (x, y + 13)); d.text((x, y), n[:40], fill=(255, 255, 160, 255))
    p = os.path.join(CS, f'contact_{name}.png'); sheet.convert('RGB').convert('RGBA').save(p, optimize=True)
    add(p, type='reference_contact_sheet', notes=f'Preview of {len(files)} files on mid-grey (strips + single sprites; individual frames omitted). Not a game asset.')
def pick(folder):
    out = []
    for f in sorted(glob.glob(os.path.join(ROOT, folder, '**', '*.png'), recursive=True)):
        if re.search(r'_\d\d\.png$', f):
            continue
        out.append(f)
    return out
for name, folder in [('characters', 'Art/Characters'), ('environment', 'Art/Environment'), ('machines', 'Art/Machines'),
                     ('props_vfx', 'Art/Props'), ('ui', 'Art/UI'), ('source', 'Art/Source'), ('reference_screens', 'Reference/Screens')]:
    files = pick(folder) + (pick('Art/VFX') if name == 'props_vfx' else [])
    contact(name, files)

# ---- manifest
with open(os.path.join(ROOT, 'asset_manifest.csv'), 'w', newline='') as fh:
    w = csv.DictWriter(fh, fieldnames=list(rows[0].keys())); w.writeheader(); w.writerows(rows)

# ---- verification
allfiles = [p for p in glob.glob(os.path.join(ROOT, '**', '*'), recursive=True) if os.path.isfile(p)]
pngs = [p for p in allfiles if p.endswith('.png')]
res = {}
bad_open = []
for p in pngs:
    try:
        Image.open(p).load()
    except Exception as e:
        bad_open.append((rel(p), str(e)))
res['png_count'] = len(pngs); res['png_open_failures'] = bad_open
res['not_rgba'] = [rel(p) for p in pngs if Image.open(p).mode != 'RGBA' and '/Source/' not in p]
res['source_not_rgba'] = [rel(p) for p in pngs if Image.open(p).mode != 'RGBA' and '/Source/' in p]
# opaque images among sprites (should have transparency); list for review
op = []
for p in pngs:
    r = rel(p)
    if not r.startswith('Art/') or '/Source/' in r:
        continue
    a = np.asarray(Image.open(p).convert('RGBA'))[..., 3]
    if (a == 0).sum() == 0:
        op.append(r)
res['fully_opaque_art'] = op
# corners: sprites whose 4 corners are an opaque single colour (matte) — excluding paintings/backgrounds
matte = []
for p in pngs:
    r = rel(p)
    if not r.startswith('Art/') or '/Source/' in r or '/Environment/' in r or '/UI/' in r:
        continue
    a = np.asarray(Image.open(p).convert('RGBA'))
    c = [tuple(a[0, 0]), tuple(a[0, -1]), tuple(a[-1, 0]), tuple(a[-1, -1])]
    if all(x[3] == 255 for x in c) and len(set(c)) == 1:
        matte.append(r)
res['possible_matte_backgrounds'] = matte
# animation frame sizes consistent
groups = defaultdict(set)
for p in pngs:
    m = re.match(r'(.*)_(\d\d)\.png$', p)
    if m:
        groups[m.group(1)].add(Image.open(p).size)
res['animations'] = len(groups)
res['animations_with_mixed_frame_sizes'] = [rel(k) for k, v in groups.items() if len(v) > 1]
# strips = n * frame size
bad_strip = []
for k, v in groups.items():
    s = k + '_strip.png'
    if os.path.exists(s):
        fw, fh = list(v)[0]; n = len(glob.glob(k + '_[0-9][0-9].png')); sw, sh = Image.open(s).size
        if (sw, sh) != (fw * n, fh):
            bad_strip.append(rel(s))
    else:
        bad_strip.append(rel(k) + ' (no strip)')
res['strip_size_errors'] = bad_strip
# character frames on the 64 grid
res['character_frames_not_64'] = [rel(p) for p in pngs if '/Art/Characters/' in p and not p.endswith('_strip.png') and Image.open(p).size != (64, 64)]
# pixel art must be native (no integer upscale) and hard-edged (alpha 0/255)
def block(a):
    h, w = a.shape[:2]
    for k in range(min(h, w), 1, -1):
        if h % k or w % k: continue
        s = a[::k, ::k]
        if np.array_equal(np.repeat(np.repeat(s, k, 0), k, 1), a): return k
    return 1
upscaled, soft = [], []
PIXEL = ('Art/Characters/', 'Art/Machines/Spring/machine_spring_idle', 'Art/Machines/Spring/machine_spring_processing', 'Art/Machines/Spring/machine_spring_ready',
         'Art/Machines/Spring/machine_spring_raw', 'Art/Machines/Spring/machine_spring_frost', 'Art/Machines/Tidal/machine_tidal_idle', 'Art/Machines/Tidal/machine_tidal_processing',
         'Art/Machines/Tidal/machine_tidal_ready', 'Art/Machines/Tidal/machine_tidal_raw', 'Art/Machines/Tidal/machine_tidal_spark', 'Art/Machines/ConveyorMachine/',
         'Art/Machines/ConveyorBelt/', 'Art/Machines/_Unused/', 'Art/VFX/vfx_emote', 'Art/UI/Icons/', 'Art/Environment/Office/', 'Art/Environment/River/env_river_fx')
for p in pngs:
    r = rel(p)
    if not r.startswith(PIXEL) or r.endswith('_strip.png'):
        continue
    a = np.asarray(Image.open(p).convert('RGBA'))
    if block(a) > 1:
        upscaled.append(r)
    al = a[..., 3]
    if ((al > 0) & (al < 255)).any():
        soft.append(r)
res['pixel_art_checked'] = sum(1 for p in pngs if rel(p).startswith(PIXEL) and not p.endswith('_strip.png'))
res['pixel_art_still_upscaled'] = upscaled
res['pixel_art_with_semitransparent_pixels'] = soft
# byte-identical files
md = defaultdict(list)
for p in allfiles:
    md[hashlib.md5(open(p, 'rb').read()).hexdigest()].append(rel(p))
res['byte_identical_groups'] = [v for v in md.values() if len(v) > 1]
# pixel-identical between Art (non-Source) files
ph = defaultdict(list)
for p in pngs:
    r = rel(p)
    if r.startswith('Art/') and '/Source/' not in r and not r.endswith('_strip.png'):
        a = np.array(Image.open(p).convert('RGBA')); a[a[..., 3] == 0] = 0
        ph[hashlib.md5(a.tobytes() + repr(a.shape).encode()).hexdigest()].append(r)
dupe_groups = [v for v in ph.values() if len(v) > 1]
res['pixel_identical_art_groups'] = dupe_groups
# manifest rows vs files
listed = {r['path'] for r in rows}
files = {rel(p) for p in allfiles} - {'asset_manifest.csv'}
res['manifest_rows'] = len(rows); res['files_excluding_manifest'] = len(files)
res['files_missing_from_manifest'] = sorted(files - listed); res['manifest_rows_without_file'] = sorted(listed - files)
res['pixel_exact_no'] = [r['path'] for r in rows if r['pixel_exact'] == 'no']
json.dump(res, open(os.path.join(A.work, 'verify.json'), 'w'), indent=1)
for k, v in res.items():
    print(k, v if not isinstance(v, list) else (len(v), v[:12]))
