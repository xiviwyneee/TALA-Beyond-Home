using System.Numerics;

namespace TalaRover;

internal enum DeliveryObstacleKind { Support, Beam, Crate, Fragile, Rock, Gate }
internal enum RelayContact { None, Delivered, Terrain, Structure, Crate, Fragile, ReceiverEdge, OutOfBounds }

internal readonly record struct DeliveryRect(double Left, double Bottom, double Right, double Top)
{
    public double Width => Right - Left;
    public double Height => Top - Bottom;
    public DeliveryRect Moved(double x, double y) => new(Left + x, Bottom + y, Right + x, Top + y);
}

internal sealed record DeliveryObstacle(string Name, DeliveryRect Bounds, DeliveryObstacleKind Kind);

internal sealed class RelayCourse
{
    internal const double ReceiverPeriod = 8;
    private static readonly RelayCourse[] Courses =
    [
        new(0, 5, 28, 5.2, new(13.55, 0, 18.25, .85),
            [new(4.5, 0), new(6, 0), new(7.6, -1.65), new(12, -1.65), new(13.5, 0), new(21, 0)],
            [new("Rockfall", new(8.5, -1.65, 9.6, 2.05), DeliveryObstacleKind.Rock),
             new("Broken crater rim", new(11.25, -1.65, 12.45, 2.25), DeliveryObstacleKind.Rock)]),
        new(1, 6, 21, 6.8, new(19.6, 0, 23.75, .85),
            [new(4.5, 0), new(6, 0), new(8.2, -1.35), new(9.4, -2.3), new(16.8, -2.3),
             new(19.2, 0), new(26, 0)],
            [new("Bridge support", new(8.3, -2.3, 9.6, 2.15), DeliveryObstacleKind.Support),
             new("Crater shelf", new(12.25, -2.3, 14.5, 1.35), DeliveryObstacleKind.Rock),
             new("Loose maintenance crate", new(13, 1.35, 13.75, 2.45), DeliveryObstacleKind.Crate),
             new("Overhead beam", new(16.25, 3.42, 24.1, 4.05), DeliveryObstacleKind.Beam),
             new("Far bridge post", new(24.1, 0, 24.85, 4.05), DeliveryObstacleKind.Support),
             new("Crater rubble", new(17.25, -2.05, 18.35, 1.04), DeliveryObstacleKind.Rock)]),
        new(2, 7, 16, 9.2, new(20.7, 2.25, 24.95, 2.85),
            [new(4.5, 0), new(6.25, 0), new(9.1, -2.65), new(16.9, -2.65),
             new(19.75, 2.25), new(27, 2.25)],
            [new("Rock spur", new(12.25, -2.65, 13.05, 2.05), DeliveryObstacleKind.Rock),
             new("Terrace rubble", new(16.5, -2.65, 17.1, 2.25), DeliveryObstacleKind.Rock),
             new("Side opening lintel", new(12.8, 4.95, 16.8, 5.55), DeliveryObstacleKind.Beam),
             new("Loose scaffold brace", new(15.1, 4.35, 15.85, 4.95), DeliveryObstacleKind.Fragile)],
            receiverTravel: .85),
        new(3, 5, 25, 5.4, new(15.2, 1.25, 18.6, 1.95), [], []),
        new(4, 4, 30, 6.1, new(19.05, 1.9, 22.15, 2.65),
            [new(9.5, 0), new(11.3, -1.1), new(14.9, -1.1), new(18.8, 1.9), new(25, 1.9)],
            [new("Basalt spur", new(12.8, -1.1, 13.85, 2.3), DeliveryObstacleKind.Rock),
             new("Clinic canopy", new(16.8, 4.65, 22.8, 5.2), DeliveryObstacleKind.Beam),
             new("Canopy support", new(22.8, 1.9, 23.18, 5.2), DeliveryObstacleKind.Support)]),
        new(5, 7, 35, 6.4, new(21.9, 2.25, 24.65, 2.9),
            [new(4.5, 0), new(6, 0), new(8.45, -2.4), new(14.6, -2.4), new(17.7, -.85),
             new(20.4, 1.35), new(28, 1.35)],
            [new("Collapsed gantry", new(8.9, -2.4, 10.15, 3.05), DeliveryObstacleKind.Support),
             new("Damaged power conduit", new(16.8, -1.45, 17.85, 4.3), DeliveryObstacleKind.Support),
             new("Broken crater rim", new(19.05, -.1, 20.1, 4.9), DeliveryObstacleKind.Rock)],
            receiverLift: .84)
    ];

