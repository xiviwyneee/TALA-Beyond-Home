# Chapter 1 · Restore the Signal

Tala and Sinag load the rover at Hiraya, drive to three outposts and launch a battery into each relay receiver. After the prologue, open **Chapter Map** and start **First Connection**. The map tracks the next unlocked outpost, the checkpoint available to resume and the strongest saved results.

## Driving and delivery controls

| Input | Action |
| --- | --- |
| Hold **D** or **Drive** | Load cargo and accelerate on wheel contact. |
| Hold **S** or **Space** | Brake while driving. |
| **A** or hold **Reverse** | Brake first. Continue holding briefly at rest to reverse. |
| **← / →** | Trim rover pitch in the air or adjust launch angle while parked. |
| **E** or the matching button | Load cargo at the start, deploy stabilizers in the marked bay, or leave delivery mode. |
| **↑ / ↓** or the speed buttons | Adjust the initial capsule speed. |
| Tap **Space** while parked, press **Launch**, or pull the cargo back and down and release | Launch one capsule. Pull further for more speed. |
| **H** or **Menu → Physics overlay** | Toggle the measurement overlay. |
| **V** or **Overview** | Switch between the delivery view and the wider survey view. |
| **Q** or **Scan** | Spend one earned charge to extend the dotted aiming guide. |
| **Menu → Flight notebook** | Review the current launch settings and the last capsule’s recorded contact. |
| **R** or **Menu → Retry checkpoint** | Return to the latest driving checkpoint. |
| **Esc** or **Menu** | Open the pause menu or return to the mission. **Esc** cancels an active pull first. |

The loaded capsule is marked by a circle. Drag it left and down to set your angle and power. The neutral dots show the opening of the arc. **Esc** cancels a pull. After launch, the recorded trail ends at the actual first contact, so you can see how to adjust the next shot. The Notebook’s free-flight height at the tray centre uses the analytic curve and can extend beyond an intervening collision.

The delivery camera holds the rover and relay receiver in the same frame during aim, flight and arrival. Exceptionally high shots gently open the frame. Reduced Motion holds the same framing during flight. Use **Overview** for a wider look at the crater and use **Scan** to survey the path.

## Missions and records

| Outpost | Driving and delivery | Allowance | Quick-delivery star |
| --- | --- | ---: | --- |
| A · First Connection | Cross a shallow dip. Arc over the rockfall and the broken crater rim. | 5 | Deliver in one shot. |
| B · Across the Crater | Control the jump and touchdown. Clear the bridge support and rubble, then descend under the beam. | 6 | Deliver in two shots or fewer. |
| C · Higher Ground | Climb to the terrace and time the shot for the sliding tray. Use the side opening or arc over the scaffold. | 7 | Deliver in two shots or fewer. |

Driving badges count checkpoint retries, a clean arrival and a controlled landing on B. Completion unlocks the next outpost. The chapter records the best number of mission stars and accumulates driving badges independently.

## Stars and results

- Each completed mission earns one star for delivering the battery, one for a quick delivery with the original capsule allowance, and one for finding all three survey chips. The Chapter Map shows your best rating of up to three stars per outpost.
- Each survey chip adds one scan. A checkpoint retry preserves the collected chips and remaining scan charges.
- A scanner charge shows a longer portion of the capsule’s free-flight arc. Aim changes update the scan. The scanner waits for a dislodged crate to settle.
- At C the tray slides 0.85 m to each side in an eight-second cycle. Watch the rail and use each shot’s trail to judge the timing. The tray stops when it catches the delivery.
- The end-of-mission report shows the rover’s peak horizontal speed and acceleration magnitude, peak braking, and time in drive mode. It shows the winning capsule’s initial velocity components, vertical acceleration, speed at the tray, time aloft, range and peak height above the muzzle.

- **Retry checkpoint** restores the rover at the latest saved location and preserves spent batteries and changes to the active delivery. B saves on approach and after the gap. C saves before the steep climb. Each bay saves a parked checkpoint. Starting a different mission from the map asks before replacing a checkpoint with progress.
- After a miss, the next capsule loads automatically and the camera returns to the rover. The next launch uses a new pull or button press. Obstacle changes persist within the attempt.
- **Retry delivery** appears when the supply is exhausted. It restores the initial obstacles and allowance at the parked bay and records an attempt restart.
- **Restart mission** returns to the start with the initial cargo and route. Campaign records are preserved.
- Chapter progress has its own versioned `chapter-one.json` alongside the prologue profile and settings. Resuming a save from an unresolved launch spends that capsule. A resumed parked checkpoint reconstructs the rover at the saved docking position and restores the delivery inventory and obstacle flags. The shot trail and control settings for an individual aim are transient.

