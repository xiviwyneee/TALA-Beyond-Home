namespace TalaRover;

internal static class FinaleDriveChecks
{
    private const double Dt = 1.0 / 120;

    public static void Run(Action<bool, string> check)
    {
        var relief = MedicalRoute.For(3);
        var reliefCourse = DriveCourse.For(3);
        check(relief.Stops.All(stop => stop.MaxX - stop.MinX <= 6.5),
            "Level 4 requires braking into two compact receiving bays");
        check(relief.Stops.Count == 2 && relief.Stops[0].MaxX < relief.Stops[1].MinX &&
            reliefCourse.Terrain.Count == 1 && reliefCourse.HeightAt(40) is not null,
            "Emergency Supplies has a continuous deck between the handoffs");
        check(reliefCourse.HeightAt(37.5) > reliefCourse.HeightAt(40) + .55 &&
            reliefCourse.HeightAt(53.9) > reliefCourse.HeightAt(56.8) + .75 &&
            reliefCourse.GripAt(37.5) < reliefCourse.GripAt(30) && relief.Stops[1].MaxX - relief.Stops[1].MinX < 5,
            "Level 4 crosses two low-grip crests before the tighter Survey Crew bay");
        double firmStop = MeasureStop(reliefCourse, relief.CrateMass, 24.5);
        double looseStop = MeasureStop(reliefCourse, relief.CrateMass, 42);
        check(firmStop > 0 && looseStop > firmStop * 1.7,
            $"the same loaded rover takes longer to stop on dust at the same speed ({looseStop:0.00} m versus {firmStop:0.00} m)");
        var truck = new RoverDrive(reliefCourse) { PayloadMass = relief.CrateMass * relief.Stops.Count };
        truck.Reset(reliefCourse.StartX);
        var blocked = new RoverDrive(reliefCourse);
        blocked.Reset(32);
        for (int i = 0; i < 600; i++) blocked.Step(Dt, true, false, 0, allowReverse: false);
        check(blocked.GateClosed && blocked.Position.X < reliefCourse.GateX && Math.Abs(blocked.Speed) < .01,
            "the closed service gate physically stops a rover under throttle");
        blocked.OpenGate();
        for (int i = 0; i < 1500 && blocked.Failure is null && blocked.Position.X < 42; i++)
            blocked.Step(Dt, true, false, 0, allowReverse: false);
        check(!blocked.GateClosed && blocked.Position.X >= 42,
            $"opening the gate makes the Survey Crew road driveable (x {blocked.Position.X:0.00} m)");
        foreach (var stop in relief.Stops)
        {
            DriveToStop(truck, stop, stop == relief.Stops[0] ? 20 : 49);
            CheckStop(check, truck, stop);
            truck.Secure();
            truck.PayloadMass -= relief.CrateMass;
            truck.OpenGate();
        }
        check(truck.PayloadMass == 0, "Both Emergency Supplies handoffs unload their own crate");
        var afterHandoff = new RoverDrive(reliefCourse) { PayloadMass = relief.CrateMass };
        afterHandoff.OpenGate();
        afterHandoff.Reset(relief.Stops[0].Center);
        check(IsSafeStop(afterHandoff, relief.Stops[0]) && afterHandoff.Speed == 0,
            "The first handoff checkpoint restores a stationary rover with one remaining crate");
        DriveToStop(afterHandoff, relief.Stops[1], 49);
        check(IsSafeStop(afterHandoff, relief.Stops[1]),
            $"Survey Crew remains reachable from the first handoff checkpoint (x {afterHandoff.Position.X:0.00} m)");
        var lateBrake = new RoverDrive(reliefCourse) { PayloadMass = relief.CrateMass };
        lateBrake.OpenGate();
        lateBrake.Reset(relief.Stops[0].Center);
        DriveToStop(lateBrake, relief.Stops[1], 52);
        check(lateBrake.Failure is not null && lateBrake.Position.X > 55,
            "braking too late for the second loose crest can roll the loaded rover");

        var ridge = MedicalRoute.For(4);
        var ridgeCourse = DriveCourse.For(4);
        MedicalStop garage = ridge.Stops.Single();
        check(garage.MaxX - garage.MinX <= 6,
            "Level 5 has a shorter stopping bay at the end of the descent");
        check(ridgeCourse.HeightAt(38) < ridgeCourse.HeightAt(36) - .35 &&
            ridgeCourse.HeightAt(38) < ridgeCourse.HeightAt(40) - .30,
            "the ridge has a washout the rover must descend into and climb out of");
        check(ridgeCourse.HeightAt(45.5) < ridgeCourse.HeightAt(48) - .35 &&
            garage.MaxX - garage.MinX < relief.Stops[1].MaxX - relief.Stops[1].MinX,
            "Level 5 has a second washout and the narrowest medical bay");
        check(ridge.CrateMass > relief.CrateMass * relief.Stops.Count &&
            ridgeCourse.HeightAt(34) > garage.Grade + 4 && garage.MinX == ridgeCourse.ParkMin &&
            garage.MaxX == ridgeCourse.ParkMax, "Over the Ridge has a heavier crate and a downhill approach to the garage");
        var loaded = new RoverDrive(ridgeCourse) { PayloadMass = ridge.CrateMass };
        var empty = new RoverDrive(ridgeCourse);
        loaded.Reset(ridgeCourse.StartX);
        check(Math.Abs(loaded.GroundForce - (RoverDrive.Mass + ridge.CrateMass) * RoverDrive.Gravity) < .01,
            "Loaded suspension starts in equilibrium under lunar gravity");
        for (int i = 0; i < 120; i++)
        {
            loaded.Step(Dt, true, false, 0);
            empty.Step(Dt, true, false, 0);
        }
        check(loaded.Speed < empty.Speed * .95,
            $"The heavier crate slows acceleration under the same motor torque ({loaded.Speed:0.00} versus {empty.Speed:0.00} m/s at 1 s)");
        var uncheckedDescent = new RoverDrive(ridgeCourse) { PayloadMass = ridge.CrateMass };
        uncheckedDescent.Reset(ridgeCourse.StartX);
        for (int i = 0; i < 5400 && uncheckedDescent.Failure is null && uncheckedDescent.Position.X < garage.MinX; i++)
            uncheckedDescent.Step(Dt, true, false, 0, allowReverse: false);
        check(uncheckedDescent.Failure is not null && uncheckedDescent.HasCheckpoint && uncheckedDescent.Position.X > 43,
            $"full throttle through the second washout causes a crash after the ridge checkpoint (x {uncheckedDescent.Position.X:0.00} m)");
        uncheckedDescent.Reset(ridgeCourse.StartX);
        DriveRidge(uncheckedDescent, garage, useTrim: false);
        check(uncheckedDescent.Failure?.Contains("damaged the medical crate") == true,
            "braking alone leaves the crate vulnerable to the landing at the tested pace");
        DriveRidge(loaded, garage);
        CheckStop(check, loaded, garage);
        loaded.Reset(ridgeCourse.CheckpointX);
        DriveRidge(loaded, garage);
        CheckStop(check, loaded, garage);
        loaded.Reset(garage.Center);
        check(loaded.CanPark && loaded.PayloadMass == ridge.CrateMass,
            "Garage checkpoint restores a stable parked rover with its loaded cargo mass");

        var final = DriveCourse.For(5);
        var finalRover = new RoverDrive(final);
        var bay = new MedicalStop("Final delivery bay", final.ParkMin, final.ParkMax, final.ParkY);
        DriveToStop(finalRover, bay);
        CheckStop(check, finalRover, bay);
        finalRover.Reset(final.ParkMax);
        check(finalRover.CanPark && final.ParkCenter == 38.5 && final.ParkY == .4 && final.EndX == 44.5 &&
            final.HeightAt(final.EndX) == .4 && final.HeightAt(final.EndX + .01) is null,
            "The entire final launch bay is supported up to the shared delivery cliff edge");
    }

