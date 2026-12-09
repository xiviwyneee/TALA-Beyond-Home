using Godot;
using World = System.Numerics.Vector2;

namespace TalaRover;

public partial class Prologue
{
    private static readonly StringName GasAction = new("rover_gas"), BrakeAction = new("rover_brake"), ReverseAction = new("rover_reverse"),
        ModeAction = new("rover_delivery"), AimLeft = new("cargo_angle_down"), AimRight = new("cargo_angle_up"),
        PowerUp = new("cargo_speed_up"), PowerDown = new("cargo_speed_down"), BrakeOrLaunch = new("rover_brake_or_launch"),
        ViewAction = new("cargo_overview"), ScanAction = new("cargo_scan");
    private static readonly StringName[] ChapterActions = [GasAction, BrakeAction, ReverseAction, AimLeft, AimRight,
        PowerUp, PowerDown, ModeAction, BrakeOrLaunch, ViewAction];
    private RoverDrive rover = null!;
    private DriveCourse driveCourse = null!;
    private RelayCourse relayCourse = null!;
    private RelayDelivery chapterDelivery = null!;
    private MissionRun missionRun = null!;
    private MissionView missionView = null!;
    private MedicalRoute? medicalRoute;
    private int medicalHandoffs;
    private DriveSavePoint drivePoint;
    private int driveRetries;
    private double parkedX, shotAngle, shotSpeed, receiptElapsed, reloadElapsed;
    private float deployment;
    private bool parked, chapterArmed, gasHeld, reverseHeld, aiming, showChapterPhysics,
        cleanArrival, jumpBadge, checkpointNotice, cargoLoaded;
    private Vector2 aimStart, pullOffset;
    private (double Angle, double Speed) aimBeforePull;
    private bool validPull;
    private bool arenaOverview, scanOverview, scanActive;
    private bool LauncherScanAvailable => missionIndex < 3;
    private bool WaitingForSurveyHandoff => relayCourse.OpensServiceGate && NextMedicalStop != null;
    private bool FullDeliveryView => arenaOverview || scanOverview;
    private (World Origin, double Angle, double Speed, bool Scanned)? aimGuideSetup;
    private double rewardNoticeTime;
    private string rewardNotice = "";
    private string missionNotice = "";
    private Control missionHud = null!;
    private Label hudState = null!, hudReadout = null!, hudHelp = null!, physicsText = null!;
    private Button modeButton = null!, shootButton = null!, shotRetryButton = null!, gasButton = null!, brakeButton = null!,
        scanButton = null!, viewButton = null!;
    private Label hudShots = null!;
    private const float BarrelMetres = 1;

    private double BeforeGapX => driveCourse.Terrain[0][^1].X - 8;
    private World Pivot
    {
        get
        {
            var offset = new World(-.53f, .62f);
            float c = MathF.Cos((float)rover.Pitch), s = MathF.Sin((float)rover.Pitch);
            return rover.Position + new World(offset.X * c - offset.Y * s, offset.X * s + offset.Y * c);
        }
    }

    private World Muzzle
    {
        get
        {
            float angle = (float)(parked ? shotAngle * Math.PI / 180 : rover.Pitch);
            return Pivot + BarrelMetres * new World(MathF.Cos(angle), MathF.Sin(angle));
        }
    }

    private World LocalMuzzle => Muzzle - new World((float)relayCourse.LaunchX, (float)relayCourse.LaunchY);

    private void BindChapterControls()
    {
        Bind(GasAction, Key.D);
        Bind(BrakeAction, Key.S);
        Bind(ReverseAction, Key.A);
        Bind(ModeAction, Key.E);
        Bind(AimLeft, Key.Left);
        Bind(AimRight, Key.Right);
        Bind(PowerUp, Key.Up);
        Bind(PowerDown, Key.Down);
        Bind(BrakeOrLaunch, Key.Space);
        Bind(ViewAction, Key.V);
        Bind(ScanAction, Key.Q);
    }

