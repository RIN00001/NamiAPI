# NAMI / API — Unity game

Open this project with **Unity 6000.5.1f1**. Open `Assets/Scenes/NamiAPI.unity` and press **Play**. If the scene needs rebuilding, choose **NAMI API → Create or refresh playable scene**. The scene creates the complete room, UI and connected systems when Play starts; the original SampleScene is preserved.

## Getting the project from GitHub

Install Git with Git LFS, then clone this repository. GitHub Desktop also supports cloning with LFS. From a terminal:

```sh
git lfs install
git clone https://github.com/RIN00001/NamiAPI.git
cd NamiAPI
git lfs pull
```

Add the cloned folder in Unity Hub and open it with **Unity 6000.5.1f1**. Let Unity restore packages and import assets, then open `Assets/Scenes/NamiAPI.unity` and press Play. Commit `.meta` files alongside their assets to preserve Unity references. `Library`, `Logs`, `UserSettings` and exported builds are excluded because Unity regenerates them locally.

The current playable prototype uses the team's original handmade map. Review artwork is saved separately under `Docs/ArtReview`; it has not been imported as a replacement scene. See `Docs/Current_Direction.txt` for the main-map decision and pending collision/UI work.

## Playing

- **WASD / arrow keys:** move. **E:** interact. **Esc:** pause/resume.
- Go to **INTAKE / DISPATCH**, read the customer's request, then accept or decline.
- Carry an accepted prompt to **SPRING** (8 water, quality 65, 4 seconds) or **TIDAL** (14 water, quality 95, 7 seconds). Press E to process.
- Return to the ready machine and press E to collect. Return to dispatch and press E to deliver.
- The sidebar provides the same actions and still requires being near the relevant station.
- Water is spent when processing starts. Customers can time out during processing; spent water is not refunded.
- Complete seven days of four requests each. Days 2–7 replenish 30 water (up to 100). Declining wasteful requests helps conserve resources and improve social value.
- Shift-end checkpoints let **Continue** resume at the next day's briefing. Mid-shift progress is not saved. Starting a new run resets the checkpoint.

## Editing the game

The 28 request assets are under `Assets/NAMI_API/Prompts`. Select the scene's bootstrap object to edit daily schedules. Refreshing the scene preserves edits to existing request assets. `NamiCampaign.cs` contains the seven-day Indonesian narrative, dialogue and defaults, including the mandatory Day 6 `Clinic Flood Flyer` card. The manager components are visible in the Hierarchy during Play mode.

`UIManager.cs` builds the interface; `NamiWorld.cs` uses the supplied PNG artwork and creates room collisions and four-direction character animations. `NamiBootstrap.cs` connects all systems. The other scripts separate movement, customers, machines, resources, days, saves and endings.

## Validation and Windows export

- **NAMI API → Build Windows player** exports `Builds/Windows/NamiAPI.exe`.
- `NamiProjectBuilder.BuildAndValidate` is the batch-mode scene-authoring and logic-check entry point.
- Launch the exported player with `--nami-smoke-test` to run a complete automated seven-day playthrough. This uses an isolated test save and does not alter an existing player checkpoint.
- Add `--nami-capture` to write visual checks to `Logs` under the working directory.

## Source and current scope

Gameplay is adapted from the starter scripts associated with `PANDUAN_NAMI_API_Unity.md`. Character and room artwork comes from the supplied `Character Animation.zip` and `background.zip`, with nearest-neighbor filtering and preserved original PNGs.

The shared Figma prototype was publicly viewable, but its design details and asset exports were unavailable to the connected account. This is a playable implementation based on the guide and supplied assets, not a verified pixel-identical reproduction. Exact Figma styling, any Figma-only outside-world imagery, and prototype-specific balancing remain for a pass when access is available. Campaign text and numerical tuning are editable implementation defaults. This is an AI-service simulation; no paid or live AI API is called. Audio is not included.
