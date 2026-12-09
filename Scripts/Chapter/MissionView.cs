using Godot;
using World = System.Numerics.Vector2;

namespace TalaRover;

public partial class MissionView : Control
{
    private const float Floor = 492;
    private const float DriveScale = 70;
    private static readonly Color GroundTints = new("fff0ff");
    private static readonly Color GroundEdge = new("a390bd");
    private static readonly Color GroundLip = new("66547f");
    private static readonly Color GravelLight = new("887598");
    private static readonly Color StoneShadow = new("3a2d51");
    private static readonly Color SteelShadow = new("443453");
    private static readonly Color Steel = new("78688e");
    private static readonly Color SteelLight = new("bcacc8");
    private static readonly Color WarmMetal = new("e78b59");
    private static readonly Color MedicalTeal = new("138780");
    private static readonly Rect2[] MedicalSites = [new(18, 144, 301, 147), new(353, 76, 311, 215), new(691, 48, 378, 243)];

    private Texture2D vista = null!;
    private Texture2D soil = null!;
    private Texture2D chassis = null!;
    private Texture2D tyre = null!;
    private Texture2D rail = null!;
    private Texture2D battery = null!;
    private Texture2D? medicalStations;
    private IReadOnlyList<GroundPoint[]>? relayLandscape;
    private float viewX, viewY, scale = DriveScale;
    private float gateOpen;
    private bool framed;

    internal RoverDrive Rover { get; set; } = null!;
    internal DriveCourse Course { get; set; } = null!;
    internal RelayDelivery Delivery { get; set; } = null!;
    internal RelayCourse Relay { get; set; } = null!;
    internal MedicalRoute? Medical { get; set; }
    internal int DeliveredCrates { get; set; }
    internal bool Parked { get; set; }
    internal bool Overview { get; set; }
    internal bool CargoLoaded { get; set; } = true;
    internal bool ShowPhysics { get; set; }
    internal bool ReducedMotion { get; set; }
    internal double Angle { get; set; }
    internal double Speed { get; set; }
    internal World Pivot { get; set; }
    internal World Muzzle { get; set; }
    internal IReadOnlyList<World> AimGuide { get; set; } = Array.Empty<World>();
    internal bool ScanActive { get; set; }
    internal int CollectedRewardMask { get; set; }
    internal Vector2? PullOffset { get; set; }
    internal bool PullValid { get; set; }
    internal float MuzzleHitRadius => Math.Max(21, (float)RelayDelivery.CapsuleRadius * scale + 10);
    internal float Deploy { get; set; }
    internal int MissionIndex { get; set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Nearest;
        TextureRepeat = TextureRepeatEnum.Enabled;
        vista = Art.Load(Medical == null ? "relay-valley" : "medical-basin");
        if (!Relay.OpensServiceGate)
        {
            var ground = Relay.Terrain[0];
            var edge = ground[^1];
            relayLandscape = [ [..ground, new(edge.X + 1.6, edge.Y), new(edge.X + 3.4, edge.Y - .16),
                new(edge.X + 6.2, edge.Y - .48), new(edge.X + 10, edge.Y - .55)] ];
        }
        if (Medical != null)
            medicalStations = Art.Load("medical-stations");
        soil = Art.Load("chapter-regolith");
        chassis = Art.Load("chapter-rover-body");
        tyre = Art.Load("chapter-rover-wheel");
        rail = Art.Load("chapter-cargo-rail");
        battery = Art.Load("chapter-battery");
        if (Rover is not null) UpdateCamera(0, snap: true);
    }

    internal Vector2 ScreenPoint(World world) =>
        new(640 + (world.X - viewX) * scale, Floor - (world.Y - viewY) * scale);

    internal void UpdateCamera(double dt, bool snap = false)
    {
        if (Relay.OpensServiceGate)
            gateOpen = snap || ReducedMotion ? (Rover.GateClosed ? 0 : 1) :
                Mathf.MoveToward(gateOpen, Rover.GateClosed ? 0 : 1, (float)dt * 1.8f);
        // Keep the world under the cursor fixed throughout a drag.
        bool launcherParked = Parked;
        if (launcherParked && PullOffset.HasValue && framed)
        {
            QueueRedraw();
            return;
        }

        var grade = Course.HeightAt(Rover.Position.X);
        float aimY = grade.HasValue ? (float)grade.Value : framed ? viewY : Rover.Position.Y - .85f;
        float lead = 3.1f + Mathf.Clamp(Rover.Velocity.X * .32f, -1.2f, 2.6f);
        float aimX = Rover.Position.X + lead;
        float aimScale = DriveScale;
        bool steadyAim = launcherParked && Deploy >= 1 && Delivery.CanLaunch && Delivery.LastShot == null;
        bool overviewActive = launcherParked && Overview;
        if (launcherParked)
        {
            (aimX, aimY, aimScale) = overviewActive ? DeliveryOverview() : DeliveryFraming(trackCapsule: true);
        }

        float follow = snap || !framed || ReducedMotion || overviewActive || steadyAim ? 1 :
            1 - Mathf.Exp(-(launcherParked ? 11 : 5.8f) * (float)dt);
        viewX = Mathf.Lerp(viewX, aimX, follow);
        viewY = Mathf.Lerp(viewY, aimY, follow);
        scale = Mathf.Lerp(scale, aimScale, follow);
        framed = true;
        QueueRedraw();
    }