    private void BuildChapterMission()
    {
        var mission = RelayMission.All[missionIndex];
        driveCourse = DriveCourse.For(missionIndex);
        rover = new RoverDrive(driveCourse);
        medicalRoute = mission.Medical ? MedicalRoute.For(missionIndex) : null;
        relayCourse = RelayCourse.For(missionIndex);
        chapterDelivery = new RelayDelivery(relayCourse);
        var resume = chapter.Active!;
        medicalHandoffs = resume.Handoffs;
        missionRun = new MissionRun(resume.Run);
        scanActive = scanOverview = LauncherScanAvailable && resume.ScanActive;
        arenaOverview = false;
        aimGuideSetup = null;
        rewardNoticeTime = 0;
        drivePoint = resume.Point;
        driveRetries = resume.CheckpointRetries;
        cleanArrival = resume.CleanArrival;
        jumpBadge = resume.ControlledLanding;
        cargoLoaded = resume.CargoLoaded || resume.Point != DriveSavePoint.Start;
        receiptElapsed = reloadElapsed = 0;
        parked = resume.Point == DriveSavePoint.Delivery;
        parkedX = Math.Clamp(resume.ParkedX, driveCourse.ParkMin, driveCourse.ParkMax);
        bool legacyGateCheckpoint = relayCourse.OpensServiceGate &&
            (resume.Point == DriveSavePoint.Handoff && resume.Delivery == null || parked && medicalHandoffs == 2);
        if (legacyGateCheckpoint)
        {
            parked = true;
            drivePoint = DriveSavePoint.Delivery;
            parkedX = relayCourse.LaunchX;
        }
        else if (relayCourse.OpensServiceGate && parked)
        {
            var pad = medicalRoute!.Stops[0];
            parkedX = Math.Clamp(resume.ParkedX, pad.MinX, pad.MaxX);
        }
        if (resume.Delivery is { } savedDelivery && !chapterDelivery.Restore(savedDelivery))
        {
            parked = false;
            drivePoint = DriveSavePoint.Start;
            medicalHandoffs = 0;
            scanActive = scanOverview = false;
        }
        if (relayCourse.OpensServiceGate && chapterDelivery.Delivered) rover.OpenGate();
        if (medicalRoute != null && cargoLoaded)
            rover.PayloadMass = medicalRoute.CrateMass * (medicalRoute.Stops.Count - medicalHandoffs);
        bool reloaded = parked && chapterDelivery.RetryShot();
        if (reloaded || legacyGateCheckpoint) SaveMission();
        rover.Reset(CheckpointX());
        if (parked) rover.Secure();
        deployment = parked ? 1 : 0;
        checkpointNotice = false;
        missionNotice = "";
        shotAngle = relayCourse.RecommendedAngle;
        shotSpeed = relayCourse.RecommendedSpeed;
        missionView = Ui.Place(page, new MissionView
        {
            Rover = rover, Course = driveCourse, Delivery = chapterDelivery, Relay = relayCourse!,
            Medical = medicalRoute, DeliveredCrates = medicalHandoffs,
            ReducedMotion = settings.ReducedMotion, MissionIndex = missionIndex,
            MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Nearest
        }, 0, 0, 1280, 720);
        SyncView(0, true);
        Ui.SceneTitle(page, mission.Outpost.ToUpperInvariant(), mission.Title, 376);
        var info = Ui.Deck(page, 422, 26, 499, 77, Ui.Lavender);
        physicsText = Ui.Text(info, "", 13, 8, 472, 61, 14, Ui.Lavender, true);
        info.Visible = showChapterPhysics;
        AddPlayMenu(PauseMission);
        missionHud = null!;
        BuildMissionHud();
        ClearChapterInput();
    }

    private double CheckpointX() => drivePoint switch
    {
        DriveSavePoint.BeforeGap => BeforeGapX,
        DriveSavePoint.AfterGap or DriveSavePoint.SlopeCheckpoint => driveCourse.CheckpointX,
        DriveSavePoint.Delivery => parkedX,
        DriveSavePoint.Handoff => medicalRoute!.Stops[medicalHandoffs - 1].Center,
        _ => driveCourse.StartX
    };

    private void SaveMission()
    {
        chapter = chapter with
        {
            Active = new MissionResume(RelayMission.All[missionIndex].Id, drivePoint, parkedX, driveRetries,
                jumpBadge, cleanArrival, drivePoint == DriveSavePoint.Delivery || relayCourse.OpensServiceGate && chapterDelivery.Delivered
                    ? chapterDelivery.Snapshot() : null, cargoLoaded,
                missionRun.Snapshot(), scanActive, medicalHandoffs)
        };
        WriteChapter();
    }

