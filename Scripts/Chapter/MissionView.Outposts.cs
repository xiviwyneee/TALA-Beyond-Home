using Godot;

namespace TalaRover;

public partial class MissionView
{
    // The relay silhouette is cut from the far-right station in relay-valley.
    private static readonly Vector2[] RelayStationSilhouette =
    [
        new(1785, 482), new(1785, 456), new(1792, 449), new(1807, 449), new(1811, 444),
        new(1819, 441), new(1830, 441), new(1830, 415), new(1834, 409), new(1847, 409),
        new(1853, 414), new(1848, 421), new(1844, 421), new(1844, 440), new(1853, 439),
        new(1855, 427), new(1866, 420), new(1869, 409), new(1878, 403), new(1946, 403),
        new(1954, 410), new(1969, 416), new(1973, 388), new(1979, 378), new(1986, 377),
        new(1988, 361), new(1967, 369), new(1949, 372), new(1937, 369), new(1934, 363),
        new(1936, 348), new(1947, 330), new(1966, 312), new(1959, 308), new(1958, 302),
        new(1962, 299), new(1967, 301), new(1970, 309), new(1985, 301), new(2011, 291),
        new(2021, 293), new(2030, 299), new(2031, 307), new(2026, 321), new(2014, 339),
        new(1999, 355), new(2004, 370), new(2017, 377), new(2022, 386), new(2028, 387),
        new(2033, 396), new(2029, 443), new(2044, 447), new(2050, 456), new(2050, 478)
    ];

    private readonly record struct Scree(double X, float Width, float Rise);

    private static readonly Scree[][] RoadScree =
    [
        [new(12, 1.8f, .43f), new(23.8, 1.35f, .53f), new(32.4, 2.2f, .57f)],
        [new(22.1, 1.55f, .51f), new(34.4, 2.1f, .56f), new(39.9, 1.65f, .78f), new(49.6, 2.15f, .57f)],
        [new(15, 1.75f, .55f), new(26.5, 2.1f, .84f), new(36.7, 2.4f, .91f), new(49.3, 2.18f, .68f)],
        [new(18.6, 1.65f, .51f), new(32.9, 2.2f, .63f), new(43.1, 1.8f, .67f),
         new(51.8, 2.1f, .55f), new(54.25, 1.8f, .72f)],
        [new(14.7, 1.55f, .47f), new(25.3, 2.24f, .83f), new(36.1, 2.05f, .65f),
         new(38.2, 1.4f, .41f), new(40.9, 1.9f, .82f), new(45.4, 1.7f, .63f), new(48.8, 2.1f, .55f)],
        [new(14.3, 2f, .63f), new(23.1, 1.77f, .58f), new(29.2, 2.23f, .77f)]
    ];

    private void DrawRelayStation()
    {
        var tray = Relay.Receiver;
        double offset = MissionIndex == 0 ? .8 : .2;
        Vector2 foot = LocalPoint((tray.Left + tray.Right) * .5 + offset, tray.Bottom - Relay.ReceiverLift - .08);
        if (foot.X - 145 > 1280 || foot.X + 145 < 0) return;
        float pixel = (MissionIndex == 5 ? 4.7f : 4.05f) * scale / 265;
        var sourceFoot = new Vector2(1920, 479);
        var pixels = new Vector2[RelayStationSilhouette.Length];
        var uv = new Vector2[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            Vector2 source = RelayStationSilhouette[i];
            pixels[i] = (foot + (source - sourceFoot) * pixel).Round();
            uv[i] = source / vista.GetSize();
        }
        DrawPolygon(pixels.AsSpan(), [new Color("aba3c2")], uv, vista);
    }

    private void DrawRoadDebris()
    {
        foreach (Scree patch in RoadScree[MissionIndex])
        {
            if (Course.HeightAt(patch.X) is not { } grade) continue;
            Vector2 foot = Point(patch.X, grade - .19);
            float width = patch.Width * scale;
            if (foot.X + width < 0 || foot.X - width > 1280) continue;
            float h = patch.Rise * scale;
            DrawRockFace(new(foot.X - width * .52f, foot.Y - h, width * .72f, h), false, false);
            DrawRockFace(new(foot.X - width * .05f, foot.Y - h * .55f, width * .56f, h * .71f), false, true);
        }
    }