## Physics

The side view uses metres and an upward-positive world axis. Rendering converts vertical coordinates to Godot’s downward-positive view. The rover and cargo simulation advance at **120 Hz** under **1.62 m/s²** lunar gravity.

- The two visible wheel contacts represent a four-wheel rover in side view. Each uses spring compression and damping, approximately `N = max(0, k·compression − c·relativeVerticalSpeed)`, with `k = 1200 N/m` and `c = 350 N·s/m`. The modeled mass is 260 kg. Motor and braking forces act along terrain tangents and are limited by contact traction. Pitch follows the total contact torque and the configured rotational inertia of 235 kg·m².
- Airborne input adds up to **125 N·m** of trim torque. Lunar gravity acts on translation in free flight. Deployment requires grounded wheel contact in the marked bay, velocity at most **0.26 m/s** and pitch magnitude at most **0.13 rad**. It secures the rover at its settled pose while aiming and firing.
- Capsule motion uses the world muzzle point `(x₀,y₀)`, `vₓ = v cos θ` and `vᵧ = v sin θ`. Then `x(t) = x₀ + vₓt` and `y(t) = y₀ + vᵧt − ½gt²`. Cargo is an ideal ballistic body with no drag or propulsion. Swept tests account for its **0.24 m** collision radius. The earliest impact determines the result. A tray catches only on descent through its opening.
- The driving overlay draws acceleration at 13 screen pixels per m/s². The delivery overlay draws velocity components at 7 screen pixels per m/s. The maintenance crate and scaffold brace react within the delivery attempt.

## Verified routes

These are observed controller and model runs. Small changes in docking position move the launch origin and change the successful speed.

| Outpost | Verified drive | In-engine delivery | Additional examples from the bay centre |
| --- | --- | --- | --- |
| A | Peak 5.55 m/s, parked at x = 37.73 m, no airtime | 28.0° at 5.60 m/s after a tutorial miss and resume | 28° at 5.20 m/s over the two rocks |
| B | Parked at x = 62.53 m. Separate tests landed cleanly at 1.98–5.15 m/s takeoff speed. | 20.5° at 6.80 m/s with mouse pull | 21° at 6.80 m/s over the support and under the beam. A 10.5° shot at 9.00 m/s can displace the crate and then deliver on a repeat. |
| C | Parked at x = 56.72 m. A separate run recovered from 1.43 m/s of rollback. | 42.0° at 6.20 m/s through the open roof | At the start of the tray cycle, 16° at 9.20 m/s through the side opening or 42° at 6.20 m/s over the scaffold. |

The tests found several consecutive power settings that work at both ends of every parking bay. They sampled four tray positions across C’s cycle and checked both approaches from the centre.

## Verification results

- C# build with zero errors and warnings. All 96 console checks passed.
- The prologue regression passed all 18 runtime layout states and reached the live chapter map.
- Chapter 1 played through all three compact arenas, watch and skip, a missed shot and saved parked resume, valid and invalid mouse pulls, pause, scoring, checkpoint protection, replay and the ending.
- The Windows x64 export rendered and verified 33 chapter states at both 1280×720 and 960×540. The checks cover close aim, full-lane overview, scanner preview, the moving battery, route rewards, and the mission reports.
- All 1,238 original-project fingerprints matched the original baseline.

## Verification commands

Run from the standalone project folder with the Godot 4.6.3 .NET console executable assigned to `$Godot`.

```powershell
dotnet build TalaRoverEdition.sln
dotnet run --project Tests/Checks.csproj
& $Godot --headless --editor --path . --import --quit
& $Godot --headless --path . --fixed-fps 120 -- --verify-chapter
$capture = Join-Path (Resolve-Path docs/screenshots) 'chapter'
& $Godot --path . --resolution 1280x720 --fixed-fps 120 --disable-vsync -- --verify-chapter "--captures=$capture"
& $Godot --path . --resolution 960x540 --fixed-fps 120 --disable-vsync -- --verify-chapter "--captures=$capture"
```

The scripted interaction uses an isolated test profile. See the [screenshot index](SCREENSHOTS.md) and [credits](CREDITS.md). Completing Chapter 1 unlocks [Chapter 2](CAMPAIGN.md). Difficulty was exercised with scripted routes and a launch grid. Human difficulty and audio listening tests remain open.
