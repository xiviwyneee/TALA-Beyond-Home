namespace TalaRover;

internal enum FlightPhase { Pad, Ascent, Coast, Transfer, Approach, Failed, Landed }
internal enum LandingOutcome { None, Safe, OffPad, Hard, Drift, OutOfBounds }

internal sealed class FlightLesson
{
    public const double EarthGravity = 9.81, MoonGravity = 1.62;
    public const double EarthThrust = 14, MoonThrust = 4;
    public const double PromptHeight = 200, CoastDuration = 2;
    public const double EarthCeiling = 460, MoonCeiling = 100;
    internal const double LunarEntryX = 4, LunarEntryHeight = 40;
    public const double PadHalfWidth = 24, FootHalfWidth = 2, MaxDownSpeed = 5, MaxSideSpeed = 3;
    public FlightPhase Phase { get; private set; }
    public LandingOutcome Outcome { get; private set; }
    public bool AtMoon { get; private set; }
    public bool IsFlying => Phase is FlightPhase.Pad or FlightPhase.Ascent or FlightPhase.Coast or FlightPhase.Approach;
    public bool Engine { get; private set; }
    public bool ReleasePrompt { get; private set; }
    public bool ObservingCoast => Phase == FlightPhase.Coast && !Engine;
    public double Height { get; private set; }
    public double X { get; private set; }
    public double Vertical { get; private set; }
    public double Horizontal { get; private set; }
    public double TouchVertical { get; private set; }
    public double TouchHorizontal { get; private set; }
    public double CoastSeconds { get; private set; }
    public double Gravity => AtMoon ? MoonGravity : EarthGravity;
    public double UpThrust => AtMoon ? MoonThrust : EarthThrust;
    public double Assist => Phase == FlightPhase.Approach ? Math.Clamp(-.62 * X - 1.45 * Horizontal, -2, 2) : 0;
    public double Support => Phase == FlightPhase.Pad && !Engine || Phase == FlightPhase.Landed ? Gravity : 0;
    public double AccelerationY => (Engine ? UpThrust : 0) - Gravity + Support;
    private bool thrustAtPrompt;

    public FlightLesson() => ResetEarth();
    public void ResetEarth() => Reset(false, FlightPhase.Pad, 0, 0, 0);
    public void StartLanding() => Reset(true, FlightPhase.Approach, LunarEntryX, LunarEntryHeight, -3);

    private void Reset(bool moon, FlightPhase phase, double x, double height, double vy)
    {
        AtMoon = moon;
        Phase = phase;
        X = x;
        Height = height;
        Vertical = vy;
        Outcome = LandingOutcome.None;
        Horizontal = TouchVertical = TouchHorizontal = CoastSeconds = 0;
        thrustAtPrompt = ReleasePrompt = false;
        ClearThrust();
    }

    public void ClearThrust() => Engine = false;

    public void Step(double dt, bool thrust)
    {
        if (!IsFlying) return;
        Engine = thrust;
        double ay = AccelerationY, ax = Assist;
        var next = FlightMath.Step(Height, Vertical, ay, dt);
        if (AtMoon)
        {
            // With upward acceleration the minimum can fall between two samples.
            double tMin = ay > 0 ? Math.Clamp(-Vertical / ay, 0, dt) : dt;
            if (Vertical < 0 && FlightMath.Step(Height, Vertical, ay, tMin).Position <= 0)
            {
                Land(ContactTime(Height, Vertical, ay, dt), ax, ay);
                return;
            }
        }

        (X, Horizontal) = FlightMath.Step(X, Horizontal, ax, dt);
        (Height, Vertical) = next;
        if (Height > (AtMoon ? MoonCeiling : EarthCeiling))
        {
            Fail(LandingOutcome.OutOfBounds);
            return;
        }
        if (AtMoon) return;

        if (Height <= 0)
        {
            ResetEarth();
            return;
        }

        bool alreadyPrompted = ReleasePrompt;
        ReleasePrompt |= Height >= PromptHeight;
        if (ReleasePrompt && thrust)
        {
            thrustAtPrompt = true;
            CoastSeconds = 0;
        }
        else if (alreadyPrompted && thrustAtPrompt)
        {
            CoastSeconds += dt;
        }

        Phase = CoastSeconds >= CoastDuration - 1e-9 ? FlightPhase.Transfer :
            CoastSeconds > 0 ? FlightPhase.Coast : FlightPhase.Ascent;
    }

    private void Land(double time, double ax, double ay)
    {
        (X, TouchHorizontal) = FlightMath.Step(X, Horizontal, ax, time);
        TouchVertical = Vertical + ay * time;
        Height = 0;
        Outcome = Judge(X, TouchVertical, TouchHorizontal);
        if (Outcome == LandingOutcome.Safe)
        {
            Vertical = Horizontal = 0;
            ClearThrust();
            Phase = FlightPhase.Landed;
        }
        else
        {
            Vertical = TouchVertical;
            Horizontal = TouchHorizontal;
            Fail(Outcome);
        }
    }

    private void Fail(LandingOutcome reason)
    {
        Outcome = reason;
        ClearThrust();
        Phase = FlightPhase.Failed;
    }

    private static double ContactTime(double height, double velocity, double acceleration, double step)
    {
        double discriminant = Math.Max(0, velocity * velocity - 2 * acceleration * height);
        double divisor = -velocity + Math.Sqrt(discriminant);
        return divisor > 0 ? Math.Clamp(2 * height / divisor, 0, step) : step;
    }

    public static LandingOutcome Judge(double x, double vertical, double horizontal)
    {
        if (Math.Abs(x) + FootHalfWidth > PadHalfWidth) return LandingOutcome.OffPad;
        if (vertical >= 0 || -vertical > MaxDownSpeed) return LandingOutcome.Hard;
        if (Math.Abs(horizontal) > MaxSideSpeed) return LandingOutcome.Drift;
        return LandingOutcome.Safe;
    }
}