    private void DrawDebrisBank(Rect2 core, bool flip)
    {
        float footWidth = Math.Max(core.Size.X * .9f, scale * .86f);
        float footHeight = Math.Min(core.Size.Y * .27f, scale * .8f);
        DrawRockFace(new(core.Position.X - footWidth * .69f, core.End.Y - footHeight * .84f,
            footWidth, footHeight), false, !flip);
        DrawRockFace(new(core.End.X - footWidth * .25f, core.End.Y - footHeight,
            footWidth * 1.17f, footHeight * 1.07f), false, flip);
        DrawRockFace(core, true, flip);
        DrawRockFace(new(core.Position.X + core.Size.X * .33f, core.End.Y - footHeight * .69f,
            footWidth * .81f, footHeight * .78f), false, !flip);
    }

    private void DrawRockFace(Rect2 box, bool obstacle, bool flip)
    {
        Vector2 At(float x, float y) =>
            box.Position + new Vector2((flip ? 1 - x : x) * box.Size.X, y * box.Size.Y);
        float shoulder = obstacle ? .09f : .5f;
        Vector2[] hull =
        [
            At(0, 1), At(.06f, .79f), At(0, .67f), At(.05f, .42f + shoulder * .33f), At(0, shoulder),
            At(.12f, shoulder * .43f), At(.27f, 0), At(.68f, 0), At(.84f, shoulder * .5f),
            At(1, shoulder * 1.32f), At(.95f, .79f), At(1, 1)
        ];
        Color outline = obstacle ? new("2b223e") : new("473955");
        Color face = obstacle ? new("e8d5ee") : new("ab9eb9");
        Vector2[] uv = hull.Select(p => (p - box.Position) / Math.Max(28, scale * .82f)).ToArray();
        DrawPolygon(hull.AsSpan(), [face], uv, soil);
        DrawColoredPolygon([At(.43f, .03f), At(.68f, .02f), At(.84f, shoulder * .5f),
            At(1, shoulder * 1.32f), At(1, 1), At(.68f, 1), At(.53f, .64f), At(.62f, .34f)],
            new Color(outline, .52f));
        DrawColoredPolygon([At(.12f, shoulder * .43f), At(.27f, 0), At(.45f, .035f), At(.27f, .36f),
            At(.35f, .64f), At(.20f, .88f), At(.15f, .58f), At(.075f, .34f)],
            new Color("bcaacc") { A = obstacle ? .55f : .27f });
        DrawPolyline([At(.27f, .36f), At(.57f, .40f), At(.67f, .55f), At(.87f, .62f)], outline, obstacle ? 2 : 1);
        DrawPolyline([At(.14f, .70f), At(.35f, .62f), At(.50f, .67f), At(.60f, .66f)], outline, 1);
        DrawPolyline(hull, outline, obstacle ? 2 : 1);
        DrawPolyline([hull[5], hull[6], hull[7], hull[8]], obstacle ? new Color("beadd2") : GroundEdge, 1.5f);
    }

    private void DrawDamagedSupport(Rect2 bounds, bool buried)
    {
        if (buried) DrawDebrisBank(bounds, bounds.Size.X < scale * 1.15f);
        float footing = buried ? .63f : 1;
        Vector2 At(float x, float y) => bounds.Position + new Vector2(x * bounds.Size.X, y * bounds.Size.Y);
        DrawColoredPolygon([At(0, footing), At(0, .045f), At(.24f, 0), At(.84f, 0), At(1, .065f), At(1, footing)],
            buried ? new Color("41374e") : SteelShadow);
        float rail = Math.Clamp(bounds.Size.X * .16f, 3, 8);
        DrawLine(At(.13f, .025f), At(.13f, footing), Ui.Ink, rail + 3);
        DrawLine(At(.13f, .025f), At(.13f, footing), Steel, rail);
        DrawLine(At(.9f, .06f), At(.9f, footing), Ui.Ink, rail + 3);
        DrawLine(At(.9f, .06f), At(.9f, footing), Steel, rail);
        DrawPolyline([At(.02f, .052f), At(.24f, .006f), At(.69f, .006f), At(.85f, .03f)], SteelLight, 2);
        for (float y = .08f; y + .23f <= footing; y += .23f)
        {
            DrawLine(At(.15f, y), At(.88f, y + .17f), new Color("b2a4bf"), 2);
            DrawLine(At(.88f, y + .17f), At(.15f, y + .23f), new Color("665779"), 3);
            DrawRect(new Rect2(At(.1f, y) - Vector2.One * 2, new(5, 3)), WarmMetal);
        }
    }
}