    private RelayCourse(int level, int allowance, double angle, double speed, DeliveryRect receiver,
        GroundPoint[] terrain, DeliveryObstacle[] obstacles, double receiverTravel = 0, double receiverLift = 0)
    {
        Level = level;
        Allowance = allowance;
        RecommendedAngle = angle;
        RecommendedSpeed = speed;
        Receiver = receiver;
        ReceiverTravel = receiverTravel;
        ReceiverLift = receiverLift;
        var drive = DriveCourse.For(level);
        if (drive.GateX is { } gate)
        {
            var pad = MedicalRoute.For(level).Stops[0];
            LaunchX = pad.Center;
            LaunchY = pad.Grade;
            double x = gate - LaunchX, ground = (drive.HeightAt(gate) ?? LaunchY) - LaunchY;
            Terrain = CollisionTerrain = drive.Terrain.Select(profile => profile
                .Select(point => new GroundPoint(point.X - LaunchX, point.Y - LaunchY)).ToArray()).ToArray();
            Obstacles = Array.AsReadOnly<DeliveryObstacle>(
                [new("Service gate", new(x - .14, ground, x + .14, ground + 2.45), DeliveryObstacleKind.Gate)]);
            WorldEnd = 24;
            OpensServiceGate = true;
            return;
        }
        LaunchX = drive.ParkCenter;
        LaunchY = drive.ParkY;
        Terrain = Array.AsReadOnly(new[] { terrain });
        // The capsule can land back in the bay before it reaches the delivery terrain.
        GroundPoint[] approach = drive.Terrain[^1]
            .Where(point => point.X < drive.ParkCenter + terrain[0].X)
            .Select(point => new GroundPoint(point.X - drive.ParkCenter, point.Y - drive.ParkY))
            .Concat(terrain).ToArray();
        CollisionTerrain = Array.AsReadOnly(new[] { approach });
        Obstacles = Array.AsReadOnly(obstacles);
        WorldEnd = terrain[^1].X;
    }

    internal static RelayCourse For(int level) => Courses.FirstOrDefault(course => course.Level == level)
        ?? throw new ArgumentOutOfRangeException(nameof(level));
    public int Level { get; }
    public int Allowance { get; }
    public double RecommendedAngle { get; }
    public double RecommendedSpeed { get; }
    public double LaunchX { get; }
    public double LaunchY { get; }
    public bool OpensServiceGate { get; }
    public DeliveryRect Receiver { get; }
    public double ReceiverTravel { get; }
    public double ReceiverLift { get; }
    public double UpperDockRise => Level == 5 ? 2.35 : 0;
    public int RequiredDeliveries => UpperDockRise > 0 ? 2 : 1;
    public DeliveryRect ReceiverAt(double time, double dockBlend = 0)
    {
        double phase = Math.Sin(time * (Math.Tau / ReceiverPeriod));
        var tray = Receiver.Moved(ReceiverTravel * phase, ReceiverLift * phase + UpperDockRise * dockBlend);
        double inset = .45 * dockBlend;
        return tray with { Left = tray.Left + inset, Right = tray.Right - inset };
    }
    public IReadOnlyList<GroundPoint[]> Terrain { get; }
    public IReadOnlyList<DeliveryObstacle> Obstacles { get; }
    internal IReadOnlyList<GroundPoint[]> CollisionTerrain { get; }
    public double WorldEnd { get; }

    public int Stars(int shots) => (Level, shots) switch
    {
        (_, <= 0) => 0,
        (0, 1) or (1 or 2 or 3 or 4 or 5, <= 2) => 3,
        (0 or 4, <= 3) or (1 or 3, <= 4) or (2 or 5, <= 5) => 2,
        _ => 1
    };
}

internal sealed record GateReceipt(float OriginX, float OriginY, double Angle, double Speed, double Seconds);
internal sealed record RelayDeliverySnapshot(int ShotsUsed, int AttemptRestarts, bool CrateDisplaced,
    bool ScaffoldBroken, bool AwaitingReload, int Received = 0, GateReceipt? Gate = null);

internal sealed class RelayShot
{
    private readonly List<Vector2> path;
    private readonly double velocityX;
    private readonly double velocityY;
    private double nextSample = .04;

    internal RelayShot(Vector2 origin, double angle, double speed)
    {
        Origin = Position = origin;
        Angle = angle;
        Speed = speed;
        path = [origin];
        double radians = angle * Math.PI / 180;
        velocityX = speed * Math.Cos(radians);
        velocityY = speed * Math.Sin(radians);
    }

