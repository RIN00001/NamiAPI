# NAMI API — Unity asset pack

Everything the game needs, exported from the Figma prototype (`NAMI API — Interactive Prototype`) and from the original source files (`Character Animation/`, `background.zip`, `automation pack.zip`, `NAMI animations/`).
Every file is listed in `asset_manifest.csv` (size, frames, fps, pivot, 9-slice borders, source, pixel-exact flag, where it is used).

```
Art/            game assets (PNG-32, transparent, 1x native pixels)
  Characters/   Nami, NPC_Blonde, NPC_PinkShortHair   (64x64 frames)
  Environment/  Office (288x288), River (paintings + FX overlays), Endings
  Machines/     Spring, Tidal, ConveyorMachine, ConveyorBelt, _Unused (rest of the pack)
  Props/  VFX/  UI/ (Buttons Panels Cards Bars Toggles Dialogs HUD Icons Logo)
  Source/       untouched originals + tools/ (scripts that built this pack)
Reference/      NOT game assets: Screens/ (every prototype screen WITH text), ContactSheets/, Fonts.md
```

## Unity import settings

| Setting | Value |
|---|---|
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | Single for one image, **Multiple** for every `*_strip.png` (Sprite Editor → Slice → Grid By Cell Size, cell = the `frame_w × frame_h` in the manifest, offset 0, padding 0) |
| Pixels Per Unit | **32** for all art |
| Filter Mode | **Point (no filter)** |
| Compression | **None** |
| Generate Mip Maps | Off |
| Wrap Mode | Clamp |
| Alpha Is Transparency | On |
| Pivot | use the `pivot` column (normalised x,y; characters and machines are bottom-centre, UI is centre) |
| 9-slice | for rows with `nine_slice_borders` (left,right,top,bottom px) set the Sprite Editor border and use Image Type *Sliced* (Mesh Type Full Rect). Each stretchable piece also has a small `*_9slice.png` version |

**Why PPU 32:** the office painting is 288×288 = 9×9 cells of 32 px, and the conveyor-pack machines sit on the same 32 px grid. The characters are drawn at the **same pixel density** as the office (in the prototype both are shown at exactly 1.5×). Their 64×64 frame is just a larger canvas (2×2 cells), so they use PPU 32 as well. With one PPU for everything, every sprite stays on one pixel grid. Use a Pixel Perfect Camera (Assets PPU 32) so nothing shimmers.

## Screen layout (prototype)

* Design resolution: **917 × 412** landscape (Android, status bar 24 px on top). Canvas Scaler: Scale With Screen Size, reference 917×412, match = 1 (height).
* Gameplay columns (frame px): conveyor panel x8 y28 128×380 · **office window x142 y24 402×388** · environment/river panel x550 y28 150×380 · stats HUD x708 y32 184×182 · Nami status x708 y222 184×116 · pause button x844 y348 48×48.
* The office painting (288×288 art px) is drawn at **1.5×** (432×432) at offset (−12, −21) inside the 402×388 office window, which clips it. So the visible part is ≈ 268×259 art px. In world space: a camera showing 268×259 px at PPU 32 (≈ 8.4 × 8.1 units), scaled to fill the window. Characters, machines, belt and ambience overlays are placed in the same 1.5× space (Figma positions ÷ 1.5 = art px).
* The river panel shows the 800×1334 painting scaled into 150×380 (cover/crop).

## Colour palette (`NAMI/*` colour styles)

| Style | Hex | | Style | Hex |
|---|---|---|---|---|
| bg/base | `#1E1A22` | | accent/water | `#3E7BD6` |
| surface/panel | `#2E2129` | | accent/cyan | `#3EC1D3` |
| surface/border | `#403647` | | accent/yellow | `#F2D21B` |
| neutral/grey | `#414141` | | accent/orange | `#E07B24` |
| neutral/mid | `#808080` | | status/danger | `#C0352B` |
| neutral/light | `#D9D9D9` | | status/success | `#3E9A4C` |
| neutral/white | `#FFFFFF` | | status/ending | `#7B5BA6` |
| neutral/black | `#000000` | | office/navy | `#1F3A63` |

## Text (use real text in Unity — no text is baked into Art/, except the logo wordmark)

Font: **Pixelify Sans** (Google Fonts, designer Stefie Justprince). Download it yourself from https://fonts.google.com/specimen/Pixelify+Sans (source: https://github.com/eifetx/Pixelify-Sans). It is not included here.
Licence: **SIL Open Font License 1.1** (checked in `google/fonts/ofl/pixelifysans/OFL.txt`, copyright "2021 The Pixelify Sans Project Authors"). You may bundle and embed it in a free or commercial game. Conditions: ship the OFL text and copyright notice with the font file, don't sell the font on its own, and keep modified versions under the OFL. No Reserved Font Name is declared. (This is not legal advice.) It is a variable font with a weight axis of 400–700 (Regular/Medium/Bold). For crisp pixels, use it as a TextMeshPro bitmap or SDF asset at multiples of its design size, with Point filtering.

