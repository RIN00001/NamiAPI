# NAMI API — animations (round 4)

Everything here is built from the user's own art: `automation pack.zip`, the three character folders, `environment_day/evening.png`, the river panel art and the emote sheet already in the file.
Nothing new was drawn. "Breathing" idles, the room ambience and the river FX are pixel shifts or brightness changes of existing pixels.

- `gif/` — the exact files used in Figma. Machines, belt, room and characters are 5× nearest-neighbour, the same density as the X5 painting, so Figma scales both identically at the 1.5× gameplay size. River FX is 2×, emotes 8×. All have 1-bit transparency.
- `strips/` — horizontal PNG strip per animation at native art resolution (1 px = 1 art px), frames left → right.
- Timing: the .aseprite file stores 250 ms per frame, so machines run at 4 fps (its durations take priority over the 8–10 fps guideline). The pack belt stores 100 ms, so the belt runs at 10 fps. Walks 8 fps, idles 2.5–3 fps.

## Overlay check (first idle frame vs painting)

| Object | Placed at (art px) | Day | Evening |
|---|---|---|---|
| SPRING (`cool on` frame 4) | 187, 53 (glass unit 187,56) | outline 1:1; after the patch method **0 px differ** | **0 px differ** |
| TIDAL (`elec on` frame 6) | 187, 89 | outline 1:1; **0 px differ** | **0 px differ** |
| Conveyor fab machine (sheet frame 3) | 10, 232 | arm + card box 1:1; body is **narrower in the painting** (see notes) → only cols 12–29 animate; **0 px differ** | **0 px differ** |
| Belt (painted, frame 0) | 17, 50 | **0 px differ** (period 16 px, exactly repeating) | **0 px differ** |

The raw pack frames match the painting's outlines exactly, but the painting has a colour grade on top: only 13–28 % of pixels matched before grading. Each frame was therefore remapped to the painting's own colours (per-colour lookup from matched pixels, separately for day and evening). Pixels identical to the painted state are taken straight from the painting, so the idle frame is pixel-identical and only the moving parts change.

## Table