    private (float X, float Y, float Scale) DeliveryFraming(bool trackCapsule)
    {
        float left = Rover.Position.X - 2.65f;
        float farEdge = (float)Math.Max(Relay.Receiver.Right + Relay.ReceiverTravel,
            Relay.Obstacles.Max(obstacle => obstacle.Bounds.Right));
        float right = (float)Relay.LaunchX + farEdge + .62f;
        float zoom = Math.Min(63, 1170 / (right - left));
        float gradeLine = 467;
        if (trackCapsule && !ReducedMotion && Delivery.Active && Delivery.LastShot is { } shot)
        {
            // Keep the bay and tray planted for ordinary arcs. Open the frame gently for very high shots.
            float altitude = Math.Max(1, shot.Position.Y + Math.Max(0, shot.Velocity.Y) * .2f);
            zoom = Mathf.Clamp(390 / altitude, zoom * .76f, zoom);
            gradeLine += Mathf.Clamp(altitude * zoom - 360, 0, 51);
        }
        return ((left + right) * .5f, (float)Relay.LaunchY + (gradeLine - Floor) / zoom, zoom);
    }

    private (float X, float Y, float Scale) DeliveryOverview()
    {
        double left = Rover.Position.X - 4.5;
        double right = Relay.LaunchX + Math.Max(Relay.Receiver.Right + Relay.ReceiverTravel,
            Relay.Obstacles.Select(item => item.Bounds.Right).DefaultIfEmpty().Max()) + 2.4;
        double bottom = Relay.Terrain.SelectMany(profile => profile).Min(point => point.Y) - .5;
        double upward = Relay.RecommendedSpeed * Math.Sin(Relay.RecommendedAngle * Math.PI / 180);
        double apex = 2 + upward * upward / (2 * RelayDelivery.Gravity);
        double top = Math.Max(apex, Math.Max(Relay.Receiver.Top + Relay.ReceiverLift + Relay.UpperDockRise,
            Relay.Obstacles.Select(item => item.Bounds.Top).DefaultIfEmpty().Max())) + 1;
        if (ScanActive && AimGuide.Count > 0)
        {
            left = Math.Min(left, Relay.LaunchX + AimGuide.Min(point => point.X) - 1);
            right = Math.Max(right, Relay.LaunchX + AimGuide.Max(point => point.X) + 1);
            bottom = Math.Min(bottom, AimGuide.Min(point => point.Y) - .5);
            top = Math.Max(top, AimGuide.Max(point => point.Y) + .5);
        }

        float zoom = (float)Math.Min(DriveScale, Math.Min(1144 / (right - left), 418 / (top - bottom)));
        zoom = Math.Min(zoom, DeliveryFraming(trackCapsule: false).Scale * .78f);
        return ((float)((left + right) * .5), (float)(Relay.LaunchY + (top + bottom) * .5) + (340 - Floor) / zoom, zoom);
    }

    public override void _Draw()
    {
        if (!framed || Rover is null) return;
        DrawBackdrop();
        DrawRearScaffold();
        if (Medical == null) DrawRelayStation();
        else DrawMedicalStations();
        if (relayLandscape != null) DrawTerrain(relayLandscape, Relay.LaunchX, Relay.LaunchY);
        DrawRoadDebris();
        DrawTerrain(Course.Terrain);
        if (Medical != null && MissionIndex == 3) DrawMedicalBridge();
        if (Course.LooseSurface is { } surface) DrawLooseSurface(surface);
        DrawMarkers();
        if (!Parked) DrawRouteRewards();
        foreach (var obstacle in Delivery.Obstacles)
            DrawStructure(obstacle);
        DrawReceiver();
        DrawRover();
        DrawFlight();
        if (ShowPhysics) DrawVectors();
        if (Parked && !Overview) DrawReceiverDirection();
    }

    private World LocalToWorld(World local) => new(local.X + (float)Relay.LaunchX, local.Y + (float)Relay.LaunchY);
    private Vector2 Point(double x, double y) => ScreenPoint(new World((float)x, (float)y));
    private Vector2 LocalPoint(double x, double y) => Point(Relay.LaunchX + x, Relay.LaunchY + y);

    private void DrawBackdrop()
    {
        float distance = Mathf.Max(0, viewX - (float)Course.StartX);
        float cropWidth = Medical != null ? 1112 : 1470;
        float start = Medical != null ? (MissionIndex == 4 ? 48 : 0) : MissionIndex == 5 ? 274 : MissionIndex * 90;
        float rightEdge = Medical == null ? 1780 : vista.GetWidth();
        float slice = Mathf.Clamp(start + distance * (Medical == null ? 4.7f : 1.85f), 0, rightEdge - cropWidth);
        float y = Mathf.Clamp((viewY - (float)Course.ParkY) * 2.2f, -18, 24);
        DrawRect(new Rect2(0, 0, 1280, 720), new Color("110e27"));
        DrawTextureRectRegion(vista, new Rect2(0, -13 - y, 1280, 684),
            new Rect2(slice, 0, cropWidth, vista.GetHeight()), Medical == null ? new Color("aa9cb8") : new Color("bbc1cc"));
        // Keep the distant panorama behind the readable collision silhouettes.
        DrawRect(new Rect2(0, 0, 1280, 581), new Color("1c14262c"));
    }

    private void DrawMedicalStations()
    {
        if (Medical == null || medicalStations == null) return;
        for (int i = 0; i < Medical.Stops.Count; i++)
        {
            var stop = Medical.Stops[i];
            bool clinic = MissionIndex == 4;
            float width = (clinic ? 6.2f : 4.55f) * scale;
            var feet = Point(stop.Center, stop.Grade) - new Vector2(0, width * .065f);
            if (feet.X + width * .58f < 0 || feet.X - width * .58f > 1280) continue;
            var grade = Point(stop.Center, stop.Grade);
            DrawColoredPolygon([feet - new Vector2(width * .49f, 6), feet + new Vector2(width * .51f, -6),
                grade + new Vector2(width * .56f, 0), grade - new Vector2(width * .55f, 0)], new Color("4b4160"));
            DrawLine(feet + new Vector2(-width * .47f, 0), feet + new Vector2(width * .47f, 0), Ui.Ink, 4);
            var source = MedicalSites[clinic ? 2 : i];
            var size = source.Size * (width / source.Size.X);
            DrawTextureRectRegion(medicalStations, new Rect2(feet - new Vector2(width / 2, size.Y), size), source);
        }

        if (Relay.OpensServiceGate) return;
        var tray = Relay.Receiver;
        Vector2 foot = LocalPoint((tray.Left + tray.Right) * .5 + .45, tray.Bottom);
        if (foot.X is < -170 or > 1450) return;
        var annex = MedicalSites[0];
        var annexSize = annex.Size * (3.8f * scale / annex.Size.X);
        DrawTextureRectRegion(medicalStations, new Rect2(foot - annexSize * new Vector2(.5f, 1), annexSize),
            annex, new Color("c9b6c6"));
    }

