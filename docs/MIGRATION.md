# Migration inventory

The project borrows finished TALA art and a small amount of flight and persistence logic. All runtime resources resolve inside this edition. Paths below are relative to their respective projects.

| Original | Standalone project | Treatment and dependency |
| --- | --- | --- |
| `Assets/LevelOne/earth-pad.png` | `Assets/Art/earth-pad.png` | Copied losslessly. Earth launch scenery driven by the vertical camera. |
| `Assets/LevelOne/hiraya-pad.png` | `Assets/Art/hiraya-pad.png` | Copied losslessly. Separate lunar exterior for descent, delivery and the rover apron. |
| `Assets/LevelOne/transfer.png` | `Assets/Art/transfer.png` | Copied losslessly. The route, rocket and labels are drawn by this edition. |
| `Assets/Opening/Art/hiraya-colony.png` | `Assets/Art/hiraya-colony.png` | Copied losslessly. Title landscape beneath live art and controls. |
| `Assets/Opening/Art/hiraya-damaged.png` | `Assets/Art/hiraya-damaged.png` | Copied losslessly. The opening begins with a lunar distress call. |
| `Assets/Opening/Art/training-bay.png` | `Assets/Art/training-bay.png` | Copied losslessly for the Earth response and preparation. Live crew and the module are staged in the bay. |
| `Assets/FirstConnection/relay-valley.png` | `Assets/Art/relay-valley.png` | Copied losslessly. Reframed as the midground and skyline for the service apron. |
| `Assets/Opening/Art/tala-pixel-logo.png` | `Assets/Art/tala-pixel-logo.png` | Copied losslessly. Title wordmark with native controls below. |
| `Assets/Opening/Art/rescue-shuttle.png`, `shuttle-sprite.tres` | `Assets/Art/rescue-shuttle.png`, `Scripts/FlightView.cs` | Copied the texture and reused the original atlas crop in C#. The same silhouette serves Earth, transfer and the Moon. |
| `Assets/FirstConnection/chapter-crew.png`, `Scripts/Campaign/ConnectionSprites.cs` | `Assets/Art/chapter-crew.png`, `Scripts/StoryStage.cs` | Copied the atlas for Tala and Sinag. Shared scale and facing in each scene keep the cast consistent. |
| Engineer’s and Tala’s crew-atlas sprites | `Assets/Art/chapter-crew.png`, `Assets/Art/engineer-helmet.png`, `Assets/Art/engineer-visor-mask.png`, `Scripts/EngineerArt.cs`, `Tools/draw_engineer.py` | Matched the reference by fitting the engineer’s original face and helmet to Tala’s suit artwork. The in-game body and portrait share the composed texture. |
| `Assets/FirstConnection/cargo-equipment.png` | `Assets/Art/cargo-equipment.png` | Copied the atlas for the module, storage cases and independently animated launcher mount and barrel. |
| `Assets/MedicalLifeline/medical-rover.png` | `Assets/Art/hiraya-rover.png`, `Tools/draw_rover.py` | Replaced the earlier truck assembly with a pixel-drawn rover using an integrated cabin, strapped cargo, suspension and nine deployment frames. |
| `Assets/Opening/icon.svg` | `Assets/tala-icon.svg` | Copied the established shuttle icon for the game window. |
| `Assets/ChapterMap/hiraya-terrain.png` | `Assets/Art/hiraya-terrain.png` | Copied map scenery used in the transport survey and campaign map. |
| `Scripts/FlightMath.cs`, `Scripts/LevelOne/FlightLesson.cs` | `Scripts/Model/FlightMath.cs`, `FlightLesson.cs` | Adapted exact constant-acceleration stepping, pad support, bounded alignment and contact-time landing. Removes legacy campaign modes. |
| `Scripts/Opening/EarthLaunch.cs` | `Scripts/Prologue.cs`, `Prologue.Flight.cs` | Adapted fresh-input arming, independent physical bindings, global pointer release, pause and retry. |
| `Scripts/Opening/PrologueSave.cs`, `OpeningSettings.cs` | `Scripts/Model/ProfileStore.cs` | Adapted version validation and same-directory temp-file replacement. Uses a new save path and a smaller checkpoint schema. |
| `Scripts/Opening/OpeningAudio.cs` | `Scripts/MissionAudio.cs` | Adapted the local PCM synthesis approach. This edition supplies its own ambient loop, interface cue, Earth motor and lunar cockpit feedback. |
| `Scripts/Opening/OpeningUi*.cs`, Godot fallback font | `Scripts/Ui.cs`, `Prologue.Screens.cs` | Replaced layouts with compact Controls. Keeps the bundled typeface, keyboard focus and dialogue portraits. |
| `Scripts/Opening/PrologueChecks.cs`, `Tests/Program.cs` | `Scripts/Prologue.Verification.cs`, `Tests/Program.cs` | Adapted real Godot input injection, solver assertions and viewport capture to revised flow. |
| Portable Godot and Windows export package feeds under `tools/` | `NuGet.Config` | The source repository restores Godot and .NET packages from NuGet.org. The Godot editor and export templates are installed tools. |
| `Assets/LICENSE.txt`, `docs/GODOT_LICENSES.txt` | Same | Copied the original license notices. |

The original opening, flight, title controls, audio, save and settings code, Chapter Map campaign catalog, rover controller and tests were assessed. This edition uses a title-to-handoff narrative and a parked showcase. Existing campaign levels, debris systems, player progress, recordings and generated caches are outside the migration.

## Provenance

The original project's ImageGen art was commissioned for TALA using the project storyboards. See [asset credits](CREDITS.md) for component licenses. The supplied December 1 reference is an art direction guide and is excluded from the game resources.
