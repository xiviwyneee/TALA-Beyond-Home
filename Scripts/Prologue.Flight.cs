using Godot;

namespace TalaRover;

public partial class Prologue
{
    private FlightView flightView = null!;
    private Label heightText = null!, velocityText = null!, engineText = null!, instruction = null!,
        alignment = null!, vectorText = null!, phaseTitle = null!;
    private Button thrustButton = null!;
    private TextureRect flightPortrait = null!;
    private Crew? flightSpeaker;
    private string guidance = "";
    private double guidanceRemaining;

    private void BuildFlight()
    {
        bool lunar = screen == Screen.Lunar;
        flightView = GD.Load<PackedScene>("res://Scenes/Flight.tscn").Instantiate<FlightView>();
        flightView.Flight = flight;
        flightView.Overlay = overlay;
        flightView.Settings = settings;
        Ui.Place(page, flightView, 0, 0, 1280, 720);

        phaseTitle = Ui.SceneTitle(page, lunar ? "HIRAYA  /  ARRIVAL" : "EARTH  /  PHILIPPINE COAST",
            lunar ? "Lunar landing" : "Earth launch", 308);
        var assistPanel = Ui.Panel(page, 867, 26, 244, 63);
        Ui.Text(assistPanel, "SINAG AUTO-ALIGNMENT", 14, 7, 216, 21, 13, Ui.Mint);
        alignment = Ui.Text(assistPanel, "", 14, 27, 216, 28, 18);
        assistPanel.Visible = lunar;
        AddPlayMenu(Pause);

        var instruments = Ui.Deck(page, 30, 618, 556, 72, Ui.Orange);
        Ui.Text(instruments, "HEIGHT ABOVE PAD", 18, 10, 164, 20, 13, Ui.Lavender);
        Ui.Text(instruments, "VERTICAL VELOCITY", 204, 10, 177, 20, 13, Ui.Lavender);
        Ui.Text(instruments, "ENGINE", 406, 10, 130, 20, 13, Ui.Lavender);
        heightText = Ui.Text(instruments, "", 18, 31, 164, 30, 23);
        velocityText = Ui.Text(instruments, "", 204, 31, 177, 30, 23);
        engineText = Ui.Text(instruments, "", 406, 31, 130, 30, 23);
        Ui.Rule(instruments, 183, 13, 1, 47, Ui.Line);
        Ui.Rule(instruments, 385, 13, 1, 47, Ui.Line);
        var radio = Ui.Deck(page, 30, 560, 616, 47, Ui.Mint);
        instruction = Ui.Text(radio, "", 15, 3, 543, 41, 17, Ui.Mint);
        flightPortrait = Ui.Place(radio, new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = false
        }, 10, 4, 35, 39);
        flightSpeaker = null;
        thrustButton = Ui.Button(page, "Thrust", 1084, 634, 166, 56, null, true, 19);

        thrustButton.FocusMode = FocusModeEnum.None;
        thrustButton.ButtonDown += () => { if (inputArmed && modal == null) pointerThrust = true; };
        thrustButton.ButtonUp += () => pointerThrust = false;
        playMenuButton.GrabFocus();

