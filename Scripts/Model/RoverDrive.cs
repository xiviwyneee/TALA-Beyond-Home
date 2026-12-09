using System.Numerics;

namespace TalaRover;

internal readonly record struct GroundPoint(double X, double Y);
internal readonly record struct DriveSurface(double StartX, double EndX, double Grip);

internal sealed class DriveCourse
{
    private const double StandardGrip = .88;
    private static readonly DriveCourse[] Courses =
    [
        new(3, 3, 36, 45, 0,
        [
            [new(-8, 0), new(6, 0), new(10, .18), new(14, .46), new(18, .55),
             new(23, .20), new(27, -.14), new(30, -.23), new(33, -.10), new(36, 0), new(46.5, 0)]
        ]),
        new(3, 46, 57, 66, 1.1,
        [
            [new(-8, .15), new(5, .15), new(9, .75), new(13, 1.25), new(17, .75),
             new(21, .2), new(25, .4), new(29, 1.05), new(32, 1.35), new(35.5, 2.1)],
            [new(38.8, 1.25), new(42.5, 1.39), new(46, 1.65), new(50, 1.65),
             new(54, 1.1), new(67.5, 1.1)]
        ]),
        new(3, 17, 53, 63, 7,
        [
            [new(-8, -.7), new(6, -.7), new(12, .1), new(19, 1.6), new(25, 2.6),
             new(30, 4.2), new(36, 5.94), new(40, 6.72), new(44, 7.1),
             new(48, 6.95), new(52, 7), new(64.25, 7)]
        ]),
        new(3, 3, 57.65, 62.35, .6,
        [
            [new(-8, .6), new(6, .6), new(10, .94), new(14, 1.55), new(18, 1.12),
             new(21.5, .6), new(24.25, .6), new(30.75, .6), new(32.2, .32), new(33.2, .35),
             new(34.5, .6), new(37.5, 1.44), new(40.8, .6), new(51, .6), new(53.9, 1.55),
             new(56.8, .6), new(62.35, .6), new(67, .6)]
        ], new DriveSurface(35.5, 62.5, .36), gateX: 34.85),
        new(3, 29.5, 56.2, 60.8, 1.8,
        [
            [new(-8, .45), new(7, .45), new(12, .91), new(17, 2.05), new(25, 4.35),
             new(32, 6.58), new(34, 6.64), new(36, 6.45), new(38, 5.45), new(40, 6.12), new(42.7, 4.88),
             new(45.5, 3.64), new(48, 4.08), new(51.5, 2.64), new(55, 1.8), new(68, 1.8)]
        ], cargoImpactLimit: 2.35),
        new(3, 3, 34, 43, .4,
        [
            [new(-8, .2), new(6, .2), new(10, .65), new(15, 1.35), new(19, .87),
             new(24, -.15), new(28, .07), new(32.5, .4), new(44.5, .4)]
        ])
    ];

    private DriveCourse(double startX, double checkpointX, double parkMin, double parkMax, double parkY,
        GroundPoint[][] terrain, DriveSurface? looseSurface = null, double? cargoImpactLimit = null, double? gateX = null)
    {
        StartX = startX;
        CheckpointX = checkpointX;
        ParkMin = parkMin;
        ParkMax = parkMax;
        ParkY = parkY;
        EndX = terrain[^1][^1].X;
        Terrain = terrain.Select(RoundProfile).ToArray();
        LooseSurface = looseSurface;
        CargoImpactLimit = cargoImpactLimit;
        GateX = gateX;
    }

    public IReadOnlyList<GroundPoint[]> Terrain { get; }
    public DriveSurface? LooseSurface { get; }
    public double? CargoImpactLimit { get; }
    public double? GateX { get; }
    public double StartX { get; }
    public double CheckpointX { get; }
    public double ParkMin { get; }
    public double ParkMax { get; }
    public double ParkY { get; }
    public double ParkCenter => (ParkMin + ParkMax) / 2;
    public double EndX { get; }
    public static DriveCourse For(int level) => Courses[level];

    public double? HeightAt(double x) => Sample(x)?.Height;

    public double GripAt(double x)
    {
        if (LooseSurface is not { } surface) return StandardGrip;
        double edgeDistance = Math.Min(x - surface.StartX, surface.EndX - x);
        double blend = Math.Clamp(edgeDistance / .8, 0, 1);
        return StandardGrip + (surface.Grip - StandardGrip) * blend;
    }

