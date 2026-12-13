# NAMI API: playtest review and game-feel pass (13 Dec 2026)

Source: a 3:36 screen recording of the tutorial, Day 1 and Day 2 played in the Unity Editor,
plus a read-through of every gameplay script. Timestamps refer to that recording.

Status key: **Fixed** = changed in this pass. **Open** = recommended, not changed.

## 1. What was reported

| # | Problem | Status | What changed |
|---|---|---|---|
| 1 | Nami and customers take unnecessary steps to reach machines and desks | Fixed | Collision boxes now follow the furniture painted in the office (they were rough guesses), the dark strip across the room is walkable (as the team handoff asked), grid routes are smoothed into straight lines, the hard-coded detour lanes are gone, and Nami walks to whichever side of a machine is closest. |
| 2 | Characters look like they don't belong in the room | Fixed | Characters were drawn at about 47 pixels per world unit while the room is 32 (the asset pack README says 32 for everything). They now use 32, so their pixels match the room's, and they snap to the room's pixel grid. |
| 3 | No shadow under characters | Fixed | Pixel-art contact shadow under Nami and every customer. |
| 4 | Assets have no animation | Fixed | Using the pack's existing frames: SPRING idle/processing/ready, TIDAL idle panel/processing/ready, the conveyor belt loop, the card fabricator stamping a card when a customer arrives (a ticket rides down the belt first), room ambience (monitors, rack lights, plant), river shimmer and dust on the river panel, Nami's breathing idles and carry poses, customers' seated idle, and reaction emotes. Day and evening variants follow the room lighting. |
| 5 | No transitions; messages and screens cut abruptly | Fixed | Screens fade through black, dialogs pop in, the request card slides up, the visual novel types its lines (tap once to finish a line) and highlights who is speaking, toasts slide in and out, and a banner announces shift start and end. |
| 6 | Must finish one task before starting another | Fixed | Several requests can be in progress at once. Nami has two hands (cards or results), SPRING and TIDAL run at the same time, every customer's patience keeps ticking, and taps made while Nami walks are queued (up to three, shown as numbered markers). |
| 7 | The game should teach efficient prompting, not play like any other game | Fixed | See section 2. |

## 2. The prompt-efficiency mechanic

Before, the only decision was "SPRING for normal, TIDAL for hard, reject junk". It was trivial, and nothing in it was about prompting.

Now every request card is a **prompt workbench**:

1. **What they need**: the customer's goal.
2. **Which prompt will you send?** Three drafts in shuffled order, each with its word count and an approximate token count:
   - **Vague** ("notes summary pls"): −30 quality. It usually misses, and the customer asks for a **redo**. The water spent is gone, and the redo spends more.
   - **Rambling** (greetings, filler, extra asks around the real request): +5 quality, but **+6 water** for the extra tokens.
   - **Clear** (goal + context + format, no filler): +25 quality, no extra water.
3. **Machine**: SPRING (cheap) or TIDAL (powerful). The buttons show the real water cost for the chosen draft.

What the player learns from it:

- A clear prompt on the cheap model handles everyday requests (SPRING + clear = 90 ≥ 60).
- A vague prompt fails on SPRING, and TIDAL can only brute-force it at almost double the water.
- Complex analysis really does need TIDAL, but only with a clear prompt. Vague still fails there.
- Requests that don't need AI (gossip, fake reviews, endless memes) should be declined. Declining them now says so.

Feedback that reinforces the lesson:

- After each delivery or decline, a non-blocking card gives a one-line **prompt lesson**, for example "Overkill: SPRING could handle this clear prompt. TIDAL used 6 more water."
- The shift summary has a **Prompt efficiency** panel: clear / rambling / vague counts, redos, water wasted, junk declined vs processed, and a letter grade.
- The briefing shows a **prompt tip of the day**, and so does the shift-start banner.
- Patience drains at 35% while a request card is open, so reading carefully isn't punished.

All 28 requests have hand-written clear and vague drafts in English and Indonesian. Rambling drafts are built from the clear draft plus filler. The logic tests check the rules above for every request.