| Text style | Font | Size / line height | Typical colours |
|---|---|---|---|
| NAMI/Display | Pixelify Sans Bold | 32 / 36 | white |
| NAMI/Title | Pixelify Sans Bold | 22 / 26 | white (black on light chips, danger red) |
| NAMI/Heading | Pixelify Sans Bold | 16 / 20 | cyan, white (yellow / success / danger / orange for stats) |
| NAMI/Button | Pixelify Sans Bold | 16 / 20 | white, cyan |
| NAMI/Body | Pixelify Sans Regular | 14 / 18 | light grey `#D9D9D9` |
| NAMI/Caption | Pixelify Sans Regular | 12 / 16 | white, light, mid grey, danger, success |
| NAMI/Label | Pixelify Sans Medium | 12 / 14 | white, cyan, black on chips |

Full per-style colour usage is in `Reference/Fonts.md`.

## Animations

| Name (Art/…) | Frames | fps | Loop | What triggers it in the game |
|---|---|---|---|---|
| `nami_walk_{up,down,left,right}` | 6 | 8 | loop | Nami moving: up = to the machines, down = to belt / customer, left = back to belt, right = to the discard bin |
| `nami_idle_down`, `nami_idle_right` | 2 | 3 | loop | Nami standing still, hands empty |
| `nami_idle_carry_right_prompt` | 2 | 3 | loop | HANDS FULL: carrying a picked-up prompt card |
| `nami_idle_carry_left_result` | 2 | 3 | loop | carrying the finished result to Dispatch |
| `npc_*_walk_{…}` | 6 | 8 | loop | customer walking in (left) / leaving (right) |
| `npc_*_sit_idle_left` | 2 | 2.5 | loop | customer seated, waiting |
| `machine_spring_idle_{day,evening}` | 4 | 4 | loop | SPRING idle / highlighted (frosted glass shimmer) |
| `machine_spring_processing_{day,evening}` | 6 | 4 | loop | SPRING working on a prompt (frost particles baked in) |
| `machine_spring_ready_{day,evening}` | 1 | – | static | SPRING finished: tap to collect (READY! label bounces in UI) |
| `machine_tidal_idle_panel_{day,evening}` | 9 | 4 | loop | TIDAL idle / highlighted: rainbow LED panel cycles (overlay on the panel only) |
| `machine_tidal_idle_windows_{day,evening}` | 4 | 4 | loop | alternative TIDAL idle (not used in the prototype) |
| `machine_tidal_processing_{day,evening}` | 9 | 4 | loop | TIDAL working (sparks baked in) |
| `machine_tidal_ready_{day,evening}` | 1 | – | static | TIDAL finished |
| `machine_conveyor_fabricating_{day,evening}` | 15 | 10 | one-shot | a new customer's prompt card is stamped onto the belt ("Customer arrives") |
| `conveyor_belt_loop_{day,evening}` | 4 | 10 | loop | belt always running (slats move down, 4 px per frame) |
| `bg_office_ambience_{day,evening}` | 8 | 4 | loop | monitors, rack lights, plant, door glow flicker over the office |
| `env_river_fx_shimmer_healthy` | 8 | 4 | loop | river panel while the water is healthy |
| `env_river_fx_dust_drying` | 8 | 4 | loop | river panel on low water (Day 6) |
| `vfx_emote_{spring,tidal}_reaction` | 8 | 8 | loop | customer reaction overlay after delivery |
| `machine_*_raw_*`, `*_frost_particles`, `*_spark_particles` | 6–11 | 4 (250 ms) | see manifest | raw pack versions and the separate particle layers (pack colours, not graded) |
| `machine_conveyor_raw_fabricating` | 17 | 10 (assumed) | one-shot | full teal machine from the spritesheet |

Machine timing comes from the .aseprite (250 ms/frame); the belt comes from the pack belt (100 ms). Walks are 8 fps, idles 2.5–3 fps (`NAMI animations/animations.md`).

## Missing, low-quality, or not pixel-exact (you may need to redraw these)

1. **Pause / close / back / sound / next / arrow icons do not exist as art.** In Figma they are text characters on an empty button. Only the empty `ui_button_icon_default.png` is exported. Use font glyphs or draw icons.
2. **No disabled button state** in Figma (Default and Pressed only). **The Ghost button has no graphic** (text only).
3. **River paintings are JPEG-only** (`env_river_01/02/03`, `ending_final_environment`). They have compression artefacts, no alpha and no clean pixel grid, and no original file exists. They are exported 1:1 with `pixel_exact = no`.
4. **Machine highlight/processing/ready overlays** (outline glow, empty label chip, progress bar) are Figma vectors drawn at the 1.5× gameplay scale. They are exported at 2× (`pixel_exact = no`). Rebuild them as UI if you want crisp 1× outlines.
5. **No separate office foreground layers.** The office (desks, chairs, discard bin, dispatch door) is one flattened painting. Characters can't walk behind furniture without cut-outs.
6. **No standalone "result item" sprite.** The result only exists inside Nami's carry poses. There are also no carry-walk animations: carry poses are static (right/up prompt, right/up/left result) plus the 2 carry idles.
7. **NPC poses:** sitting is static for down/right/up, with a 2-frame idle for left only. The only emotes are the two reaction hops.
8. **Endings / splash:** there is no unique ending or cutscene art beyond `ending_final_environment` and the river stages. The splash and menu reuse the office painting and the logo.
9. **Logo** keeps its "NAMI API" wordmark: that is Pixelify Sans text, kept because it is the logo.
10. Teal conveyor machine (`machine_conveyor_raw_fabricating`): the spritesheet has no timing, so 10 fps is assumed. The aseprite tag called "fabricating" is a different (orange) machine and is in `_Unused`.
11. The aseprite "text" layer ("SIERRASSETS" credit) was not exported.