    private void DrawMedicalBridge()
    {
        const double start = 34.5, end = 44.8;
        foreach (var deck in Course.Terrain)
        {
            var top = deck.Where(point => point.X >= start && point.X <= end)
                .Select(point => Point(point.X, point.Y)).ToArray();
            if (top.Length < 2 || top[0].X > 1300 || top[^1].X < -20) continue;
            float depth = scale * .29f;
            Vector2[] face = [..top, ..top.Reverse().Select(point => point + Vector2.Down * depth)];
            DrawColoredPolygon(face, SteelShadow);
            DrawPolyline(top.Select(point => point + Vector2.Down * (depth - 2)).ToArray(), Ui.Ink, 4);
            DrawPolyline(top.Select(point => point + Vector2.Down).ToArray(), SteelLight, 3);
            for (int i = 1; i < top.Length - 1; i += 3)
                DrawRect(new Rect2(top[i] + new Vector2(-2, 4), new(5, 3)), WarmMetal);
        }
    }

    private void DrawLooseSurface(DriveSurface surface)
    {
        if (Course.HeightAt(surface.StartX) is not { } startGrade || Course.HeightAt(surface.EndX) is not { } endGrade) return;
        Vector2 edge = Point(surface.StartX, startGrade);
        Vector2 exit = Point(surface.EndX, endGrade);
        if (edge.X > 1320 || exit.X < -40) return;
        var bed = Course.Terrain[0].Where(point => point.X > surface.StartX && point.X < surface.EndX)
            .Select(point => Point(point.X, point.Y)).ToArray();
        Vector2[] top = [edge, ..bed, exit];
        float depth = Math.Max(8, scale * .21f);
        Vector2[] face = [..top, ..top.Reverse().Select((point, index) =>
            point + Vector2.Down * (depth + index % 4))];
        DrawColoredPolygon(face, new Color("786a80"));
        DrawPolyline(top, new Color("a696aa"), 2);
        for (int i = 0; i < top.Length; i++)
        {
            var at = top[i];
            if (at.X < 0 || at.X > 1280) continue;
            DrawRect(new Rect2(at + new Vector2(2, depth * .26f), new(scale * .11f, 2)), new Color("a096a4"));
            DrawRect(new Rect2(at + new Vector2(-3, depth * .66f), new(scale * .09f, 2)), new Color("574d63"));
        }
        if (edge.X is > -80 and < 1360)
        {
            Beacon(edge, Ui.Orange);
            double labelX = Relay.OpensServiceGate ? surface.StartX + 2.1 : surface.StartX;
            Sign(Point(labelX, Course.HeightAt(labelX) ?? startGrade), "LOOSE REGOLITH", Ui.Orange);
        }
    }

    private void DrawRearScaffold()
    {
        if (MissionIndex is not (2 or 4)) return;
        foreach (var beam in Relay.Obstacles.Where(obstacle => obstacle.Kind == DeliveryObstacleKind.Beam))
        {
            var span = beam.Bounds;
            foreach (double edge in new[] { span.Left + .48, span.Right - .46 })
            {
                // A far-plane leg carries the canopy behind the unobstructed flight corridor.
                var joint = LocalPoint(edge, span.Bottom);
                var top = LocalPoint(edge + .42, span.Bottom - .22);
                var foot = LocalPoint(edge + .42, Relay.Terrain[0].Min(point => point.Y) - .15);
                float width = Math.Max(4, scale * .24f);
                DrawLine(joint, top, new Color("382b52"), width + 3);
                DrawLine(top, foot, new Color("382b52"), width + 3);
                DrawLine(top, foot, new Color("665777"), width * .54f);
                DrawLine(top, LocalPoint(edge + .93, span.Bottom - 1.15), new Color("59486d"), width * .5f);
            }
        }
    }