## 3. Other issues found in the recording and code

### Fixed in this pass
- **Missing glyphs** (console: "character ✓ was not found"). Pixelify Sans has no ✓ ▼ → ← ★ ☺, so labels such as "✓ NICE WORK", "▼ TAP THE ORDER CARD", "Continue →" and the reaction smiley showed as boxes. They now use characters the font has.
- **Tutorial highlight drawn over dialogs** (0:39: the cyan frame overlaps the "Customer reaction" modal). Reactions are no longer modal, so nothing is underneath.
- **Every delivery stopped play with a modal** that needed a click ("Customer leaves →"). It's now a reaction card that fades on its own.
- **Customers vanished the instant they were served.** They now walk out of the door and fade.
- **SPRING and DISCARD world labels overlapped** at the top right (2:13). Labels moved.
- **Customers only sat in a front-facing pose** that didn't match the chairs. Seats are now the chairs beside each desk, using the seated idle that faces the desk.
- **Only one customer showed patience.** Every seated customer now has a request bubble ("!" new, "REDO", "…" in progress, "DELIVER!") and a patience bar above their head, and the conveyor list shows each customer's status and patience.
- **Dragging was the only way to seat a customer.** Tapping them now seats them at the nearest free desk.
- **The shift clock suggested a time limit** that didn't exist. It now shows requests done / total.
- **Pausing cancelled Nami's walk.** It now resumes after unpausing.
- **A logic test was already failing** before this pass. It expected the old rule "many declines leads to Wasted Potential", but an earlier commit made endings depend only on the three stats. The test now matches the current design.
- **Sprite pivots were ignored.** The loader set custom pivots without setting the alignment to Custom, so characters and overlays were drawn offset.
- **Engine deprecation warnings** (42) are cleared.
- **Machine times** were 1.5 s for both. They're now 4 s (SPRING) and 6 s (TIDAL), as the README describes, so overlapping jobs matters.

### Open (recommended next)
1. **No audio at all.** This is the biggest remaining game-feel gap: no music, no UI clicks, no machine hum or ding, no customer reactions. Even 6–8 sound effects would change how the game feels.
2. **Customers waiting at the door have no patience timer.** They can be left there forever without penalty. Consider a slow timer or a "leaves after 20 s" rule.
3. **The UI is built in code (UIManager.cs, about 2,000 lines)** and ignores the pack's UI art (buttons, panels, cards, toggles with pixel shadows). The team can't edit it in the Inspector. Moving screens to prefabs would let artists work on it.
4. **Target screen mismatch.** The README designs for 917×412 landscape phones, but the UI is a 1400×800 desktop layout with 9–13 pt text. On a phone most text would be unreadable. Test with a 917×412 or 1920×1080 Game view, not Free Aspect.
5. **Water balance.** Days 2–7 restore exactly the 30 water that optimal play spends, so there's little tension until mistakes pile up. Consider varying the restore by day, or making the clinic day cost more.
6. **Side-view halo.** In the left/right walk frames the character's halo is seen edge-on as a thin vertical bar beside the head, which reads like a glitch. Consider redrawing it as a short arc, or hiding it in side views.
7. **No foreground layers.** Characters always draw on top of desks because the office is one flat painting (asset README point 5). Cut-out desk tops would let customers sit "behind" desks.
8. **Unused heavy packages.** `com.unity.ai.assistant` (pre-release), `com.unity.ai.inference` and `com.unity.pipeline` (experimental) aren't used by the game and slow imports. The TextMesh Pro "Examples & Extras" folder can also go.
9. **The tutorial disables Decline without saying why.** Add a line like "You'll learn when to decline on Day 2".

## 4. Verification
- Logic tests: 481 assertions pass (`NamiProjectBuilder.BuildAndValidate`).
- Windows build plus the automated seven-day playthrough (`--nami-smoke-test`): 2,820 assertions pass, including parallel jobs on both machines, hand capacity, redo, pause/restart, checkpoint and the balanced ending.
- New `--nami-showcase` flag: plays in real time with real walking and saves screenshots to `Logs/`.
