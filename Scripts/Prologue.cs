using Godot;

namespace TalaRover;

internal enum Screen
{
    Title, Story, Earth, Transfer, Lunar, Delivery, Rover, Complete, Map, ChapterIntro,
    ChapterMission, ChapterResults, ChapterEnding, MedicalBriefing, CampaignFinale, CampaignCredits, MarsTeaser
}

public partial class Prologue : Control
{
    private static readonly StringName Up = new("flight_thrust"), RetryAction = new("flight_retry"),
        PauseAction = new("flight_pause"), OverlayAction = new("flight_overlay");
    private readonly FlightLesson flight = new();
    private ProfileStore store = null!;
    private Settings settings = new();
    private Control page = null!;
    private Control? modal;
    private Screen screen;
    private double age;
    private bool pointerThrust, inputArmed, overlay, replay;
    private Progress? activeProgress;
    private bool saveProblem;
    private bool IsFlight => screen is Screen.Earth or Screen.Lunar;

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        MouseFilter = MouseFilterEnum.Ignore;
        Bind(Up, Key.Space, Key.W, Key.Up);
        Bind(RetryAction, Key.R);
        Bind(PauseAction, Key.Escape);
        Bind(OverlayAction, Key.H);
        BindChapterControls();
        GetWindow().FocusExited += OnWindowFocusLost;
        GetWindow().MouseExited += CancelCargoDrag;
        string[] args = OS.GetCmdlineUserArgs();
        bool benchmark = args.Contains("--benchmark");
        bool verify = args.Contains("--verify");
        bool verifyChapter = args.Contains("--verify-chapter");
        scriptedRun = benchmark || verify || verifyChapter;
        string saveDirectory = ProjectSettings.GlobalizePath("user://");
        store = new ProfileStore(scriptedRun ? System.IO.Path.Combine(saveDirectory, "checks", Guid.NewGuid().ToString("N")) : saveDirectory);
        settings = store.LoadSettings();
        chapter = store.LoadChapter();
        audio = new MissionAudio();
        AddChild(audio);
        audio.SetVolumes(settings.Music, settings.Effects);
        if (settings.Fullscreen) DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        Enter(benchmark ? Screen.Earth : Screen.Title);
        if (!benchmark) audio.PlayTitleCue(MissionAudio.TitleCue.Arrival);
        if (benchmark) _ = Benchmark();
        if (verify) _ = Verify();
        if (verifyChapter) _ = VerifyChapter();
    }

    public override void _ExitTree()
    {
        GetWindow().FocusExited -= OnWindowFocusLost;
        GetWindow().MouseExited -= CancelCargoDrag;
    }

    private static void Bind(StringName action, params Key[] keys)
    {
        if (!InputMap.HasAction(action)) InputMap.AddAction(action);
        foreach (Key key in keys)
        {
            var binding = new InputEventKey { PhysicalKeycode = key };
            if (!InputMap.ActionHasEvent(action, binding)) InputMap.ActionAddEvent(action, binding);
        }
    }

    private void Enter(Screen next)
    {
        ClearInput();
        if (modal is not null) CloseModal();
        if (page is not null)
        {
            RemoveChild(page);
            page.QueueFree();
        }
        age = 0;
        screen = next;
        page = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        if (IsFlight)
        {
            if (screen == Screen.Earth) flight.ResetEarth();
            else flight.StartLanding();
            BuildFlight();
        }
        else if (screen == Screen.ChapterMission) BuildChapterMission();
        else BuildStoryScreen();
    }

    private void ContinueFlight()
    {
        if (modal != null) CloseModal();
        ClearInput();
        playMenuButton.GrabFocus();
    }

    private void ClearInput()
    {
        pointerThrust = inputArmed = false;
        flight.ClearThrust();
        ClearChapterInput();
        audio?.Engine(false, flight.AtMoon);
    }

    private void OnWindowFocusLost()
    {
        if (!scriptedRun) FocusLost();
    }

    private void FocusLost()
    {
        ClearInput();
        if (IsFlight && flight.IsFlying && modal == null) Pause();
        if (screen == Screen.ChapterMission && modal == null) PauseMission();
    }

    private static bool KeyboardThrust()
    {
        // Query each binding separately so one key release cannot end another key's thrust.
        foreach (var binding in InputMap.ActionGetEvents(Up))
            if (binding is InputEventKey key && Input.IsPhysicalKeyPressed(key.PhysicalKeycode)) return true;
        return false;
    }

    public override void _Input(InputEvent e)
    {
        if (closeControls is { } close)
        {
            if (e.IsActionPressed(PauseAction))
            {
                close();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (screen == Screen.ChapterMission)
        {
            if (HandleChapterInput(e)) GetViewport().SetInputAsHandled();
            return;
        }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) pointerThrust = false;
        if (e.IsActionPressed(PauseAction) && IsFlight)
        {
            if (backFromSettings is { } back) back();
            else if (modal != null && flight.Phase != FlightPhase.Failed) ContinueFlight();
            else if (modal == null && flight.Phase != FlightPhase.Failed) Pause();
            GetViewport().SetInputAsHandled();
        }
        else if (IsFlight && (modal == null || flight.Phase == FlightPhase.Failed) && e.IsActionPressed(RetryAction))
        {
            Enter(screen);
            GetViewport().SetInputAsHandled();
        }
        else if (IsFlight && modal == null && e.IsActionPressed(OverlayAction))
        {
            ToggleOverlay();
            GetViewport().SetInputAsHandled();
        }
        else if (IsFlight && modal == null && e.IsAction(Up))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (modal != null || screen == Screen.Transfer && !scriptedRun && !GetWindow().HasFocus()) return;
        age += delta;
        if (screen == Screen.ChapterMission)
        {
            StepChapterMission(delta);
            return;
        }
        if (!IsFlight)
        {
            AnimateStory();
            return;
        }
        if (!inputArmed && !KeyboardThrust() && !Input.IsMouseButtonPressed(MouseButton.Left)) inputArmed = true;
        flight.Step(delta, inputArmed && (KeyboardThrust() || pointerThrust));
        UpdateFlight(delta);
        switch (flight.Phase)
        {
            case FlightPhase.Transfer:
                departureRocketTop = flightView.RocketTop;
                Enter(Screen.Transfer);
                break;
            case FlightPhase.Failed:
                ShowFailure();
                break;
            case FlightPhase.Landed:
                beat = 0;
                audio?.PlayCue();
                Enter(Screen.Delivery);
                break;
        }
    }

    private async Task Benchmark()
    {
        await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string capture = OS.GetCmdlineUserArgs().First(arg => arg.StartsWith("--capture="))[10..];
        var pixels = GetViewport().GetTexture().GetImage();
        var result = pixels.SavePng(capture);
        GD.Print($"Benchmark {pixels.GetWidth()}×{pixels.GetHeight()} {result}.");
        GetTree().Quit(result == Error.Ok ? 0 : 1);
    }
}