    private static void DriveRidge(RoverDrive rover, MedicalStop stop, bool useTrim = true)
    {
        bool easingOff = false;
        for (int i = 0; i < 5400 && rover.Failure is null && !IsSafeStop(rover, stop); i++)
        {
            easingOff = (easingOff || rover.Speed >= 3.45) && rover.Speed > 2.8;
            bool brake = rover.Position.X >= 55 || rover.Position.X >= 36.6 && easingOff;
            int trim = useTrim && rover.Position.X is >= 31 and < 40 ? 1 : 0;
            rover.Step(Dt, !brake, brake, trim, allowReverse: false);
        }
    }

    private static double MeasureStop(DriveCourse course, double cargo, double startX)
    {
        var rover = new RoverDrive(course) { PayloadMass = cargo };
        rover.OpenGate();
        rover.Reset(startX);
        for (int i = 0; i < 1200 && rover.Speed < 2.2 && rover.Failure is null; i++)
            rover.Step(Dt, true, false, 0, allowReverse: false);
        if (rover.Failure != null || rover.Speed < 2.2) return double.NaN;
        double brakeX = rover.Position.X;
        for (int i = 0; i < 1200 && rover.Speed > .12 && rover.Failure is null; i++)
            rover.Step(Dt, false, true, 0, allowReverse: false);
        return rover.Failure == null && rover.Speed <= .12 ? rover.Position.X - brakeX : double.NaN;
    }

    private static void DriveToStop(RoverDrive rover, MedicalStop stop, double? brakeX = null)
    {
        bool brake = false;
        for (int i = 0; i < 5400 && rover.Failure is null; i++)
        {
            double projectedStop = rover.Position.X + Math.Pow(Math.Max(0, rover.Speed), 2) / 2.4;
            brake |= rover.Speed > .1 && (brakeX is { } x ? rover.Position.X >= x : projectedStop >= stop.Center);
            rover.Step(Dt, !brake, brake, 0, allowReverse: false);
            if (brake && IsSafeStop(rover, stop)) return;
        }
    }

    private static void CheckStop(Action<bool, string> check, RoverDrive rover, MedicalStop stop)
    {
        check(IsSafeStop(rover, stop), $"{stop.Name} safe park at x {rover.Position.X:0.00} m, " +
            $"speed {rover.Speed:0.00} m/s, pitch {rover.Pitch:0.00} rad ({rover.Failure ?? "no route error"})");
    }

    private static bool IsSafeStop(RoverDrive rover, MedicalStop stop) => rover.Failure is null && rover.Grounded &&
        rover.RearWheel.X >= stop.MinX && rover.FrontWheel.X <= stop.MaxX &&
        rover.Velocity.Length() <= stop.HandoffSpeed && Math.Abs(rover.Pitch) <= RoverDrive.ParkPitch;
}
