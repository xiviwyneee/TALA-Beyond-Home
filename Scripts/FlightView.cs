using Godot;

namespace TalaRover;

public partial class FlightView : Control
{
    private const float EarthScale = 4.3f, MoonScale = 3.75f;
    private const float EarthPadX = 640, EarthPadY = 526;
    private const float EarthArtPadX = 414, EarthArtPadY = 474;
    private const float EarthArtZoom = EarthPadX / EarthArtPadX;
    internal const float MoonPadX = 611, MoonPadY = 455;
    internal const float EarthRocketHeight = 338;
    internal const float LunarRocketHeight = 248;
    private static readonly Rect2 ShuttleAtlas = new(210, 5, 604, 1518);
    private static readonly Color PadSky = new("277aef"), HighSky = new("20599d"), HighHorizon = new("3981d8");
    internal static Vector2 LunarEntryFeet => new(MoonPadX + (float)FlightLesson.LunarEntryX * MoonScale,
        MoonPadY - (float)FlightLesson.LunarEntryHeight * MoonScale);
    private Texture2D earth = null!, moon = null!, rocket = null!;
    internal FlightLesson Flight { get; set; } = null!;
    internal Settings Settings { get; set; } = new();
    internal bool Overlay { get; set; }
    internal bool ShowExhaust { get; set; } = true;
    internal double VisualTime { get; set; }
    private float cameraLift;
    private float ViewScale => Flight.AtMoon ? MoonScale : EarthScale;
    private float HeightPixels => (float)Flight.Height * ViewScale;
    private float GroundY => Flight.AtMoon ? MoonPadY : EarthPadY;
    private float CameraOffset => Mathf.Round(cameraLift);
    private float PadY => GroundY + CameraOffset;
    private float RocketHeight => Flight.AtMoon ? LunarRocketHeight : EarthRocketHeight;
    internal float RocketX => (Flight.AtMoon ? MoonPadX : EarthPadX) + (float)Flight.X * ViewScale;
    internal float RocketTop => PadY - HeightPixels - RocketHeight;
    private float EarthCameraHeight => CameraOffset / EarthScale;

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        earth = Art.Load("earth-pad");
        rocket = Art.Load("rescue-shuttle");
    }

    internal void MoveCamera(double delta)
    {
        float margin = Flight.AtMoon ? 55 : 90;
        float target = Mathf.Max(0, HeightPixels + RocketHeight + margin - GroundY);
        float eased = Mathf.Lerp(cameraLift, target, 1 - Mathf.Exp(-8 * (float)delta));
        cameraLift = Settings.ReducedMotion ? target : Mathf.Max(eased, target - 12);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Flight is null) return;
        bool lunar = Flight.AtMoon;
        if (lunar) moon ??= Art.Load("hiraya-pad");
        float padY = PadY;
        float shake = ShowExhaust && Flight.Engine && !lunar && !Settings.ReducedShake &&
            !Settings.ReducedMotion && Flight.Height < 8 ? Mathf.Round(Mathf.Sin((float)VisualTime * 45)) : 0;
        Vector2 feet = new(RocketX, padY - HeightPixels + shake);
        if (lunar)
        {
            if (CameraOffset > 0) DrawRect(new(0, 0, 1280, CameraOffset + 1), new Color("010006"));
            DrawTextureRect(moon, new(0, CameraOffset, 1280, 720), false);
        }
        else
        {
            // Keep the pad registered at liftoff, then let the distant coast drift more slowly.
            float sceneryLift = CameraOffset - Mathf.Max(0, CameraOffset - 48) * .29f;
            float top = Mathf.Round(EarthPadY + sceneryLift - EarthArtPadY * EarthArtZoom);
            float altitude = Mathf.SmoothStep(0, 1, (EarthCameraHeight - 24) / 165);
            DrawAtmosphere(this, altitude);
            if (top < 720)
            {
                float panoramaOpacity = 1 - Mathf.SmoothStep(0, 1, (EarthCameraHeight - 148) / 65);
                if (panoramaOpacity > 0) DrawEarthPanorama(top, panoramaOpacity);
            }
        }

        float clearance = (float)Flight.Height;
        if (clearance < 22) DrawShuttleShadow(this, new(feet.X, padY), RocketHeight, clearance);
        if (lunar && Flight.IsFlying)
        {
            float limit = (float)FlightLesson.PadHalfWidth * ViewScale;
            DrawRect(new(MoonPadX - limit, padY - 3, limit * 2, 3), new Color(Ui.Mint, .65f));
            if (Flight.Height < 37) DrawDashedLine(new(MoonPadX, padY - 10),
                new(MoonPadX, Mathf.Max(feet.Y + 9, padY - 148)), new Color(Ui.Mint, .70f), 2, 7);
        }

        if (Flight.Engine && ShowExhaust) Exhaust(feet, lunar);
        DrawShuttle(this, rocket, feet.Round(), RocketHeight);
        if (Overlay) Vectors(feet);
    }

    private void DrawEarthPanorama(float top, float opacity)
    {
        const float width = 1280, blendHeight = 96, pictureHeight = 720 * EarthArtZoom;
        float sourceWidth = earth.GetWidth() / EarthArtZoom;
        float sourceBlendHeight = earth.GetHeight() * blendHeight / pictureHeight;
        Color tint = new(Colors.White, opacity);
        Color clear = new(Colors.White, 0);
        if (top > -blendHeight)
            DrawPolygon([new(0, top), new(width, top), new(width, top + blendHeight), new(0, top + blendHeight)],
                [clear, clear, tint, tint],
                [Vector2.Zero, new(1 / EarthArtZoom, 0),
                    new(1 / EarthArtZoom, blendHeight / pictureHeight), new(0, blendHeight / pictureHeight)], earth);
        DrawTextureRectRegion(earth, new(0, top + blendHeight, width, pictureHeight - blendHeight),
            new(0, sourceBlendHeight, sourceWidth, earth.GetHeight() - sourceBlendHeight), tint);
    }

    internal static void DrawAtmosphere(CanvasItem target, float altitude, float night = 0)
    {
        Color zenith = PadSky.Lerp(HighSky, altitude).Lerp(new("04040e"), night);
        Color horizon = PadSky.Lerp(HighHorizon, altitude).Lerp(new("142642"), night);
        target.DrawPolygon([new(0, 0), new(1280, 0), new(1280, 720), new(0, 720)],
            [zenith, zenith, horizon, horizon]);
    }

    internal static void DrawShuttle(CanvasItem target, Texture2D texture, Vector2 feet, float height)
    {
        float width = ShuttleWidth(height);
        target.DrawTextureRectRegion(texture, new(feet.X - width / 2, feet.Y - height, width, height), ShuttleAtlas);
    }

    private static float ShuttleWidth(float height) => Mathf.Round(height * ShuttleAtlas.Size.Aspect());

    internal static void DrawShuttleShadow(CanvasItem target, Vector2 pad, float height, float clearance = 0)
    {
        float opacity = .39f * (1 - clearance / 22);
        target.DrawSetTransform((pad + new Vector2(0, 2)).Round(), 0, new Vector2(1, .18f));
        target.DrawCircle(Vector2.Zero, ShuttleWidth(height) * .39f + clearance * .4f, new Color(.10f, .08f, .16f, opacity));
        target.DrawSetTransform(Vector2.Zero);
    }

    private void Exhaust(Vector2 feet, bool lunar)
    {
        float flicker = Settings.ReducedMotion ? 0 : Mathf.Sin((float)VisualTime * 34) * .024f;
        float scale = RocketHeight / ShuttleAtlas.Size.Y;
        float length = RocketHeight * ((lunar ? .145f : .19f) + flicker);
        float floor = Mathf.Min(feet.Y + length, PadY + 2);
        float halfWidth = 53 * scale;
        for (int i = -1; i <= 1; i++)
        {
            float x = Mathf.Round(feet.X + i * 142 * scale);
            float y = feet.Y - (i == 0 ? 12 : 29) * scale;
            float tip = Mathf.Lerp(y, floor, i == 0 ? 1 : .80f);
            DrawColoredPolygon([new(x - halfWidth, y), new(x + halfWidth, y), new(x, tip)], Ui.Orange);
            DrawColoredPolygon([new(x - halfWidth * .45f, y), new(x + halfWidth * .45f, y), new(x, Mathf.Lerp(y, tip, .62f))], Ui.Ivory);
        }
        if (lunar || Settings.ReducedMotion || Flight.Height >= 6) return;
        for (int i = 0; i < 7; i++)
        {
            float age = ((float)VisualTime * 1.8f + i * .19f) % 1;
            float side = i % 2 == 0 ? -1 : 1;
            DrawRect(new(feet.X + side * (ShuttleWidth(RocketHeight) * .29f + age * 57), PadY - age * 11, 6 - age * 3, 3),
                new Color("e5af82") { A = (1 - age) * .42f });
        }
    }

    internal static Vector2 VelocityVector(FlightLesson flight) => new((float)flight.Horizontal, (float)-flight.Vertical);

    private void Vectors(Vector2 feet)
    {
        Vector2 middle = feet + Vector2.Up * (RocketHeight * .46f);
        float side = ShuttleWidth(RocketHeight) / 2 + 14;
        Arrow(middle + new Vector2(-side, 0), Vector2.Down * (float)(Flight.Gravity * 5 + 16), "Gravity", Ui.Lavender, true);
        if (Flight.Engine)
            Arrow(middle + new Vector2(side, 0), Vector2.Up * (float)(Flight.UpThrust * 5 + 16), "Thrust", Ui.Orange);
        if (Flight.Support > 0)
            Arrow(middle + new Vector2(side, 0), Vector2.Up * (float)(Flight.Support * 5 + 16), "Pad support", Ui.Orange);
        Vector2 velocity = VelocityVector(Flight);
        if (velocity.Length() > .03f)
            Arrow(middle + new Vector2(side + 82, 0), velocity.Normalized() * Mathf.Clamp(velocity.Length() * 4, 17, 119),
                "Velocity", Ui.Mint);
        if (Math.Abs(Flight.Assist) > .08)
            Arrow(feet + new Vector2(0, -RocketHeight - 14), new((float)Flight.Assist * 17, 0), "Alignment", Ui.Orange, Flight.Assist < 0);
    }

    private void Arrow(Vector2 from, Vector2 delta, string label, Color color, bool labelOnLeft = false)
    {
        Vector2 to = from + delta, normal = delta.Normalized();
        DrawLine(from, to, Ui.Ink, 7);
        DrawLine(from, to, color, 3);
        var wing = normal.Orthogonal() * 6;
        DrawColoredPolygon([to + normal * 3, to - normal * 10 + wing, to - normal * 10 - wing], Ui.Ink);
        DrawColoredPolygon([to + normal, to - normal * 8 + wing * .67f, to - normal * 8 - wing * .67f], color);
        float width = ThemeDB.FallbackFont.GetStringSize(label, fontSize: 14).X;
        Vector2 text = to + new Vector2(labelOnLeft ? -width - 11 : 9, delta.Y > 0 ? 14 : -5);
        DrawRect(new(text.X - 3, text.Y - 15, width + 7, 20), Ui.Ink);
        DrawString(ThemeDB.FallbackFont, text, label, fontSize: 14, modulate: color);
    }
}
