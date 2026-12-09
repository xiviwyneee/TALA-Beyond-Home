# TALA: Beyond Home

By Group 7. Berganio, Calzado, Cortez, Pacon, Silveron.

Built with C# (.NET 8) and Godot Engine 4.6.

## Asset and license credits

- **Original TALA project and user-supplied storyboard** — characters, narrative, visual direction and equipment identity.
- **OpenAI ImageGen for the original TALA project** — original raster backgrounds, logo, crew atlas, shuttle and equipment atlas. See the [migration inventory](MIGRATION.md) for files and uses. The original project dedicates these assets under [CC0 1.0](../Assets/LICENSE.txt).
- **Additional TALA assets** — pixel-drawn rover, deployment frames, engineer’s helmet and sprite composition, interface, scene composition, route graphics and synthesized audio. These assets use the same CC0 dedication.
- **Chapter 1 art** — the valley panorama, base imagery and crew carry over from the prologue. The cab uses helmet crops from the existing Tala and Sinag atlas. The Medical Coordinator portrait is a nearest-neighbor crop of the original relay and medical crew atlas. The upright rover silhouette takes cues from TALA’s medical rover. The rover, launcher rail, tyres, capsules and regolith were drawn locally with the prologue palette and composed in Godot. [Rover art source](../Tools/draw_chapter_rover.py)
- **Chapter 2 and post-credits art** — the original TALA medical basin and station atlas supply the lunar medical routes. The Mars outpost uses recolored terrain and a damaged relay built from the same TALA artwork. [Mars art source](../Tools/draw_mars_outpost.py)
- **Shuttle cockpit** — the original Hiraya landing backdrop is framed by a hand-drawn cockpit foreground on a 320 × 180 pixel grid. [Cockpit art source](../Tools/draw_transfer_cockpit.py)
- **Godot contributors** — Godot Engine, bundled default font and third-party components. See the [Godot notices](GODOT_LICENSES.txt). The NuGet packages retain their own metadata and license notices.
- **Microsoft and .NET contributors** — .NET 8 runtime and libraries. Runtime package terms are included with the local Microsoft packages and distributed runtime notices.
