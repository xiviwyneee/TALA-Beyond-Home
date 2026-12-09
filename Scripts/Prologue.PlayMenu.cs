using Godot;

namespace TalaRover;

public partial class Prologue
{
    private enum ControlsSection { Flight, Relay, Medical, Beacon }
    private Button playMenuButton = null!;
    private Action? closeControls;

    private void AddPlayMenu(Action open)
    {
        playMenuButton = Ui.Button(page, "Menu", 1126, 26, 124, 43, open, fontSize: 17);
    }

    private void OpenPlayMenu(bool flying)
    {
        var section = flying ? ControlsSection.Flight : medicalRoute != null ? ControlsSection.Medical :
            LauncherScanAvailable ? ControlsSection.Relay : ControlsSection.Beacon;
        var actions = new List<(string Name, Action Press)>
        {
            ("Settings", () => ShowSettings(Reopen)),
            ("Controls", () => ShowControlsGuide(section, "Back to menu", Reopen)),
            ("Retry checkpoint", flying ? () => Enter(screen) : RetryDriveCheckpoint)
        };
        if (!flying)
        {
            actions.Add(("Restart mission", () => OpenMission(missionIndex, showControls: false)));
            if (parked) actions.Add(("Flight notebook", () => { CloseModal(); OpenNotebook(); }));
        }
        actions.Add(flying ? ("Return to title", () => Enter(Screen.Title)) : ("Chapter Map", () => Enter(Screen.Map)));

        var menu = OpenModal(324, 163 + 48 * actions.Count, new(926, 82), .47f);
        Ui.Text(menu, flying ? "Flight paused" : "Mission paused", 20, 12, 284, 38, 26);
        Ui.Button(menu, flying ? "Resume flight" : "Resume", 20, 62, 284, 42,
            flying ? ContinueFlight : ResumeMission, true).GrabFocus();
        var physics = Ui.Button(menu, PhysicsCaption(), 20, 115, 284, 39, null, fontSize: 17);
        physics.Pressed += () =>
        {
            if (flying) ToggleOverlay();
            else ToggleChapterPhysics();
            physics.Text = PhysicsCaption();
        };
        for (int i = 0; i < actions.Count; i++)
            Ui.Button(menu, actions[i].Name, 20, 163 + 48 * i, 284, 39, actions[i].Press, fontSize: 17);

        string PhysicsCaption() => $"Physics overlay · {((flying ? overlay : showChapterPhysics) ? "On" : "Off")}";

        void Reopen()
        {
            CloseModal();
            if (flying) Pause();
            else PauseMission();
        }
    }