    private void DrawTerrain(IReadOnlyList<GroundPoint[]> profiles, double offsetX = 0, double offsetY = 0)
    {
        foreach (var profile in profiles)
        {
            // Keep adjacent off-screen endpoints so the same segment crosses the screen edge.
            var top = new List<Vector2>();
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                var left = Point(profile[i].X + offsetX, profile[i].Y + offsetY);
                var right = Point(profile[i + 1].X + offsetX, profile[i + 1].Y + offsetY);
                if (right.X < -64 || left.X > 1344) continue;
                if (top.Count == 0) top.Add(left);
                top.Add(right);
            }
            if (top.Count < 2) continue;
            float bottom = Math.Max(725, top.Max(point => point.Y) + 64);
            Vector2[] face = [..top, new(top[^1].X, bottom), new(top[0].X, bottom)];
            Vector2[] uv = face.Select(vertex => new Vector2(
                ((vertex.X - 640) / scale + viewX) / 4.1f, (vertex.Y - Floor - viewY * scale) / scale / 2.9f)).ToArray();
            Color[] tint = [GroundTints];
            DrawPolygon(face, tint, uv, soil);
            var shelf = top.Select(p => p + Vector2.Down * Math.Max(4, scale * .12f)).Reverse();
            DrawColoredPolygon([..top, ..shelf], GroundLip);
            DrawPolyline(top.ToArray(), GroundEdge, 1.5f);
            DrawSurfaceStone(top);
        }
    }

    private void DrawSurfaceStone(List<Vector2> top)
    {
        for (int i = 1; i < top.Count; i++)
        {
            var a = top[i - 1];
            var b = top[i];
            float run = b.X - a.X;
            if (run <= 0) continue;
            const float gap = .53f;
            float worldStart = (a.X - 640) / scale + viewX;
            float worldEnd = (b.X - 640) / scale + viewX;
            int first = Mathf.CeilToInt(worldStart / gap);
            for (int j = first; j * gap < worldEnd; j++)
            {
                float variant = Mathf.PosMod(j * 13, 17) / 16f;
                var at = a.Lerp(b, (j * gap - worldStart) / (worldEnd - worldStart));
                at += Vector2.Down * Math.Max(4, scale * (.12f + variant * .08f));
                float w = Math.Max(4, scale * (.08f + variant * .13f));
                if (at.X + w > top[^1].X) continue;
                float h = Math.Max(1, w * (.17f + variant * .13f));
                DrawColoredPolygon([at, at + new Vector2(w * .36f, -h), at + new Vector2(w, .6f),
                    at + new Vector2(w * .76f, h), at + new Vector2(w * .12f, h)], StoneShadow);
                DrawLine(at, at + new Vector2(w * .36f, -h), GravelLight, 1);
            }
        }
    }

    private void DrawMarkers()
    {
        if (Medical is { } medical)
        {
            for (int i = 0; i < medical.Stops.Count; i++)
            {
                var stop = medical.Stops[i];
                var color = i < DeliveredCrates ? Ui.Mint : i == DeliveredCrates ? Ui.Orange : Ui.Lavender;
                DrawBay(stop.MinX, stop.MaxX, stop.Grade, color, Parked ? null : stop.Name.ToUpperInvariant());
            }
            var edge = Course.Terrain[^1][^1];
            Vector2 limit = Point(edge.X, edge.Y);
            if (!Parked && limit.X is >= 0 and <= 1280)
            {
                Beacon(limit, Ui.Orange);
                Sign(limit, "ROAD ENDS", Ui.Orange);
            }
        }
        else DrawBay(Course.ParkMin, Course.ParkMax, Course.ParkY,
            Parked ? Ui.Mint : Ui.Orange, Parked ? null : "DELIVERY AREA");

        if (!Parked && Course.CheckpointX > Course.StartX + 1 && Course.CheckpointX < Course.ParkMin - 1 &&
            Course.HeightAt(Course.CheckpointX) is { } checkpointGrade)
        {
            Vector2 checkpoint = Point(Course.CheckpointX, checkpointGrade);
            if (checkpoint.X is > -50 and < 1330)
            {
                Beacon(checkpoint, Rover.HasCheckpoint ? Ui.Mint : Ui.Lavender);
                Sign(checkpoint, Rover.HasCheckpoint ? "CHECKPOINT SET" : "CHECKPOINT", Ui.Lavender);
            }
        }

        if (!Parked)
        {
            for (int i = 0; i + 1 < Course.Terrain.Count; i++)
            {
                var edge = Course.Terrain[i][^1];
                if (Course.Terrain[i + 1][0].X - edge.X < .75) continue;
                var at = Point(edge.X, edge.Y);
                if (at.X is < -60 or > 1340) continue;
                Beacon(at, Ui.Orange);
                Sign(at, "GAP AHEAD", Ui.Orange);
            }
        }
    }

    private void DrawBay(double min, double max, double grade, Color light, string? name)
    {
        Vector2 left = Point(min, grade);
        Vector2 right = Point(max, grade);
        if (right.X < -20 || left.X > 1300) return;
        DrawLine(left + Vector2.Down * 5, right + Vector2.Down * 5, new Color("76617c"), 7);
        DrawLine(left + Vector2.Down * 3, right + Vector2.Down * 3, light.Darkened(.34f), 2);
        Beacon(left, light);
        Beacon(right, light);
        if (name != null) Sign(left, name, light);
    }

    private void Beacon(Vector2 ground, Color light)
    {
        float h = Math.Max(16, scale * .57f);
        DrawLine(ground, ground - new Vector2(0, h), Ui.Ink, 7);
        DrawLine(ground, ground - new Vector2(0, h), Steel, 3);
        DrawRect(new Rect2(ground.X - 5, ground.Y - h - 2, 10, 7), Ui.Ink);
        DrawRect(new Rect2(ground.X - 3, ground.Y - h, 6, 3), light);
        DrawRect(new Rect2(ground.X - 5, ground.Y - 2, 10, 3), SteelShadow);
    }

    private void DrawRouteRewards()
    {
        foreach (var reward in MissionRun.RouteRewards(MissionIndex))
        {
            if ((CollectedRewardMask & reward.Bit) != 0 || Course.HeightAt(reward.X) is not { } grade) continue;
            Vector2 ground = Point(reward.X, grade);
            if (ground.X is < -24 or > 1304) continue;
            Vector2 center = Point(reward.X, grade + .94).Round();
            DrawLine(ground, center + Vector2.Down * 8, SteelShadow, 3);
            DrawRect(new Rect2(ground.X - 7, ground.Y - 1, 14, 3), Ui.Ink);
            DrawColoredPolygon([center + new Vector2(-9, -10), center + new Vector2(8, -10),
                center + new Vector2(12, -6), center + new Vector2(12, 8), center + new Vector2(8, 11),
                center + new Vector2(-11, 11), center + new Vector2(-13, 8), center + new Vector2(-13, -6)], Ui.Ink);
            DrawRect(new Rect2(center.X - 9, center.Y - 7, 18, 13), SteelShadow);
            DrawRect(new Rect2(center.X - 6, center.Y - 5, 12, 8), Steel);
            DrawRect(new Rect2(center.X - 4, center.Y - 3, 8, 5), Ui.Mint);
            DrawRect(new Rect2(center.X - 2, center.Y - 2, 4, 3), Ui.Ink);
            DrawRect(new Rect2(center.X - 8, center.Y + 6, 4, 2), Ui.Orange);
            DrawRect(new Rect2(center.X + 4, center.Y + 6, 4, 2), Ui.Orange);
        }
    }

    private void Sign(Vector2 ground, string text, Color color)
    {
        float height = Math.Max(42, scale * .96f);
        float width = ThemeDB.FallbackFont.GetStringSize(text, fontSize: 14).X;
        var basePoint = ground - new Vector2(width / 2, height);
        DrawRect(new Rect2(basePoint - new Vector2(6, 16), new Vector2(width + 12, 23)), Ui.Ink);
        DrawLine(basePoint + new Vector2(-6, 7), basePoint + new Vector2(width + 6, 7), SteelLight, 1);
        DrawString(ThemeDB.FallbackFont, basePoint, text, fontSize: 14, modulate: color);
    }

    private Rect2 Shape(DeliveryRect rect) =>
        new(LocalPoint(rect.Left, rect.Top), LocalPoint(rect.Right, rect.Bottom) - LocalPoint(rect.Left, rect.Top));

    private void DrawStructure(DeliveryObstacle obstacle)
    {
        Rect2 rect = Shape(obstacle.Bounds);
        if (rect.End.X < -20 || rect.Position.X > 1300) return;
        if (obstacle.Kind == DeliveryObstacleKind.Gate)
        {
            float height = Mathf.Lerp(rect.Size.Y, Math.Max(4, scale * .1f), gateOpen);
            var gate = new Rect2(rect.Position.X, rect.End.Y - height, rect.Size.X, height);
            DrawRect(gate.Grow(2), Ui.Ink);
            DrawRect(gate, Steel);
            DrawRect(new Rect2(gate.Position, new(3, height)), SteelLight);
            DrawRect(new Rect2(gate.Position, new(gate.Size.X, 4)), WarmMetal);
            Vector2 basePoint = new(rect.GetCenter().X, rect.End.Y);
            DrawRect(new Rect2(basePoint - new Vector2(17, 4), new(34, 7)), SteelShadow);
            Sign(new Vector2(rect.GetCenter().X, Rover.GateClosed ? rect.Position.Y : rect.End.Y),
                Rover.GateClosed ? "GATE LOCKED" : "GATE OPEN", Rover.GateClosed ? Ui.Orange : Ui.Mint);
            return;
        }
        if (obstacle.Kind == DeliveryObstacleKind.Rock)
        {
            DrawDebrisBank(rect, obstacle.Bounds.Top > 2.1);
            return;
        }
        if (obstacle.Kind == DeliveryObstacleKind.Support && MissionIndex is 1 or 5)
        {
            DrawDamagedSupport(rect, MissionIndex == 5);
            return;
        }
        DrawRect(rect, Ui.Ink);
        var skin = rect.Grow(-2);
        if (skin.Size.X < 1 || skin.Size.Y < 1) return;
        bool crate = obstacle.Kind == DeliveryObstacleKind.Crate;
        bool fragile = obstacle.Kind == DeliveryObstacleKind.Fragile;
        DrawRect(skin, crate ? new Color("a35c4e") : SteelShadow);
        var rh = Math.Min(4, skin.Size.Y * .24f);
        DrawRect(new Rect2(skin.Position, new(skin.Size.X, rh)), crate ? WarmMetal : SteelLight);
        if (obstacle.Kind == DeliveryObstacleKind.Beam)
        {
            DrawRect(new Rect2(skin.Position.X, skin.End.Y - 3, skin.Size.X, 3), Steel);
            for (float x = skin.Position.X + 8; x < skin.End.X - 7; x += 34)
            {
                DrawRect(new Rect2(x, skin.Position.Y + rh + 2, 9, 2), WarmMetal);
                DrawRect(new Rect2(x + 1, skin.Position.Y + rh + 2, 2, 1), SteelLight);
            }
            return;
        }

        if (crate || fragile)
        {
            DrawLine(skin.Position + new Vector2(4, 4), skin.End - new Vector2(4, 4), WarmMetal, 3);
            DrawLine(new Vector2(skin.End.X - 4, skin.Position.Y + 4),
                new Vector2(skin.Position.X + 4, skin.End.Y - 4), WarmMetal, 3);
        }
        else
        {
            float border = Math.Clamp(skin.Size.X * .15f, 3, 7);
            DrawRect(new Rect2(skin.Position, new(border, skin.Size.Y)), Steel);
            DrawRect(new Rect2(skin.End.X - border, skin.Position.Y, border, skin.Size.Y), Steel);
            DrawRect(new Rect2(skin.Position.X + 1, skin.Position.Y + 2, 1, skin.Size.Y - 3), SteelLight);
            float bay = Math.Max(16, Math.Min(38, skin.Size.X * 1.4f));
            for (float y = skin.Position.Y + 5; y + 8 < skin.End.Y; y += bay)
            {
                float end = Math.Min(y + bay, skin.End.Y);
                float left = skin.Position.X + border, right = skin.End.X - border;
                DrawLine(new Vector2(left, y), new Vector2(right, end), Ui.Ink, 5);
                DrawLine(new Vector2(left, y), new Vector2(right, end), SteelLight, 2);
                DrawLine(new Vector2(right, y), new Vector2(left, end), Steel, 2);
                DrawRect(new Rect2(skin.Position.X, y - 2, border + 3, 4), WarmMetal);
                DrawRect(new Rect2(right - 2, y - 2, border + 2, 4), SteelLight);
            }
        }
    }

    private void DrawReceiver()
    {
        if (Relay.ReceiverTravel > 0) DrawReceiverRail();
        if (Relay.ReceiverLift > 0) DrawReceiverLift();
        var rect = Shape(Delivery.Receiver);
        if (rect.End.X < -20 || rect.Position.X > 1300) return;
        float foot = Math.Max(6, scale * .31f);
        float ledge = Math.Max(7, scale * .18f);
        Color light = Delivery.Delivered ? Ui.Mint : Ui.Orange;
        float center = rect.GetCenter().X;
        if (Relay.OpensServiceGate)
        {
            double x = (Relay.Receiver.Left + Relay.Receiver.Right) * .5;
            var basePoint = Point(Relay.LaunchX + x, Course.HeightAt(Relay.LaunchX + x) ?? Relay.LaunchY);
            DrawLine(basePoint, new Vector2(center, rect.End.Y), SteelShadow, 18);
            DrawLine(basePoint - new Vector2(3, 0), new Vector2(center - 3, rect.End.Y), SteelLight, 5);
            DrawRect(new Rect2(basePoint - new Vector2(14, 7), new(28, 8)), Steel);
        }
        DrawRect(new Rect2(rect.Position.X + 5, rect.End.Y - 3, rect.Size.X - 10, foot + 5), Ui.Ink);
        DrawRect(new Rect2(rect.Position.X + 8, rect.End.Y + 1, rect.Size.X - 16, foot), Steel);
        DrawRect(new Rect2(center - 11, rect.End.Y + 3, 22, foot - 3), SteelShadow);
        DrawRect(new Rect2(center - 4, rect.End.Y + 4, 8, 2), light);
        DrawColoredPolygon([rect.Position - new Vector2(ledge, 0), rect.Position + new Vector2(2, 0),
            rect.End - new Vector2(rect.Size.X - 12, 0), rect.End - new Vector2(12, 0),
            new Vector2(rect.End.X - 2, rect.Position.Y), new Vector2(rect.End.X + ledge, rect.Position.Y),
            new Vector2(rect.End.X - 6, rect.End.Y + 7), new Vector2(rect.Position.X + 6, rect.End.Y + 7)], Ui.Ink);
        DrawPolyline([rect.Position - new Vector2(ledge - 2, -2), new(rect.Position.X + 12, rect.End.Y + 2),
            new(rect.End.X - 12, rect.End.Y + 2), new(rect.End.X + ledge - 2, rect.Position.Y + 2)], WarmMetal, 5);
        DrawLine(new Vector2(rect.Position.X + 10, rect.End.Y - 1),
            new Vector2(rect.End.X - 10, rect.End.Y - 1), SteelLight, 3);
        foreach (float x in new[] { rect.Position.X - ledge, rect.End.X + ledge })
        {
            DrawRect(new Rect2(x - 5, rect.Position.Y - 4, 10, 7), Ui.Ink);
            DrawRect(new Rect2(x - 3, rect.Position.Y - 2, 6, 3), light);
        }
        if (Delivery.Delivered)
            DrawCapsule(new Vector2(rect.GetCenter().X, rect.End.Y - (float)RelayDelivery.CapsuleRadius * scale), 0);
        var anchor = Shape(Relay.Receiver);
        Sign(new Vector2(anchor.GetCenter().X, rect.Position.Y - 8), ReceiverName, light);
    }

    private void DrawReceiverRail()
    {
        var receiver = Relay.Receiver;
        double travel = Relay.ReceiverTravel + .19;
        Vector2 left = LocalPoint(receiver.Left - travel, receiver.Bottom) + new Vector2(0, scale * .35f);
        Vector2 right = LocalPoint(receiver.Right + travel, receiver.Bottom) + new Vector2(0, scale * .35f);
        DrawLine(left, right, Ui.Ink, 10);
        DrawLine(left, right, Steel, 6);
        DrawLine(left - Vector2.Down * 2, right - Vector2.Down * 2, SteelLight, 2);
        foreach (var end in new[] { left, right })
        {
            DrawRect(new Rect2(end - new Vector2(4, 8), new(8, 13)), Ui.Ink);
            DrawRect(new Rect2(end - new Vector2(2, 6), new(4, 8)), WarmMetal);
        }
    }

    private void DrawReceiverLift()
    {
        var tray = Relay.Receiver;
        double foundation = tray.Bottom - Relay.ReceiverLift - .06;
        foreach (double x in new[] { tray.Left + .25, tray.Right - .25 })
        {
            Vector2 foot = LocalPoint(x, foundation);
            Vector2 head = LocalPoint(x, tray.Bottom + Relay.ReceiverLift + Relay.UpperDockRise + .24);
            float width = Math.Max(5, scale * .19f);
            DrawLine(foot, head, Ui.Ink, width + 4);
            DrawLine(foot, head, Steel, width);
            DrawLine(foot + Vector2.Left, head + Vector2.Left, SteelLight, 2);
            DrawRect(new Rect2(foot - new Vector2(width, 5), new(2 * width, 6)), SteelShadow);
            DrawRect(new Rect2(head - new Vector2(width * .5f, 2), new(width, 5)), WarmMetal);
            Vector2 lowerDock = LocalPoint(x, tray.Bottom + .11);
            DrawRect(new Rect2(lowerDock - new Vector2(width * .5f, 2), new(width, 5)),
                Delivery.Received > 0 ? Ui.Mint : SteelLight);
        }
    }

    private string ReceiverName => MissionIndex switch
    {
        3 => "GATE RECEIVER",
        4 => "CLINIC TRAY",
        5 when Delivery.Received == 0 => "LOWER DOCK",
        5 => "UPPER DOCK",
        _ => $"RELAY {(char)('A' + MissionIndex)}"
    };

    private void DrawReceiverDirection()
    {
        var tray = Shape(Delivery.Receiver);
        var target = new Vector2(tray.GetCenter().X, tray.Position.Y);
        var visible = new Rect2(48, 112, 1184, 422);
        if (visible.HasPoint(target)) return;

        var direction = target.X < visible.Position.X ? Vector2.Left :
            target.X > visible.End.X ? Vector2.Right : target.Y < visible.Position.Y ? Vector2.Up : Vector2.Down;
        bool pointsLeft = direction == Vector2.Left;
        float width = MissionIndex == 5 ? 146 : 116;
        var panel = new Rect2(
            Mathf.Clamp(target.X - width / 2, 33, 1247 - width), Mathf.Clamp(target.Y - 14, 127, 526), width, 28);
        Color accent = Delivery.Delivered ? Ui.Mint : Ui.Orange;
        DrawRect(panel, Ui.Ink);
        DrawRect(panel, SteelShadow, filled: false, width: 1);
        DrawString(ThemeDB.FallbackFont, panel.Position + new Vector2(pointsLeft ? 31 : 11, 19),
            ReceiverName, fontSize: 14, modulate: accent);
        Vector2 icon = panel.Position + new Vector2(pointsLeft ? 15 : width - 18, 14);
        DrawColoredPolygon([icon + direction * 6, icon - direction * 4 + direction.Orthogonal() * 4,
            icon - direction * 4 - direction.Orthogonal() * 4], accent);
    }

    private void DrawRover()
    {
        Vector2 center = ScreenPoint(Rover.Position);
        Vector2 rear = ScreenPoint(Rover.RearWheel);
        Vector2 front = ScreenPoint(Rover.FrontWheel);
        float wheel = (float)RoverDrive.WheelRadius * 2 * scale;
        float spin = (float)Rover.WheelSpin;
        float pitch = -(float)Rover.Pitch;
        Wheel(rear + new Vector2(5, -2), wheel * .97f, spin, new Color("776786"));
        Wheel(front + new Vector2(5, -2), wheel * .97f, spin, new Color("776786"));
        foreach (var (hub, offset) in new[] { (rear, -1.08f), (front, 1.08f) })
        {
            Vector2 upper = center + (new Vector2(offset, -.04f) * scale).Rotated(pitch);
            DrawStrut(upper, hub);
            Wheel(hub, wheel, spin, Colors.White);
        }

        DrawSetTransform(center.Round(), pitch);
        const float width = 3.42f;
        DrawTextureRect(chassis, new Rect2(-width * .5f * scale, -.73f * scale, width * scale, 1.1f * scale), false);
        if (Medical != null && (CargoLoaded || Parked))
        {
            int remaining = Medical.Stops.Count - DeliveredCrates;
            for (int i = 0; i < remaining; i++)
                DrawMedicalCase(new Vector2(-1.27f + i * .55f, -.36f) * scale, .51f * scale);
        }
        DrawSetTransform(Vector2.Zero);

        if (Medical != null && !Parked && Deploy == 0) return;

        if (Deploy > 0)
        {
            foreach (int direction in new[] { -1, 1 })
            {
                float bodyX = Rover.Position.X + direction * 1.52f;
                Vector2 pivot = Point(bodyX, Rover.Position.Y - .16f);
                Vector2 basePoint = Point(bodyX + direction * .34f, Relay.LaunchY);
                Vector2 toe = pivot.Lerp(basePoint, Deploy);
                DrawStrut(pivot, toe);
                DrawRect(new Rect2(toe.X - 9, toe.Y - 3, 18, 4), Ui.Ink);
                DrawRect(new Rect2(toe.X - 7, toe.Y - 2, 14, 2), WarmMetal);
            }
        }

        Vector2 origin = ScreenPoint(Pivot);
        Vector2 end = ScreenPoint(Muzzle);
        if (Deploy < 1)
        {
            // The rail travels between the stow saddle and its calibrated firing position.
            Vector2 stowed = center + (new Vector2(-1.05f, -.62f) * scale).Rotated(pitch);
            float angle = Mathf.LerpAngle(pitch, (end - origin).Angle(), Deploy);
            origin = stowed.Lerp(origin, Deploy);
            end = origin + (Vector2.Right * scale).Rotated(angle);
        }
        Vector2 saddle = center + (new Vector2(-.37f, 0) * scale).Rotated(pitch);
        DrawStrut(saddle, origin);
        DrawRail(origin, end);
        if (CargoLoaded && Parked && Deploy >= 1 && Delivery.CanLaunch && PullOffset == null)
            DrawCapsule(end, (end - origin).Angle());
    }

    private void DrawMedicalCase(Vector2 centered, float width)
    {
        float pixel = width / 30;
        Vector2 origin = (centered - Vector2.One * width * .5f).Round();
        Rect2 Part(float x, float y, float w, float h) => new(origin + new Vector2(x, y) * pixel, new Vector2(w, h) * pixel);
        DrawRect(Part(0, 4, 30, 23), Ui.Ink);
        DrawRect(Part(3, 1, 24, 28), Ui.Ink);
        DrawRect(Part(2, 6, 26, 19), WarmMetal);
        DrawRect(Part(6, 4, 18, 23), SteelLight);
        DrawRect(Part(6, 4, 18, 18), Ui.Ivory);
        DrawRect(Part(11, 1, 8, 3), WarmMetal);
        DrawRect(Part(12, 11, 7, 3), MedicalTeal);
        DrawRect(Part(14, 9, 3, 7), MedicalTeal);
        DrawRect(Part(4, 23, 22, 3), SteelShadow);
    }

    private void DrawStrut(Vector2 from, Vector2 to)
    {
        float width = Math.Max(4, scale * .12f);
        DrawLine(from, to, Ui.Ink, width);
        DrawLine(from, to, SteelLight, Math.Max(2, width * .45f));
        DrawLine(from, from.Lerp(to, .36f), WarmMetal, Math.Max(3, width * .65f));
    }

    private void Wheel(Vector2 at, float diameter, float spin, Color tint)
    {
        DrawSetTransform(at.Round(), spin);
        // The authored tread occupies 46 of 48 columns.
        float d = diameter * 48f / 46f;
        DrawTextureRect(tyre, new Rect2(-d / 2, -d / 2, d, d), false, tint);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawRail(Vector2 origin, Vector2 muzzle)
    {
        Vector2 axis = muzzle - origin;
        float unit = axis.Length() / 60f;
        if (unit < .001f) return;
        DrawSetTransform(origin, axis.Angle());
        DrawTextureRect(rail, new Rect2(-14 * unit, -16 * unit, 76 * unit, 32 * unit), false);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawCapsule(Vector2 point, float rotation)
    {
        float span = (float)RelayDelivery.CapsuleRadius * 2 * scale;
        DrawSetTransform(point.Round(), rotation);
        if (Medical != null && !Relay.OpensServiceGate) DrawMedicalCase(Vector2.Zero, span);
        else DrawTextureRect(battery, new Rect2(-span / 2, -span / 2, span, span), false);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawFlight()
    {
        if (!Parked) return;
        var shot = Delivery.LastShot;
        var previous = Delivery.Active ? Delivery.PreviousShot : shot;
        if (previous is not null)
        {
            Trail(previous.Path, new Color("d39b737e"), 3);
            if (previous.Contact != RelayContact.Delivered && previous.ImpactPoint is { } impact)
            {
                Vector2 at = ScreenPoint(LocalToWorld(impact));
                DrawLine(at + new Vector2(-5, -5), at + new Vector2(5, 5), Ui.Orange, 2);
                DrawLine(at + new Vector2(-5, 5), at + new Vector2(5, -5), Ui.Orange, 2);
            }
        }
        if (Delivery.Active && shot is not null)
        {
            Trail(shot.Path, new Color("fff0d8"), 4, outlined: true);
            float rotation = Mathf.Atan2((float)(RoverDrive.Gravity * shot.Elapsed -
                shot.Speed * Math.Sin(shot.Angle * Math.PI / 180)), (float)(shot.Speed * Math.Cos(shot.Angle * Math.PI / 180)));
            Vector2 position = ScreenPoint(LocalToWorld(shot.Position)).Round();
            float radius = (float)RelayDelivery.CapsuleRadius * scale + 2;
            DrawCircle(position, radius, Ui.Ink);
            DrawArc(position, radius, 0, Mathf.Tau, 28, new Color("ebb478"), 1.25f);
            DrawCapsule(position, rotation);
        }
        else if (CargoLoaded && Deploy >= 1 && Delivery.CanLaunch)
        {
            Vector2 muzzle = ScreenPoint(Muzzle);
            if (PullOffset is { } offset)
            {
                Vector2 handle = muzzle + offset;
                Color tension = PullValid ? Ui.Ivory : Ui.Orange;
                DrawLine(muzzle, handle, Ui.Ink, 5);
                DrawLine(muzzle, handle, tension, 2);
                DrawCapsule(handle, -(float)(Angle * Math.PI / 180));
                if (!PullValid) return;
            }
            else
            {
                DrawArc(muzzle, MuzzleHitRadius, 0, Mathf.Tau, 40, new Color(Ui.Ivory, .62f), 1.25f);
            }
            Color guide = ScanActive ? Ui.Lavender : Ui.Ivory;
            Trail(AimGuide, new Color(guide, .81f), 3, outlined: true);
        }
    }

    private void Trail(IReadOnlyList<World> path, Color tint, float width, bool outlined = false)
    {
        float spacing = 0;
        for (int i = 1; i < path.Count; i++)
        {
            Vector2 a = ScreenPoint(LocalToWorld(path[i - 1]));
            Vector2 b = ScreenPoint(LocalToWorld(path[i]));
            float length = a.DistanceTo(b);
            if (length <= .001f) continue;
            for (; spacing <= length; spacing += 11)
            {
                Vector2 point = a.Lerp(b, spacing / length).Round();
                var dot = new Rect2(point - Vector2.One * width * .5f, Vector2.One * width);
                if (outlined) DrawRect(dot.Grow(1), Ui.Ink);
                DrawRect(dot, tint);
            }
            spacing -= length;
        }
    }

    private void DrawVectors()
    {
        if (!Parked)
        {
            Vector2 origin = ScreenPoint(Rover.Position) + new Vector2(0, -scale * .86f);
            DrawVector(origin, new Vector2(Rover.Acceleration.X, -Rover.Acceleration.Y) * 13, Ui.Mint);
            DrawVector(origin + new Vector2(10, 0), Vector2.Down * (float)RoverDrive.Gravity * 13, Ui.Orange);
        }
        else
        {
            var shot = Delivery.LastShot;
            double speed = Delivery.Active && shot is not null ? shot.Speed : Speed;
            double angle = (Delivery.Active && shot is not null ? shot.Angle : Angle) * Math.PI / 180;
            double elapsed = Delivery.Active && shot is not null ? shot.Elapsed : 0;
            Vector2 origin = Delivery.Active && shot is not null
                ? ScreenPoint(LocalToWorld(shot.Position)) : ScreenPoint(Muzzle);
            var components = new Vector2((float)(speed * Math.Cos(angle)),
                (float)(RoverDrive.Gravity * elapsed - speed * Math.Sin(angle))) * 7;
            DrawVector(origin, new Vector2(components.X, 0), Ui.Mint);
            DrawVector(origin + new Vector2(components.X, 0), new Vector2(0, components.Y), Ui.Orange);
        }
    }

    private void DrawVector(Vector2 origin, Vector2 arrow, Color tint)
    {
        if (arrow.LengthSquared() < 3) return;
        Vector2 top = origin + arrow;
        Vector2 direction = arrow.Normalized();
        Vector2 tail = top - direction * 7;
        Vector2 side = direction.Orthogonal() * 4;
        DrawLine(origin, top, Ui.Ink, 5);
        DrawLine(origin, top, tint, 2);
        DrawColoredPolygon([top, tail + side, tail - side], tint);
    }
}