    private void ClearChapterInput()
    {
        CancelCargoDrag();
        chapterArmed = gasHeld = reverseHeld = false;
    }

    private void CancelCargoDrag()
    {
        if (!aiming) return;
        (shotAngle, shotSpeed) = aimBeforePull;
        aiming = validPull = false;
    }

    private bool HandleChapterInput(InputEvent input)
    {
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } release)
        {
            gasHeld = reverseHeld = false;
            if (aiming)
            {
                if (GetViewport().GetVisibleRect().HasPoint(release.Position) && UpdateDrag(ToMission(release.Position)))
                {
                    aiming = validPull = false;
                    LaunchCargo();
                }
                else CancelCargoDrag();
                return true;
            }
        }
        if (input.IsActionPressed(PauseAction))
        {
            if (backFromSettings is { } back) back();
            else if (modal != null && rover.Failure == null) ResumeMission();
            else if (modal == null && aiming) { missionNotice = "Aim cancelled."; ClearChapterInput(); }
            else if (modal == null) PauseMission();
            return true;
        }
        if (input.IsActionPressed(RetryAction))
        {
            if (modal == null || rover.Failure != null) RetryDriveCheckpoint();
            return true;
        }
        if (modal != null) return false;
        if (input.IsActionPressed(OverlayAction)) { ToggleChapterPhysics(); return true; }
        if (input.IsActionPressed(ViewAction)) { ToggleDeliveryView(); return true; }
        if (input.IsActionPressed(ScanAction)) { ActivateScan(); return true; }
        if (input.IsActionPressed(ModeAction))
        {
            if (chapterArmed) ToggleDelivery();
            return true;
        }
        if (input.IsActionPressed(BrakeOrLaunch))
        {
            if (chapterArmed && parked) LaunchCargo();
            return true;
        }
        if (input.IsActionPressed(GasAction))
        {
            if (chapterArmed && !parked && !cargoLoaded) ToggleDelivery();
            return true;
        }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } drag &&
            parked && deployment >= 1 && chapterArmed && chapterDelivery.CanLaunch &&
            ToMission(drag.Position).DistanceTo(missionView.ScreenPoint(Muzzle)) <= missionView.MuzzleHitRadius)
        {
            GetViewport().GuiReleaseFocus();
            aimStart = ToMission(drag.Position);
            pullOffset = Vector2.Zero;
            aimBeforePull = (shotAngle, shotSpeed);
            validPull = false;
            aiming = true;
            missionNotice = "";
            return true;
        }
        if (input is InputEventMouseMotion move && aiming)
        {
            if (GetViewport().GetVisibleRect().HasPoint(move.Position)) UpdateDrag(ToMission(move.Position));
            else CancelCargoDrag();
            return true;
        }
        return input is InputEventKey && ChapterActions.Any(action => input.IsAction(action));
    }

    private Vector2 ToMission(Vector2 point) => missionView.GetGlobalTransformWithCanvas().AffineInverse() * point;

    private bool UpdateDrag(Vector2 cursor)
    {
        Vector2 pull = cursor - aimStart;
        pullOffset = pull.LimitLength(CargoPull.FullPull);
        validPull = CargoPull.TryRead(pull.X, pull.Y, out double angle, out double speed);
        (shotAngle, shotSpeed) = validPull
            ? (Math.Clamp(angle, RelayDelivery.MinAngle, RelayDelivery.MaxAngle), speed)
            : aimBeforePull;
        return validPull;
    }

    private void StepChapterMission(double dt)
    {
        rewardNoticeTime = Math.Max(0, rewardNoticeTime - dt);
        if (!chapterArmed && !ChapterActions.Any(IsHeld) && !(LauncherScanAvailable && IsHeld(ScanAction)) &&
            !Input.IsMouseButtonPressed(MouseButton.Left))
            chapterArmed = true;
        float direction = parked ? 1 : -1;
        if (settings.ReducedMotion) deployment = parked ? 1 : 0;
        else deployment = Mathf.Clamp(deployment + direction * (float)dt * 2.6f, 0, 1);
        if (!parked && deployment == 0)
        {
            bool drivingInput = cargoLoaded && chapterArmed;
            bool gas = drivingInput && (IsHeld(GasAction) || gasHeld);
            bool manualBrake = drivingInput && (IsHeld(BrakeAction) || IsHeld(BrakeOrLaunch));
            bool reverse = drivingInput && !manualBrake && (IsHeld(ReverseAction) || reverseHeld);
            bool brake = cargoLoaded && (!gas || manualBrake || reverse);
            int trim = !chapterArmed ? 0 : (IsHeld(AimLeft) ? 1 : 0) - (IsHeld(AimRight) ? 1 : 0);
            double previousX = rover.Position.X;
            rover.Step(dt, gas, brake, trim, allowReverse: reverse);
            if (cargoLoaded)
            {
                missionRun.Observe(rover, dt);
                int pickedUp = missionRun.Collect(missionIndex, previousX, rover);
                if (pickedUp > 0)
                {
                    rewardNotice = missionRun.PickupCount == MissionRun.RewardsPerRoute
                        ? "All survey chips found · Finish the delivery to earn your survey star."
                        : $"Survey chips {missionRun.PickupCount}/{MissionRun.RewardsPerRoute}" +
                          (LauncherScanAvailable ? " · Scan charge earned" : " collected");
                    rewardNoticeTime = 2.4;
                    audio?.PlayCue();
                    SaveMission();
                }
            }
            audio?.Engine((gas && !brake || reverse) && rover.Grounded && Math.Abs(rover.Speed) > .2, true);
            UpdateDrivingCheckpoint();
            if ((gas || manualBrake || reverse) && missionNotice.Length > 0) missionNotice = "";
            if (rover.Failure != null)
            {
                ShowDriveFailure();
                return;
            }
        }
        if (parked && deployment >= 1 && chapterArmed && chapterDelivery.CanLaunch && !aiming)
        {
            shotAngle = Math.Clamp(shotAngle + dt * 27 * ((IsHeld(AimRight) ? 1 : 0) - (IsHeld(AimLeft) ? 1 : 0)),
                RelayDelivery.MinAngle, RelayDelivery.MaxAngle);
            shotSpeed = Math.Clamp(shotSpeed + dt * 2.8 * ((IsHeld(PowerUp) ? 1 : 0) - (IsHeld(PowerDown) ? 1 : 0)),
                RelayDelivery.MinSpeed, RelayDelivery.MaxSpeed);
        }
        bool capsuleWasFlying = chapterDelivery.Active;
        chapterDelivery.Step(dt);
        if (capsuleWasFlying && !chapterDelivery.Active)
        {
            if (chapterDelivery.Delivered)
            {
                audio?.PlayChapterCue(2);
                if (relayCourse.OpensServiceGate) rover.OpenGate();
                if (WaitingForSurveyHandoff) SaveMission();
                else FinishRelay();
            }
            else
            {
                audio?.PlayChapterCue(chapterDelivery.LastShot?.Contact == RelayContact.Delivered ? 2 : 1);
                SaveMission();
            }
        }
        if (parked && chapterDelivery.Delivered && (receiptElapsed += dt) >= 1.25)
        {
            if (WaitingForSurveyHandoff)
            {
                parked = false;
                drivePoint = DriveSavePoint.Handoff;
                arenaOverview = scanOverview = false;
                missionNotice = "Service gate open. Take the remaining crate to Survey Crew.";
                SaveMission();
                ClearChapterInput();
                BuildMissionHud();
            }
            else
            {
                OpenMissionResults();
                return;
            }
        }
        if (parked && chapterDelivery.NeedsReload && chapterDelivery.Remaining > 0 &&
            (reloadElapsed += dt) >= .65 && chapterDelivery.CanScan && chapterDelivery.RetryShot())
        {
            arenaOverview = scanOverview = false;
            SaveMission();
        }
        SyncView(dt);
        RefreshMissionHud();
    }

    private void OpenMissionResults()
    {
        beat = 0;
        Enter(Screen.ChapterResults);
    }

    private static bool IsHeld(StringName action) => Input.IsActionPressed(action, true);

    private void UpdateDrivingCheckpoint()
    {
        jumpBadge |= rover.CleanJump;
        if (drivePoint == DriveSavePoint.Delivery) return;
        if (missionIndex is 2 or 4 && drivePoint == DriveSavePoint.Start && rover.HasCheckpoint)
        {
            drivePoint = DriveSavePoint.SlopeCheckpoint;
            checkpointNotice = true;
            SaveMission();
        }
        if (missionIndex != 1) return;
        if (rover.HasCheckpoint && drivePoint != DriveSavePoint.AfterGap)
        {
            drivePoint = DriveSavePoint.AfterGap;
            checkpointNotice = true;
            SaveMission();
        }
        else if (drivePoint == DriveSavePoint.Start && rover.Position.X >= BeforeGapX && rover.Grounded)
        {
            drivePoint = DriveSavePoint.BeforeGap;
            checkpointNotice = true;
            SaveMission();
        }
    }

    private void SyncView(double dt, bool snap = false)
    {
        missionView.Parked = parked;
        missionView.CargoLoaded = cargoLoaded && (!parked || chapterDelivery.CanLaunch || chapterDelivery.Active);
        missionView.DeliveredCrates = medicalHandoffs;
        missionView.Deploy = deployment;
        missionView.ShowPhysics = showChapterPhysics;
        missionView.Pivot = Pivot;
        missionView.Muzzle = Muzzle;
        missionView.Angle = shotAngle;
        missionView.Speed = shotSpeed;
        missionView.PullOffset = aiming ? pullOffset : null;
        missionView.PullValid = validPull;
        missionView.Overview = FullDeliveryView;
        missionView.ScanActive = scanActive;
        missionView.CollectedRewardMask = missionRun.CollectedMask;
        RefreshAimGuide();
        missionView.UpdateCamera(dt, snap);
        missionView.QueueRedraw();
    }

    private void RefreshAimGuide()
    {
        if (!parked || deployment < 1 || !chapterDelivery.CanLaunch || aiming && !validPull)
        {
            missionView.AimGuide = [];
            aimGuideSetup = null;
            return;
        }

        var setup = (LocalMuzzle, shotAngle, shotSpeed, scanActive);
        if (setup == aimGuideSetup) return;
        aimGuideSetup = setup;
        var shot = new RelayShot(LocalMuzzle, shotAngle, shotSpeed);
        // The dots show initial motion. Contact is resolved when the launched capsule reaches it.
        int samples = scanActive ? 37 : 14;
        var points = new World[samples];
        for (int i = 0; i < samples; i++) points[i] = shot.PositionAt(i / 20.0);
        missionView.AimGuide = points;
    }

    private void ToggleDeliveryView()
    {
        if (!parked || modal != null || aiming || deployment < 1) return;
        arenaOverview = !FullDeliveryView;
        scanOverview = false;
        SyncView(0);
    }

    private void ActivateScan()
    {
        if (!LauncherScanAvailable || !parked || modal != null || aiming || deployment < 1 || scanActive ||
            !chapterDelivery.CanLaunch || !chapterDelivery.CanScan || !missionRun.UseScan()) return;
        scanActive = scanOverview = true;
        missionNotice = "";
        audio?.PlayCue();
        SaveMission();
        SyncView(0, true);
    }

    private string ParkReason()
    {
        if (rover.Failure != null) return "Retry from the driving checkpoint.";
        if (deployment > 0 && !parked) return "Stabilizers retracting…";
        if (rover.Position.X < driveCourse.ParkMin || rover.Position.X > driveCourse.ParkMax)
            return "Reach the marked delivery bay.";
        if (!rover.Grounded) return "All wheels must be on the ground.";
        if (rover.Velocity.Length() > RoverDrive.ParkSpeed) return "Brake to a near stop.";
        if (Math.Abs(rover.Pitch) > RoverDrive.ParkPitch) return "Settle on level ground.";
        return "";
    }

    private void ToggleDelivery()
    {
        if (modal != null || chapterDelivery.Delivered && !WaitingForSurveyHandoff) return;
        if (!cargoLoaded)
        {
            cargoLoaded = true;
            if (medicalRoute != null) rover.PayloadMass = medicalRoute.CrateMass * medicalRoute.Stops.Count;
            audio?.PlayCue();
            SaveMission();
            return;
        }
        if (medicalRoute != null)
        {
            if (!parked) HandoffMedicine();
            return;
        }
        if (parked)
        {
            if (chapterDelivery.Active) return;
            parked = false;
            arenaOverview = scanOverview = false;
            missionNotice = "";
            ClearChapterInput();
            BuildMissionHud();
            return;
        }
        if (ParkReason() is { Length: > 0 } reason) { missionNotice = reason; return; }
        cleanArrival |= Math.Abs(rover.Speed) <= .23 && Math.Abs(rover.Pitch) < .10;
        rover.Secure();
        DeployLauncher();
    }

    private void DeployLauncher()
    {
        parked = true;
        scanOverview = scanActive;
        parkedX = rover.Position.X;
        drivePoint = DriveSavePoint.Delivery;
        missionNotice = "";
        audio?.Engine(false, true);
        audio?.PlayCue();
        SaveMission();
        ClearChapterInput();
        BuildMissionHud();
    }

    private void LaunchCargo()
    {
        if (!parked || modal != null || !chapterArmed || aiming || deployment < 1 || !chapterDelivery.CanLaunch) return;
        missionNotice = "";
        if (chapterDelivery.TryLaunch(LocalMuzzle, shotAngle, shotSpeed))
        {
            reloadElapsed = 0;
            scanActive = scanOverview = false;
            audio?.PlayChapterCue(0);
            // A save taken in flight records the capsule as spent.
            SaveMission();
            SyncView(0);
        }
    }

    private void RestartDelivery()
    {
        if (!parked || modal != null || !chapterDelivery.NeedsReload || chapterDelivery.Remaining != 0) return;
        chapterDelivery.ResetAttempt();
        aiming = false;
        arenaOverview = scanOverview = false;
        missionNotice = "";
        audio?.PlayCue();
        SaveMission();
    }

    private void RetryDriveCheckpoint()
    {
        if (chapterDelivery.Delivered && !WaitingForSurveyHandoff) return;
        ClearChapterInput();
        if (chapterDelivery?.Active == true) { missionNotice = "Wait for the capsule to land."; return; }
        if (modal != null) CloseModal();
        driveRetries++;
        rover.Reset(CheckpointX());
        parked = drivePoint == DriveSavePoint.Delivery;
        arenaOverview &= parked;
        scanOverview = parked && scanActive && !arenaOverview;
        if (parked) rover.Secure();
        deployment = parked ? 1 : 0;
        missionNotice = parked ? "Parked checkpoint restored. Shot history kept." : "Driving checkpoint restored.";
        checkpointNotice = false;
        SaveMission();
        SyncView(0, true);
        BuildMissionHud();
    }

    private void FinishRelay()
    {
        SaveFinishedMission(chapterDelivery.Stars, chapterDelivery.ShotsUsed, chapterDelivery.AttemptRestarts);
    }

    private void SaveFinishedMission(int legacyStars, int deliveries, int attemptRestarts)
    {
        var badges = driveRetries == 0 ? DrivingBadges.NoRetries : DrivingBadges.None;
        if (cleanArrival) badges |= DrivingBadges.CleanArrival;
        if (jumpBadge && missionIndex == 1) badges |= DrivingBadges.ControlledLanding;
        var rating = CurrentMissionRating();
        lastRelayResult = new RelayResult(legacyStars, deliveries, badges,
            attemptRestarts, BestMissionStars: rating.Stars);
        chapter = chapter.Complete(missionIndex, lastRelayResult);
        WriteChapter();
        receiptElapsed = 0;
    }

    private MissionRating CurrentMissionRating()
    {
        var rating = missionRun.Rate(missionIndex, chapterDelivery.Delivered, chapterDelivery.ShotsUsed, chapterDelivery.AttemptRestarts);
        return medicalRoute == null || driveRetries == 0 ? rating : rating with { Efficient = false };
    }

    private void ToggleChapterPhysics()
    {
        showChapterPhysics = !showChapterPhysics;
        ((Control)physicsText.GetParent()).Visible = showChapterPhysics;
        SyncView(0);
    }
}