    public Vector2 Origin { get; }
    public Vector2 Position { get; private set; }
    public double Angle { get; }
    public double Speed { get; }
    public double Elapsed { get; private set; }
    public Vector2 InitialVelocity => new((float)velocityX, (float)velocityY);
    public Vector2 Velocity => new((float)velocityX, (float)VerticalAt(Elapsed));
    public Vector2? ImpactPoint { get; private set; }
    public double Range => velocityX * Elapsed;
    public double? ImpactSpeed => ImpactPoint.HasValue ? Velocity.Length() : null;
    public double ApexAboveMuzzle
    {
        get
        {
            double time = Math.Min(Elapsed, velocityY / RelayDelivery.Gravity);
            return (velocityY - .5 * RelayDelivery.Gravity * time) * time;
        }
    }
    public RelayContact Contact { get; private set; }
    public DeliveryObstacle? HitObstacle { get; private set; }
    public IReadOnlyList<Vector2> Path => path;
    public string Description => Contact switch
    {
        RelayContact.Delivered => "The tray caught the battery.",
        RelayContact.Terrain => "The capsule touched the terrain.",
        RelayContact.Structure => $"The capsule struck the {HitObstacle?.Name.ToLowerInvariant() ?? "structure"}.",
        RelayContact.Crate => "The capsule hit the maintenance crate.",
        RelayContact.Fragile => "The capsule hit the loose scaffold brace.",
        RelayContact.ReceiverEdge => "The capsule clipped the tray edge. Aim for the middle on descent.",
        RelayContact.OutOfBounds => "The capsule passed the delivery area.",
        _ => "Capsule in flight."
    };

    public Vector2 PositionAt(double seconds) =>
        new((float)(Origin.X + velocityX * seconds),
            (float)(Origin.Y + velocityY * seconds - .5 * RelayDelivery.Gravity * seconds * seconds));

    internal double VerticalAt(double seconds) => velocityY - RelayDelivery.Gravity * seconds;

    internal void Advance(double elapsed)
    {
        Elapsed = elapsed;
        Position = PositionAt(elapsed);
        while (nextSample <= elapsed)
        {
            path.Add(PositionAt(nextSample));
            nextSample += .04;
        }
    }

    internal void Finish(double elapsed, RelayContact contact, DeliveryObstacle? obstacle)
    {
        Advance(elapsed);
        Contact = contact;
        HitObstacle = obstacle;
        ImpactPoint = Position;
        if (path[^1] != Position) path.Add(Position);
    }
}

internal sealed class RelayDelivery
{
    public const double Gravity = 1.62, CapsuleRadius = .24;
    public const double MinAngle = 10, MaxAngle = 75, MinSpeed = 3, MaxSpeed = 14;
    private const double Tick = 1d / 120, CrateSlide = 2, CrateLedgeEnd = 14.5, CrateDrop = 3.65;
    private const double FlightLimit = 24;
    private const double DockTransferTime = .6;
    private readonly List<DeliveryObstacle> obstacles;
    private readonly int crateIndex;
    private bool crateDisplaced, scaffoldBroken, awaitingReload;
    private double crateSpeed, crateOffset, crateFallTime, pendingTime;
    private double receiverTime, launchTime, dockTransferTime;

    internal RelayDelivery(RelayCourse course)
    {
        Course = course;
        obstacles = new List<DeliveryObstacle>(course.Obstacles);
        crateIndex = obstacles.FindIndex(item => item.Kind == DeliveryObstacleKind.Crate);
    }

    public RelayCourse Course { get; }
    private double DockBlend => Course.RequiredDeliveries == 1 || Received == 0 ? 0 : dockTransferTime / DockTransferTime;
    public DeliveryRect Receiver =>
        Course.ReceiverAt(Active || Delivered ? launchTime + LastShot!.Elapsed : receiverTime, DockBlend);
    public IReadOnlyList<DeliveryObstacle> Obstacles => obstacles;
    public int ShotsUsed { get; private set; }
    public int Remaining => Course.Allowance - ShotsUsed;
    public int Stars => Delivered ? Course.Stars(ShotsUsed) : 0;
    public int AttemptRestarts { get; private set; }
    public bool Active => LastShot is { Contact: RelayContact.None };
    public int Received { get; private set; }
    public bool Delivered => Received == Course.RequiredDeliveries;
    public bool NeedsReload => awaitingReload && !Active;
    public bool CanLaunch => !awaitingReload && !Active && !Delivered && Remaining > 0;
    internal bool CanScan => !Active && crateSpeed == 0;
    public RelayShot? LastShot { get; private set; }
    public RelayShot? PreviousShot { get; private set; }

