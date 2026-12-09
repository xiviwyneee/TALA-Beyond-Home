using Godot;

namespace TalaRover;

public partial class Prologue
{
    private async Task VerifyChapter()
    {
        try
        {
            captureDirectory = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith("--captures="))?[11..];
            if (captureDirectory != null) Directory.CreateDirectory(captureDirectory);
            await Frames(5);
            Enter(Screen.Map);
            Check(FindButton("Start mission").Disabled == false &&
                Descendants(page).OfType<Button>().Count(button => button.Text == "Locked" && button.Disabled) == 5,
                "fresh map opens the first of six missions");
            await Click("Start mission");
            for (int i = 0; i < Briefing.Length; i++)
            {
                CheckSpeaker(Briefing[i].Crew, StoryStage.SpeakerName(Briefing[i].Crew));
                await Frame($"chapter-01-briefing-{Briefing[i].Scene + 1}");
                await Click(i == Briefing.Length - 1 ? "Accept mission" : "Continue");
            }
            Check(screen == Screen.ChapterIntro && !store.LoadChapter().IntroSeen, "Level 1 controls wait until after the chapter briefing");
            CheckControlsGuide("Rover and launcher controls", "Rover", "Launcher");
            await Frame("chapter-01a-relay-controls");
            await Click("Start Level 1");
            var watched = chapter.Active;
            Check(screen == Screen.ChapterMission && watched is { Point: DriveSavePoint.Start, CargoLoaded: false } &&
                store.LoadChapter().IntroSeen, "briefing advances to fresh mission and persists completion");
            Check(modal == null, "the first drive opens without a second controls guide");
            await Click("Menu");
            await Frame("chapter-02-pause");
            await Click("Controls");
            CheckControlsGuide("Rover and launcher controls", "Rover", "Launcher");
            KeyPress(Key.Escape);
            await Frames(2);
            await Click("Settings");
            await Frame("chapter-03-settings");
            KeyPress(Key.Escape);
            await Frames(3);
            await Click("Chapter Map");
            chapter = ChapterProgress.New;
            Enter(Screen.Map);
            await Click("Start mission");
            await Click("Skip briefing");
            await Click("Start Level 1");
            Check(screen == Screen.ChapterMission && chapter.Active == watched, "watch and skip produce the same mission state");

            await CheckRoverKeyboard();
            OpenMission(0, showControls: false);

            for (int level = 0; level < 3; level++)
            {
                await CheckMissionRun(level);
                await Click("Continue");
                Check(Descendants(page).OfType<CapsuleTrace>().Any(trace => trace.Shot == chapterDelivery.LastShot) &&
                    Descendants(page).OfType<Label>().Any(label => label.Text == "Peak |horizontal accel.|") &&
                    Descendants(page).OfType<MissionStarsView>().SingleOrDefault()?.Earned == (level == 0 ? 2 : 3),
                    "mission results show the earned stars, measured rover data and successful flight trace");
                await Frame($"chapter-{level + 4}-result");
                if (level < 2) await Click("Next mission");
            }

            await Click("Signal restored");
            for (int i = 0; i < SignalRestored.Length; i++)
            {
                var line = SignalRestored[i];
                CheckSpeaker(line.Crew, line.Name);
                Check(stage.StoryContact == (i == 0 ? Crew.Engineer : Crew.Coordinator),
                    "the Chapter 1 ending hands the scene over to the medical coordinator");
                if (i == 1) await Frame("chapter-07-medical-call");
                await Click("Continue");
            }
            await Frame("chapter-08-complete");
            var reopened = store.LoadChapter();
            Check(reopened.SignalRestored && !reopened.Finished && reopened.Unlocked(3) && !reopened.Unlocked(4) &&
                reopened.Active == null, "Chapter 1 completion unlocks only the first medical route");
            await Click("Emergency Supplies");
            Check(screen == Screen.MedicalBriefing, "Chapter 2 opens with the medical briefing");
            CheckSpeaker(Crew.Coordinator, StoryStage.SpeakerName(Crew.Coordinator));
            Check(stage.StoryContact == Crew.Coordinator, "the medical briefing shows the coordinator in the rover yard");
            await Frame("campaign-04-briefing");
            await Click("Continue");
            await Click("Start route");
            Check(screen == Screen.MedicalBriefing && !store.LoadChapter().MedicalIntroSeen,
                "Level 4 controls appear after the medical briefing and before the route");
            CheckControlsGuide("Medical delivery controls", "Rover", "Handoffs");
            await Frame("campaign-04a-medical-controls");
            await Click("Start Level 4");
            Check(store.LoadChapter().MedicalIntroSeen, "the medical briefing is recorded");
            for (int level = 3; level < 5; level++)
            {
                await CheckMedicalRun(level);
                Check(stage.View == Screen.MedicalBriefing && stage.StoryContact == Crew.Coordinator,
                    $"Level {level + 1} debrief uses the medical cast in the rover yard");
                CheckSpeaker(Crew.Coordinator, StoryStage.SpeakerName(Crew.Coordinator));
                if (level == 3) await Frame("campaign-04-debrief");
                await Click("Continue");
                Check(Descendants(page).OfType<Label>().Any(label => label.Text == "HANDOFF LOG") &&
                    Descendants(page).OfType<Label>().Any(label => label.Text == "Peak |horizontal accel.|") &&
                    Descendants(page).OfType<CapsuleTrace>().Any(trace => trace.Shot == chapterDelivery.LastShot) &&
                    Descendants(page).OfType<MissionStarsView>().SingleOrDefault()?.Earned == 3,
                    "medical results show the rover measurements, handoffs, projectile trace and earned stars");
                await Frame($"campaign-{level + 1:00}-results");
                await Click("Next mission");
            }
            await CheckMissionRun(5);
            Check(stage.StoryContact == Crew.Coordinator, "the Home Beacon debrief uses the Chapter 2 coordinator");
            CheckSpeaker(Crew.Coordinator, StoryStage.SpeakerName(Crew.Coordinator));
            await Click("Continue");
            Check(Descendants(page).OfType<CapsuleTrace>().Any() && store.LoadChapter().Finished,
                "the Home Beacon delivery records projectile data and completes the campaign");
            await Frame("campaign-06-results");
            await Click("Finish story");
            Check(screen == Screen.CampaignFinale && !Descendants(page).OfType<MarsOutpostView>().Any(),
                "the lunar story resolves before the credits");
            Check(stage.StoryContact == Crew.Coordinator, "the Chapter 2 finale keeps the medical coordinator with the crew");
            CheckSpeaker(Crew.Coordinator, StoryStage.SpeakerName(Crew.Coordinator));
            await Frame("campaign-07-ending");
            await Click("Continue");
            CheckSpeaker(Crew.Tala, StoryStage.SpeakerName(Crew.Tala));
            await Click("Credits");
            Check(screen == Screen.CampaignCredits && !Descendants(page).OfType<MarsOutpostView>().Any(),
                "credits precede the Mars outpost");
            CheckCredits(page);
            await Frame("campaign-08-credits");
            await Click("Continue");
            Check(screen == Screen.MarsTeaser && Descendants(page).OfType<MarsOutpostView>().Any(),
                "the broken outpost appears after the credits");
            await Frame("campaign-09-mars");
            await Click("Continue");
            await Frame("campaign-10-teaser-title");
            await Click("Chapter Map");
            Check(!FindButton("Replay ending").Disabled && Descendants(page).OfType<Button>().Count(b => b.Text == "Replay") == 6,
                "the finished map retains all six missions and the replayable ending");
            await Frame("chapter-10-map");
            await Click("Replay briefing");
            await Click("Skip briefing");
            Check(screen == Screen.Map && store.LoadChapter().Finished, "replaying the briefing preserves mission records");
            await Click("Replay");
            await Click("Start Level 1");
            Check(screen == Screen.ChapterMission && missionIndex == 0 && rover.Position.X == driveCourse.StartX &&
                chapterDelivery.Remaining == 5, "mission replay starts from scratch with best results retained");
            await Click("Menu");
            await Click("Restart mission");
            Check(chapter.Record(0) is { Stars: 2, Shots: 2 } && chapterDelivery.ShotsUsed == 0 &&
                drivePoint == DriveSavePoint.Start, "mission restart resets attempts without changing the saved record");

            await Click("Load cargo");
            await Click("Menu");
            await Click("Chapter Map");
            await Click("Replay");
            Check(modal != null && chapter.Active is { MissionId: "first-connection", CargoLoaded: true },
                "switching missions asks before replacing the active checkpoint");
            await Click("Keep checkpoint");
            Check(modal == null && chapter.Active is { MissionId: "first-connection", CargoLoaded: true },
                "cancelling a switch preserves the active checkpoint");

            await Click("Resume");
            await CheckEmptyDelivery();

            GD.Print($"CHAPTER VERIFIED {checkedScreens} screen states at {GetWindow().Size}.");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr(error.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task CheckEmptyDelivery()
    {
        rover.Reset(driveCourse.ParkCenter);
        Check(rover.CanPark, "the supply check starts in a valid delivery bay");
        await RunTo(() => chapterArmed, 1, "arming the delivery bay");
        KeyPress(Key.E);
        await RunTo(() => parked && deployment == 1 && chapterArmed, 2, "deploying the launcher for the supply check");
        shotAngle = RelayDelivery.MinAngle;
        shotSpeed = RelayDelivery.MinSpeed;
        var shortShot = new RelayShot(LocalMuzzle, shotAngle, shotSpeed);
        await RunTo(() => missionView.AimGuide.Count == 14 && missionView.AimGuide[^1] == shortShot.PositionAt(.65),
            1, "drawing the short aiming guide");
        Check(chapterDelivery.ShotsUsed == 0 && !Descendants(missionHud).OfType<Label>().Any(label => label.Text == "Too short"),
            "the short guide shows the initial arc of a missed shot without flagging the result");
        while (chapterDelivery.Remaining > 0)
        {
            KeyPress(Key.Space);
            await RunTo(() => chapterDelivery.NeedsReload, 10, "resolving a deliberately short shot");
            if (chapterDelivery.Remaining > 0)
                await RunTo(() => chapterDelivery.CanLaunch, 3, "waiting for the next capsule");
        }
        await Frames(105);
        Check(chapterDelivery.ShotsUsed == relayCourse.Allowance && !chapterDelivery.CanLaunch && shotRetryButton.Visible,
            "auto-reload stops at zero and offers a retry from the same bay");
        await Frame("easier-delivery-empty");
        await Click("Retry delivery");
        Check(parked && chapterDelivery.CanLaunch && chapterDelivery.Remaining == relayCourse.Allowance &&
            chapterDelivery.AttemptRestarts == 1, "retry restocks the bay and records one delivery restart");
    }

    private async Task CheckRoverKeyboard()
    {
        await RunTo(() => chapterArmed, 1, "arming the drive controls");
        double start = rover.Position.X;
        SetKey(Key.Space, true);
        await Frames(60);
        Check(!cargoLoaded && Math.Abs(rover.Speed) < .12 && Math.Abs(rover.Position.X - start) < .2,
            "Space stays a brake on an unloaded rover");
        SetKey(Key.Space, false);

        SetKey(Key.D, true);
        await RunTo(() => cargoLoaded && rover.Speed > .65, 4, "loading and accelerating with D");
        SetKey(Key.S, true);
        await RunTo(() => Math.Abs(rover.Speed) <= .12, 4, "braking with S while D is held");
        SetKey(Key.Space, true);
        SetKey(Key.S, false);
        await Frames(60);
        Check(Math.Abs(rover.Speed) <= .12, "Space keeps braking when S is released");
        SetKey(Key.Space, false);
        await RunTo(() => rover.Speed > .5, 4, "accelerating after both brake keys are released");
        SetKey(Key.Space, true);
        await RunTo(() => Math.Abs(rover.Speed) <= .12, 4, "braking with Space while D is held");
        SetKey(Key.D, false);
        double stopped = rover.Position.X;
        await Frames(120);
        Check(Math.Abs(rover.Speed) <= .12 && Math.Abs(rover.Position.X - stopped) < .2,
            "holding Space at rest does not shift into reverse");
        SetKey(Key.Space, false);
        SetKey(Key.A, true);
        await RunTo(() => rover.Speed < -.25, 3, "backing up with the manual reverse control");
        SetKey(Key.S, true);
        await RunTo(() => Math.Abs(rover.Speed) <= .12, 4, "braking while reversing");
        await Frames(45);
        Check(Math.Abs(rover.Speed) <= .12, "S takes priority over reverse");
        SetKey(Key.A, false);
        SetKey(Key.S, false);
        Check(chapterDelivery.ShotsUsed == 0, "driving and reversing leave the launcher inventory intact");

        SetKey(Key.D, true);
        await RunTo(() => rover.Speed >= .5, 4, "driving into the pause check");
        KeyPress(Key.Escape);
        KeyPress(Key.Escape);
        await RunTo(() => Math.Abs(rover.Speed) <= .12, 4, "braking on resume with D still held");
        Check(!chapterArmed, "resuming a mission requires a fresh D press to drive");
        SetKey(Key.D, false);
        await RunTo(() => chapterArmed, 1, "rearming after releasing D");

        Vector2 driveButton = FindButton("Drive").GetGlobalRect().GetCenter();
        Pointer(driveButton, true);
        await RunTo(() => rover.Speed > .5, 4, "driving with the on-screen button");
        Pointer(driveButton, false);
        await RunTo(() => Math.Abs(rover.Speed) <= .12, 4, "braking after releasing the on-screen button");
    }

    private async Task CheckMedicalRun(int level)
    {
        string prefix = $"campaign-{level + 1:00}";
        Check(screen == Screen.ChapterMission && missionIndex == level && medicalRoute != null && !cargoLoaded,
            $"Level {level + 1} opens with the medical cargo options");
        var route = medicalRoute!;
        await RunTo(() => chapterArmed, 1, "arming the medical route controls");
        KeyPress(Key.E);
        await Frames(3);
        Check(cargoLoaded && rover.PayloadMass == route.CrateMass * route.Stops.Count, "medical loading applies payload mass");
        KeyPress(Key.E);
        Check(medicalHandoffs == 0, "medicine cannot be handed off outside a receiving bay");
        var first = route.Stops[0];
        rover.Reset(first.MinX + .25);
        Check(rover.Position.X > first.MinX && rover.RearWheel.X < first.MinX &&
            MedicalHandoffReason(first).Length > 0, "straddling the loading-bay line cannot complete a handoff");
        if (level == 3)
        {
            rover.Reset(32);
            SetKey(Key.D, true);
            await RunTo(() => rover.Position.X > 33 && Math.Abs(rover.Speed) < .01, 5, "stopping at the locked service gate");
            Check(rover.GateClosed && rover.Position.X < driveCourse.GateX &&
                medicalHandoffs == 0, "the unpowered gate physically blocks the rover before the Survey Crew road");
            SetKey(Key.D, false);
        }
        rover.Reset(driveCourse.StartX);
        for (int i = 0; i < route.Stops.Count; i++)
        {
            var stop = route.Stops[i];
            await RunTo(() => chapterArmed, 1, "arming the rover controls");
            SetKey(Key.D, true);
            if (i == 0)
            {
                if (level == 4)
                {
                    await RunTo(() => rover.Position.X >= 31, 21, "approaching the ridge crest");
                    SetKey(Key.Left, true);
                }
                await RunTo(() => rover.Position.X > (level == 4 ? 36.6 : 12), 24, "driving the medical route");
                KeyPress(Key.H);
                await Frame(prefix + "-drive");
                Check(physicsText.Text.Contains(level == 3 ? "Momentum pₓ" : "Gravity along slope"),
                    "the drive overlay connects the route to its physics concept");
                if (level == 4) Check(rover.Balancing && physicsText.Text.Contains("Trim torque"),
                    "the left arrow applies torque to raise the nose while airborne");
                KeyPress(Key.H);
            }
            if (level == 3 && i == 1)
            {
                await RunTo(() => rover.Position.X > 38.55, 24, "crossing the dusty crest with one crate");
                KeyPress(Key.H);
                await Frame(prefix + "-crossing");
                Check(driveCourse.GripAt(rover.FrontWheel.X) < .5 &&
                    physicsText.Text.Contains("Grip μ 0.36"), "traction drops on the crest and appears in the physics overlay");
                KeyPress(Key.H);
            }
            Key brake = i == 0 ? Key.S : Key.Space;
            if (level == 4)
            {
                Check(store.LoadChapter().Active is { Point: DriveSavePoint.SlopeCheckpoint, CargoLoaded: true },
                    "the ridge checkpoint saves the loaded rover before the washouts");
                bool easingOff = false;
                bool trimming = true;
                await RunTo(() =>
                {
                    if (trimming && rover.Position.X >= 40)
                    {
                        SetKey(Key.Left, false);
                        trimming = false;
                    }
                    bool nextEase = (easingOff || rover.Speed >= 3.45) && rover.Speed > 2.8;
                    if (nextEase != easingOff) SetKey(brake, easingOff = nextEase);
                    return rover.Position.X >= 55;
                }, 24, "trimming the rover and moderating speed through the washouts");
            }
            else
            {
                double testBrakeX = i == 0 ? 20 : 49;
                await RunTo(() => rover.Speed > .1 && rover.Position.X >= testBrakeX, 32,
                    $"approaching the bay at {stop.Name}");
            }
            SetKey(brake, true);
            if (level == 3 && i == 1)
            {
                await RunTo(() => rover.Position.X >= 53.4, 12, "braking over the second dusty crest");
                await Frame(prefix + "-second-crest");
            }
            await RunTo(() => Math.Abs(rover.Speed) <= .12, 14, $"braking for {stop.Name}");
            SetKey(Key.D, false);
            SetKey(brake, false);
            await RunTo(() => MedicalHandoffReason(stop).Length == 0, 3, $"settling in {stop.Name}");
            Check(rover.RearWheel.X >= stop.MinX && rover.FrontWheel.X <= stop.MaxX &&
                rover.Velocity.Length() <= stop.HandoffSpeed, "both wheels settle inside the marked bay at handoff speed");
            await Frame(prefix + $"-handoff-{i + 1}");
            bool deploy = level == 3 ? i == 0 : i == route.Stops.Count - 1;
            if (deploy) SetKey(Key.Space, true);
            KeyPress(Key.E);
            Check(medicalHandoffs == i + 1 && rover.PayloadMass == route.CrateMass * (route.Stops.Count - i - 1),
                $"{stop.Name} receives its crate and removes the matching payload mass");
            if (deploy)
            {
                await CheckMedicalLaunch(level, prefix, i + 1);
            }
        }
        await RunTo(() => screen == Screen.ChapterResults, 3, "opening medical results");
        Check(lastRelayResult?.StarRating == 3 && store.LoadChapter().Record(level) == lastRelayResult &&
            missionRun.PeakAcceleration > 0 && missionRun.PeakSpeed > 0, "medical run persists a three-star rating and real measurements");
    }

    private async Task CheckMedicalLaunch(int level, string prefix, int handoffs)
    {
        await RunTo(() => parked && deployment == 1 && DeliverySharesFrame(), 3, "framing the medical launch bay and receiver");
        Check(!chapterArmed && !chapterDelivery.Active &&
            store.LoadChapter().Active is { Point: DriveSavePoint.Delivery, Delivery.ShotsUsed: 0 } launch &&
            launch.Handoffs == handoffs && chapter.Record(level) == null,
            "the launcher handoff parks the rover and saves the shot without firing or completing the mission");
        SetKey(Key.Space, false);
        await RunTo(() => chapterArmed, 1, "rearming the launcher");
        Check(!Descendants(missionHud).OfType<Button>().Any(button => button.Text.StartsWith("Scan")),
            "the medical launcher uses manual aiming");
        KeyPress(Key.H);
        await Frame(prefix + "-launcher");
        KeyPress(Key.H);

        shotAngle = level == 3 ? 10 : 43;
        shotSpeed = level == 3 ? 4.9 : 6.4;
        KeyPress(Key.Space);
        await RunTo(() => chapterDelivery.NeedsReload, 10, "checking the medical obstacle collision");
        Check(chapterDelivery.LastShot?.HitObstacle?.Name == (level == 3 ? "Service gate" : "Clinic canopy") &&
            chapterDelivery.Remaining == relayCourse.Allowance - 1, "a blocked medical shot spends exactly one capsule");
        if (level == 3) Check(rover.GateClosed, "missing the receiver leaves the gate locked");
        await RunTo(() => chapterDelivery.CanLaunch, 3, "reloading the next medical capsule");
        if (level == 4)
        {
            await Click("Menu");
            await Click("Chapter Map");
            chapter = store.LoadChapter();
            await Click("Resume");
            Check(parked && medicalHandoffs == handoffs && chapterDelivery.ShotsUsed == 1 &&
                chapterDelivery.CanLaunch && rover.PayloadMass == 0, "resuming restores the launcher, crate handoffs and spent capsule");
        }
        await RunTo(() => chapterArmed, 1, "arming the medical launcher");
        var aim = FindLaunchSetup(level);
        shotAngle = aim.Angle;
        shotSpeed = aim.Speed;
        KeyPress(Key.Space);
        await RunTo(() => chapterDelivery.Active && chapterDelivery.LastShot!.Elapsed >= aim.Time * .54, 9, "following the medical capsule");
        Check(DeliverySharesFrame(), "the rover and medical receiver stay visible during the shot");
        await Frame(prefix + "-flight");
        await RunTo(() => chapterDelivery.Delivered, 9, "receiving the medical capsule");
        Check(chapterDelivery.LastShot is { Contact: RelayContact.Delivered } && chapterDelivery.ShotsUsed == 2,
            "the receiver catches the capsule on the second shot");
        if (level != 3) return;

        Check(!rover.GateClosed && medicalHandoffs == 1 && chapter.Record(level) == null,
            "the power cell opens the gate and leaves the Survey Crew handoff to complete");
        await Frames(40);
        await Frame(prefix + "-gate-open");
        await RunTo(() => !parked && deployment == 0, 3, "stowing the launcher for Survey Crew");
        await Click("Menu");
        await Click("Chapter Map");
        chapter = store.LoadChapter();
        Check(chapter.Active is { Point: DriveSavePoint.Handoff, Handoffs: 1, Delivery.Gate: not null },
            "the opened gate and measured shot persist at the driving checkpoint");
        await Click("Resume");
        Check(!parked && !rover.GateClosed && rover.PayloadMass == medicalRoute!.CrateMass &&
            chapterDelivery.LastShot?.Contact == RelayContact.Delivered,
            "resuming keeps the open route, flight record and remaining crate");
    }

    private async Task CheckMissionRun(int level)
    {
        string prefix = $"chapter-{level + 4}";
        Check(screen == Screen.ChapterMission && missionIndex == level && !cargoLoaded &&
            chapterDelivery.Remaining == relayCourse.Allowance, $"Outpost {level + 1}: fresh cargo allowance");
        if (level == 0) await Frame(prefix + "-load");
        await RunTo(() => chapterArmed, 1, "arming the delivery route controls");
        KeyPress(Key.E);
        await Frames(4);
        Check(cargoLoaded && store.LoadChapter().Active?.CargoLoaded == true, "loading cargo is saved");
        KeyPress(Key.E);
        await Frames(3);
        Check(!parked, "deploying outside the delivery bay is blocked");
        await RunTo(() => chapterArmed, 1, "waiting for controls");
        SetKey(Key.D, true);
        if (level == 1)
        {
            await RunTo(() => rover.Position.X > 37.3, 23, "crossing the crater");
            Check(!rover.Grounded && rover.Velocity.X > 1.9, "crater jump uses existing momentum");
            await Frame(prefix + "-jump");
        }
        else if (level == 2)
        {
            await RunTo(() => rover.Position.X > 34, 23, "climbing to Outpost C");
            Check(rover.Position.Y > 5 && rover.Grounded, "climb reaches higher ground using wheel traction");
            await Frame(prefix + "-climb");
        }
        else
        {
            await RunTo(() => rover.Position.X > 12, 15, "crossing the shallow hills");
            await Frame(prefix + "-drive");
        }
        await RunTo(() => rover.Position.X + rover.Speed * rover.Speed / 2.4 >= driveCourse.ParkCenter, 28,
            "approaching the marked bay");
        SetKey(Key.D, false);
        await RunTo(() => Math.Abs(rover.Speed) <= .15, 15, "braking in the delivery bay");
        await RunTo(() => rover.CanPark, 3, "settling in the mounted launcher bay");
        Check(rover.CanPark, $"Outpost {level + 1}: safely parked at x={rover.Position.X:0.00} m");
        Check(missionRun.PickupCount == 3 && missionRun.ScanCharges == 3, "driving collects the three survey chips");
        Check(missionRun.PeakSpeed > 4 && missionRun.PeakAcceleration > 1 && missionRun.PeakBraking > 1 &&
            missionRun.DriveSeconds > 5, "driving samples live speed and acceleration for the report");
        var settled = rover.Position;
        if (level == 1) Check(drivePoint == DriveSavePoint.AfterGap && jumpBadge, "crater touchdown sets the checkpoint and badge");
        if (level == 2) Check(drivePoint == DriveSavePoint.SlopeCheckpoint, "terrace route saves the climb checkpoint");
        SetKey(Key.Space, true);
        KeyPress(Key.E);
        await RunTo(() => parked && deployment == 1, 2, "setting stabilizers");
        Check(!chapterArmed && !chapterDelivery.Active && chapterDelivery.ShotsUsed == 0,
            "holding the brake through deployment does not fire the launcher");
        SetKey(Key.Space, false);
        await RunTo(() => chapterArmed, 1, "rearming after the driving brake is released");
        if (level == 0) Check(modal == null && chapterDelivery.ShotsUsed == 0, "launcher setup opens without another controls prompt");
        Check(rover.Position == settled && rover.Velocity == System.Numerics.Vector2.Zero,
            "stabilizers hold the actual settled pose");
        await RunTo(() => DeliverySharesFrame() && MissionCameraScale() >= 33, 1.5,
            "framing the full rover and receiving tray together");
        if (level == 5)
        {
            var charges = missionRun.ScanCharges;
            KeyPress(Key.Q);
            Check(!scanActive && missionRun.ScanCharges == charges &&
                !Descendants(missionHud).OfType<Button>().Any(button => button.Text.StartsWith("Scan")),
                "Home Beacon aiming has no scan or scan charge requirement");
            var lift = chapterDelivery.Receiver;
            await RunTo(() => Math.Abs(chapterDelivery.Receiver.Top - lift.Top) > .3, 3.5,
                "watching the beacon lift change height");
            Check(lift.Left == chapterDelivery.Receiver.Left && DeliverySharesFrame(),
                "the beacon tray moves vertically while the rover and lift share the delivery frame");
        }
        KeyPress(Key.H);
        await Frame(prefix + "-delivery-controls");
        KeyPress(Key.H);
        float closeScale = MissionCameraScale();
        KeyPress(Key.V);
        await RunTo(() => MissionCameraScale() < closeScale - 8, 1.5, "showing the entire delivery lane");
        if (level == 0) await Frame(prefix + "-overview");
        KeyPress(Key.V);
        await RunTo(() => MissionCameraScale() > closeScale - 3, 1.5, "returning to close aim");
        if (level == 2)
        {
            double left = chapterDelivery.Receiver.Left;
            var openingArc = missionView.AimGuide;
            await RunTo(() => Math.Abs(chapterDelivery.Receiver.Left - left) > .25, 2.8,
                "watching the receiving tray travel along its rail");
            Check(openingArc.SequenceEqual(missionView.AimGuide), "the aiming guide does not react to the moving tray");
            await Frame(prefix + "-moving-tray");
        }

        if (level == 0)
        {
            missionView.ReducedMotion = true;
            KeyPress(Key.V);
            await RunTo(() => MissionCameraScale() < closeScale - 8, 1, "showing overview with reduced motion");
            KeyPress(Key.V);
            await RunTo(() => MissionCameraScale() > closeScale - 3, 1, "returning to close aim with reduced motion");
            missionView.ReducedMotion = false;
            // The shortest, flattest shot is a deliberate tutorial miss.
            shotAngle = RelayDelivery.MinAngle;
            shotSpeed = RelayDelivery.MinSpeed;
            KeyPress(Key.V);
            KeyPress(Key.Space);
            Check(chapterDelivery.Active && missionView.Overview, "manually selected overview stays on for the shot");
            KeyPress(Key.V);
            await RunTo(() => chapterDelivery.NeedsReload, 10, "waiting for the first attempt");
            Check(chapterDelivery.ShotsUsed == 1 && chapterDelivery.Remaining == 4, "a miss spends one capsule");
            await Frame(prefix + "-miss");
            await RunTo(() => chapterDelivery.CanLaunch, 3, "automatically loading the next capsule after a miss");
            Check(chapterDelivery.ShotsUsed == 1 && !chapterDelivery.Active && !missionView.Overview,
                "the launcher returns to close aim without firing or spending the next capsule");
            Check(hudHelp.Text == chapterDelivery.LastShot!.Description, "the recorded miss is visible while the next capsule is ready");
            await Click("Menu");
            await Click("Flight notebook");
            await Frame(prefix + "-notebook");
            await Click("Back to menu");
            await Click("Chapter Map");
            chapter = store.LoadChapter();
            await Click("Resume");
            Check(parked && chapterDelivery.ShotsUsed == 1 && chapterDelivery.CanLaunch &&
                missionRun.PickupCount == 3 && missionRun.ScanCharges == 3 && missionRun.PeakSpeed > 4,
                "resuming parking keeps shots, survey chips, and driving readings");
        }

        var solution = FindLaunchSetup(level);
        shotAngle = solution.Angle;
        shotSpeed = solution.Speed;
        await RunTo(() => chapterArmed, 1, "arming the launcher");
        var trajectory = new RelayShot(LocalMuzzle, shotAngle, shotSpeed);
        await RunTo(() => missionView.AimGuide.Count == 14 && missionView.AimGuide[^1] == trajectory.PositionAt(.65),
            1, "drawing the initial arc for a successful shot");
        Check(missionRun.ScanCharges == 3 && !chapterDelivery.Delivered &&
            !Descendants(missionHud).OfType<Label>().Any(label =>
                label.Text.Contains("On target") || label.Text.StartsWith("Predicted landing")),
            "a valid aim doesn't announce the result before release");
        if (level == 0) await Frame("easier-delivery-aim");
        if (level == 0)
        {
            var shortGuide = missionView.AimGuide;
            KeyPress(Key.Q);
            await RunTo(() => missionView.AimGuide.Count == 37, 1, "extending the aiming guide");
            Check(missionView.ScanActive && missionView.AimGuide.Take(shortGuide.Count).SequenceEqual(shortGuide) &&
                missionView.AimGuide[^1] == trajectory.PositionAt(1.8),
                "the scan adds more of the same arc without a landing prediction");
            var savedScan = store.LoadChapter().Active;
            Check(missionRun.ScanCharges == 2 && savedScan is { ScanActive: true, Run.ScanCharges: 2 } &&
                chapterDelivery.ShotsUsed == 1, "a scan spends one chip charge and no capsules");
            await Frame(prefix + "-scan");
            KeyPress(Key.Q);
            Check(missionRun.ScanCharges == 2, "an active scanner cannot spend a second charge");
            KeyPress(Key.V);
            await RunTo(() => MissionCameraScale() > closeScale - 3, 1.5, "returning from scan overview");
        }
        if (level < 2)
        {
            Vector2 muzzle = missionView.ScreenPoint(Muzzle);
            int shotsBeforePull = chapterDelivery.ShotsUsed;
            Pointer(muzzle, true);
            Pointer(muzzle, false);
            Check(chapterDelivery.ShotsUsed == shotsBeforePull, "clicking the muzzle without pulling does not launch");
            Pointer(muzzle, true);
            Pointer(muzzle + new Vector2(48, 20), false);
            Check(chapterDelivery.ShotsUsed == shotsBeforePull && shotAngle == solution.Angle && shotSpeed == solution.Speed,
                "an invalid pull preserves the aim and inventory");
            double fraction = (shotSpeed - RelayDelivery.MinSpeed) / (RelayDelivery.MaxSpeed - RelayDelivery.MinSpeed);
            Vector2 pull = Vector2.FromAngle((float)(-shotAngle * Math.PI / 180)) *
                Mathf.Lerp(CargoPull.DeadZone, CargoPull.FullPull, (float)fraction);
            Pointer(muzzle, true);
            Vector2 heldAt = muzzle - pull;
            GetViewport().PushInput(new InputEventMouseMotion { Position = heldAt, GlobalPosition = heldAt }, true);
            await Frame(prefix + "-pull");
            Pointer(muzzle - pull, false);
        }
        else KeyPress(Key.Space);
        await RunTo(() => chapterDelivery.Active, 1, "launching the cargo");
        Check(chapterDelivery.LastShot is { } shot &&
            (shot.Origin - LocalMuzzle).Length() < .001f, "launch starts at the mounted muzzle");
        Check(!scanActive && missionView.AimGuide.Count == 0, "flight clears the aiming guide");
        var frozenPosition = rover.Position;
        KeyPress(Key.Escape);
        double elapsed = chapterDelivery.LastShot!.Elapsed;
        var frozenTray = chapterDelivery.Receiver;
        await Frames(10);
        Check(modal != null && chapterDelivery.LastShot.Elapsed == elapsed && rover.Position == frozenPosition &&
            chapterDelivery.Receiver == frozenTray, "pause freezes the capsule, rover and receiver");
        KeyPress(Key.Escape);
        await RunTo(() => chapterDelivery.LastShot!.Elapsed >= solution.Time * .51, 12, "following the ballistic arc");
        var inFlight = chapterDelivery.LastShot!.Position;
        Vector2 inFrame = missionView.ScreenPoint(inFlight +
            new System.Numerics.Vector2((float)relayCourse.LaunchX, (float)relayCourse.LaunchY));
        Check(new Rect2(10, 5, 1260, 565).HasPoint(inFrame), "flight camera keeps the moving capsule above the HUD");
        Check(DeliverySharesFrame(), "the rover and receiver stay visible during cargo flight");
        await Frame(prefix + "-flight");
        await RunTo(() => chapterDelivery.Delivered || chapterDelivery.NeedsReload, 14, "reaching the tray");
        Check(chapterDelivery.LastShot!.Contact == RelayContact.Delivered,
            $"Outpost {level + 1}: captured at {solution.Angle:0.0}° and {solution.Speed:0.00} m/s");
        if (level == 5)
        {
            Check(!chapterDelivery.Delivered && chapterDelivery.Received == 1 &&
                store.LoadChapter().Active?.Delivery is { Received: 1, ShotsUsed: 1 },
                "the lower dock powers on and saves progress without finishing the mission");
            await RunTo(() => chapterDelivery.CanLaunch, 2, "raising the lift and automatically loading the second cell");
            Check(chapterDelivery.Receiver.Top > relayCourse.Receiver.Top + relayCourse.ReceiverLift && DeliverySharesFrame(),
                "the higher dock remains in frame with the rover");
            await Frame(prefix + "-upper-dock");
            var second = FindLaunchSetup(level);
            shotAngle = second.Angle;
            shotSpeed = second.Speed;
            KeyPress(Key.Space);
            await RunTo(() => chapterDelivery.Active && chapterDelivery.LastShot!.Elapsed >= second.Time * .51,
                12, "following the second power cell");
            Check(DeliverySharesFrame(), "the rover and upper dock stay visible during the second flight");
            await Frame(prefix + "-upper-flight");
            await RunTo(() => chapterDelivery.Delivered || chapterDelivery.NeedsReload, 14, "receiving the second power cell");
            Check(chapterDelivery is { Delivered: true, Received: 2, ShotsUsed: 2 },
                "both docks must receive a cell to finish Level 6");
        }
        Check(chapterDelivery.Delivered, "all required cargo has been delivered");
        Check(DeliverySharesFrame(), "the rover and receiver stay visible when the cargo lands");
        await Frame(prefix + "-received");
        await RunTo(() => screen == Screen.ChapterResults, 3, "opening relay results");
        Check(lastRelayResult?.Stars == (level == 0 ? 2 : 3) &&
            lastRelayResult.StarRating == (level == 0 ? 2 : 3) &&
            store.LoadChapter().Record(level) == lastRelayResult, "mission stars and driving badges persisted");
    }

    private float MissionCameraScale() => missionView.ScreenPoint(Muzzle + System.Numerics.Vector2.UnitX).X -
        missionView.ScreenPoint(Muzzle).X;

    private bool DeliverySharesFrame()
    {
        var frame = new Rect2(32, 105, 1216, 447);
        var roverLeftFoot = new System.Numerics.Vector2(rover.Position.X - 1.95f, (float)relayCourse.LaunchY);
        var roverRightShoulder = rover.Position + new System.Numerics.Vector2(1.95f, .78f);
        var tray = chapterDelivery.Receiver;
        var leftLip = new System.Numerics.Vector2((float)(relayCourse.LaunchX + tray.Left - .2),
            (float)(relayCourse.LaunchY + tray.Top));
        var rightBase = new System.Numerics.Vector2((float)(relayCourse.LaunchX + tray.Right + .2),
            (float)(relayCourse.LaunchY + tray.Bottom - .3));
        return frame.HasPoint(missionView.ScreenPoint(roverLeftFoot)) &&
            frame.HasPoint(missionView.ScreenPoint(roverRightShoulder)) &&
            frame.HasPoint(missionView.ScreenPoint(leftLip)) &&
            frame.HasPoint(missionView.ScreenPoint(rightBase));
    }

    private (double Angle, double Speed, double Time) FindLaunchSetup(int level)
    {
        double desiredAngle = level switch { 2 => 42, 5 => 45, _ => relayCourse.RecommendedAngle };
        double desiredSpeed = level == 2 ? 6.2 : relayCourse.RecommendedSpeed;
        var candidates = from angleStep in Enumerable.Range(-18, 37)
                         from speedStep in Enumerable.Range(-24, 49)
                         let angle = desiredAngle + .5 * angleStep
                         let speed = desiredSpeed + .1 * speedStep
                         where angle is >= RelayDelivery.MinAngle and <= RelayDelivery.MaxAngle &&
                             speed is >= RelayDelivery.MinSpeed and <= RelayDelivery.MaxSpeed
                         orderby Math.Abs(angleStep) + Math.Abs(speedStep)
                         select (angle, speed);
        foreach (var (angle, speed) in candidates)
        {
            shotAngle = angle;
            if (chapterDelivery.Predict(LocalMuzzle, angle, speed) is { Contact: RelayContact.Delivered } shot &&
                (level != 5 || Math.Abs(shot.Position.X - (relayCourse.Receiver.Left + relayCourse.Receiver.Right) / 2) < .5))
                return (angle, speed, shot.Elapsed);
        }
        throw new InvalidOperationException($"Could not verify a launch from x={rover.Position.X:0.00}.");
    }

    private async Task RunTo(Func<bool> condition, double seconds, string step)
    {
        for (int i = 0; i < seconds / Tick && !condition(); i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        if (!condition()) throw new InvalidOperationException(
            $"Timed out {step}. Screen={screen}, x={rover.Position.X:F2}, v={rover.Speed:F2}, failure={rover.Failure}, " +
            $"parked={parked}, controls={chapterArmed}, last contact={chapterDelivery?.LastShot?.Contact}.");
    }
}