| Name | Source file | Frames / tag | Frame size (native px) | fps | Loop | Where used in Figma |
|---|---|---|---|---|---|---|
| `SPRING_idle_day` | `automation pack/machines on conveyor.aseprite` | layer "cool on/off" (= `cool on`) frames 3,4,5,4 ping-pong; frame 4 = the painted state | 39×34 (4 fr); file 5× | 4 | loop | Machine · Spring · Idle / Highlight / Highlight B · Light=Day |
| `SPRING_processing_day` | `automation pack/machines on conveyor.aseprite` | tag `cooling` 0–5 (layers "cool" + "cool particles" = frost) | 45×37 (6 fr); file 5× | 4 | loop | Machine · Spring · Processing / Processing B · Day → "18 Machine processes — SPRING" |
| `SPRING_ready_day` | `automation pack/machines on conveyor.aseprite` | tag `cooling` frame 5, held | 39×30 (1 fr); file 5× | – | static; READY! label bounces via variants (0.3 s) | Machine · Spring · Ready / Ready B · Day → "19 Collect … SPRING ready" |
| `TIDAL_idle_panel_day` | `automation pack/machines on conveyor.aseprite` | tag `electrify` 0–8, rainbow-panel region only (rods masked out) | 27×13 (9 fr); file 5× | 4 | loop | Machine · Tidal · Idle / Highlight / Highlight B · Day |
| `TIDAL_idle_windows_day` | `automation pack/machines on conveyor.aseprite` | tag `elec on/off` (= `elec on`) frames 5,6,7,6; frame 6 = painted | 39×30 (4 fr); file 5× | 4 | loop | export only (in Figma replaced by TIDAL_idle_panel) |
| `TIDAL_processing_day` | `automation pack/machines on conveyor.aseprite` | tag `electrify` 0–8 (layers "elec electrify" + "elec particles" = sparks) | 39×37 (9 fr); file 5× | 4 | loop | Machine · Tidal · Processing / Processing B · Day → "18 Machine processes — TIDAL" |
| `TIDAL_ready_day` | `automation pack/machines on conveyor.aseprite` | tag `electrify` frame 8, held | 39×32 (1 fr); file 5× | – | static; READY! bounce via variants | Machine · Tidal · Ready / Ready B · Day |
| `FAB_fabricating_day` | `automation pack/automation spritesheet.png` rows 45–55 (teal arm machine — no .aseprite tag) | sheet frames 3–16 then 3; arm + card-box columns only | 18×40 (15 fr); file 5× | 10 | one-shot (no GIF loop flag) | Conveyor Belt · Fab=Fabricating · Day → the 4 "12 Customer arrives" frames |
| `BELT_loop_day` | `environment_day.png` painted belt x17–46, y50–231 (pack belt does not match) | 4 frames, 4 px (¼ of the 16 px slat period) shift downward per frame | 30×182 (4 fr); file 5× | 10 | loop | Conveyor Belt (all variants) · Day → all 41 gameplay frames |
| `ROOM_ambience_day` | `environment_day.png` (only the painting's own pixels, brightened/shifted) | 8 frames: desk monitors + wall TV flicker, rack lights out of sync, cabinet/oven/red lights, plant sway, door glow, lamp | 211×236 (8 fr); file 5× | 4 | loop | Room Ambience · Light=Day → all 41 gameplay frames |
| `SPRING_idle_evening` | `automation pack/machines on conveyor.aseprite` | layer "cool on/off" (= `cool on`) frames 3,4,5,4 ping-pong; frame 4 = the painted state | 39×34 (4 fr); file 5× | 4 | loop | Machine · Spring · Idle / Highlight / Highlight B · Light=Evening |
| `SPRING_processing_evening` | `automation pack/machines on conveyor.aseprite` | tag `cooling` 0–5 (layers "cool" + "cool particles" = frost) | 45×37 (6 fr); file 5× | 4 | loop | Machine · Spring · Processing / Processing B · Evening → "18 Machine processes — SPRING" |
| `SPRING_ready_evening` | `automation pack/machines on conveyor.aseprite` | tag `cooling` frame 5, held | 39×30 (1 fr); file 5× | – | static; READY! label bounces via variants (0.3 s) | Machine · Spring · Ready / Ready B · Evening → "19 Collect … SPRING ready" |
| `TIDAL_idle_panel_evening` | `automation pack/machines on conveyor.aseprite` | tag `electrify` 0–8, rainbow-panel region only (rods masked out) | 27×13 (9 fr); file 5× | 4 | loop | Machine · Tidal · Idle / Highlight / Highlight B · Evening |
| `TIDAL_idle_windows_evening` | `automation pack/machines on conveyor.aseprite` | tag `elec on/off` (= `elec on`) frames 5,6,7,6; frame 6 = painted | 39×30 (4 fr); file 5× | 4 | loop | export only (in Figma replaced by TIDAL_idle_panel) |
| `TIDAL_processing_evening` | `automation pack/machines on conveyor.aseprite` | tag `electrify` 0–8 (layers "elec electrify" + "elec particles" = sparks) | 39×37 (9 fr); file 5× | 4 | loop | Machine · Tidal · Processing / Processing B · Evening → "18 Machine processes — TIDAL" |
| `TIDAL_ready_evening` | `automation pack/machines on conveyor.aseprite` | tag `electrify` frame 8, held | 39×32 (1 fr); file 5× | – | static; READY! bounce via variants | Machine · Tidal · Ready / Ready B · Evening |
| `FAB_fabricating_evening` | `automation pack/automation spritesheet.png` rows 45–55 (teal arm machine — no .aseprite tag) | sheet frames 3–16 then 3; arm + card-box columns only | 18×40 (15 fr); file 5× | 10 | one-shot (no GIF loop flag) | Conveyor Belt · Fab=Fabricating · Evening → the 4 "12 Customer arrives" frames |
| `BELT_loop_evening` | `environment_evening.png` painted belt x17–46, y50–231 (pack belt does not match) | 4 frames, 4 px (¼ of the 16 px slat period) shift downward per frame | 30×182 (4 fr); file 5× | 10 | loop | Conveyor Belt (all variants) · Evening → all 41 gameplay frames |
| `ROOM_ambience_evening` | `environment_evening.png` (only the painting's own pixels, brightened/shifted) | 8 frames: desk monitors + wall TV flicker, rack lights out of sync, cabinet/oven/red lights, plant sway, door glow, lamp | 211×251 (8 fr); file 5× | 4 | loop | Room Ambience · Light=Evening → all 41 gameplay frames |
| `RIVER_shimmer_healthy` | river panel art (healthy) | 8 frames, drifting glints on water pixels only | 150×380 (8 fr); file 2× | 4 | loop | River FX · Healthy → Environment (live), 33 frames |
| `RIVER_dust_drying` | river panel art (drying up) | 8 frames, warm dust specks, no water motion | 150×380 (8 fr); file 2× | 4 | loop | River FX · Drying → Environment (live), 8 Day-6 frames |
| `WALK_Nami_Down` | `Sporty Ponytail User/Down/Walk_Down_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | Character Sprite · Walk c/d/e/f (to belt / customer) |
| `WALK_Nami_Up` | `Sporty Ponytail User/Up/Walk_Up_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | Character Sprite · Walk a/b (to machines) |
| `WALK_Nami_Left` | `Sporty Ponytail User/Left/Walk_Left_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | Character Sprite · Walk h/i (back to belt) |
| `WALK_Nami_Right` | `Sporty Ponytail User/Right/Walk_Right_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | Character Sprite · Walk g (to discard bin) |
| `WALK_Blonde_Down` | `Blonde office Worker User/Down/Walk_Down_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | export only |
| `WALK_Blonde_Up` | `Blonde office Worker User/Up/Walk_Up_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | export only |
| `WALK_Blonde_Left` | `Blonde office Worker User/Left/Walk_Left_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | NPC customer fill, "12 Customer arrives" (walk in) |
| `WALK_Blonde_Right` | `Blonde office Worker User/Right/Walk_Right_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | NPC customer fill, reject / waited too long (walk out) |
| `WALK_Pink_Down` | `Cute Short Hair User/Down/Walk_Down_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | export only |
| `WALK_Pink_Up` | `Cute Short Hair User/Up/Walk_Up_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | export only |
| `WALK_Pink_Left` | `Cute Short Hair User/Left/Walk_Left_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | NPC customer fill, "12 Customer arrives" (walk in) |
| `WALK_Pink_Right` | `Cute Short Hair User/Right/Walk_Right_1…6.png` | 1–6 | 64×64 (6 fr); file 5× | 8 | loop | NPC customer fill, reject / waited too long (walk out) |
| `IDLE_Nami_Down` | `Sporty Ponytail User/Down/Walk_Down_1.png` | source frame + 1-px breathing shift of upper body | 64×64 (2 fr); file 5× | 3 | loop | Character Sprite · Idle Down |
| `IDLE_Nami_Right` | `Sporty Ponytail User/Right/Walk_Right_1.png` | source frame + 1-px breathing shift of upper body | 64×64 (2 fr); file 5× | 3 | loop | Character Sprite · Idle Right |
| `IDLE_Nami_Carry_Right_Prompt` | `GEN_Carry_Right_Prompt_Nami.png` (round 2) | source frame + 1-px breathing shift of upper body | 64×64 (2 fr); file 5× | 3 | loop | Character Sprite · Carry Prompt (HANDS FULL) |
| `IDLE_Nami_Carry_Left_Result` | `GEN_Carry_Left_Result_Nami.png` (round 2) | source frame + 1-px breathing shift of upper body | 64×64 (2 fr); file 5× | 3 | loop | Character Sprite · Carry Result (deliver) |
| `SITIDLE_Blonde_Left` | `GEN_Sit_Left_Blonde.png` (round 2) | source frame + 1-px breathing shift of upper body | 64×64 (2 fr); file 5× | 2.5 | loop | NPC customer fill while seated |
| `SITIDLE_Pink_Left` | `GEN_Sit_Left_Pink.png` (round 2) | source frame + 1-px breathing shift of upper body | 64×64 (2 fr); file 5× | 2.5 | loop | NPC customer fill while seated |
| `EMOTE_spring_reaction` | emote sheet already used on the Face layer (hash 4454260c) | hop: y offsets 4,1,0,1,4,4,4,4 | 16×20 (8 fr); file 8× | 8 | loop | Face (emote GIF) on SPRING reaction overlays |
| `EMOTE_tidal_reaction` | emote sheet already used on the Face layer (hash 4454260c) | hop: y offsets 4,1,0,1,4,4,4,4 | 16×20 (8 fr); file 8× | 8 | loop | Face (emote GIF) on TIDAL reaction overlays |

## Notes / mismatches (trusting what is visible)

1. **`fabricating` tag ≠ teal machine.** In `machines on conveyor.aseprite` the tags `fabricate on/off` and `fabricating` drive the **orange dome** machine (layers "fabricating on/off", "fabricating v3"). The teal arm machine on the conveyor has no .aseprite tag; its 17 frames exist only in the spritesheet (rows 45–55), and those are what's used.
2. **Teal machine width.** In the painting the teal machine's side posts are at art cols 6–37 of the sprite box; in the spritesheet they're at 1–38, so the painted one is narrower. Arm, card box and teal body line up, so only the arm/box columns animate and the painted posts stay.
3. **Belt.** `conveyor belt.aseprite` (4 frames, 256×224) is a green-edged loop tile set that doesn't match the painted dark slat belt. The loop is built from the painted belt instead (exact 16 px period, 4 px shift per frame).
4. **Belt direction:** downward (tunnel → teal machine), as requested. The painted slats are symmetric, so nothing in the art contradicts that.
5. **Unused per the brief:** furnace, recycler, randomizer, smoke, side views, frost/spark side variants.
6. **`cool on` / `elec on`** are power-up sequences, not loops. The idles ping-pong around the frame that matches the painting (cool 3-4-5-4, elec 5-6-7-6). In Figma, TIDAL's idle uses the `electrify` rainbow-panel cycle (panel pixels only) to make the "rainbow panel cycles" detail visible; the windows version is kept here as an export-only alternative.
7. **FAB one-shot:** the GIF has no loop flag. Figma's player may still loop it while the "12 Customer arrives" frame is open (about 1.2 s, so you see at most one press).
