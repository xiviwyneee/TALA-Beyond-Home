# Verification

## Source and physics

Godot 4.6.3 .NET, .NET SDK 8.0.302 and the Godot Compatibility renderer were used on Windows. The C# solution built with zero warnings or errors. The standalone console suite passed 143 checks across flight physics, the rover missions and persistence.

| Measurement | Observed |
| --- | --- |
| Earth thrust acceleration above gravity | 4.19 m/s² upward |
| First fixed tick at the release prompt | 200.179 m |
| Required continuous engine-off coast | 2.000 s |
| Observed height at cinematic handoff | 264.120 m on the uninterrupted coast |
| Lunar gravitational acceleration | 1.62 m/s² downward |
| Initial full-thrust braking distance | About 1.89 m |
| Unbraked touchdown | 11.77 m/s down, measured before contact response |
| Scripted mouse-controlled safe touchdown | 3.803 m/s down, under 0.001 m/s sideways |

## Godot flow and visuals

The runtime verification uses Godot keyboard and pointer events. It exercised New Game, Continue at all three supported checkpoints, confirmation before resetting, story watch and skip, settings persistence, flight pause, focus-loss handling, simultaneous thrust inputs, release outside the thrust button, and fresh input after transitions. It checked motion and velocity readings during the Earth coast, the automatic transfer and its camera, the matching cinematic and playable approach positions, and safe lunar input after the handoff. It performed a failed landing and local retry, then landed using the on-screen Thrust button and continued to the chapter map. Replaying the transfer with Reduced Motion preserved the completed checkpoint and reached the same lunar entry.

Twenty-nine prologue screen layouts were checked at each of **1280×720** and **960×540**, including the higher Earth release prompt, the transition through upper ascent, Earth receding through the windshield, the Moon approaching, Hiraya from the cockpit and the Reduced Motion view. Runtime checks confirm the cockpit covers the flight and the approach, compare dialogue names to their portrait textures, verify Sinag’s height, and flag off-screen controls, overlapping sibling buttons and clipped wrapped text. [Open the prologue and chapter viewport captures](SCREENSHOTS.md).

## Standalone source and Windows package

A copy outside the original workspace restored its build packages using a fresh package cache and the edition’s local feed. It built, imported its own assets and passed the Godot flow. A SHA-256 comparison matched 1,238 original source, asset, test and documentation files against their pre-build values.

The matching Godot 4.6.3 Windows .NET template generated the x64 release. A copied Windows package completed the scripted prologue from a separate directory using its packaged runtime. Keep the executable, PCK and .NET data folder together.

The Higher Ascent single-file executable also passed the 29-layout prologue check from its embedded runtime. The folder export passed the 53-state campaign replay twice using the documented 60 fps setting.

## Six-level campaign

The campaign build compiled with zero warnings or errors. The model suite passed 142 checks, including the two-stop handoff checkpoint, cargo mass, all six star records and the final launch from both ends of its bay.

The updated launcher checks cover a miss followed by automatic reloading, a return to the parked rover, aim feedback without a scan charge, exhaustion of the full supply, and a manual restock from the same bay. The Hiraya terrain map and the new aim guide were inspected at **1280×720** and **960×540**.

