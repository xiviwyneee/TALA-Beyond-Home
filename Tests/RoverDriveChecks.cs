namespace TalaRover;

internal static class RoverDriveChecks
{
    private const double Dt = 1.0 / 120;

    public static void Run()
    {
        for (int level = 0; level < 3; level++)
            CheckCourse(level);
        CheckCraterApproaches();
        CheckHillRecovery();
        CheckBrakeReverse();
    }

    private static void CheckCourse(int level)
    {
        var course = DriveCourse.For(level);
        var rover = new RoverDrive(course);
        rover.Reset(course.StartX);
        for (int i = 0; i < 240; i++)
            rover.Step(Dt, false, false, 0);
        Expect(rover.Grounded && Math.Abs(rover.Velocity.Y) < .05, $"Course {level + 1} settles at its start.");

        double topSpeed = 0;
        int airborneTicks = 0;
        bool brake = false;
        for (int i = 0; i < 6000 && (rover.Position.X < course.ParkMin || Math.Abs(rover.Speed) > .15); i++)
        {
            Expect(rover.Failure is null, $"Course {level + 1} drive failed at {rover.Position}: {rover.Failure}");
            double brakingDistance = Math.Max(0, rover.Speed * rover.Speed / 2.4);
            brake |= rover.Position.X + brakingDistance >= course.ParkCenter && rover.Speed > .1;
            bool wasAirborne = !rover.RearContact && !rover.FrontContact;
            double beforeSpeed = rover.Speed;
            rover.Step(Dt, !brake, brake, 0);
            bool airborne = !rover.RearContact && !rover.FrontContact;
            if (airborne)
            {
                airborneTicks++;
                if (wasAirborne)
                {
                    Expect(Math.Abs(rover.Speed - beforeSpeed) < .001, "Airborne wheels add no longitudinal acceleration.");
                    Expect(Math.Abs(rover.Acceleration.Y + RoverDrive.Gravity) < .001, "An airborne rover uses lunar gravity.");
                }
            }
            topSpeed = Math.Max(topSpeed, Math.Abs(rover.Speed));
        }

        Expect(rover.Failure is null && rover.CanPark, $"Course {level + 1} parked at {rover.Position}, speed {rover.Speed:0.00} m/s. {rover.Failure}");
        if (level == 0)
            Expect(airborneTicks == 0, "First Connection can be driven without a jump.");
        if (level == 1)
            Expect(airborneTicks >= 12 && rover.CleanJump && rover.HasCheckpoint, "Crater route has a real jump and post-landing checkpoint.");
        if (level == 2)
            Expect(rover.Position.Y > 7, "Higher Ground climbs to the terrace.");

        var position = rover.Position;
        var pitch = rover.Pitch;
        bool checkpoint = rover.HasCheckpoint, cleanJump = rover.CleanJump;
        rover.Secure();
        Expect(rover.Position == position && rover.Pitch == pitch && rover.Velocity.LengthSquared() == 0 &&
            rover.HasCheckpoint == checkpoint && rover.CleanJump == cleanJump,
            "Securing the rover holds its exact pose and driving record.");
        rover.Reset(course.ParkMax);
        Expect(rover.CanPark, "The whole marked parking area supports the rover.");
        Console.WriteLine($"PASS rover {level + 1}: top {topSpeed:0.00} m/s, park x {position.X:0.00} m, total airtime {airborneTicks * Dt:0.00} s");
    }

    private static void CheckCraterApproaches()
    {
        var course = DriveCourse.For(1);
        double lip = course.Terrain[0][^1].X;
        double bank = course.Terrain[1][0].X;
        double low = 0, high = 0;
        foreach (double releaseAt in new[] { 13.0, 18, 24, 30, course.EndX })
        {
            var rover = new RoverDrive(course);
            double departure = 0;
            for (int i = 0; i < 3000 && !rover.HasCheckpoint && rover.Failure is null; i++)
            {
                bool hadContact = rover.RearContact || rover.FrontContact;
                rover.Step(Dt, rover.Position.X < releaseAt || rover.Position.X >= bank + 4.2, false, 0);
                if (hadContact && !rover.RearContact && !rover.FrontContact &&
                    rover.Position.X >= lip && rover.Position.X < bank && departure == 0)
                    departure = rover.Speed;
            }

            Expect(rover.Failure is null && rover.CleanJump && rover.HasCheckpoint && departure > 0,
                $"Outpost B has a clean crater landing when coasting from x {releaseAt}.");
            if (low == 0) low = departure;
            high = departure;
        }

        var trim = new RoverDrive(course);
        var baseline = new RoverDrive(course);
        for (int i = 0; i < 2000 && (trim.Position.X < lip || trim.RearContact || trim.FrontContact); i++)
        {
            trim.Step(Dt, true, false, 0);
            baseline.Step(Dt, true, false, 0);
        }
        for (int i = 0; i < 12; i++)
        {
            trim.Step(Dt, true, false, 1);
            baseline.Step(Dt, true, false, 0);
        }
        Expect(trim.Balancing && trim.Pitch > baseline.Pitch && Math.Abs(trim.Speed - baseline.Speed) < .001,
            "Assisted trim applies airborne torque without forward thrust.");

        var retry = new RoverDrive(course);
        retry.Reset(lip - 8);
        for (int i = 0; i < 2400 && !retry.HasCheckpoint && retry.Failure is null; i++)
            retry.Step(Dt, true, false, 0);
        Expect(retry.Failure is null && retry.CleanJump && retry.HasCheckpoint,
            "The pre-gap restart leads to a clean landing and post-gap checkpoint.");
        Console.WriteLine($"PASS crater approaches: five clean landings at takeoff speeds from {low:0.00} to {high:0.00} m/s; trim adds no forward thrust");
    }

    private static void CheckHillRecovery()
    {
        var rover = new RoverDrive(DriveCourse.For(2));
        rover.Reset(32);
        for (int i = 0; i < 1200 && rover.Position.X > 29; i++)
            rover.Step(Dt, false, false, 0);
        double rollbackSpeed = rover.Speed;
        Expect(rover.Position.X <= 29 && rollbackSpeed < -1 && rover.Failure is null,
            "A stopped rover can roll back and remain on the route.");
        for (int i = 0; i < 3000 && rover.Position.X < 55; i++)
            rover.Step(Dt, true, false, 0);
        Expect(rover.Position.X >= 55 && rover.Grounded && rover.Failure is null,
            "Traction recovers a rollback and carries the rover to the terrace.");
        Console.WriteLine($"PASS hill recovery: driving resumed from a {rollbackSpeed:0.00} m/s rollback and reached the terrace");
    }

    private static void CheckBrakeReverse()
    {
        var rover = new RoverDrive(DriveCourse.For(0));
        for (int i = 0; i < 38; i++)
            rover.Step(Dt, false, true, 0);
        Expect(Math.Abs(rover.Speed) < .01, "A first applies the brake.");
        for (int i = 0; i < 60; i++)
            rover.Step(Dt, false, true, 0);
        Expect(rover.Speed < -.3, "Keeping the brake held at rest allows deliberate reverse.");
        Console.WriteLine("PASS brake before reverse");
    }

    private static void Expect(bool condition, string failure)
    {
        if (!condition) throw new InvalidOperationException(failure);
    }
}