    public bool TryLaunch(Vector2 muzzle, double angleDegrees, double speed)
    {
        if (!CanLaunch || !ValidShot(muzzle, angleDegrees, speed)) return false;
        PreviousShot = LastShot;
        LastShot = new RelayShot(muzzle, angleDegrees, speed);
        launchTime = receiverTime;
        ShotsUsed++;
        awaitingReload = true;
        return true;
    }

    private static bool ValidShot(Vector2 muzzle, double angleDegrees, double speed) =>
        float.IsFinite(muzzle.X) && float.IsFinite(muzzle.Y) &&
        angleDegrees is >= MinAngle and <= MaxAngle && speed is >= MinSpeed and <= MaxSpeed;

    public bool RetryShot()
    {
        if (!NeedsReload || Delivered || Remaining == 0 || Received > 0 && dockTransferTime < DockTransferTime) return false;
        awaitingReload = false;
        return true;
    }

    public void ResetAttempt()
    {
        if (Active) return;
        Restore(new RelayDeliverySnapshot(0, AttemptRestarts + 1, false, false, false));
    }

    public RelayDeliverySnapshot Snapshot() =>
        new(ShotsUsed, AttemptRestarts, crateDisplaced, scaffoldBroken, awaitingReload || Active, Received,
            Course.OpensServiceGate && Delivered && LastShot is { } shot
                ? new GateReceipt(shot.Origin.X, shot.Origin.Y, shot.Angle, shot.Speed, shot.Elapsed) : null);

    public bool Restore(RelayDeliverySnapshot snapshot)
    {
        var receipt = snapshot.Gate;
        bool gatePowered = receipt != null;
        if (receipt != null && (!Course.OpensServiceGate || snapshot.AwaitingReload ||
            snapshot.Received != 1 || receipt.Seconds is <= 0 or > FlightLimit ||
            !double.IsFinite(receipt.Seconds) || !ValidShot(new(receipt.OriginX, receipt.OriginY), receipt.Angle, receipt.Speed)))
            return false;
        if (snapshot.ShotsUsed < 0 || snapshot.ShotsUsed > Course.Allowance || snapshot.AttemptRestarts < 0 ||
            snapshot.Received < 0 || !gatePowered && snapshot.Received >= Course.RequiredDeliveries || snapshot.Received > snapshot.ShotsUsed ||
            snapshot.CrateDisplaced && Course.Level != 1 || snapshot.ScaffoldBroken && Course.Level != 2 ||
            snapshot.ShotsUsed == 0 && (snapshot.AwaitingReload || snapshot.CrateDisplaced || snapshot.ScaffoldBroken) ||
            snapshot.ShotsUsed == Course.Allowance && !snapshot.AwaitingReload && !gatePowered) return false;
        ShotsUsed = snapshot.ShotsUsed;
        Received = snapshot.Received;
        dockTransferTime = Received > 0 ? DockTransferTime : 0;
        AttemptRestarts = snapshot.AttemptRestarts;
        crateDisplaced = snapshot.CrateDisplaced;
        scaffoldBroken = snapshot.ScaffoldBroken;
        awaitingReload = snapshot.AwaitingReload;
        crateSpeed = crateOffset = crateFallTime = pendingTime = 0;
        receiverTime = launchTime = 0;
        PreviousShot = LastShot = null;
        if (receipt != null)
        {
            LastShot = new RelayShot(new(receipt.OriginX, receipt.OriginY), receipt.Angle, receipt.Speed);
            LastShot.Finish(receipt.Seconds, RelayContact.Delivered, null);
        }
        obstacles.Clear();
        obstacles.AddRange(Course.Obstacles);
        if (crateDisplaced) SetCratePosition(CrateSlide, -CrateDrop);
        if (scaffoldBroken) obstacles.RemoveAll(item => item.Kind == DeliveryObstacleKind.Fragile);
        return true;
    }

    internal IReadOnlyList<Vector2> Scan(Vector2 origin, double angleDegrees, double speed) =>
        Predict(origin, angleDegrees, speed)?.Path ?? [];