The campaign playthrough checked 49 screen states at each of **1280×720** and **960×540**. It used Godot input events to complete the driving routes and launcher deliveries, resumed the first medical handoff from disk, and checked the results, credits and teaser order. The source and exported prologue both passed 18 layout checks. The single Windows executable completed the full campaign verification from its embedded runtime. See the [campaign viewport captures](SCREENSHOTS.md#complete-campaign).

## Outpost camera and terrain

The campaign replay checked 53 screen states at 1280×720 and 960×540. Runtime checks confirmed that the rover and receiving tray stayed above the HUD during aiming, flight and touchdown at all three Chapter 1 outposts. The playthrough included short and high arcs, automatic reload, the wider overview and the scanner. The Windows single-file release passed the full prologue and six-level campaign from its embedded runtime. [Open the delivery screenshots](SCREENSHOTS.md#chapter-1-gameplay).

## Rover keyboard controls

The campaign replay checked the updated controls guides before Levels 1 and 4 at 1280×720 and 960×540. The playthrough used D to drive all six levels, tested each brake key against held acceleration, and checked that Space keeps braking after S is released. It also checked reverse, pause and resume, and that holding Space through launcher deployment leaves the capsule loaded. [Open the controls screenshots](SCREENSHOTS.md).

## Relay challenge

The model suite passed 153 checks. The relay checks covered the two added obstacles, workable aim windows at both ends of the parking bays and four positions in C’s tray cycle. They also verified that C’s live shot matches the predicted contact and that the tray stops on receipt. [Open the relay screenshots](SCREENSHOTS.md#chapter-1-gameplay).

## Manual aiming

The launcher checks cover the short guide, the longer survey scan, the moving tray at Outpost C and the recorded trail after a miss. The guide shows the same opening of the arc regardless of the eventual contact. A confirmed catch is shown after flight. [Open the in-engine launcher screenshots](SCREENSHOTS.md#chapter-1-gameplay).

## Chapter 2 physics

The medical route checks covered the narrow bays, including the second Level 4 stop after resuming the first handoff. The runtime replay checked that each handoff requires both wheels inside the bay and that the physics overlay shows momentum in Level 4 and slope gravity in Level 5. The Home Beacon replay kept the rover and tray in frame during aim, flight and touchdown. [Open the Chapter 2 screenshots](SCREENSHOTS.md#complete-campaign).

## Medical route terrain

At the same approach speed, the loaded rover stopped in 4.14 m on loose regolith and 1.84 m on firm ground. Level 4 tests reached both handoffs and verified that the player can reverse safely into the second bay after braking late. The tests also verified the ridge washout and that all three survey chips remain reachable on each medical route. [Open the medical route screenshots](SCREENSHOTS.md#complete-campaign).

## Chapter 2 difficulty progression

The model suite passed 165 checks. Level 4’s loaded rover stopped in 4.09 m on loose regolith and 1.84 m on firm ground at the same speed. Level 5’s full-throttle run hit the second washout. Braking completed the route from both its start and its checkpoint. The Level 6 tests checked all three obstacles, successful arcs from both ends of the launch bay, and a shot that caught or missed solely because of the lift’s position. The campaign replay passed 55 screen states at both 1280×720 and 960×540. [Open the Chapter 2 captures](SCREENSHOTS.md#complete-campaign).

## Endgame challenge

The model suite passed 172 checks. At Survey Crew, braking before the second dusty crest parks the rover. Braking late can roll it. On the ridge, the same speed-control strategy damaged the crate with neutral pitch input and completed the route with trim torque. The final launch was verified from both ends of the bay and at two lift heights. A parked save retains the lower-dock catch, and a full supply refill restarts both dock objectives. [Open the in-engine captures](SCREENSHOTS.md#complete-campaign).

## Medical projectile deliveries

The 177-check model suite verified launch range over the Level 4 rockfall and an angle window between the basalt spur and clinic canopy in Level 5. The campaign replay used the rover controls for the handoffs, checked that holding the brake cannot fire the launcher, and verified that a miss spends one capsule before the next loads automatically. It also resumed the Level 5 launcher checkpoint with the crate handoff and spent capsule saved. Both medical results showed the successful projectile trace alongside the driving measurements. [Open the in-engine captures](SCREENSHOTS.md#complete-campaign).

## Field Aid service gate

The model suite passed 181 checks. The Level 4 playthrough hit the locked gate with a low first shot, loaded the next cell automatically and opened the gate with a catch. It resumed the driving checkpoint with the gate open, the successful trajectory saved and one crate left. The mission only finished after the Survey Crew handoff. [Open the in-engine captures](SCREENSHOTS.md#complete-campaign).

## Chapter 2 medical coordinator

The Level 4 debrief check reproduced the original cast mismatch. The campaign replay then verified the coordinator’s scene sprite, portrait and name during the medical call, briefing, Level 4 through Level 6 debriefs and finale. Her portrait uses the same imported sprite as the rover yard. [Open the debrief capture](screenshots/campaign/campaign-04-debrief-1280x720.png).

## Hiraya title screen

The prologue replay passed 30 screen checks at both 1280×720 and 960×540. Keyboard checks covered the utility row, skipping disabled Continue on a fresh profile, and reaching Continue once a valid checkpoint exists. [Open the in-engine captures](SCREENSHOTS.md).

## Reproduce

Run from this project's root. Set `$Godot` to your installed Godot 4.6.3 .NET console executable.

```powershell
dotnet build TalaRoverEdition.sln
dotnet run --project Tests/Checks.csproj
& $Godot --headless --path . --import
& $Godot --headless --path . --fixed-fps 120 -- --verify
$capture = (Resolve-Path docs/screenshots).Path
& $Godot --path . --resolution 1280x720 --fixed-fps 120 --disable-vsync -- --verify "--captures=$capture"
& $Godot --path . --resolution 960x540 --fixed-fps 120 --disable-vsync -- --verify "--captures=$capture"
$campaignCapture = (Resolve-Path docs/screenshots/campaign).Path
& $Godot --path . --resolution 1280x720 --fixed-fps 60 --disable-vsync -- --verify-chapter "--captures=$campaignCapture"
& $Godot --path . --resolution 960x540 --fixed-fps 60 --disable-vsync -- --verify-chapter "--captures=$campaignCapture"
```

## Known limitations

The transfer condenses off-screen flight maneuvers as a cinematic. The landing and rover routes were flown using scripted input. Human difficulty evaluation, listening tests for audio balance and fullscreen checks across multiple displays remain open.