    // Keep the mesh and wheel contacts on one profile. Round each join before sampling it.
    private static GroundPoint[] RoundProfile(GroundPoint[] input)
    {
        var points = new List<GroundPoint> { input[0] };
        for (int i = 1; i < input.Length; i++)
        {
            GroundPoint a = input[i - 1], b = input[i];
            double width = b.X - a.X;
            double slope = (b.Y - a.Y) / width;
            double before = i == 1 ? slope : (a.Y - input[i - 2].Y) / (a.X - input[i - 2].X);
            double after = i == input.Length - 1 ? slope : (input[i + 1].Y - b.Y) / (input[i + 1].X - b.X);
            double leftTangent = (before * slope > 0 ? 2 * before * slope / (before + slope) : 0) * width;
            double rightTangent = (after * slope > 0 ? 2 * after * slope / (after + slope) : 0) * width;
            int steps = (int)Math.Ceiling(width * 2);
            for (int j = 1; j <= steps; j++)
            {
                double t = (double)j / steps;
                double smooth = t * t * (3 - 2 * t);
                double y = a.Y + (b.Y - a.Y) * smooth +
                    leftTangent * t * (1 - t) * (1 - t) - rightTangent * t * t * (1 - t);
                points.Add(new(a.X + width * t, y));
            }
        }
        return points.ToArray();
    }

    internal (double Height, double Slope)? Sample(double x)
    {
        foreach (var segment in Terrain)
        {
            if (x < segment[0].X || x > segment[^1].X) continue;
            for (int i = 1; i < segment.Length; i++)
            {
                var right = segment[i];
                if (x > right.X) continue;
                var left = segment[i - 1];
                double slope = (right.Y - left.Y) / (right.X - left.X);
                return (left.Y + (x - left.X) * slope, slope);
            }
        }
        return null;
    }
}

internal sealed class RoverDrive
{
    public const double Gravity = 1.62, WheelRadius = .42, HalfWheelbase = 1.08;
    internal const double Mass = 260, Moment = 235, Spring = 1200, Damper = 350;
    internal const double TrimTorque = 125, ParkSpeed = .26, ParkPitch = .13;
    private const double SuspensionRest = .49, AxleMount = -.17;
    private const double MotorForce = 310, BrakeForce = 640, ForwardLimit = 5.6, ReverseLimit = 2;
    private const double ReverseDelay = .38, CabinImpactSpeed = 2.85, FrontBumper = 1.56;
    private static readonly Vector2[] HullContacts =
    [
        new(-1.56f, -.38f), new(0, -.43f), new(1.56f, -.38f),
        new(-1.36f, .4f), new(1.36f, .4f)
    ];

    private readonly DriveCourse course;
    private readonly double hazardFloor;
    private double angularSpeed;
    private double brakeStationaryTime;
    private double sidewaysTime;
    private bool reversing;
    private bool crossingAirborne;
    private bool controlledLanding;
    internal double LoadedMass => Mass + PayloadMass;
    // Cargo is strapped down close to the chassis center, with a small added pitch inertia.
    private double LoadedMoment => Moment + .6 * PayloadMass;

    public RoverDrive(DriveCourse course)
    {
        this.course = course;
        GateClosed = course.GateX.HasValue;
        hazardFloor = course.Terrain.SelectMany(segment => segment).Min(point => point.Y) - 3.6;
        Reset(course.StartX);
    }

    public Vector2 Position { get; private set; }
    public Vector2 Velocity { get; private set; }
    public Vector2 Acceleration { get; private set; }
    public Vector2 RearWheel { get; private set; }
    public Vector2 FrontWheel { get; private set; }
    public double Pitch { get; private set; }
    public double WheelSpin { get; private set; }
    public double GroundForce { get; private set; }
    public double PayloadMass { get; set; }
    public double Speed => Velocity.X;
    public bool RearContact { get; private set; }
    public bool FrontContact { get; private set; }
    public bool Grounded => RearContact && FrontContact;
    public bool HasCheckpoint { get; private set; }
    public bool CleanJump { get; private set; }
    public string? Failure { get; private set; }
    public bool InParkArea => Position.X >= course.ParkMin && Position.X <= course.ParkMax;
    public bool CanPark => Failure is null && InParkArea && Grounded && Velocity.Length() <= ParkSpeed &&
        Math.Abs(Pitch) <= ParkPitch;
    public bool Balancing { get; private set; }
    public bool GateClosed { get; private set; }

    public void OpenGate() => GateClosed = false;

    public void Secure()
    {
        Velocity = Acceleration = Vector2.Zero;
        angularSpeed = brakeStationaryTime = 0;
        reversing = Balancing = false;
    }

