using System.Text.Json;

namespace TalaRover;

internal static class MissionRunChecks
{
    private const double Dt = 1.0 / 120;

    public static void Run(Action<bool, string> check)
    {
        for (int level = 0; level < RelayMission.All.Length; level++)
        {
            var run = new MissionRun();
            var rover = DriveToBay(level, run);
            check(rover.Failure is null && run.PickupCount == 3 && run.ScanCharges == 3,
                $"Outpost {level + 1} awards three route chips on a normal drive");
            check(run.PeakSpeed > 4 && run.PeakAcceleration > .25 && run.DriveSeconds > 5,
                $"Outpost {level + 1} records live rover physics");

            for (int i = 0; i < 24; i++)
            {
                rover.Step(Dt, false, true, 0);
                run.Observe(rover, Dt);
            }
            check(run.PeakBraking > .3, $"Outpost {level + 1} records horizontal braking");
            check(run.UseScan(), $"Outpost {level + 1} spends one earned scan");
            var resume = new MissionRun(JsonSerializer.Deserialize<MissionRunSnapshot>(
                JsonSerializer.Serialize(run.Snapshot())));
            check(resume.Snapshot() == run.Snapshot() && resume.ScanCharges == 2,
                $"Outpost {level + 1} reloads spent scans and recorded driving physics");
            DriveToBay(level, resume);
            check(resume.PickupCount == 3 && resume.ScanCharges == 2,
                $"Outpost {level + 1} does not duplicate chips on checkpoint replay");
            int limit = level == 0 ? 1 : 2;
            check(resume.Rate(level, true, limit, 0) is { Stars: 3, Delivered: true, Efficient: true, Surveyed: true } &&
                resume.Rate(level, true, limit + 1, 0).Stars == 2,
                $"Outpost {level + 1} awards stars for delivery, efficient aim and survey chips");
            check(resume.Rate(level, true, limit, 1).Stars == 2 && resume.Rate(level, false, limit, 0).Stars == 0,
                $"Outpost {level + 1} reserves the fast-delivery star for the original capsule allowance");
        }

        var progress = ChapterProgress.New.Complete(0, new RelayResult(3, 1, DrivingBadges.NoRetries, BestMissionStars: 3));
        progress = progress.Complete(0, new RelayResult(2, 3, DrivingBadges.CleanArrival, BestMissionStars: 2));
        check(progress.Record(0) is { Stars: 3, Shots: 1, StarRating: 3,
            Badges: DrivingBadges.NoRetries | DrivingBadges.CleanArrival }, "a replay preserves the best mission stars and badges");
        var oldPerfectRun = new RelayResult(3, 1, DrivingBadges.None, BestPoints: 1250);
        var oldChipsOnly = new RelayResult(2, 2, DrivingBadges.None, BestPoints: 1100);
        check(oldPerfectRun.StarRating == 3 && oldChipsOnly.StarRating == 2 &&
            (oldChipsOnly with { BestPoints = 1000 }).StarRating == 1 &&
            (oldPerfectRun with { BestPoints = 0 }).StarRating == 2, "earlier records convert to stars without inventing completed objectives");
        check(new MissionRun().Rate(0, true, 3, 0).Stars == 1 &&
            new MissionRun().Rate(0, true, 1, 0).Stars == 2, "chips and a quick delivery are independent star goals");

        const string oldSave = """
            {"Version":1,"IntroSeen":true,"A":{"Stars":2,"Shots":3,"Badges":0},
             "B":null,"C":null,"Active":{"MissionId":"across-the-crater","Point":0}}
            """;
        var legacy = JsonSerializer.Deserialize<ChapterProgress>(oldSave);
        check(legacy?.IsValid() == true && legacy.Active?.Run is null && legacy.A?.StarRating == 1,
            "Existing saves load before points and run telemetry were recorded");
        check((legacy! with { Active = legacy.Active! with { Run = new MissionRunSnapshot(1, 2, 0, 0, 0, 0) } }).IsValid() == false,
            "Save validation rejects more scan charges than collected chips");

        var scannedRun = new MissionRun();
        check(!scannedRun.UseScan(), "A fresh mission cannot scan without a chip");
        DriveToBay(1, scannedRun);
        scannedRun.UseScan();
        var parked = new MissionResume("across-the-crater", DriveSavePoint.Delivery, ParkedX: 62,
            Delivery: new RelayDeliverySnapshot(0, 0, false, false, false), CargoLoaded: true,
            Run: scannedRun.Snapshot(), ScanActive: true);
        var armedSave = legacy with { Active = parked };
        var armedReload = JsonSerializer.Deserialize<ChapterProgress>(JsonSerializer.Serialize(armedSave));
        check(armedReload?.IsValid() == true && armedReload.Active?.ScanActive == true &&
            armedReload.Active.Run?.ScanCharges == 2, "A parked active scan survives reload without refunding its charge");
        check(!(armedSave with { Active = parked with { Run = null } }).IsValid(),
            "An active scan must be backed by a spent charge");
    }

    private static RoverDrive DriveToBay(int level, MissionRun run)
    {
        var course = DriveCourse.For(level);
        var rover = new RoverDrive(course);
        if (level == 3) rover.OpenGate();
        if (level == 4)
        {
            rover.PayloadMass = MedicalRoute.For(level).CrateMass;
            rover.Reset(course.StartX);
        }
        bool easingOff = false;
        for (int i = 0; i < 3600 && rover.Position.X < course.ParkMin && rover.Failure is null; i++)
        {
            double previousX = rover.Position.X;
            easingOff = (easingOff || rover.Speed >= 3.45) && rover.Speed > 2.8;
            bool brake = level == 4 && previousX >= 36.6 && easingOff;
            int trim = level == 4 && previousX is >= 31 and < 40 ? 1 : 0;
            rover.Step(Dt, !brake, brake, trim, allowReverse: false);
            run.Observe(rover, Dt);
            run.Collect(level, previousX, rover);
        }
        return rover;
    }
}
