using System.Numerics;

namespace TalaRover;

internal static class FinalDeliveryChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var field = RelayCourse.For(3);
        var fieldDrive = DriveCourse.For(3);
        check(Shoot(field, fieldDrive, field.LaunchX, 26, 5.8).Contact == RelayContact.Delivered &&
            Shoot(field, fieldDrive, field.LaunchX, 26, 7.2).Contact == RelayContact.OutOfBounds,
            "the gate power cell reaches or overshoots the receiver when only launch speed changes");
        check(Shoot(field, fieldDrive, field.LaunchX, 10, 4.9).HitObstacle?.Name == "Service gate",
            "the actual Level 4 service gate also blocks a flat shot");
        var fieldDelivery = new RelayDelivery(field);
        check(fieldDelivery.TryLaunch(Muzzle(field, fieldDrive, field.LaunchX, 26), 26, 5.8),
            "the gate power cell launches from Field Aid");
        fieldDelivery.Step(25);
        var gateCheckpoint = new RelayDelivery(field);
        check(fieldDelivery.Delivered && gateCheckpoint.Restore(fieldDelivery.Snapshot()) && gateCheckpoint.Delivered &&
            gateCheckpoint.LastShot!.Path.SequenceEqual(fieldDelivery.LastShot!.Path) &&
            !gateCheckpoint.CanLaunch,
            "the gate catch and measured path restore after the rover returns to driving");

        var clinic = RelayCourse.For(4);
        var clinicDrive = DriveCourse.For(4);
        check(Shoot(clinic, clinicDrive, clinicDrive.ParkCenter, 30, 6.3).Contact == RelayContact.Delivered &&
            Shoot(clinic, clinicDrive, clinicDrive.ParkCenter, 45, 6.3).HitObstacle?.Name == "Clinic canopy" &&
            Shoot(clinic, clinicDrive, clinicDrive.ParkCenter, 15, 6.3).HitObstacle?.Name == "Basalt spur",
            "the Level 5 capsule needs an arc between the spur and canopy at the same launch speed");
        check(Shoot(clinic, clinicDrive, 57.3, 30, 6.55).Contact == RelayContact.Delivered &&
            Shoot(clinic, clinicDrive, 59.7, 30, 6.25).Contact == RelayContact.Delivered,
            "the clinic delivery is reachable from both ends of the usable handoff bay");

        var course = RelayCourse.For(5);
        var drive = DriveCourse.For(5);
        var raised = course.ReceiverAt(2);
        var lowered = course.ReceiverAt(6);
        check(raised.Left == lowered.Left && raised.Top > lowered.Top + 1 &&
            raised.Width < RelayCourse.For(2).Receiver.Width,
            "Level 6 uses a narrower vertical lift, with more than a meter of travel");
        check(course is { Level: 5, Allowance: 7 } && course.Receiver.Bottom - course.ReceiverLift >= 1.35 &&
            (course.Receiver.Left + course.Receiver.Right) * .5 is >= 21 and <= 24 &&
            course.Terrain[0][1] == new GroundPoint(drive.EndX - drive.ParkCenter, 0),
            "the Level 6 power-cell arena joins the drive lip and has a compact raised receiving tray");

        var delivery = new RelayDelivery(course);
        delivery.Step(6);
        var muzzle = Muzzle(course, drive, drive.ParkCenter, 32);
        var prediction = delivery.Predict(muzzle, 32, 7);
        check(delivery.TryLaunch(muzzle, 32, 7),
            "the finale accepts cargo from the parked rover's mounted launcher");
        delivery.Step(25);
        check(delivery is { Delivered: false, Stars: 0, Remaining: 6, NeedsReload: true } && delivery.LastShot!.Velocity.Y < 0 &&
            prediction is { Contact: RelayContact.Delivered } && prediction.Path.SequenceEqual(delivery.LastShot.Path),
            "one catch powers the lower dock and reloads without finishing the finale");
        check(delivery.Received == 1 && !delivery.RetryShot(),
            "the second shot waits for the lift to reach its upper range");
        var savedLowerDock = delivery.Snapshot();
        var resumed = new RelayDelivery(course);
        check(resumed.Restore(savedLowerDock) && resumed.RetryShot() && resumed.Received == 1 &&
            resumed.Receiver.Top > raised.Top && resumed.Receiver.Width < raised.Width,
            "the parked checkpoint remembers the first catch and restores the smaller upper dock");
        check(resumed.Predict(muzzle, 32, 7)?.Contact != RelayContact.Delivered,
            "the lower-dock aim does not reach the upper dock");
        var upperMuzzle = Muzzle(course, drive, drive.ParkCenter, 42);
        check(resumed.TryLaunch(upperMuzzle, 42, 6.6), "the upper dock accepts a second launch");
        resumed.Step(25);
        check(resumed is { Delivered: true, Received: 2, Stars: 3, ShotsUsed: 2, Remaining: 5 },
            "two cells complete the finale inside the original seven-shot supply");
        var restarted = new RelayDelivery(course);
        check(restarted.Restore(savedLowerDock), "the first catch can be restored");
        restarted.ResetAttempt();
        check(restarted is { Received: 0, Remaining: 7, AttemptRestarts: 1 } && restarted.Receiver == course.Receiver,
            "a supply refill restarts both dock objectives at the parked rover");
        check(Shoot(course, drive, drive.ParkCenter, 32, 7, phase: 2).Contact == RelayContact.OutOfBounds,
            "the same power-cell shot misses if the lift is at a different height on arrival");

        var gantry = Shoot(course, drive, drive.ParkCenter, 12, 8);
        var conduit = Shoot(course, drive, drive.ParkCenter, 19, 6.8);
        var rim = Shoot(course, drive, drive.ParkCenter, 28, 7);
        check(gantry is { Contact: RelayContact.Structure, HitObstacle.Name: "Collapsed gantry" } &&
            conduit is { Contact: RelayContact.Structure, HitObstacle.Name: "Damaged power conduit" } &&
            rim is { Contact: RelayContact.Structure, HitObstacle.Name: "Broken crater rim" },
            "all three finale obstacles can block the cell before delivery");

        check(Shoot(course, drive, drive.ParkMin, 42, 6.8).Contact == RelayContact.Delivered &&
            Shoot(course, drive, drive.ParkMin, 48, 6.8).Contact == RelayContact.Delivered &&
            Shoot(course, drive, drive.ParkMax, 40, 5.8).Contact == RelayContact.Delivered &&
            Shoot(course, drive, drive.ParkMax, 48, 5.6).Contact == RelayContact.Delivered,
            "both edges of the finale parking bay offer two distinct launcher arcs");
        check(course.Stars(2) == 3 && course.Stars(3) == 2 && course.Stars(5) == 2 && course.Stars(7) == 1,
            "finale launch stars use the seven-cell scoring bands");
    }

    private static RelayShot Shoot(RelayCourse course, DriveCourse drive, double x, double angle, double speed, double phase = 0)
    {
        var delivery = new RelayDelivery(course);
        delivery.Step(phase);
        if (!delivery.TryLaunch(Muzzle(course, drive, x, angle), angle, speed))
            throw new InvalidOperationException("Could not start the test shot.");
        delivery.Step(25);
        return delivery.LastShot!;
    }

    private static Vector2 Muzzle(RelayCourse course, DriveCourse drive, double x, double angle)
    {
        var rover = new RoverDrive(drive);
        if (course.OpensServiceGate) rover.PayloadMass = MedicalRoute.For(course.Level).CrateMass;
        rover.Reset(x);
        rover.Secure();
        float pitch = (float)rover.Pitch;
        float c = MathF.Cos(pitch), s = MathF.Sin(pitch);
        var pivot = rover.Position + new Vector2(-.53f * c - .62f * s, -.53f * s + .62f * c);
        float radians = (float)(angle * Math.PI / 180);
        return pivot + new Vector2(MathF.Cos(radians), MathF.Sin(radians)) -
            new Vector2((float)course.LaunchX, (float)course.LaunchY);
    }
}