    internal RelayShot? Predict(Vector2 origin, double angleDegrees, double speed)
    {
        if (!CanScan || Received > 0 && dockTransferTime < DockTransferTime || !ValidShot(origin, angleDegrees, speed)) return null;
        var sample = new RelayShot(origin, angleDegrees, speed);
        while (sample.Contact == RelayContact.None) AdvanceShot(sample, Tick, receiverTime);
        return sample;
    }

    public void Step(double dt)
    {
        if (!double.IsFinite(dt) || dt <= 0) return;
        if (Received > 0 && !Delivered) dockTransferTime = Math.Min(DockTransferTime, dockTransferTime + dt);
        if ((Course.ReceiverTravel > 0 || Course.ReceiverLift > 0) && !Delivered)
            receiverTime = (receiverTime + dt % RelayCourse.ReceiverPeriod) % RelayCourse.ReceiverPeriod;
        pendingTime += dt;
        while (pendingTime >= Tick && (Active || crateSpeed > 0))
        {
            UpdateCrate(Tick);
            if (LastShot is { Contact: RelayContact.None } shot)
            {
                AdvanceShot(shot, Tick, launchTime);
                if (shot.Contact != RelayContact.None) ApplyContact(shot);
            }
            pendingTime -= Tick;
        }
        if (!Active && crateSpeed == 0) pendingTime = 0;
    }

    private void AdvanceShot(RelayShot shot, double dt, double shotStartTime)
    {
        double start = shot.Elapsed, end = start + dt;
        Vector2 from = shot.Position, to = shot.PositionAt(end);
        double first = double.PositiveInfinity;
        RelayContact contact = RelayContact.None;
        DeliveryObstacle? obstacleHit = null;

        void Consider(double fraction, RelayContact kind, DeliveryObstacle? obstacle = null)
        {
            if (!double.IsFinite(fraction) || fraction < 0 || fraction > 1 || fraction >= first) return;
            first = fraction;
            contact = kind;
            obstacleHit = obstacle;
        }

        foreach (var profile in Course.CollisionTerrain)
        {
            for (int i = 0; i < profile.Length - 1; i++)
            {
                var a = profile[i];
                var b = profile[i + 1];
                if (a.X > to.X + CapsuleRadius || b.X < from.X - CapsuleRadius) continue;
                double fraction = SweepSegment(from, to, new((float)a.X, (float)a.Y), new((float)b.X, (float)b.Y));
                Consider(fraction, RelayContact.Terrain);
            }
        }

        foreach (var obstacle in obstacles)
        {
            if (obstacle.Bounds.Left > to.X + CapsuleRadius || obstacle.Bounds.Right < from.X - CapsuleRadius) continue;
            Consider(SweepBox(from, to, obstacle.Bounds), obstacle.Kind switch
            {
                DeliveryObstacleKind.Crate => RelayContact.Crate,
                DeliveryObstacleKind.Fragile => RelayContact.Fragile,
                _ => RelayContact.Structure
            }, obstacle);
        }

        // Sweep in the tray's frame so the analysis and live shot include its motion.
        var tray = Course.ReceiverAt(shotStartTime + start, DockBlend);
        var nextTray = Course.ReceiverAt(shotStartTime + end, DockBlend);
        double verticalShift = nextTray.Top - tray.Top;
        Vector2 relativeTo = to - new Vector2((float)(nextTray.Left - tray.Left), (float)verticalShift);
        if (Math.Min(from.X, relativeTo.X) <= tray.Right + CapsuleRadius &&
            Math.Max(from.X, relativeTo.X) >= tray.Left - CapsuleRadius)
        {
            double trayHit = SweepBox(from, relativeTo, tray);
            if (double.IsFinite(trayHit))
            {
                var center = Vector2.Lerp(from, relativeTo, (float)trayHit);
                bool seats = center.Y >= tray.Top + CapsuleRadius - .001 &&
                    center.X >= tray.Left + CapsuleRadius && center.X <= tray.Right - CapsuleRadius &&
                    shot.VerticalAt(start + dt * trayHit) < Math.Min(0, verticalShift / dt);
                Consider(trayHit, seats ? RelayContact.Delivered : RelayContact.ReceiverEdge);
            }
        }

        if (to.X >= Course.WorldEnd) Consider((Course.WorldEnd - from.X) / (to.X - from.X), RelayContact.OutOfBounds);
        if (to.Y <= -9) Consider((-9 - from.Y) / (to.Y - from.Y), RelayContact.OutOfBounds);
        if (end >= FlightLimit) Consider((FlightLimit - start) / dt, RelayContact.OutOfBounds);

        if (contact == RelayContact.None)
        {
            shot.Advance(end);
            return;
        }

        shot.Finish(start + dt * first, contact, obstacleHit);
    }