        var vectorPanel = Ui.Panel(page, 30, 124, 315, 56);
        vectorText = Ui.Text(vectorPanel, "", 12, 3, 292, 49, 15, Ui.Ivory);
        vectorPanel.Visible = overlay;
        guidance = "";
        guidanceRemaining = 0;
        UpdateFlight(0);
    }

    private void ToggleOverlay()
    {
        overlay = !overlay;
        flightView.Overlay = overlay;
        ((Control)vectorText.GetParent()).Visible = overlay;
        UpdateFlight(0);
    }

    private void UpdateFlight(double delta)
    {
        flightView.VisualTime = age;
        flightView.MoveCamera(delta);
        heightText.Text = $"{flight.Height:0.0} m";
        string direction = flight.Vertical switch { > .045 => "↑", < -.045 => "↓", _ => "·" };
        velocityText.Text = $"{Math.Abs(flight.Vertical):0.0} m/s  {direction}";
        audio?.Engine(flight.Engine, flight.AtMoon);
        engineText.Text = flight.Engine ? "Firing" : "Off";
        engineText.Modulate = flight.Engine ? Ui.Orange : Colors.White;
        thrustButton.Modulate = flight.Engine ? new Color("ffb288") : Colors.White;
        vectorText.Text = $"Gravity ↓ {flight.Gravity:0.00} m/s²   •   aᵧ {flight.AccelerationY:+0.00;-0.00;0} m/s²\n"
            + (flight.Engine ? $"Thrust ↑ {flight.UpThrust:0.00} m/s²" :
                flight.Support > 0 ? $"Pad support ↑ {flight.Support:0.00} m/s²" : "Thrust off");
        if (screen == Screen.Earth)
        {
            phaseTitle.Text = flight.ObservingCoast ? "Engine-off coast" : "Earth launch";
            var (speaker, words) = EarthInstruction();
            FlightInstruction(words, speaker);
        }
        else
        {
            alignment.Text = flight.Assist switch
            {
                < -.15 => "Correcting left",
                > .15 => "Correcting right",
                _ => Math.Abs(flight.X) < .35 ? "Centered on pad" : "Holding alignment"
            };
            if (age < 2.5)
            {
                FlightInstruction("I’ll handle alignment. You slow our descent.", Crew.Sinag);
                return;
            }

            guidanceRemaining -= delta;
            if (guidanceRemaining > 0) return;
            guidance = flight.Vertical switch
            {
                > .65 => "Rising above the pad.",
                < -4.2 => "Descent is fast. Target touchdown below 5 m/s.",
                > -.65 when flight.Engine => "Holding altitude.",
                _ => "Descent within touchdown range."
            };
            FlightInstruction(guidance);
            guidanceRemaining = .55;
        }
    }

    private void FlightInstruction(string words, Crew? speaker = null)
    {
        if (flightSpeaker != speaker)
        {
            flightSpeaker = speaker;
            flightPortrait.Visible = speaker.HasValue;
            flightPortrait.Texture = speaker is Crew crew ? StoryStage.Portrait(crew) : null;
            instruction.Position = new(speaker.HasValue ? 51 : 15, instruction.Position.Y);
            instruction.AddThemeColorOverride("font_color", speaker is Crew voice ? StoryStage.SpeakerColor(voice) : Ui.Mint);
        }
        instruction.Text = speaker is Crew active ? $"{StoryStage.SpeakerName(active)}  ·  {words}" : words;
        ((Control)instruction.GetParent()).Visible = words.Length != 0;
    }

    private (Crew? Speaker, string Words) EarthInstruction()
    {
        if (flight.ObservingCoast)
            return flight.Vertical switch
            {
                > .045 when flight.CoastSeconds < .93 => (Crew.Tala, "Engine off. We’re still going up."),
                > .045 => (Crew.Sinag, "Gravity is slowing our upward motion."),
                < -.045 => (Crew.Sinag, "Gravity is speeding up our descent."),
                _ => (Crew.Tala, "We’ve reached the top of the climb.")
            };
        if (!flight.ReleasePrompt)
            return flight.Phase == FlightPhase.Pad ? (null, "") : (null, $"Ascent target · {FlightLesson.PromptHeight:0} m");
        if (!flight.Engine) return (null, "Press thrust again, then release to observe the coast.");
        return (null, "Release thrust and watch your motion.");
    }

    private void ShowFailure()
    {
        ClearInput();
        flightView.QueueRedraw();
        var box = OpenModal(632, 288);
        Ui.Text(box, screen == Screen.Earth ? "Return to the launchpad" : "Retry lunar approach", 24, 19, 585, 43, 29);
        string message = flight.Outcome switch
        {
            LandingOutcome.Hard => $"Touchdown at {Math.Abs(flight.TouchVertical):0.00} m/s down. Aim for 5 m/s or less.",
            LandingOutcome.Drift => $"Lateral speed was {Math.Abs(flight.TouchHorizontal):0.00} m/s. Allow Sinag time to align.",
            LandingOutcome.OffPad => "The landing feet missed the usable pad.",
            _ => screen == Screen.Earth ? $"The shuttle passed the {FlightLesson.EarthCeiling:0} m flight boundary." :
                $"The shuttle passed the {FlightLesson.MoonCeiling:0} m approach boundary."
        };
        Ui.Text(box, message, 24, 74, 580, 75, 20, Ui.Lavender, true);
        Ui.Button(box, "Retry checkpoint", 24, 211, 224, 48, () => Enter(screen), true).GrabFocus();
        Ui.Button(box, "Return to title", 268, 211, 200, 48, () => Enter(Screen.Title));
    }

    private void Pause()
    {
        ClearInput();
        UpdateFlight(0);
        OpenPlayMenu(true);
    }
}
