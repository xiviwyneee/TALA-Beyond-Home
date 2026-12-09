using Godot;

namespace TalaRover;

internal partial class TransferView : Control
{
    internal const double AscentDuration = 2.1, Duration = AscentDuration + 11.75;
    private const double CockpitStart = 1.45, ApproachStart = 8.10, HandoffStart = 11.25;
    private const float Width = 1280, Height = 720;
    private static readonly Color Space = new("04040e");
    private static readonly Vector2 ScreenCenter = new(640, 345);
    private static readonly Vector2 Earth = new(164, 458), Moon = new(1670, 508);
    private static readonly Vector2 Departure = new(388, 293), DepartureTangent = new(650, 89),
        ApproachTangent = new(1320, 92), Arrival = new(1570, 298);
    private static readonly Vector2[] Disc = Enumerable.Range(0, 80)
        .Select(i => Vector2.FromAngle(i * Mathf.Tau / 80)).ToArray();
    private static readonly (Vector2 Position, float Depth, int Size, Color Color)[] Starfield = CreateStars();
    private Texture2D planets = null!, shuttle = null!, landingPad = null!, cockpit = null!;
    internal bool ReducedMotion { get; init; }
    internal float AscentStartTop { get; init; }
    internal double Time { get; set; }
    private double TransitTime => Time - AscentDuration;
    private float Progress => Mathf.Clamp((float)(TransitTime / ApproachStart), 0, 1);
    private Vector2 ShipPosition => Departure.BezierInterpolate(DepartureTangent, ApproachTangent, Arrival, Progress);
    private Vector2 CameraFocus => ReducedMotion ? new(920, 350) :
        new(ShipPosition.X + Mathf.Lerp(76, 128, Ease(.4, 3.5, TransitTime)), Mathf.Lerp(348, 374, Ease(3, 6, TransitTime)));
    private float Zoom => ReducedMotion ? .70f : 1.08f - .10f * Ease(0, CockpitStart, TransitTime);
    private float TransitProgress => Mathf.Clamp((float)((TransitTime - CockpitStart) / (ApproachStart - CockpitStart)), 0, 1);
    internal (Vector2 Center, float Radius) EarthThroughGlass
    {
        get
        {
            float receding = Ease(CockpitStart, 5.05, TransitTime);
            return (new Vector2(367, 347).Lerp(new(-166, 383), receding), Mathf.Lerp(230, 127, receding));
        }
    }
    internal (Vector2 Center, float Radius) MoonThroughGlass =>
        (new Vector2(930, 218).Lerp(new(645, 341), Ease(CockpitStart, ApproachStart, TransitTime)),
            45 + 300 * Mathf.Pow(TransitProgress, 2.55f));
    internal Vector2 CockpitStarDrift => ReducedMotion ? Vector2.Zero :
        new Vector2(540, -115) * Ease(CockpitStart, ApproachStart, TransitTime);
    internal bool InCockpit => TransitTime >= CockpitStart && TransitTime < HandoffStart;
    internal bool InCockpitTransit => InCockpit && TransitTime < ApproachStart;
    internal bool InUpperAscent => TransitTime < 0;
    internal bool ShowExteriorCaption => TransitTime < CockpitStart;
    internal float Darkness => TransitTime switch
    {
        < 0 => Ease(-.24, 0, TransitTime),
        < CockpitStart => Mathf.Max(1 - Ease(0, .26, TransitTime), Ease(CockpitStart - .21, CockpitStart, TransitTime)),
        < HandoffStart => Mathf.Max(1 - Ease(CockpitStart, CockpitStart + .28, TransitTime),
            Ease(HandoffStart - .23, HandoffStart, TransitTime)),
        _ => 1 - Ease(HandoffStart, HandoffStart + .39, TransitTime)
    };
    internal string CockpitHeading => InCockpitTransit ? "EARTH TO MOON" : "HIRAYA APPROACH";
    internal string CockpitStatus => !InCockpitTransit ? "PAD IN SIGHT" :
        TransitTime < 3.3 ? "LEAVING EARTH" : "MOON AHEAD";

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        MouseFilter = MouseFilterEnum.Ignore;
        planets = Art.Load("transfer");
        shuttle = Art.Load("rescue-shuttle");
        landingPad = Art.Load("hiraya-pad");
        cockpit = Art.Load("transfer-cockpit");
    }

    public override void _Draw()
    {
        if (InUpperAscent) DrawUpperAscent();
        else if (InCockpit) DrawCockpit();
        else if (ShowExteriorCaption) DrawExteriorTransit();
        else DrawApproach();
        if (Darkness > 0) DrawRect(new(0, 0, Width, Height), new Color(Space, Darkness));
    }

    private void DrawUpperAscent()
    {
        float progress = Ease(0, AscentDuration, Time);
        FlightView.DrawAtmosphere(this, 1, progress);
        Vector2 drift = ReducedMotion ? Vector2.Zero : new(0, -88 * progress);
        DrawStarfield(drift, .8f * Ease(.38, 1.85, Time));
        float height = FlightView.EarthRocketHeight * (1 - (ReducedMotion ? .10f : .38f) * progress);
        float top = AscentStartTop - (ReducedMotion ? 0 : 62 * progress);
        FlightView.DrawShuttle(this, shuttle, new Vector2(640, top + height).Round(), height);
    }

    private void DrawStars(Vector2 drift)
    {
        DrawRect(new(0, 0, Width, Height), Space);
        DrawStarfield(drift);
    }

    private void DrawStarfield(Vector2 drift, float opacity = 1)
    {
        foreach (var star in Starfield)
        {
            var p = star.Position - drift * star.Depth;
            p = new Vector2(Mathf.PosMod(p.X, Width), Mathf.PosMod(p.Y, Height)).Round();
            Color color = new(star.Color, star.Color.A * opacity);
            if (star.Size == 3)
            {
                DrawRect(new(p.X - 4, p.Y, 9, 1), new Color(color, .29f * opacity));
                DrawRect(new(p.X, p.Y - 4, 1, 9), new Color(color, .34f * opacity));
                DrawRect(new(p.X, p.Y, 2, 2), color);
            }
            else DrawRect(new(p.X, p.Y, star.Size, star.Size), color);
        }
    }

    private void DrawExteriorTransit()
    {
        Vector2 focus = CameraFocus;
        DrawStars(focus - ScreenCenter);
        float zoom = Zoom;
        Vector2 Project(Vector2 point) => ScreenCenter + (point - focus) * zoom;
        DrawPlanet(Project(Earth), 236 * zoom, new(321, 507), 175);
        DrawPlanet(Project(Moon), 181 * zoom, new(1332, 504), 143);

        float shipHeight = Mathf.Lerp(183, 158, Ease(.15, CockpitStart, TransitTime));
        float heading = Departure.BezierDerivative(DepartureTangent, ApproachTangent, Arrival, Progress).Angle();
        DrawSetTransform(Project(ShipPosition), heading + Mathf.Pi / 2);
        FlightView.DrawShuttle(this, shuttle, new(0, shipHeight / 2), shipHeight);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawPlanet(Vector2 center, float radius, Vector2 sourceCenter, float sourceRadius)
    {
        if (center.X + radius < 0 || center.X - radius > Width) return;
        var points = new Vector2[Disc.Length];
        var uvs = new Vector2[Disc.Length];
        for (int i = 0; i < Disc.Length; i++)
        {
            points[i] = center + Disc[i] * radius;
            uvs[i] = (sourceCenter + Disc[i] * sourceRadius) / planets.GetSize();
        }
        DrawPolygon(points.AsSpan(), [Colors.White], uvs, planets);
    }

    private void DrawApproach()
    {
        DrawTextureRect(landingPad, new(0, 0, Width, Height), false);
        FlightView.DrawShuttle(this, shuttle, FlightView.LunarEntryFeet.Round(), FlightView.LunarRocketHeight);
    }

    private void DrawCockpit()
    {
        if (InCockpitTransit)
        {
            DrawStars(CockpitStarDrift);
            var earth = EarthThroughGlass;
            var moon = MoonThroughGlass;
            DrawPlanet(earth.Center, earth.Radius, new(321, 507), 175);
            DrawPlanet(moon.Center, moon.Radius, new(1332, 504), 143);
        }
        else
        {
            float closingIn = ReducedMotion ? .5f : Ease(ApproachStart + .38, HandoffStart, TransitTime);
            float zoom = Mathf.Lerp(1.08f, 1.19f, closingIn);
            Vector2 aim = new Vector2(653, 389).Lerp(new(637, 402), closingIn);
            var pad = new Vector2(FlightView.MoonPadX, FlightView.MoonPadY);
            DrawTextureRect(landingPad, new(aim - pad * zoom, new Vector2(Width, Height) * zoom), false);
        }

        // Transition the view through the windshield while the cockpit stays in place.
        float windshieldFade = InCockpitTransit ? Ease(ApproachStart - .32, ApproachStart, TransitTime) :
            1 - Ease(ApproachStart, ApproachStart + .42, TransitTime);
        if (windshieldFade > 0)
            DrawRect(new(0, 0, Width, Height), new Color(Space, windshieldFade));
        DrawTextureRect(cockpit, new(0, 0, Width, Height), false);
    }

    private static (Vector2, float, int, Color)[] CreateStars()
    {
        var random = new Random(431);
        Color[] colors = [new("8e87b3"), new("b4b3db"), new("e4def7"), new("92a5cc")];
        var stars = new (Vector2, float, int, Color)[148];
        for (int i = 0; i < stars.Length; i++)
        {
            int size = i < 6 ? 3 : i < 27 ? 2 : 1;
            float depth = size == 1 ? .035f : .094f;
            Color color = colors[i % colors.Length];
            color.A = size == 1 ? .33f + random.NextSingle() * .42f : .72f;
            stars[i] = (new(random.NextSingle() * Width, random.NextSingle() * Height), depth, size, color);
        }
        return stars;
    }

    private static float Ease(double from, double to, double time) =>
        Mathf.SmoothStep(0, 1, Mathf.Clamp((float)((time - from) / (to - from)), 0, 1));
}