    public void Reset(double x)
    {
        double rear = course.HeightAt(x - HalfWheelbase) ?? course.ParkY;
        double front = course.HeightAt(x + HalfWheelbase) ?? course.ParkY;
        Pitch = Math.Atan2(front - rear, HalfWheelbase * 2);
        double sag = LoadedMass * Gravity / (Spring * 2);
        Position = new((float)x, (float)((rear + front) / 2 + WheelRadius + SuspensionRest - AxleMount - sag));
        Velocity = Acceleration = Vector2.Zero;
        angularSpeed = WheelSpin = brakeStationaryTime = sidewaysTime = 0;
        GroundForce = LoadedMass * Gravity;
        Failure = null;
        reversing = crossingAirborne = controlledLanding = CleanJump = Balancing = false;
        HasCheckpoint = course.CheckpointX > course.StartX && x >= course.CheckpointX;
        RefreshContacts();
    }

    public void Step(double dt, bool gas, bool brake, int airborneTrim, bool allowReverse = true)
    {
        if (Failure != null) return;
        bool wasAirborne = !RearContact && !FrontContact;
        if (!brake || !allowReverse)
        {
            brakeStationaryTime = 0;
            reversing = false;
        }
        else if (!reversing && Math.Abs(Speed) <= .12 && Grounded)
        {
            brakeStationaryTime += dt;
            reversing = brakeStationaryTime >= ReverseDelay;
        }
        else if (!reversing)
        {
            brakeStationaryTime = 0;
        }

        int direction = brake ? reversing ? -1 : 0 : gas ? 1 : 0;
        bool braking = brake && !reversing;
        var rear = Contact(-HalfWheelbase);
        var front = Contact(HalfWheelbase);
        Vector2 rearForce = WheelForce(rear, direction, braking);
        Vector2 frontForce = WheelForce(front, direction, braking);
        double mass = LoadedMass;
        var total = new Vector2(0, (float)(-mass * Gravity)) + rearForce + frontForce;
        GroundForce = rear.NormalForce + front.NormalForce;
        Acceleration = total / (float)mass;
        double torque = Cross(rear.Lever, rearForce) + Cross(front.Lever, frontForce);
        Balancing = !rear.Touching && !front.Touching && airborneTrim != 0;
        if (Balancing && (Math.Abs(angularSpeed) < 1.05 || Math.Sign(angularSpeed) != Math.Sign(airborneTrim)))
            torque += TrimTorque * Math.Sign(airborneTrim);

        Velocity += Acceleration * (float)dt;
        Position += Velocity * (float)dt;
        if (GateClosed && course.GateX is { } gate && Position.X > gate - FrontBumper)
        {
            Position = new((float)(gate - FrontBumper), Position.Y);
            Velocity = new(Math.Min(Velocity.X, 0), Velocity.Y);
        }
        angularSpeed += torque / LoadedMoment * dt;
        Pitch = Math.IEEERemainder(Pitch + angularSpeed * dt, Math.Tau);
        WheelSpin = Math.IEEERemainder(WheelSpin + Speed / WheelRadius * dt, Math.Tau);
        ResolveCabinContact();
        RefreshContacts();
        CheckJump(wasAirborne);
        CheckFailure(dt);
        if (course.CheckpointX > course.StartX && Grounded && Position.X >= course.CheckpointX)
            HasCheckpoint = true;
    }

    private void RefreshContacts()
    {
        var rear = Contact(-HalfWheelbase);
        var front = Contact(HalfWheelbase);
        RearWheel = rear.Center;
        FrontWheel = front.Center;
        RearContact = rear.Touching;
        FrontContact = front.Touching;
    }

    private WheelContact Contact(double offset)
    {
        Vector2 mount = Rotate(new((float)offset, (float)AxleMount));
        Vector2 rest = Position + mount - new Vector2(0, (float)SuspensionRest);
        var ground = course.Sample(rest.X);
        if (ground is null || ground.Value.Height + WheelRadius < rest.Y)
            return new(rest, rest - Position, Vector2.Zero, Vector2.UnitX, 0, false);

        double compression = ground.Value.Height + WheelRadius - rest.Y;
        var tangent = Vector2.Normalize(new Vector2(1, (float)ground.Value.Slope));
        var normal = new Vector2(-tangent.Y, tangent.X);
        var center = new Vector2(rest.X, (float)(ground.Value.Height + WheelRadius));
        var lever = center - Position - normal * (float)WheelRadius;
        Vector2 pointVelocity = Velocity + Turn(lever) * (float)angularSpeed;
        double force = Math.Max(0, Spring * compression - Damper * Vector2.Dot(pointVelocity, normal));
        return new(center, lever, normal, tangent, force, true);
    }

