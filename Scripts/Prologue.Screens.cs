using Godot;

namespace TalaRover;

public partial class Prologue
{
    private readonly List<(Control Control, FocusModeEnum Mode)> disabledFocus = new();
    private MissionAudio? audio;
    private StoryStage stage = null!;
    private int beat;
    private float departureRocketTop;
    private TransferView transferView = null!;
    private Control transferCaption = null!;
    private Label transferHeading = null!;
    private Control cockpitReadout = null!;
    private Label cockpitHeading = null!, cockpitStatus = null!;
    private Action? backFromSettings;

    private void BuildStoryScreen()
    {
        stage = GD.Load<PackedScene>("res://Scenes/StoryStage.tscn").Instantiate<StoryStage>();
        // Packed scenes carry the CanvasItem configuration. Each screen supplies its presentation state.
        stage.View = screen;
        stage.Beat = beat;
        stage.ReducedMotion = settings.ReducedMotion;
        Ui.Place(page, stage, 0, 0, 1280, 720);

        switch (screen)
        {
            case Screen.Title: Title(); break;
            case Screen.Story: OpeningStory(); break;
            case Screen.Transfer: Transfer(); break;
            case Screen.Delivery: Delivery(); break;
            case Screen.Rover: Rover(); break;
            case Screen.Complete: Complete(); break;
            case Screen.Map: BuildCampaignMap(); break;
            case Screen.ChapterIntro: BuildBriefing(); break;
            case Screen.ChapterResults: BuildRelayResults(); break;
            case Screen.ChapterEnding: BuildChapterEnding(); break;
            case Screen.MedicalBriefing: BuildMedicalBriefing(); break;
            case Screen.CampaignFinale: BuildCampaignFinale(); break;
            case Screen.CampaignCredits: BuildCampaignCredits(); break;
            case Screen.MarsTeaser: BuildMarsTeaser(); break;
        }

        if (saveProblem)
        {
            var saveNotice = Ui.Panel(page, 802, 8, 444, 36);
            Ui.Text(saveNotice, "Progress could not be saved on this device.", 12, 3, 416, 29, 16, Ui.Orange);
        }
    }