    private void ShowControlsGuide(ControlsSection section, string action, Action next, bool beforePlay = false)
    {
        var returnFocus = modal == null ? GetViewport().GuiGetFocusOwner() : null;
        ClearInput();
        var guide = OpenModal(1280, 720, shade: 1);
        var surround = new Color("21182f");
        guide.AddThemeStyleboxOverride("panel", Ui.Box(surround, Colors.Transparent, 0, 0));
        closeControls = beforePlay ? Dismiss : next;
        page.Hide();

        var banner = Ui.Place(guide, new Control
        {
            MouseFilter = MouseFilterEnum.Ignore,
            TextureFilter = TextureFilterEnum.Nearest
        }, 0, 0, 1280, 197);
        var stars = Art.Load("hiraya-colony");
        var wordmark = Art.Load("tala-pixel-logo");
        banner.Draw += () =>
        {
            // Sample only open sky from the title artwork, above the mountains and between Earth and the dish.
            banner.DrawTextureRectRegion(stars, new(0, 0, 1280, 197), new(430, 0, 760, 117), new Color("9a8eb7"));
            var clear = new Color(surround, 0);
            banner.DrawPolygon(new Vector2[] { new(0, 110), new(1280, 110), new(1280, 197), new(0, 197) },
                new[] { clear, clear, surround, surround });
            banner.DrawTextureRect(wordmark, new(930, 32, 278, 105), false);
        };

        var heading = Ui.Deck(guide, 48, 46, 552, 82, Ui.Orange);
        string title = section switch
        {
            ControlsSection.Flight => "Flight controls",
            ControlsSection.Relay or ControlsSection.Beacon => "Rover and launcher controls",
            _ => "Medical delivery controls"
        };
        Ui.Text(heading, title, 24, 7, 504, 66, 35);
        Ui.Deck(guide, 48, 155, 1184, 515, Ui.Mint);
        Ui.Rule(guide, 640, 190, 1, 330, Ui.Line);
        if (section == ControlsSection.Flight)
        {
            Column(72, "Launch",
                ("Space / W / ↑", "Hold for thrust. Release to coast."),
                ("Mouse", "Hold the Thrust button to fire the engine."));
            Column(665, "Descent",
                ("Tap thrust", "Use short bursts to slow down."),
                ("Touchdown", "Aim for 5 m/s down or less."));
        }
        else
        {
            bool launcher = section is ControlsSection.Relay or ControlsSection.Beacon;
            Column(72, "Rover",
                ("D", "Hold to load cargo and accelerate."),
                ("S / Space", "Hold to brake."),
                ("A", "Hold to brake, then reverse."),
                ("← / →", "Raise or lower the nose while airborne."),
                ("E", launcher ? "Load cargo, deploy, or return to driving." : "Load supplies or hand over a crate."));
            if (launcher)
                Column(665, "Launcher",
                    ("Mouse drag", "Pull the capsule back and down. Release to launch."),
                    ("← / →   ↑ / ↓", "Adjust the angle and speed."),
                    ("Space", "Launch while parked."),
                    section == ControlsSection.Relay ? ("Q / V", "Extend the guide or switch views.") : ("V", "Switch delivery views."));
            else
                Column(665, "Handoffs",
                    ("E / Handoff", "Stop inside the marked bay to hand over a crate."),
                    ("← / →   ↑ / ↓", "Adjust launch angle and speed."),
                    ("Space / Drag", "Launch with Space or pull the capsule back and release."),
                    ("V", "Switch delivery views."));
        }

        Ui.Rule(guide, 72, 555, 1136, 1, Ui.Line);
        Shortcut("Esc", "Menu", 72);
        Shortcut("R", "Retry checkpoint", 226);
        Shortcut("H", "Physics overlay", 442);
        if (beforePlay) Ui.Button(guide, "Back", 868, 597, 117, 48, Dismiss);
        Ui.Button(guide, action, 1001, 597, 207, 48, next, true).GrabFocus();

        void Dismiss()
        {
            CloseModal();
            if (GodotObject.IsInstanceValid(returnFocus)) returnFocus!.GrabFocus();
        }

        void Column(float x, string title, params (string Key, string Detail)[] rows)
        {
            Ui.Text(guide, title, x, 189, 527, 43, 26, Ui.Mint);
            for (int i = 0; i < rows.Length; i++)
            {
                var (key, detail) = rows[i];
                float y = 250 + (rows.Length > 4 ? 58 : 64) * i;
                KeyTag(key, x, y + 7, 124);
                Ui.Text(guide, detail, x + 143, y, 386, 51, 18, Ui.Ivory, true);
            }
        }

        void Shortcut(string key, string detail, float x)
        {
            KeyTag(key, x, 603, 53);
            Ui.Text(guide, detail, x + 65, 603, 145, 36, 17, Ui.Lavender);
        }

        void KeyTag(string key, float x, float y, float width)
        {
            var box = Ui.Panel(guide, x, y, width, 36, new Color("30263e"));
            Ui.Rule(box, 4, 4, width - 8, 1, new Color("645071"));
            Ui.Text(box, key, 0, 0, width, 36, 15).HorizontalAlignment = HorizontalAlignment.Center;
        }
    }
}
