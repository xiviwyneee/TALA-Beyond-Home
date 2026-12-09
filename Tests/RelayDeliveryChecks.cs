using System.Numerics;

namespace TalaRover;

internal static class RelayDeliveryChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var movingRelay = new RelayDelivery(RelayCourse.For(2));
        var openings = Enumerable.Range(0, 61).Select(index => 5.3 + index * .04).ToArray();
        bool[] earlyContacts = openings.Select(speed =>
            movingRelay.Predict(Muzzle(2, 42), 42, speed)?.Contact == RelayContact.Delivered).ToArray();
        movingRelay.Step(4);
        bool[] laterContacts = openings.Select(speed =>
            movingRelay.Predict(Muzzle(2, 42), 42, speed)?.Contact == RelayContact.Delivered).ToArray();
        check(!earlyContacts.SequenceEqual(laterContacts) &&
            earlyContacts.Count(hit => hit) >= 3 && laterContacts.Count(hit => hit) >= 3,
            "the moving relay changes which shots land and leaves several workable settings");
        double passingSpeed = openings[Array.FindIndex(laterContacts, hit => hit)];
        Vector2 movingMuzzle = Muzzle(2, 42);
        var forecast = movingRelay.Predict(movingMuzzle, 42, passingSpeed)!;
        check(movingRelay.TryLaunch(movingMuzzle, 42, passingSpeed), "a predicted moving-tray delivery can launch");
        while (movingRelay.Active) movingRelay.Step(1d / 120);
        var docked = movingRelay.Receiver;
        movingRelay.Step(2);
        check(movingRelay.Delivered && movingRelay.LastShot!.ImpactPoint == forecast.ImpactPoint &&
            docked == movingRelay.Receiver, "the moving tray catches at the predicted point and stops on receipt");
        check(RelayCourse.For(0).Obstacles.Count == 2 && RelayCourse.For(1).Obstacles.Count == 6,
            "each of the first two outposts adds one visible collision obstacle");

        check(Center(RelayCourse.For(0).Receiver) is >= 15 and <= 16 &&
            Center(RelayCourse.For(1).Receiver) is >= 20 and <= 22 &&
            Center(RelayCourse.For(2).Receiver) is >= 21 and <= 24 &&
            RelayCourse.For(2).Receiver.Top is >= 2.5 and <= 3 &&
            Enumerable.Range(0, 3).All(level => RelayCourse.For(level).WorldEnd <= 28),
            "all three receiving trays fit the compact delivery arenas");
        check(Enumerable.Range(0, 3).All(level =>
        {
            var drive = DriveCourse.For(level);
            return RelayCourse.For(level).Terrain[0][1] == new GroundPoint(drive.EndX - drive.ParkCenter, 0);
        }), "each delivery crater starts at the matching driving lip");

        var first = Shoot(0, 28, 5.2);
        var second = Shoot(1, 21, 6.8);
        var lower = Shoot(2, 16, 9.2);
        var higher = Shoot(2, 42, 6.2);
        check(first is { Delivered: true, ShotsUsed: 1, Remaining: 4, Stars: 3 }, "A clears both rocks and delivers one capsule");
        check(second.Delivered && Height(second.LastShot!, 8.06) > 2.39f && Height(second.LastShot!, 9.84) > 2.39f &&
            Height(second.LastShot!, 16.01) < 3.18f && second.LastShot!.Velocity.Y < 0,
            "B takes one uninterrupted ballistic arc over the support and under the beam");
        check(lower.Delivered && higher.Delivered && Height(lower.LastShot!, 14.5) < 4.11f &&
            Height(higher.LastShot!, 12.56) > 5.79f && Height(higher.LastShot!, 17.04) > 5.79f &&
            lower.LastShot!.Velocity.Y < 0 && higher.LastShot!.Velocity.Y < 0,
            "C side and open-roof arcs both work with the scaffold intact");

        var parkingSetups = new (int Level, double Offset, double Angle, double Speed)[]
        {
            (0, -4.5, 15, 7.2), (0, 4.5, 18, 4.5),
            (1, -4.5, 16, 8.2), (1, 4.5, 18, 6.0),
            (2, -5, 36, 7.0), (2, 0, 42, 6.2), (2, 5, 43, 5.4)
        };
        foreach (var (level, offset, angle, speed) in parkingSetups)
        {
            double[] phases = level == 2 ? [0, 2, 4, 6] : [0];
            check(phases.All(phase => HasAimWindow(level, offset, angle, speed, phase)),
                $"Outpost {level + 1} has a forgiving aim window from {offset:+0.0;-0.0;0} m at every sampled phase");
        }

        var bay = Shoot(0, 10, 3, -4.5);
        check(bay.LastShot is { Contact: RelayContact.Terrain, ImpactPoint: { X: < 4.5f, Y: > .23f and < .25f } },
            "short launches hit the visible floor within the parking bay");

        var collision = Shoot(0, 10, 7.2);
        check(collision.LastShot is { Contact: RelayContact.Structure, ImpactPoint.X: < 8.5f } &&
            collision.LastShot.Path[^1] == collision.LastShot.ImpactPoint && !collision.Delivered && !collision.CanLaunch,
            "a support hit ends the shot immediately and requires a reload");
        check(collision.RetryShot() && collision.ShotsUsed == 1 && collision.Remaining == 4,
            "shot retry retains spent cargo");
        check(collision.TryLaunch(Muzzle(0, 28), 28, 5.2) && !collision.TryLaunch(Muzzle(0, 28), 28, 5.2) &&
            collision.ShotsUsed == 2, "only one capsule can be unresolved");
        var resumed = new RelayDelivery(RelayCourse.For(0));
        check(resumed.Restore(collision.Snapshot()) && !resumed.Active && resumed.ShotsUsed == 2 &&
            !resumed.CanLaunch && resumed.RetryShot(), "interrupted flight resumes as a spent shot");
        var empty = new RelayDelivery(RelayCourse.For(0));
        check(empty.Restore(new RelayDeliverySnapshot(5, 2, false, false, true)) && !empty.RetryShot(),
            "no capsule can be reloaded after the allowance is spent");
        empty.ResetAttempt();
        check(empty is { ShotsUsed: 0, Remaining: 5, AttemptRestarts: 3, CanLaunch: true },
            "attempt restart refills the configured allowance and records a restart");

        var crate = Shoot(1, 10.5, 9);
        check(crate.LastShot?.Contact == RelayContact.Crate && crate.Snapshot().CrateDisplaced,
            "the B alternate approach moves the marked maintenance crate");
        crate.Step(6);
        var crateBounds = crate.Obstacles.Single(item => item.Kind == DeliveryObstacleKind.Crate).Bounds;
        check(Math.Abs(crateBounds.Bottom + 2.3) < .001 && crateBounds.Left > 14.5 && crateBounds.Right < 16.8 &&
            crate.RetryShot() && crate.TryLaunch(Muzzle(1, 10.5), 10.5, 9),
            "the loose crate settles in the crater pocket away from the receiver");
        crate.Step(24);
        check(crate.Delivered && crate.ShotsUsed == 2 && crate.PreviousShot?.Contact == RelayContact.Crate,
            "the B alternate trajectory succeeds after the crate is displaced");

        var brace = Shoot(2, 21, 7.9);
        check(brace.LastShot?.Contact == RelayContact.Fragile && brace.Snapshot().ScaffoldBroken &&
            brace.Obstacles.All(item => item.Kind != DeliveryObstacleKind.Fragile) && brace.RetryShot() &&
            brace.TryLaunch(Muzzle(2, 21), 21, 7.9), "the C brace breaks once and the impact is a spent shot");
        brace.Step(24);
        check(brace.Delivered && brace.ShotsUsed == 2, "the second C shot uses the opened alternate path");
        brace.ResetAttempt();
        check(brace.Obstacles.SequenceEqual(brace.Course.Obstacles), "attempt restart restores the original scaffold");

        var update = new RelayDelivery(RelayCourse.For(0));
        update.TryLaunch(Muzzle(0, 28), 28, 5.2);
        while (update.Active) update.Step(.01);
        check(update.LastShot!.Contact == first.LastShot!.Contact &&
            update.LastShot.ImpactPoint == first.LastShot.ImpactPoint, "shot outcomes are identical across update rates");

        CheckScan(check);
    }

    private static void CheckScan(Action<bool, string> check)
    {
        var delivery = new RelayDelivery(RelayCourse.For(0));
        var blocked = delivery.Scan(Muzzle(0, 10), 10, 7.2);
        var delivered = delivery.Scan(Muzzle(0, 28), 28, 5.2);
        check(blocked.SequenceEqual(Shoot(0, 10, 7.2).LastShot!.Path) &&
            delivered.SequenceEqual(Shoot(0, 28, 5.2).LastShot!.Path),
            "surveys report the exact first-impact path for a blocked shot and a delivered shot");
        check(delivery.CanScan && delivery.Snapshot() == new RelayDeliverySnapshot(0, 0, false, false, false) &&
            delivery.LastShot == null && delivery.PreviousShot == null && delivery.Obstacles.SequenceEqual(delivery.Course.Obstacles),
            "surveying does not use cargo, modify structures, or update shot history");
        check(delivery.Scan(new Vector2(float.NaN, 0), 28, 5.2).Count == 0 &&
            delivery.Scan(Muzzle(0, 28), 28, 0).Count == 0,
            "invalid survey inputs do not produce a trajectory");

        var brace = new RelayDelivery(RelayCourse.For(2));
        var muzzle = Muzzle(2, 21);
        var intact = brace.Scan(muzzle, 21, 7.9);
        check(brace.Obstacles.Any(item => item.Kind == DeliveryObstacleKind.Fragile), "scanning an impact leaves the brace intact");
        brace.TryLaunch(muzzle, 21, 7.9);
        check(!brace.CanScan && brace.Scan(muzzle, 21, 7.9).Count == 0, "an unresolved capsule gates surveying");
        brace.Step(24);
        var broken = brace.Scan(muzzle, 21, 7.9);
        check(intact.SequenceEqual(brace.LastShot!.Path) && broken[^1].X > intact[^1].X &&
            broken[^1].Y > brace.Course.Receiver.Top && brace.ShotsUsed == 1 && brace.NeedsReload,
            "the next survey reflects a broken brace without changing the reload state");

        var crate = new RelayDelivery(RelayCourse.For(1));
        var crateMuzzle = Muzzle(1, 10.5);
        crate.TryLaunch(crateMuzzle, 10.5, 9);
        while (crate.Active) crate.Step(1d / 120);
        check(!crate.CanScan && crate.Scan(crateMuzzle, 10.5, 9).Count == 0,
            "a moving crate temporarily gates surveying");
        crate.Step(6);
        check(crate.CanScan && crate.Scan(crateMuzzle, 10.5, 9)[^1].X > crate.LastShot!.ImpactPoint!.Value.X,
            "surveying resumes after a crate settles and includes its new position");

        var shot = Shoot(0, 28, 5.2).LastShot!;
        var expectedApex = shot.InitialVelocity.Y * shot.InitialVelocity.Y / (2 * RelayDelivery.Gravity);
        check(Math.Abs(shot.ApexAboveMuzzle - expectedApex) < .001 &&
            Math.Abs(shot.Range - (shot.ImpactPoint!.Value.X - shot.Origin.X)) < .001 &&
            Math.Abs(shot.ImpactSpeed!.Value - shot.Velocity.Length()) < .001,
            "shot telemetry uses measured flight time and impact kinematics");
    }

    private static Vector2 Muzzle(int level, double angle, double offset = 0)
    {
        var course = DriveCourse.For(level);
        var rover = new RoverDrive(course);
        rover.Reset(course.ParkCenter + offset);
        rover.Secure();
        float pitch = (float)rover.Pitch;
        float c = MathF.Cos(pitch), s = MathF.Sin(pitch);
        var pivot = rover.Position + new Vector2(-.53f * c - .62f * s, -.53f * s + .62f * c);
        float radians = (float)(angle * Math.PI / 180);
        return pivot + new Vector2(MathF.Cos(radians), MathF.Sin(radians)) -
            new Vector2((float)course.ParkCenter, (float)course.ParkY);
    }

    private static bool HasAimWindow(int level, double offset, double angle, double speed, double phase)
    {
        var delivery = new RelayDelivery(RelayCourse.For(level));
        delivery.Step(phase);
        for (int degree = -5; degree <= 6; degree++)
        {
            double candidateAngle = angle + degree;
            var muzzle = Muzzle(level, candidateAngle, offset);
            int consecutive = 0;
            for (int step = -13; step <= 13; step++)
            {
                bool good = delivery.Predict(muzzle, candidateAngle, speed + step * .1)?.Contact == RelayContact.Delivered;
                consecutive = good ? consecutive + 1 : 0;
                if (consecutive >= 3) return true;
            }
        }
        return false;
    }

    private static RelayDelivery Shoot(int level, double angle, double speed, double offset = 0)
    {
        var delivery = new RelayDelivery(RelayCourse.For(level));
        if (!delivery.TryLaunch(Muzzle(level, angle, offset), angle, speed)) throw new InvalidOperationException("Could not start test shot.");
        while (delivery.Active) delivery.Step(1d / 120);
        return delivery;
    }

    private static float Height(RelayShot shot, double x) => shot.PositionAt((x - shot.Origin.X) / shot.InitialVelocity.X).Y;
    private static double Center(DeliveryRect rect) => (rect.Left + rect.Right) * .5;
}
