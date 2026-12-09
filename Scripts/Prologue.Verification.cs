using Godot;

namespace TalaRover;

public partial class Prologue
{
    private const double Tick = 1.0 / 120;
    private bool scriptedRun;
    private string? captureDirectory;
    private int checkedScreens;

    private async Task Verify()
    {
        try
        {
            captureDirectory = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith("--captures="))?[11..];
            if (captureDirectory != null) Directory.CreateDirectory(captureDirectory);
            var titleAudio = audio?.GetNodeOrNull<AudioStreamPlayer>("TitleEffects");
            bool checkAudio = DisplayServer.GetName() != "headless";
            if (checkAudio)
                Check(titleAudio is { Playing: true, Stream.ResourceName: "Title arrival" },
                    "title audio: opening plays the arrival cue");
            await Frames(5);
            Check(screen == Screen.Title && FindButton("Continue").Disabled, "title: new profile disables Continue");
            Check(Mathf.IsEqualApprox(FindButton("Settings").GetGlobalRect().Position.Y,
                FindButton("Credits").GetGlobalRect().Position.Y),
                "title: auxiliary actions share one compact row");
            Check(ProjectSettings.GetSetting("application/config/name").AsString() == "TALA: Beyond Home" &&
                Descendants(page).OfType<Label>().Any(label => label.Text == "By Group 7"),
                "the window and title screen show the new branding");
            Check(Mathf.IsEqualApprox(StoryStage.ActorHeight(Crew.Sinag, 200), 110) &&
                StoryStage.ActorHeight(Crew.Engineer, 200) > StoryStage.ActorHeight(Crew.Tala, 200),
                "shared cast scale keeps Sinag at 55% of Tala's height");
            await Frame("01-title");
            KeyPress(Key.Down);
            Check(FindButton("Settings").HasFocus(), "title: Down skips a disabled Continue");
            if (checkAudio)
                Check(titleAudio?.Stream?.ResourceName == "Title navigation", "title audio: keyboard movement plays navigation");
            KeyPress(Key.Right);
            Check(FindButton("Credits").HasFocus(), "title: Right moves between utility actions");
            KeyPress(Key.Left);
            KeyPress(Key.Up);
            Check(FindButton("New Game").HasFocus(), "title: Up returns to the available main action");
            if (checkAudio)
            {
                titleAudio!.Stop();
                MovePointerTo("Continue");
                Check(!titleAudio.Playing, "title audio: disabled Continue stays quiet");
                MovePointerTo("Credits");
                Check(titleAudio is { Playing: true, Stream.ResourceName: "Title navigation" },
                    "title audio: pointer hover plays navigation");
            }
            await Click("Credits");
            if (checkAudio)
                Check(titleAudio?.Stream?.ResourceName == "Title confirmation", "title audio: clicking plays confirmation");
            CheckCredits(modal!);
            await Frame("02b-title-credits");
            await Click("Back to Title");

            await Click("Settings");
            await Frame("02-settings");
            var slider = Descendants(modal!).OfType<HSlider>().First();
            slider.GrabFocus();
            KeyPress(Key.Right);
            await Frames(2);
            Check(slider.Value > .48, "settings: keyboard moves music volume");
            var effectsSlider = Descendants(modal!).OfType<HSlider>().Skip(1).First();
            double effectsVolume = effectsSlider.Value;
            if (checkAudio) effectsSlider.Value = 0;
            await Click("Reduced shake");
            await Click("Reduced motion");
            await Click("Apply");
            Check(store.LoadSettings() is { ReducedShake: true, ReducedMotion: true, Music: > .48f },
                "settings: applied values persist");
            Check(ProjectSettings.GlobalizePath("user://").Contains("TALA Rover Edition"), "the new title opens the existing save directory");
            if (checkAudio)
            {
                KeyPress(Key.Down);
                Check(titleAudio is { Playing: false, VolumeDb: <= -80 },
                    "title audio: muted effects stop playback and stay quiet during navigation");
            }
            await Click("Settings");
            if (checkAudio) Descendants(modal!).OfType<HSlider>().Skip(1).First().Value = effectsVolume;
            await Click("Reduced motion");
            await Click("Apply");
            Check(!settings.ReducedMotion, "motion can be restored for the parked demonstration");

            // Space confirms the focused New Game button when pressed and released.
            KeyPress(Key.Space);
            await Frames(2);
            Check(screen == Screen.Story && modal == null, "New Game opens the prologue directly");
            Check(screen == Screen.Story && beat == 0, "keyboard opens story");
            if (checkAudio)
                Check(titleAudio is { Stream.ResourceName: "Title confirmation", VolumeDb: > -80 },
                    "title audio: keyboard confirmation follows the restored effects volume");
            Check(Descendants(page).OfType<Label>().Any(label =>
                label.Name == "SpeakerName" && label.Text == "HIRAYA RADIO"),
                "the opening distress call identifies the radio operator shown in the control room");
            CheckSpeaker(Crew.RadioOperator, "HIRAYA RADIO");
            await Frame("03-story-hiraya");
            await CaptureStoryMotion();
            await Click("Continue");
            CheckSpeaker(Crew.Engineer, "HIRAYA HEAD ENGINEER");
            double openingAge = stage.Age;
            stage.Age = .5;
            Check(stage.RadioReach is > 0 and < 1 && !stage.RadioTransmitting, "the engineer reaches before the radio transmits");
            stage.Age = 1.2;
            Check(Mathf.IsEqualApprox(stage.RadioReach, 1) && stage.RadioTransmitting, "the engineer holds the transmit switch");
            stage.ReducedMotion = true;
            Check(stage.RadioReach == 0 && stage.RadioTransmitting, "reduced motion keeps a still pose and readable radio signal");
            stage.ReducedMotion = false;
            stage.Age = 3.1;
            Check(stage.RadioReach == 0 && !stage.RadioTransmitting, "the hand settles and the radio returns to standby");
            stage.Age = openingAge;
            await Frame("03b-story-engineer");
            await CaptureGesture("03c-story-engineer-transmitting", 1.04);
            await CaptureStoryMotion();
            await Click("Continue");
            CheckSpeaker(Crew.Tala, "TALA");
            await Frame("04-story-earth");
            await CaptureStoryMotion();
            await Click("Continue");
            Check(beat == 3, "all four opening story beats");
            CheckSpeaker(Crew.Sinag, "SINAG");
            await Frame("04b-story-sinag");
            await CaptureGesture("04c-story-sinag-scanning", .92);
            await CaptureStoryMotion();
            await Click("Continue");
            Check(screen == Screen.Story && store.LoadProgress() == null, "flight controls come after the prologue dialogue and before launch");
            CheckControlsGuide("Flight controls", "Launch", "Descent");
            await Frame("05a-flight-controls");
            KeyPress(Key.Escape);
            await Frames(3);
            Check(screen == Screen.Story && beat == 3 && page.Visible && modal == null && store.LoadProgress() == null,
                "back returns to the last story beat without starting flight");
            await Click("Continue");
            SetKey(Key.W, true);
            await Click("Start flight");
            await Frames(5);
            Check(OnPad() && store.LoadProgress() is { StoryViewed: true }, "watch starts at rest and records story");
            Check(modal == null && instruction.Text == "" && !inputArmed, "holding a flight key through the guide cannot start the engine");
            SetKey(Key.W, false);
            Check(flightView.RocketTop is >= 180 and <= 215, "the launch rocket reaches the upper service tower");
            Check(Mathf.IsEqualApprox(flightView.RocketX, 640), "the Earth pad and rocket open at the center of the viewport");
            await Frame("05-launch");
            await Click("Menu");
            await Click("Controls");
            CheckControlsGuide("Flight controls", "Launch", "Descent");
            SetKey(Key.W, true);
            await Frames(6);
            Check(OnPad(), "flight input stays frozen while the guide is open");
            SetKey(Key.W, false);
            await Click("Back to menu");
            await Click("Physics overlay · Off");
            await Click("Resume flight");
            Check(flightView.Overlay && flight.Support == 9.81 && flight.Vertical == 0, "overlay: support balances Earth gravity");
            await Frame("06-launch-overlay");

            SetKey(Key.W, true);
            await Until(() => flight.Engine && flight.Height > 0, 1);
            SetKey(Key.Space, true);
            await Frames(3);
            SetKey(Key.W, false);
            await Frames(3);
            Check(flight.Engine, "releasing one thrust key preserves another");
            Pointer(FindButton("Thrust").GetGlobalRect().GetCenter(), true);
            await Frames(3);
            SetKey(Key.Space, false);
            await Frames(3);
            Check(flight.Engine, "pointer independently holds thrust");
            Pointer(new(660, 375), false);
            await Frames(3);
            Check(!flight.Engine, "release outside thrust control cuts engine");

            SetKey(Key.W, true);
            await Until(() => flight.Engine, 1);
            KeyPress(Key.Escape);
            await Frames(3);
            double pausedHeight = flight.Height;
            await Frames(14);
            Check(modal != null && !flight.Engine && flight.Height == pausedHeight, "pause freezes fixed-step flight");
            await Frame("07-pause");
            await Click("Resume flight");
            await Frames(6);
            Check(!flight.Engine, "held thrust cannot carry through resume");
            SetKey(Key.W, false);
            await Frames(3);
            SetKey(Key.W, true);
            await Until(() => flight.Engine, 1);
            FocusLost();
            Check(modal != null && !flight.Engine, "focus loss pauses and clears thrust");
            SetKey(Key.W, false);
            await Click("Resume flight");
            KeyPress(Key.R);
            Check(OnPad(), "Earth retry restores pad conditions");

            await FlyEarth(true);
            Check(!Descendants(page).OfType<Button>().Any(), "transfer begins with no watch or skip controls");
            Check(transferView.InUpperAscent && Mathf.IsEqualApprox(transferView.AscentStartTop, departureRocketTop),
                "the cinematic starts from the playable rocket framing");
            await Until(() => age >= 1.18, 2);
            await Frame("09a-upper-ascent");
            await Until(() => age >= TransferView.AscentDuration + .45, 3);
            Check(!transferView.InUpperAscent && !transferView.InCockpit, "ascent continues into the exterior departure");
            await Frame("09-transfer");
            SetKey(Key.W, true);
            await Until(() => age >= TransferView.AscentDuration + 2.10, 3);
            Check(transferView.InCockpitTransit && cockpitReadout.Visible && cockpitStatus.Text == "LEAVING EARTH",
                "the Earth-to-Moon flight is already seen from the captain’s seat");
            var departingEarth = transferView.EarthThroughGlass;
            var distantMoon = transferView.MoonThroughGlass;
            await Frame("09e-captain-pov");
            await Until(() => age >= TransferView.AscentDuration + 6.85, 6);
            Check(transferView.InCockpitTransit && cockpitReadout.Visible && cockpitStatus.Text == "MOON AHEAD" &&
                transferView.EarthThroughGlass.Center.X + transferView.EarthThroughGlass.Radius < 0 &&
                transferView.EarthThroughGlass.Radius < departingEarth.Radius &&
                transferView.MoonThroughGlass.Radius > distantMoon.Radius + 100 &&
                transferView.MoonThroughGlass.Center.X < distantMoon.Center.X,
                "Earth recedes and the Moon approaches through the same windshield");
            await Frame("09b-lunar-transit");
            await Until(() => screen != Screen.Transfer || age >= TransferView.AscentDuration + 9.2, 3);
            Check(screen == Screen.Transfer && transferView.InCockpit && !transferView.InCockpitTransit &&
                cockpitReadout.Visible && cockpitStatus.Text == "PAD IN SIGHT",
                "the captain’s view continues from space to the Hiraya approach");
            await Frame("09c-hiraya-approach");
            await Until(() => age >= TransferView.Duration - .06, 3);
            Check(!transferView.InCockpit && !cockpitReadout.Visible && transferView.Darkness == 0,
                "the cockpit clears for the playable exterior view");
            await Until(() => screen == Screen.Lunar, 3);
            await Frames(6);
            Check(screen == Screen.Lunar && !flight.Engine && store.LoadProgress() is { Checkpoint: Checkpoint.Lunar },
                "automatic transfer reaches lunar checkpoint with held thrust blocked");
            SetKey(Key.W, false);
            KeyPress(Key.R);
            var lunarEntry = FlightState();
            KeyPress(Key.Escape);
            await Click("Return to title");
            await Click("Continue");
            Check(screen == Screen.Lunar && flight.AtMoon && !flight.Engine, "Continue restores lunar approach with safe input");
            KeyPress(Key.R);
            await Frames(10);
            Check(flightSpeaker == Crew.Sinag && flightPortrait.Visible, "lunar approach radio shows Sinag");
            Check(flightView.RocketTop is >= 43 and <= 75, "the larger shuttle fits above the lunar landing pad");
            await Frame("10-lunar-approach");
            await Until(() => flight.Phase == FlightPhase.Failed, 12);
            Check(flight.Outcome == LandingOutcome.Hard &&
                Math.Abs(flight.TouchVertical + Math.Sqrt(9 + 2 * 1.62 * 40)) < .00001,
                "hard landing records actual pre-contact velocity");
            await Frame("11-hard-landing");
            KeyPress(Key.R);
            Check(screen == Screen.Lunar && FlightState() == lunarEntry, "R retries lunar approach directly");

            await Until(() => inputArmed, 1);
            bool pointerDown = false;
            Vector2 thrust = FindButton("Thrust").GetGlobalRect().GetCenter();
            for (int i = 0; i < 3900 && screen == Screen.Lunar; i++)
            {
                bool brake = flight.Vertical < -3.8;
                if (brake != pointerDown)
                {
                    Pointer(thrust, brake);
                    pointerDown = brake;
                }
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            }
            if (pointerDown) Pointer(new(660, 375), false);
            Check(screen == Screen.Delivery && flight.Outcome == LandingOutcome.Safe &&
                flight.TouchVertical is < 0 and >= -5 && Math.Abs(flight.TouchHorizontal) <= 3 &&
                flight.Height == 0 && flight.Vertical == 0 && !flight.Engine, "mouse thrust achieves actual safe landing");
            GD.Print($"MEASUREMENT touchdown {-flight.TouchVertical:F3} m/s down, {Math.Abs(flight.TouchHorizontal):F3} m/s lateral");
            CheckSpeaker(Crew.Tala, "TALA");
            await Frame("12-delivery");
            await Click("Continue");
            CheckSpeaker(Crew.Engineer, "HIRAYA HEAD ENGINEER");
            await Click("Continue");
            CheckSpeaker(Crew.Engineer, "HIRAYA HEAD ENGINEER");
            var mapLabels = Descendants(page).OfType<Label>().Where(label => label.IsVisibleInTree())
                .Select(label => label.Text).ToHashSet();
            Check(Descendants(page).OfType<HirayaOutpostMap>().SingleOrDefault() is { } outpostMap && outpostMap.IsVisibleInTree() &&
                new[] { "Hiraya Base", "Ridge Clinic", "Field Aid Station", "Repair Yard", "Bridge out" }.All(mapLabels.Contains),
                "the transport report identifies the outposts and the damaged crossing");
            await Frame("13-routes");
            await Click("See the rover");
            CheckSpeaker(Crew.Engineer, "HIRAYA HEAD ENGINEER");
            await Frame("14-rover");
            await Click("Continue");
            CheckSpeaker(Crew.Sinag, "SINAG");
            await Until(() => age > 2.5, 3);
            await Frame("15-rover-deployed");
            await Click("Continue");
            CheckSpeaker(Crew.Tala, "TALA");
            var beforeComplete = store.LoadProgress();
            await Click("Finish prologue");
            Check(screen == Screen.Complete && beforeComplete is { Checkpoint: Checkpoint.Lunar } &&
                store.LoadProgress() is { ChapterOneAvailable: true, ModuleDelivered: true },
                "completion writes chapter availability once on handoff");
            await Frame("16-complete");
            await Click("Chapter Map");
            Check(screen == Screen.Map && Descendants(page).OfType<Button>().Count(button => button.Text == "Start mission" && !button.Disabled) == 1 &&
                Descendants(page).OfType<Button>().Count(button => button.Text == "Locked" && button.Disabled) == 5, "map opens the first relay mission");
            await Frame("17-chapter-map");
            await Click("Back to prologue");
            await Click("Replay Prologue");
            await Click("Skip Story");
            CheckControlsGuide("Flight controls", "Launch", "Descent");
            await Click("Start flight");
            await Frames(3);
            Check(OnPad() && modal == null && store.LoadProgress() is { Checkpoint: Checkpoint.Complete, StoryViewed: true },
                "replay and story skip start at rest while preserving completed progress");
            settings = settings with { ReducedMotion = true };
            await FlyEarth(false);
            settings = settings with { ReducedMotion = false };
            var distantMoonWithReducedMotion = transferView.MoonThroughGlass;
            await Until(() => age >= TransferView.AscentDuration + 3.4, 6);
            Check(transferView.InCockpitTransit && transferView.CockpitStarDrift == Vector2.Zero &&
                transferView.MoonThroughGlass.Radius > distantMoonWithReducedMotion.Radius,
                "reduced motion keeps the starfield still while the Moon approaches");
            await Frame("09d-transfer-reduced-motion");
            await Until(() => screen == Screen.Lunar, 13);
            Check(FlightState() == lunarEntry, "replayed transfer reaches the same lunar entry state");
            await Until(() => inputArmed, 1);
            SetKey(Key.W, true);
            await Until(() => flight.Height > 93, 10);
            Check(flight.Engine && flight.Vertical > 0 && flightView.RocketTop > 40,
                "lunar camera keeps the rocket visible during a sustained climb near the upper boundary");
            await Frame("10b-lunar-climb");
            SetKey(Key.W, false);
            KeyPress(Key.Escape);
            await Click("Return to title");
            Check(!FindButton("Continue").Disabled, "title enables Continue for valid save");
            KeyPress(Key.Down);
            Check(FindButton("Continue").HasFocus(), "title: keyboard focus reaches Continue with a save");
            await Frame("01b-title-continue");
            await Click("Continue");
            Check(screen == Screen.Complete, "Continue opens completed checkpoint");
            await Click("Return to Title");
            await Click("New Game");
            Check(modal != null && store.LoadProgress()?.Checkpoint == Checkpoint.Complete, "New Game prompts before reset");
            await Click("Keep progress");
            await Click("New Game");
            await Click("Start new game");
            await Click("Skip Story");
            await Click("Start flight");
            Check(OnPad() && store.LoadProgress() is { Checkpoint: Checkpoint.Earth, StorySkipped: true }, "confirmed reset creates new Earth checkpoint");
            KeyPress(Key.Escape);
            await Click("Return to title");
            await Click("Continue");
            Check(OnPad(), "Continue restores Earth checkpoint at rest");

            GD.Print($"VERIFICATION PASS · {checkedScreens} screen layouts checked");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError("VERIFICATION FAILED: " + error);
            GetTree().Quit(1);
        }
    }

    private async Task FlyEarth(bool capture)
    {
        await Until(() => inputArmed, 1);
        double departureHeight = flight.Height;
        SetKey(Key.Space, true);
        await Until(() => flight.ReleasePrompt, 12);
        double promptHeight = flight.Height;
        Check(departureHeight == 0 && promptHeight >= FlightLesson.PromptHeight &&
            promptHeight < FlightLesson.PromptHeight + 1 && flight.Engine && flight.Vertical > 0,
            "the higher release prompt derives from live pad ascent");
        if (capture) await Frame("08a-ascent-prompt");
        await Frames(4);
        Check(flight.Height > promptHeight && flight.Engine, "prompt leaves trajectory and throttle active");
        SetKey(Key.Space, false);
        await Until(() => flight.ObservingCoast, 1);
        double releaseHeight = flight.Height, releaseSpeed = flight.Vertical;
        await Until(() => flight.CoastSeconds > .20, 1);
        Check(flight.Height > releaseHeight && flight.Vertical < releaseSpeed && !flight.Engine &&
            FlightView.VelocityVector(flight).Y < 0, "coast rises and slows with velocity arrow up and thrust off");
        if (capture)
        {
            await Frame("08-coast");
            SetKey(Key.Space, true);
            await Until(() => flight.Engine, 1);
            Check(flight.CoastSeconds == 0, "refiring resets the continuous coast");
            SetKey(Key.Space, false);
            await Until(() => flight.ObservingCoast, 1);
            await Until(() => flight.CoastSeconds > 1.8, 2);
            Check(flight.Height > releaseHeight + 45 && Mathf.IsEqualApprox(flightView.RocketX, 640) && flightView.RocketTop > 60,
                "the rocket remains centered and clear of the top edge during the coast");
            await Frame("08b-high-coast");
        }
        await Until(() => screen == Screen.Transfer, 3);
        Check(flight.Vertical > 0 && flight.Height > FlightLesson.PromptHeight + 50,
            "the rocket is still climbing as the later ascent begins");
        GD.Print($"MEASUREMENT prompt {promptHeight:F3} m, coast {flight.CoastSeconds:F3} s, handoff {flight.Height:F3} m");
    }

    private (double Height, double Vertical, double Offset, double Horizontal, bool Engine) FlightState() =>
        (flight.Height, flight.Vertical, flight.X, flight.Horizontal, flight.Engine);

    private bool OnPad() => screen == Screen.Earth && flight.Phase == FlightPhase.Pad &&
        flight.Height == 0 && flight.Vertical == 0 && !flight.Engine;

    private static IEnumerable<Node> Descendants(Node root)
    {
        foreach (Node child in root.GetChildren())
        {
            yield return child;
            foreach (Node node in Descendants(child)) yield return node;
        }
    }

    private BaseButton FindButton(string text) =>
        Descendants(modal ?? page).OfType<BaseButton>().FirstOrDefault(button =>
            button is Button named && named.Text == text) ??
        throw new InvalidOperationException($"Missing button '{text}' on {screen}.");

    private async Task Click(string text)
    {
        await Frames(3);
        Vector2 point = FindButton(text).GetGlobalRect().GetCenter();
        Pointer(point, true);
        Pointer(point, false);
        await Frames(2);
    }

    private void MovePointerTo(string text)
    {
        Vector2 point = FindButton(text).GetGlobalRect().GetCenter();
        GetViewport().PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);
    }

    private void Pointer(Vector2 point, bool pressed)
    {
        GetViewport().PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);
        GetViewport().PushInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Position = point, GlobalPosition = point, Pressed = pressed
        }, true);
    }

    private static void SetKey(Key key, bool pressed)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
        Input.FlushBufferedEvents();
    }

    private static void KeyPress(Key key)
    {
        SetKey(key, true);
        SetKey(key, false);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task Until(Func<bool> condition, double seconds)
    {
        for (int i = 0; i < seconds / Tick && !condition(); i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        if (!condition()) throw new InvalidOperationException(
            $"Timed out on {screen}/{flight.Phase} at {flight.Height:F2} m, {flight.Vertical:F2} m/s.");
    }

    private void CheckSpeaker(Crew expected, string displayName)
    {
        var portrait = Descendants(page).OfType<TextureRect>().SingleOrDefault(node => node.Name == "SpeakerPortrait");
        var speaker = Descendants(page).OfType<Label>().SingleOrDefault(node => node.Name == "SpeakerName");
        using var expectedPortrait = StoryStage.Portrait(expected);
        if (expected == Crew.Engineer)
            Check(expectedPortrait.Atlas.GetInstanceId() == EngineerArt.Sprite.GetInstanceId() &&
                expectedPortrait.Region.Size.Y < expectedPortrait.Atlas.GetHeight(),
                "engineer portrait crops the full suit sprite");
        if (expected == Crew.Coordinator)
            Check(expectedPortrait.Atlas.ResourcePath.EndsWith("/medical-coordinator-suit.png", StringComparison.Ordinal) &&
                expectedPortrait.Region.Size.Y < expectedPortrait.Atlas.GetHeight() && portrait?.FlipH == true,
                "the coordinator's portrait crops the same suit and faces the same way as her scene sprite");
        Check(portrait?.Texture is AtlasTexture atlas && atlas.Region == expectedPortrait.Region &&
            atlas.Atlas.GetInstanceId() == expectedPortrait.Atlas.GetInstanceId() &&
            speaker?.Text == displayName && stage.Speaker == expected,
            $"{screen} beat {beat + 1}: scene, portrait and subtitle identify {displayName}");
    }

    private static void CheckCredits(Control root)
    {
        string[] labels = Descendants(root).OfType<Label>().Select(label => label.Text).ToArray();
        Check(new[] { "TALA: Beyond Home", "By Group 7", "Berganio", "Calzado", "Cortez", "Pacon", "Silveron" }
            .All(labels.Contains), "credits identify TALA: Beyond Home and all five Group 7 members");
        Check(labels.Any(text => text.Contains("C#") && text.Contains("Godot Engine")) &&
            labels.All(text => !text.Contains("Codex", StringComparison.OrdinalIgnoreCase) &&
                !text.Contains("Rover Edition", StringComparison.OrdinalIgnoreCase)),
            "credits show the language and engine under the new branding");
    }

    private void CheckControlsGuide(string title, params string[] sections)
    {
        Check(modal is ColorRect { Color.A: 1 } && !page.Visible && closeControls != null,
            "the controls guide covers the whole screen and hides the game scene");
        string[] labels = Descendants(modal!).OfType<Label>().Select(label => label.Text).ToArray();
        string[] sectionLabels = ["Launch", "Descent", "Rover", "Launcher", "Handoffs"];
        Check(labels.Contains(title) && labels.Intersect(sectionLabels).ToHashSet().SetEquals(sections) &&
            !Descendants(modal!).OfType<TextureRect>().Any(), $"{title} shows the relevant inputs without scene art");
        if (sections.Contains("Rover"))
            Check(labels.Contains("D") && labels.Contains("S / Space") && labels.Contains("A"),
                $"{title} lists acceleration, braking and reverse");
    }

    private async Task Frame(string name)
    {
        await Frames(2);
        var visible = GetViewport().GetVisibleRect().Grow(1);
        var buttons = Descendants(modal ?? page).OfType<BaseButton>().Where(button => button.IsVisibleInTree()).ToArray();
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            var rect = button.GetGlobalRect();
            if (!visible.Encloses(rect))
                throw new InvalidOperationException($"A button is clipped in {name}: {button} {rect}");
            for (int j = i + 1; j < buttons.Length; j++)
                if (button.GetParent() == buttons[j].GetParent() && rect.Intersects(buttons[j].GetGlobalRect()))
                    throw new InvalidOperationException($"Buttons overlap in {name}: {button} and {buttons[j]}");
        }
        foreach (var label in Descendants(modal ?? page).OfType<Label>().Where(label => label.AutowrapMode != TextServer.AutowrapMode.Off))
        {
            var bounds = label.GetGlobalRect();
            if (!visible.Encloses(bounds) || label.GetVisibleLineCount() != label.GetLineCount() ||
                label.GetVisibleLineCount() == 0)
                throw new InvalidOperationException($"Wrapped text leaves its viewport in {name}: {bounds}.");
        }
        checkedScreens++;
        if (captureDirectory == null) return;
        RenderingServer.ForceDraw(false);
        using var pixels = GetViewport().GetTexture().GetImage();
        string path = System.IO.Path.Combine(captureDirectory, $"{name}-{pixels.GetWidth()}x{pixels.GetHeight()}.png");
        if (pixels.SavePng(path) != Error.Ok) throw new InvalidOperationException("Screenshot write failed: " + path);
    }

    private async Task CaptureGesture(string name, double seconds)
    {
        if (captureDirectory == null || !OS.GetCmdlineUserArgs().Contains("--gesture-stills")) return;
        await Until(() => age >= seconds, seconds + .1);
        await Frame(name);
    }

    private async Task CaptureStoryMotion()
    {
        if (captureDirectory == null || !OS.GetCmdlineUserArgs().Contains("--story-motion")) return;
        string directory = System.IO.Path.Combine(captureDirectory, "motion");
        Directory.CreateDirectory(directory);
        double start = age;
        for (int i = 0; i < 42; i++)
        {
            await Until(() => age >= start + i / 12.0, .3);
            await Frames(1);
            RenderingServer.ForceDraw(false);
            using var pixels = GetViewport().GetTexture().GetImage();
            pixels.Resize(640, 360, Image.Interpolation.Lanczos);
            if (pixels.SavePng(System.IO.Path.Combine(directory, $"{beat:D2}-{i:D2}.png")) != Error.Ok)
                throw new InvalidOperationException("Could not save the opening animation preview.");
        }
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        GD.Print("PASS " + description);
    }
}