    private void ApplyContact(RelayShot shot)
    {
        if (shot.Contact == RelayContact.Delivered)
        {
            Received++;
            awaitingReload = !Delivered;
        }
        if (shot.Contact == RelayContact.Crate && !crateDisplaced)
        {
            crateDisplaced = true;
            crateSpeed = Math.Clamp(shot.Velocity.X * .22, .8, 3.5);
        }
        if (shot.Contact == RelayContact.Fragile && shot.HitObstacle is { } obstacle)
        {
            scaffoldBroken = true;
            obstacles.Remove(obstacle);
        }
    }

    private void UpdateCrate(double dt)
    {
        if (crateSpeed == 0) return;
        crateOffset = Math.Min(CrateSlide, crateOffset + crateSpeed * dt);
        if (Course.Obstacles[crateIndex].Bounds.Left + crateOffset > CrateLedgeEnd) crateFallTime += dt;
        double fall = Math.Min(CrateDrop, .5 * Gravity * crateFallTime * crateFallTime);
        SetCratePosition(crateOffset, -fall);
        if (crateOffset == CrateSlide && fall == CrateDrop) crateSpeed = 0;
    }

    private void SetCratePosition(double x, double y)
    {
        var crate = Course.Obstacles[crateIndex];
        obstacles[crateIndex] = crate with { Bounds = crate.Bounds.Moved(x, y) };
    }

    // A swept circle touches the rectangle at a face or at one of its rounded expansion corners.
    private static double SweepBox(Vector2 from, Vector2 to, DeliveryRect rect)
    {
        double r = CapsuleRadius;
        double hit = Math.Min(
            SweepSlab(from, to, rect.Left - r, rect.Right + r, rect.Bottom, rect.Top),
            SweepSlab(from, to, rect.Left, rect.Right, rect.Bottom - r, rect.Top + r));
        hit = Math.Min(hit, SweepPoint(from, to, new((float)rect.Left, (float)rect.Bottom)));
        hit = Math.Min(hit, SweepPoint(from, to, new((float)rect.Left, (float)rect.Top)));
        hit = Math.Min(hit, SweepPoint(from, to, new((float)rect.Right, (float)rect.Bottom)));
        return Math.Min(hit, SweepPoint(from, to, new((float)rect.Right, (float)rect.Top)));
    }

    private static double SweepSegment(Vector2 from, Vector2 to, Vector2 a, Vector2 b)
    {
        var along = b - a;
        double length = along.Length();
        if (length == 0) return SweepPoint(from, to, a);
        along /= (float)length;
        var normal = new Vector2(-along.Y, along.X);
        Vector2 Project(Vector2 point) => new(Vector2.Dot(point - a, along), Vector2.Dot(point - a, normal));
        return Math.Min(SweepSlab(Project(from), Project(to), 0, length, -CapsuleRadius, CapsuleRadius),
            Math.Min(SweepPoint(from, to, a), SweepPoint(from, to, b)));
    }

    private static double SweepSlab(Vector2 from, Vector2 to, double left, double right, double bottom, double top)
    {
        double enter = 0, leave = 1;
        return Axis(from.X, to.X - from.X, left, right) && Axis(from.Y, to.Y - from.Y, bottom, top)
            ? enter : double.PositiveInfinity;

        bool Axis(double start, double delta, double min, double max)
        {
            if (Math.Abs(delta) < 1e-9) return start >= min && start <= max;
            double a = (min - start) / delta, b = (max - start) / delta;
            enter = Math.Max(enter, Math.Min(a, b));
            leave = Math.Min(leave, Math.Max(a, b));
            return enter <= leave;
        }
    }

    private static double SweepPoint(Vector2 from, Vector2 to, Vector2 point)
    {
        var offset = from - point;
        var travel = to - from;
        double c = Vector2.Dot(offset, offset) - CapsuleRadius * CapsuleRadius;
        if (c <= 0) return 0;
        double a = Vector2.Dot(travel, travel);
        double b = Vector2.Dot(offset, travel);
        double discriminant = b * b - a * c;
        if (a <= 0 || b >= 0 || discriminant < 0) return double.PositiveInfinity;
        double fraction = (-b - Math.Sqrt(discriminant)) / a;
        return fraction is >= 0 and <= 1 ? fraction : double.PositiveInfinity;
    }
}