    private void Title()
    {
        stage.UseChapterRover = true;
        var logo = new TextureRect
        {
            Texture = Art.Load("tala-pixel-logo"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        Ui.Place(page, logo, 59, 86, 431, 164);
        Ui.Rule(page, 73, 267, 24, 2, Ui.Orange);
        Ui.Text(page, "By Group 7", 108, 254, 200, 27, 16, Ui.Lavender);

        var actions = Ui.Place(page, new VBoxContainer(), 72, 326, 314, 114);
        actions.AddThemeConstantOverride("separation", 6);
        var newGame = TitleButton(actions, "New Game", StartNewGame, mainAction: true);
        var resume = TitleButton(actions, "Continue", ContinueGame, mainAction: true);
        resume.Disabled = store.LoadProgress() == null;

        Ui.Rule(page, 72, 456, 314, 1, new Color("756985a7"));
        var tools = Ui.Place(page, new HBoxContainer(), 72, 467, 314, 42);
        tools.AddThemeConstantOverride("separation", 8);
        Button[] utilities =
        [
            TitleButton(tools, "Settings", () => ShowSettings(() => Enter(Screen.Title))),
            TitleButton(tools, "Credits", Credits),
            TitleButton(tools, "Quit", () => GetTree().Quit())
        ];
        newGame.FocusNeighborBottom = newGame.GetPathTo(resume.Disabled ? utilities[0] : resume);
        resume.FocusNeighborTop = resume.GetPathTo(newGame);
        resume.FocusNeighborBottom = resume.GetPathTo(utilities[0]);
        for (int i = 0; i < utilities.Length; i++)
        {
            var button = utilities[i];
            button.FocusNeighborTop = button.GetPathTo(resume.Disabled ? newGame : resume);
            button.FocusNeighborLeft = button.GetPathTo(utilities[(i + utilities.Length - 1) % utilities.Length]);
            button.FocusNeighborRight = button.GetPathTo(utilities[(i + 1) % utilities.Length]);
        }
        newGame.GrabFocus();
        foreach (var button in utilities.Prepend(resume).Prepend(newGame))
        {
            button.FocusEntered += () =>
            {
                if (modal == null && !button.Disabled && !button.IsHovered())
                    audio?.PlayTitleCue(MissionAudio.TitleCue.Navigate);
            };
            button.MouseEntered += () =>
            {
                if (modal == null && !button.Disabled && !button.HasFocus())
                    audio?.PlayTitleCue(MissionAudio.TitleCue.Navigate);
            };
        }

        var location = Ui.Text(page, "HIRAYA OUTPOST · THE MOON", 832, 661, 386, 28, 14, Ui.Lavender);
        location.HorizontalAlignment = HorizontalAlignment.Right;
    }

    private Button TitleButton(Control parent, string text, Action action, bool mainAction = false)
    {
        float height = mainAction ? 54 : 42;
        var button = Ui.Button(parent, text, 0, 0, 96, height, () =>
        {
            audio?.PlayTitleCue(MissionAudio.TitleCue.Confirm);
            action();
        }, fontSize: mainAction ? 23 : 17);
        button.CustomMinimumSize = new Vector2(96, height);
        button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.Alignment = mainAction ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        button.AddThemeColorOverride("font_disabled_color", new Color("a99db4"));
        button.AddThemeStyleboxOverride("normal", Style(mainAction ? new Color("1b1927b8") : Colors.Transparent, Colors.Transparent));
        button.AddThemeStyleboxOverride("hover", Style(new Color("293b40cc"), new Color("87aea1")));
        button.AddThemeStyleboxOverride("pressed", Style(new Color("514032"), Ui.Orange));
        button.AddThemeStyleboxOverride("disabled", Style(new Color("16152182"), Colors.Transparent));
        var focus = Style(new Color("253639e8"), Ui.Mint);
        if (mainAction) focus.BorderWidthLeft = 3;
        button.AddThemeStyleboxOverride("focus", focus);
        return button;

        StyleBoxFlat Style(Color fill, Color border)
        {
            var style = Ui.Box(fill, border, 1, 2);
            style.ContentMarginLeft = mainAction ? 19 : 8;
            style.ContentMarginRight = mainAction ? 12 : 8;
            return style;
        }
    }

    private void StartNewGame()
    {
        if (store.LoadProgress() == null) { BeginStory(false); return; }
        var box = OpenModal(588, 224);
        Ui.Text(box, "Start a new game?", 23, 17, 540, 44, 29);
        Ui.Text(box, "Starting the launch will replace your saved progress.",
            23, 71, 536, 44, 19, Ui.Lavender, true);
        Ui.Button(box, "Keep progress", 23, 147, 222, 47, () => Enter(Screen.Title)).GrabFocus();
        Ui.Button(box, "Start new game", 268, 147, 296, 47, () => BeginStory(false), true);
    }

    private void ContinueGame()
    {
        if (store.LoadProgress() is not { } saved) { Enter(Screen.Title); return; }
        activeProgress = saved;
        replay = false;
        Enter(saved.Checkpoint switch
        {
            Checkpoint.Lunar => Screen.Lunar, Checkpoint.Complete => Screen.Complete, _ => Screen.Earth
        });
    }

    private void BeginStory(bool isReplay)
    {
        replay = isReplay;
        if (!replay) saveProblem = false;
        beat = 0;
        if (replay || modal != null) audio?.PlayCue();
        Enter(Screen.Story);
    }

    private void OpeningStory()
    {
        var (place, topic, words, speaker) = beat switch
        {
            0 => ("MOON  /  HIRAYA RELAY", "Hiraya calling",
                "Earth Control, a meteor shower took out our relay and cut the road. We need your help.", Crew.RadioOperator),
            1 => ("MOON  /  HIRAYA CONTROL", "The engineer’s request",
                "Bring a replacement communications module. We can still guide you to the landing pad.", Crew.Engineer),
            2 => ("EARTH  /  PHILIPPINE LAUNCH FACILITY", "Signal received",
                "We hear you, Hiraya. We have the module. Hold tight—we’re on our way.", Crew.Tala),
            _ => ("EARTH  /  PHILIPPINE LAUNCH FACILITY", "Ready for launch",
                "Module secured. Launch systems ready.", Crew.Sinag)
        };
        Heading(place, topic, 390);
        Dialogue(speaker, words, "Continue", () =>
        {
            if (beat < 3) NextBeat(Screen.Story);
            else BeginEarth(false);
        }, "Skip Story", () => BeginEarth(true));
    }

    private void BeginEarth(bool skipped)
    {
        ShowControlsGuide(ControlsSection.Flight, "Start flight", () =>
        {
            activeProgress = Progress.New(skipped);
            SaveCheckpoint(Checkpoint.Earth);
            Enter(Screen.Earth);
        }, beforePlay: true);
    }

    private void Transfer()
    {
        transferView = Ui.Place(page, new TransferView
        {
            ReducedMotion = settings.ReducedMotion,
            AscentStartTop = departureRocketTop
        }, 0, 0, 1280, 720);
        transferCaption = Ui.Deck(page, 30, 604, 350, 86, Ui.Mint);
        transferHeading = Ui.Text(transferCaption, "Continuing ascent", 16, 9, 316, 34, 24);
        Ui.Text(transferCaption, "Ascent and orbit condensed", 16, 46, 316, 25, 16, Ui.Lavender);
        cockpitReadout = Ui.Place(page, new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false },
            475, 566, 330, 66);
        cockpitHeading = Ui.Text(cockpitReadout, "", 0, 5, 330, 25, 14, Ui.Mint);
        cockpitStatus = Ui.Text(cockpitReadout, "", 0, 29, 330, 35, 20);
        cockpitHeading.HorizontalAlignment = cockpitStatus.HorizontalAlignment = HorizontalAlignment.Center;
    }

    private void FinishTransfer()
    {
        if (screen != Screen.Transfer) return;
        SaveCheckpoint(Checkpoint.Lunar);
        audio?.PlayCue();
        Enter(Screen.Lunar);
    }

    private void Delivery()
    {
        Heading("HIRAYA  /  LANDING PAD", beat == 0 ? "Module delivery" : "Communications restored", beat == 0 ? 352 : 428);
        switch (beat)
        {
            case 0:
                Dialogue(Crew.Tala, "Touchdown. We’ve brought your communications module.", "Continue", () => NextBeat(Screen.Delivery));
                break;
            case 1:
                Dialogue(Crew.Engineer, "Our signal is back. Now we can hear the outposts.", "Continue", () => NextBeat(Screen.Delivery));
                break;
            default:
                var report = Ui.Deck(page, 646, 28, 604, 350, Ui.Mint);
                Ui.Text(report, "Hiraya outposts", 13, 7, 352, 36, 23);
                Ui.Text(report, "ROUTE DAMAGE", 397, 9, 194, 31, 14, Ui.Lavender)
                    .HorizontalAlignment = HorizontalAlignment.Right;
                Ui.Place(report, new HirayaOutpostMap(), 12, 47, 580, 290);
                Dialogue(Crew.Engineer, "The crater bridge is out. Supplies still can’t reach the crews.", "See the rover", () =>
                {
                    beat = 0;
                    audio?.PlayCue();
                    Enter(Screen.Rover);
                });
                break;
        }
    }

    private void Rover()
    {
        stage.Demonstrating = beat == 1;
        Heading("HIRAYA  /  SERVICE APRON", "Meet the rover", 327);
        var (crew, words) = beat switch
        {
            0 => (Crew.Engineer, "This rover can cross the rough ground. Its launcher can send supplies across the gaps."),
            1 => (Crew.Sinag, "We drive where we can—and launch where we can’t."),
            _ => (Crew.Tala, "Then let’s reconnect those crews.")
        };
        var safety = Ui.Deck(page, 887, 26, 363, 38, Ui.Mint);
        string safetyText = beat != 1 ? "CARGO SECURED  ·  LAUNCHER STOWED" :
            settings.ReducedMotion ? "PARKED  ·  STABILIZERS SET" : "PARKED  ·  STABILIZERS DEPLOYING";
        demoStatus = Ui.Text(safety, safetyText, 14, 5, 334, 27, 14, Ui.Mint);
        demoContinue = Dialogue(crew, words, beat < 2 ? "Continue" : "Finish prologue", () =>
        {
            if (beat < 2) NextBeat(Screen.Rover);
            else
            {
                SaveCheckpoint(Checkpoint.Complete);
                replay = false;
                audio?.PlayCue();
                Enter(Screen.Complete);
            }
        });
        demoContinue.Disabled = beat == 1 && !settings.ReducedMotion;
    }

    private Label? demoStatus;
    private Button? demoContinue;

    private void Complete()
    {
        var deck = Ui.Deck(page, 30, 561, 1220, 129, Ui.Mint);
        Ui.Text(deck, "PROLOGUE COMPLETE", 20, 13, 550, 24, 15, Ui.Mint);
        Ui.Text(deck, "Welcome to Hiraya", 20, 38, 525, 44, 34);
        Ui.Text(deck, "The outposts are back on the radio.", 20, 88, 525, 30, 19, Ui.Lavender);
        Ui.Button(deck, "Chapter Map", 576, 58, 198, 49, () => Enter(Screen.Map), true).GrabFocus();
        Ui.Button(deck, "Replay Prologue", 786, 58, 200, 49, () => BeginStory(true));
        Ui.Button(deck, "Return to Title", 998, 58, 200, 49, () => Enter(Screen.Title));
    }

    private void NextBeat(Screen same)
    {
        beat++;
        audio?.PlayCue();
        Enter(same);
    }

    private void AnimateStory()
    {
        if (screen == Screen.Transfer)
        {
            if (age >= TransferView.Duration) FinishTransfer();
            else
            {
                transferView.Time = age;
                transferView.QueueRedraw();
                var opacity = new Color(Colors.White, 1 - transferView.Darkness);
                transferCaption.Visible = transferView.ShowExteriorCaption;
                transferCaption.Modulate = opacity;
                if (!transferView.InUpperAscent && transferHeading.Text != "Leaving Earth")
                    transferHeading.Text = "Leaving Earth";
                cockpitReadout.Visible = transferView.InCockpit;
                cockpitReadout.Modulate = opacity;
                if (transferView.InCockpit)
                {
                    if (cockpitHeading.Text != transferView.CockpitHeading) cockpitHeading.Text = transferView.CockpitHeading;
                    if (cockpitStatus.Text != transferView.CockpitStatus) cockpitStatus.Text = transferView.CockpitStatus;
                }
            }
            return;
        }
        stage.Age = age;
        if (screen == Screen.Rover && beat == 1 && age >= 2.4 && demoStatus != null && demoContinue is { Disabled: true })
        {
            demoStatus.Text = "PARKED  ·  STABILIZERS SET";
            demoContinue.Disabled = false;
            demoContinue.GrabFocus();
        }
        if (!settings.ReducedMotion && stage.IsPerforming) stage.QueueRedraw();
    }

    private void SaveCheckpoint(Checkpoint checkpoint)
    {
        activeProgress = (activeProgress ?? Progress.New(false)).At(checkpoint);
        // Replays are transient when the player already has a completed save.
        if (replay) return;
        saveProblem = !store.SaveProgress(activeProgress);
    }

    private void Heading(string context, string title, float width)
    {
        Ui.SceneTitle(page, context, title, width);
    }

    private Button Dialogue(Crew crew, string words, string primary, Action next,
        string? secondary = null, Action? secondaryAction = null, string? speakerName = null)
    {
        stage.Speaker = crew;
        stage.QueueRedraw();
        Color accent = StoryStage.SpeakerColor(crew);
        var deck = Ui.Deck(page, 30, 562, 1220, 128, accent);
        var portraitFrame = Ui.Panel(deck, 18, 13, 106, 101, new Color("282437"));
        Ui.Rule(portraitFrame, 0, 98, 106, 3, accent);
        var portrait = new TextureRect
        {
            Name = "SpeakerPortrait",
            Texture = StoryStage.Portrait(crew), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore,
            FlipH = (crew == Crew.Engineer && screen is Screen.Delivery or Screen.Rover) ||
                crew == Crew.Coordinator ||
                (crew == Crew.Sinag && screen == Screen.Story)
        };
        Ui.Place(portraitFrame, portrait, 5, 2, 96, 96);
        Label name = Ui.Text(deck, speakerName ?? StoryStage.SpeakerName(crew), 150, 16, 775, 25, 15, accent);
        name.Name = "SpeakerName";
        var wordsLabel = Ui.Text(deck, words, 150, 44, 784, 72, 23, Ui.Ivory, true);
        wordsLabel.VerticalAlignment = VerticalAlignment.Top;
        Ui.Rule(deck, 954, 18, 1, 92, Ui.Line);
        var advance = Ui.Button(deck, primary, 976, secondary == null ? 41 : 18, 224, 43, next, true);
        advance.GrabFocus();
        if (secondary != null) Ui.Button(deck, secondary, 976, 69, 224, 41, secondaryAction);
        return advance;
    }

    private void Credits()
    {
        var box = OpenModal(551, 517);
        ShowGroupCredits(box, 34, 28, 483, "Back to Title", () => Enter(Screen.Title));
    }

    private void ShowSettings(Action back)
    {
        backFromSettings = back;
        var box = OpenModal(622, 450);
        backFromSettings = back;
        Ui.Text(box, "Settings", 25, 17, 565, 46, 32);
        Settings draft = settings;
        Slider("Music volume", 83, settings.Music, value => draft = draft with { Music = value });
        Slider("Effects volume", 145, settings.Effects, value => draft = draft with { Effects = value });
        Toggle("Fullscreen", 207, settings.Fullscreen, state => draft = draft with { Fullscreen = state });
        Toggle("Reduced shake", 255, settings.ReducedShake, state => draft = draft with { ReducedShake = state });
        Toggle("Reduced motion", 303, settings.ReducedMotion, state => draft = draft with { ReducedMotion = state });
        Ui.Button(box, "Apply", 25, 374, 272, 47, () =>
        {
            settings = draft;
            audio?.SetVolumes(settings.Music, settings.Effects);
            if (DisplayServer.GetName() != "headless")
                DisplayServer.WindowSetMode(settings.Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
            if (IsFlight) flightView.Settings = settings;
            if (screen == Screen.ChapterMission) missionView.ReducedMotion = settings.ReducedMotion;
            if (!store.SaveSettings(settings))
            {
                Ui.Text(box, "Settings could not be saved.", 25, 345, 565, 22, 15, Ui.Orange);
                return;
            }
            back();
        }, true).GrabFocus();
        Ui.Button(box, "Cancel", 317, 374, 280, 47, back);

        void Slider(string caption, int y, float value, Action<float> change)
        {
            Ui.Text(box, caption, 25, y, 205, 38, 19);
            var slider = Ui.Place(box, new HSlider { MaxValue = 1, Step = .01, Value = value }, 241, y + 7, 286, 30);
            slider.AddThemeStyleboxOverride("slider", Ui.Box(new("302740"), Ui.Line));
            slider.AddThemeStyleboxOverride("grabber_area", Ui.Box(new("7db4a1"), Ui.Mint));
            slider.AddThemeStyleboxOverride("grabber_area_highlight", Ui.Box(new("7db4a1"), Ui.Mint, 2));
            var percent = Ui.Text(box, $"{value:P0}", 544, y, 63, 37, 16, Ui.Lavender);
            slider.ValueChanged += changed => { change((float)changed); percent.Text = $"{changed:P0}"; };
        }

        void Toggle(string caption, int y, bool enabled, Action<bool> change)
        {
            var check = new CheckButton { TextureFilter = TextureFilterEnum.Linear, Text = caption, ButtonPressed = enabled };
            check.AddThemeFontSizeOverride("font_size", 19);
            check.AddThemeStyleboxOverride("focus", Ui.Box(Colors.Transparent, Ui.Mint, 2));
            Ui.Place(box, check, 25, y, 571, 38);
            check.Toggled += state => change(state);
        }
    }

    private Control OpenModal(float width, float height, Vector2? position = null, float shade = .79f)
    {
        CloseModal();
        modal = new ColorRect { Color = new Color(new Color("100b1a"), shade) };
        AddChild(modal);
        modal.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        DisableFocus(page);
        Vector2 at = position ?? new((1280 - width) / 2, (720 - height) / 2);
        return Ui.Panel(modal, at.X, at.Y, width, height);
    }

    private void DisableFocus(Node node)
    {
        if (node is Control control && control.FocusMode != FocusModeEnum.None)
        {
            disabledFocus.Add((control, control.FocusMode));
            control.FocusMode = FocusModeEnum.None;
        }
        foreach (Node child in node.GetChildren()) DisableFocus(child);
    }

    private void CloseModal()
    {
        if (modal == null) return;
        RemoveChild(modal);
        modal.QueueFree();
        modal = null;
        backFromSettings = null;
        if (closeControls is not null) page.Show();
        closeControls = null;
        foreach (var item in disabledFocus) item.Control.FocusMode = item.Mode;
        disabledFocus.Clear();
    }
}