    private Vector2 WheelForce(WheelContact wheel, int direction, bool braking)
    {
        if (!wheel.Touching) return Vector2.Zero;
        Vector2 pointVelocity = Velocity + Turn(wheel.Lever) * (float)angularSpeed;
        double tangentSpeed = Vector2.Dot(pointVelocity, wheel.Tangent);
        double force = -Math.Clamp(tangentSpeed * 29, -18, 18);
        if (braking)
            force -= Math.Clamp(tangentSpeed * 2300, -BrakeForce / 2, BrakeForce / 2);
        else if (direction != 0)
        {
            double limit = direction > 0 ? ForwardLimit : ReverseLimit;
            double torqueFraction = Math.Clamp((limit - tangentSpeed * direction) / .72, 0, 1);
            force += direction * MotorForce / 2 * torqueFraction;
        }
        double gripForce = course.GripAt(wheel.Center.X) * wheel.NormalForce;
        force = Math.Clamp(force, -gripForce, gripForce);
        return wheel.Normal * (float)wheel.NormalForce + wheel.Tangent * (float)force;
    }

    private void ResolveCabinContact()
    {
        double deepest = 0;
        Vector2 lever = default, normal = default;
        foreach (var corner in HullContacts)
        {
            Vector2 offset = Rotate(corner);
            Vector2 world = Position + offset;
            if (course.Sample(world.X) is not { } ground || ground.Height - world.Y <= deepest) continue;
            deepest = ground.Height - world.Y;
            lever = offset;
            normal = Vector2.Normalize(new Vector2((float)-ground.Slope, 1));
        }
        if (deepest <= 0) return;

        double inward = Vector2.Dot(Velocity + Turn(lever) * (float)angularSpeed, normal);
        if (PayloadMass > 0 && course.CargoImpactLimit is { } limit && inward < -limit)
        {
            Failure = "The landing damaged the medical crate. Slow down and land wheels first.";
            return;
        }
        if (inward < -CabinImpactSpeed)
        {
            Failure = "The cabin hit the ground hard. Try braking earlier.";
            return;
        }

        Position += new Vector2(0, (float)deepest);
        if (inward >= 0) return;
        double arm = Cross(lever, normal);
        double mass = LoadedMass, moment = LoadedMoment;
        double impulse = -inward / (1 / mass + arm * arm / moment);
        Velocity += normal * (float)(impulse / mass);
        angularSpeed += impulse * arm / moment;
    }

    private void CheckJump(bool wasAirborne)
    {
        if (course.Terrain.Count != 2) return;
        double launchX = course.Terrain[0][^1].X;
        double landingX = course.Terrain[1][0].X;
        if (!RearContact && !FrontContact && Position.X >= launchX - HalfWheelbase && Position.X < landingX + HalfWheelbase)
            crossingAirborne = true;
        if (!crossingAirborne) return;
        if (wasAirborne && !Grounded && (RearContact || FrontContact))
            controlledLanding = Math.Abs(Pitch) < .38 && Math.Abs(Velocity.Y) < 2.2;
        if (!Grounded || Position.X <= launchX) return;
        CleanJump = Position.X >= landingX && (controlledLanding ||
            (Math.Abs(Pitch) < .34 && Math.Abs(Velocity.Y) < 1.25));
        crossingAirborne = controlledLanding = false;
    }

    private void CheckFailure(double dt)
    {
        if (Failure != null) return;
        sidewaysTime = Math.Abs(Pitch) > 1.17 ? sidewaysTime + dt : 0;
        if (sidewaysTime > .65)
            Failure = "The rover rolled over. Take the slopes a little slower.";
        else if (Position.Y < hazardFloor)
            Failure = "The rover fell below the marked crossing. Build speed on the approach.";
        else if (Position.X < course.Terrain[0][0].X - .6 || Position.X > course.EndX + 1.6)
            Failure = "The rover left the marked route. Stop inside the delivery area.";
    }

    private Vector2 Rotate(Vector2 offset)
    {
        float cos = (float)Math.Cos(Pitch), sin = (float)Math.Sin(Pitch);
        return new(offset.X * cos - offset.Y * sin, offset.X * sin + offset.Y * cos);
    }

    private static Vector2 Turn(Vector2 v) => new(-v.Y, v.X);
    private static double Cross(Vector2 a, Vector2 b) => (double)a.X * b.Y - (double)a.Y * b.X;
    private readonly record struct WheelContact(Vector2 Center, Vector2 Lever, Vector2 Normal,
        Vector2 Tangent, double NormalForce, bool Touching);
}
