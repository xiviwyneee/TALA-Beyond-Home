# TALA: Beyond Home

By Group 7. Berganio, Calzado, Cortez, Pacon, Silveron.

Tala Reyes and Sinag launch from the Philippine coast to deliver a replacement communications module to Hiraya. The playable prologue leads into two chapters with six rover missions. **Restore the Signal** reopens communications and the crater crossing. **Hiraya Together** supplies the stranded crews and lights the route home. The lunar story ends at Level 6, followed by credits and a short teaser.

## Open the Godot project

Install **Godot 4.6.3 .NET** and the **.NET 8 SDK** (8.0.302 or a later 8.0 SDK). The first build restores dependencies from NuGet.org. Import `project.godot` into Godot Project Manager, open it and press **F5**. In PowerShell, you can build, import and launch in one step with the path to your installed Godot console executable.

```powershell
.\Launch.ps1 -Godot 'C:\path\to\Godot_v4.6.3-stable_mono_win64_console.exe'
```

You can also set the `GODOT_DOTNET` environment variable to that executable or add `godot-mono` to `PATH`.

## Build and verify

```powershell
dotnet build TalaRoverEdition.sln
dotnet run --project Tests/Checks.csproj
```

To export for Windows x64, install the matching Godot **.NET export templates**, then use **Project → Export → Windows Desktop**. The preset writes the game under `Build/Windows-TitleAudio/`. Keep the executable, PCK and .NET runtime directory together. The [portable Windows launcher source](Tools/WindowsLauncher/PortableTala.cs) is included for the single-file build.

## Controls

Controls appear just before the Earth launch, Level 1, and Level 4. Each full-screen guide covers the inputs for that section. Open **Menu → Controls** during play to revisit the relevant guide.

| Input | Action |
| --- | --- |
| **Space**, **W**, **↑** or hold the **Thrust** button | Apply upward thrust. Release to cut thrust. |
| **R** or **Menu → Retry checkpoint** | Restart the current flight checkpoint. |
| **Esc** or **Menu** | Pause or resume flight. |
| **H** or **Menu → Physics overlay** | Show or hide the force and motion overlay. |
| **Tab**, arrow keys, **Enter** or mouse | Navigate menus and advance the story. |

Hold thrust until the Earth release prompt at **200 m**. Release to coast and watch the rocket keep rising as gravity slows it. The automatic cinematic continues the ascent before following the Earth-to-Moon flight and the approach to Hiraya from the captain’s seat. Sinag aligns the rocket horizontally while you manage the playable descent. The safe touchdown limit is **5 m/s down**.

Settings and progress use the existing Godot user directory. Continue loads the latest prologue checkpoint. After completing the prologue, open **Chapter Map** from its completion screen. Existing Chapter 1 records carry forward into the six-mission campaign.

## Documentation

- [Chapter 1 controls, physics and verified routes](docs/CHAPTER_ONE.md)
- [Six-level campaign and controls](docs/CAMPAIGN.md)
- [In-engine screenshots at 1280×720 and 960×540](docs/SCREENSHOTS.md)
- [Verification and known limitations](docs/VERIFICATION.md)
- [Flight physics](docs/PHYSICS.md)
- [Art direction](docs/ART_DIRECTION.md)
- [Migration inventory](docs/MIGRATION.md)
- [Asset and license credits](docs/CREDITS.md)

After the prologue, open **Chapter Map** and start **First Connection**. Hold **D** or the on-screen **Drive** button to load cargo and accelerate. Hold **S** or **Space** to brake. Hold **A** to brake and reverse from a stop. Press **E** in a marked bay to deploy the launcher or hand over a medical crate. In Level 4, the first handoff sets up a shot that powers the gate to Survey Crew. In Level 5, the garage handoff sets up the medical capsule shot. Collect survey chips for the survey star. Pull the cargo back and down, then release to launch. **V** toggles the lane overview. You can also use **← / →** to aim, **↑ / ↓** to adjust speed and tap **Space** to launch with stabilizers deployed. Each mission ends with an earned star rating, measured driving data and the successful flight trace.

The dotted guide shows the opening of the arc. In Chapter 1, **Q** extends the guide using one scan charge. Follow the recorded trail after each shot to judge your next adjustment. After a miss, the launcher automatically readies the next capsule. Choose **Retry delivery** to restock at the bay after the final capsule is spent.
