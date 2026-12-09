using Godot;

namespace TalaRover;

public partial class Prologue
{
    private string CargoName => missionIndex switch
    {
        0 => "Battery",
        1 or 2 => "Repair module",
        3 => "Gate power cell",
        4 => "Medical capsule",
        _ => "Power cell"
    };

    private void BuildMissionHud()
    {
        if (missionHud != null && missionHud.IsInsideTree())
        {
            page.RemoveChild(missionHud);
            missionHud.QueueFree();
        }
        missionHud = Ui.Deck(page, 30, 578, 1220, 112, Ui.Mint);
        hudState = Ui.Text(missionHud, "", 17, 8, 442, 27, 14, Ui.Mint);
        hudReadout = Ui.Text(missionHud, "", 17, 32, 465, 28, 21);
        hudHelp = Ui.Text(missionHud, "", 17, 74, 1186, 26, 18, Ui.Lavender);
        Ui.Rule(missionHud, 17, 68, 1185, 1, Ui.Line);
        if (!parked)
        {
            hudShots = Ui.Text(missionHud, "", 380, 11, 260, 43, 17, Ui.Lavender);
            gasButton = Ui.Button(missionHud, "Drive", 793, 13, 119, 45, null, true, 16);
            brakeButton = Ui.Button(missionHud, "Reverse", 924, 13, 119, 45, null, fontSize: 16);
            gasButton.ButtonDown += () =>
            {
                if (!chapterArmed) return;
                if (!cargoLoaded) ToggleDelivery();
                gasHeld = true;
            };
            gasButton.ButtonUp += () => gasHeld = false;
            brakeButton.ButtonDown += () => reverseHeld = chapterArmed;
            brakeButton.ButtonUp += () => reverseHeld = false;
            modeButton = Ui.Button(missionHud, "Deploy", 1055, 13, 148, 45, ToggleDelivery, true, 17);
            if (!cargoLoaded) modeButton.GrabFocus();
        }
        else
        {
            hudShots = Ui.Text(missionHud, "", 16, 28, 245, 33, 18, Ui.Lavender);
            hudReadout.Position = new Vector2(274, 31);
            Ui.Button(missionHud, "−°", 275, 9, 36, 24, () => AdjustAim(-2, 0), fontSize: 15);
            Ui.Button(missionHud, "+°", 316, 9, 36, 24, () => AdjustAim(2, 0), fontSize: 15);
            Ui.Button(missionHud, "− v", 358, 9, 42, 24, () => AdjustAim(0, -.15), fontSize: 15);
            Ui.Button(missionHud, "+ v", 406, 9, 42, 24, () => AdjustAim(0, .15), fontSize: 15);
            shootButton = Ui.Button(missionHud, "Launch", 467, 13, 135, 45, LaunchCargo, true, 15);
            shotRetryButton = Ui.Button(missionHud, "Retry delivery", 609, 13, 142, 45, RestartDelivery, true, 15);
            if (LauncherScanAvailable)
                scanButton = Ui.Button(missionHud, "Scan", 808, 13, 120, 45, ActivateScan, fontSize: 15);
            viewButton = Ui.Button(missionHud, "Overview", 940, 13, 122, 45, ToggleDeliveryView, fontSize: 15);
            if (medicalRoute == null)
                modeButton = Ui.Button(missionHud, "Drive", 1074, 13, 129, 45, ToggleDelivery, fontSize: 15);
        }
        RefreshMissionHud();
    }

    private void AdjustAim(double degrees, double speed)
    {
        if (aiming || chapterDelivery.Active || !chapterDelivery.CanLaunch) return;
        shotAngle = Math.Clamp(shotAngle + degrees, RelayDelivery.MinAngle, RelayDelivery.MaxAngle);
        shotSpeed = Math.Clamp(shotSpeed + speed, RelayDelivery.MinSpeed, RelayDelivery.MaxSpeed);
    }

    private void RefreshMissionHud()
    {
        if (saveProblem) missionNotice = "Progress could not be saved.";
        if (medicalRoute != null && !parked)
        {
            RefreshMedicalHud();
            return;
        }
        if (!parked)
        {
            hudState.Text = cargoLoaded ? "DRIVE  /  REACH THE DELIVERY BAY" : $"LOAD THE {CargoName.ToUpperInvariant()}";
            string reverse = rover.Speed < -.01 ? " reverse" : "";
            hudReadout.Text = $"{Math.Abs(rover.Speed):0.0} m/s{reverse}";
            hudShots.Text = cargoLoaded ? $"{chapterDelivery.Remaining} capsules · {missionRun.PickupCount}/3 chips" :
                $"{chapterDelivery.Remaining} capsules ready";
            string reason = ParkReason();
            brakeButton.Disabled = !cargoLoaded;
            modeButton.Text = cargoLoaded ? "Deploy" : "Load cargo";
            modeButton.Disabled = cargoLoaded && reason.Length != 0;
            string guide = !cargoLoaded ? "Capsules ready for loading." :
                reason.Length == 0 ? "Parked in the delivery bay." : DrivingGuidance(reason);
            hudHelp.Text = missionNotice.Length > 0 ? missionNotice : rewardNoticeTime > 0 ? rewardNotice : guide;
        }
        else
        {
            string deliveryLabel = relayCourse.OpensServiceGate ? "POWER THE GATE" :
                medicalRoute != null ? "MEDICAL DELIVERY" : $"DELIVER {CargoName.ToUpperInvariant()}";
            hudState.Text = $"{deliveryLabel}  ·  {missionRun.PickupCount}/3 CHIPS";
            hudReadout.Text = $"{shotAngle:0.0}°   ·   {shotSpeed:0.0} m/s";
            hudShots.Text = $"{chapterDelivery.Remaining} capsules  ·  {chapterDelivery.Received}/{relayCourse.RequiredDeliveries} delivered";
            shootButton.Disabled = aiming || deployment < 1 || !chapterDelivery.CanLaunch;
            bool depleted = chapterDelivery.NeedsReload && chapterDelivery.Remaining == 0;
            shotRetryButton.Visible = depleted;
            if (medicalRoute == null) modeButton.Disabled = chapterDelivery.Active || chapterDelivery.Delivered;
            if (LauncherScanAvailable)
            {
                scanButton.Text = scanActive ? "Scan active" : $"Scan · {missionRun.ScanCharges}";
                scanButton.Disabled = aiming || deployment < 1 || scanActive || missionRun.ScanCharges == 0 ||
                    !chapterDelivery.CanScan || !chapterDelivery.CanLaunch;
            }
            viewButton.Text = FullDeliveryView ? "Delivery view" : "Overview";
            viewButton.Disabled = aiming || deployment < 1;
            string guide;
            if (chapterDelivery.Delivered) guide = missionIndex switch
            {
                3 => "Service gate powered. Stowing the launcher.",
                5 => "Both docks powered. The home beacon is lighting up.",
                _ => $"{CargoName} received."
            };
            else if (deployment < 1) guide = "Setting the stabilizers…";
            else if (chapterDelivery.Active) guide = $"{CargoName} in flight…";
            else if (depleted)
                guide = missionIndex == 5 && chapterDelivery.Received > 0
                    ? "Out of capsules. Restart both dock deliveries to restock."
                    : "Out of capsules. Retry the delivery to restock at this bay.";
            else if (chapterDelivery.NeedsReload && chapterDelivery.LastShot?.Contact == RelayContact.Delivered)
                guide = "Lower dock powered. The lift is moving to the upper dock.";
            else if (chapterDelivery.NeedsReload)
                guide = $"{chapterDelivery.LastShot?.Description} Loading next capsule…";
            else if (aiming)
                guide = !validPull ? "Pull the cargo left and down." : "Release to launch.";
            else if (scanActive)
                guide = "Scan active · Extended aiming guide.";
            else if (chapterDelivery.LastShot is { ImpactPoint: not null, Contact: not RelayContact.Delivered } last)
                guide = last.Description;
            else
                guide = missionIndex switch
                {
                    0 => "Relay A · Clear both rock piles to reach the tray.",
                    1 => "Sinag · Clear the rubble and descend beneath the overhead beam.",
                    2 => "Sinag · Time your shot for the sliding tray.",
                    3 => "Sinag · Send the power cell over the locked gate into the receiver.",
                    4 => "Sinag · Clear the basalt and land beneath the clinic canopy.",
                    _ when chapterDelivery.Received == 0 => "Sinag · Clear the debris and deliver the first cell to the lower dock.",
                    _ => "Sinag · The upper dock is higher and narrower. Adjust your aim for the second cell."
                };
            hudHelp.Text = missionNotice.Length > 0 ? missionNotice : guide;
        }
        if (showChapterPhysics)
        {
            if (parked)
            {
                double radians = shotAngle * Math.PI / 180;
                string detail = missionIndex == 5 ? $"Lift height {chapterDelivery.Receiver.Top:0.00} m above bay" : "7 px per m/s";
                physicsText.Text = $"Angle {shotAngle:0.0}°   Speed {shotSpeed:0.0} m/s   Gravity 1.62 m/s²\n" +
                    $"Initial vₓ {shotSpeed * Math.Cos(radians):0.00} m/s   vᵧ {shotSpeed * Math.Sin(radians):0.00} m/s   ·   {detail}";
            }
            else
                physicsText.Text = $"aₓ {rover.Acceleration.X:0.00} m/s²   aᵧ {rover.Acceleration.Y:0.00} m/s²   N {rover.GroundForce:0} N\n" +
                    $"Pitch {rover.Pitch * 180 / Math.PI:0.0}°   ·   {(rover.Grounded ? "Wheel contact" : rover.Balancing ? "Trim active · torque only" : "Airborne")}   ·   13 px per m/s²";
        }
    }

    private void RefreshMedicalHud()
    {
        int remaining = medicalRoute!.Stops.Count - medicalHandoffs;
        hudState.Text = cargoLoaded ? $"MEDICAL HANDOFFS  ·  {medicalHandoffs}/{medicalRoute.Stops.Count}" : "LOAD THE MEDICAL CARGO";
        hudReadout.Text = $"{Math.Abs(rover.Speed):0.0} m/s" + (rover.Speed < -.01 ? " reverse" : "");
        hudShots.Text = $"{remaining} {(remaining == 1 ? "crate" : "crates")}  ·  {missionRun.PickupCount}/3 chips";
        brakeButton.Disabled = !cargoLoaded;
        modeButton.Text = cargoLoaded ? "Handoff" : "Load crates";
        string reason = NextMedicalStop is { } stop ? MedicalHandoffReason(stop) : "";
        modeButton.Disabled = cargoLoaded && reason.Length > 0;
        string guide = !cargoLoaded ? "Medical crates ready for loading." : reason.Length > 0 ? reason :
            relayCourse.OpensServiceGate
                ? remaining == medicalRoute.Stops.Count ? "Hand over the crate to deploy the launcher." : "Crate ready for handoff."
                : "Hand over the crate to deploy the launcher.";
        if (rover.GateClosed && driveCourse.GateX is { } gate && rover.Position.X > gate - 3)
            guide = "Service gate locked. Return to Field Aid to launch its power cell.";
        if (missionIndex == 4 && cargoLoaded && rover.Position.X is >= 27 and < 53)
            guide = !rover.RearContact && !rover.FrontContact
                ? "← raises the nose · → lowers it. Match the slope and land wheels first."
                : "Fragile cargo. Slow down before the washouts and trim the pitch in the air.";
        hudHelp.Text = missionNotice.Length > 0 ? missionNotice : rewardNoticeTime > 0 ? rewardNotice : guide;
        if (showChapterPhysics)
        {
            double grade = driveCourse.Sample(rover.Position.X)?.Slope ?? 0;
            double slopeGravity = -RoverDrive.Gravity * grade / Math.Sqrt(1 + grade * grade);
            double grip = driveCourse.GripAt(rover.Position.X);
            string measurement = missionIndex == 3 ?
                $"Momentum pₓ {rover.LoadedMass * rover.Velocity.X:0} kg·m/s  ·  Grip μ {grip:0.00}" :
                $"Gravity along slope {slopeGravity:+0.00;-0.00;0.00} m/s²  ·  Pitch {rover.Pitch * 180 / Math.PI:0.0}°" +
                (rover.Balancing ? "  ·  Trim torque" : "");
            physicsText.Text = $"aₓ {rover.Acceleration.X:0.00} m/s²   aᵧ {rover.Acceleration.Y:0.00} m/s²   N {rover.GroundForce:0} N\n" +
                $"Total mass {rover.LoadedMass:0} kg  ·  {measurement}";
        }
    }

    private string DrivingGuidance(string reason)
    {
        if (reason != "Reach the marked delivery bay.") return reason;
        if (checkpointNotice && Math.Abs(rover.Position.X - CheckpointX()) < 6) return drivePoint switch
        {
            DriveSavePoint.AfterGap => "Touchdown checkpoint saved. Continue to the delivery bay.",
            DriveSavePoint.SlopeCheckpoint => "Checkpoint saved. Carry momentum up the climb.",
            _ => "Approach checkpoint saved. Build speed before the marked gap."
        };
        return missionIndex switch
        {
            0 => "Delivery bay ahead.",
            1 when rover.Position.X < BeforeGapX => "Marked jump ahead. Build momentum before the gap.",
            1 => "Keep the rover level for touchdown, then continue to the bay.",
            2 => "Carry momentum up the climb. Ease off at the crest and brake on the terrace.",
            _ => "Follow the marked road to the home beacon. Brake in the final delivery bay."
        };
    }

    private void PauseMission()
    {
        if (modal != null) return;
        ClearChapterInput();
        audio?.Engine(false, true);
        OpenPlayMenu(false);
    }

    private void ResumeMission()
    {
        if (rover.Failure != null) return;
        CloseModal();
        ClearChapterInput();
        if (!cargoLoaded) modeButton.GrabFocus();
        else if (parked && !shootButton.Disabled) shootButton.GrabFocus();
        else playMenuButton.GrabFocus();
    }

    private void ShowDriveFailure()
    {
        if (modal != null) return;
        ClearChapterInput();
        audio?.Engine(false, true);
        audio?.PlayChapterCue(1);
        var menu = OpenModal(620, 278);
        Ui.Text(menu, "Let’s try that section again", 22, 17, 576, 54, 26);
        Ui.Text(menu, rover.Failure!, 22, 86, 570, 71, 19, Ui.Lavender, true);
        Ui.Button(menu, "Retry checkpoint", 22, 183, 278, 50, RetryDriveCheckpoint, true).GrabFocus();
        Ui.Button(menu, "Restart mission", 317, 183, 280, 50, () => OpenMission(missionIndex, showControls: false));
    }

    private void OpenNotebook()
    {
        if (modal != null) return;
        ClearChapterInput();
        var book = OpenModal(721, 479);
        Ui.Text(book, "Flight Notebook", 22, 14, 670, 41, 28);
        double radians = shotAngle * Math.PI / 180;
        double vx = shotSpeed * Math.Cos(radians), vy = shotSpeed * Math.Sin(radians);
        double apex = LocalMuzzle.Y + vy * vy / (2 * RoverDrive.Gravity);
        var tray = chapterDelivery.Receiver;
        double atTray = ((tray.Left + tray.Right) * .5 - LocalMuzzle.X) / vx;
        double predicted = LocalMuzzle.Y + vy * atTray - .5 * RoverDrive.Gravity * atTray * atTray;
        Ui.Text(book, "CURRENT SETUP  /  RELATIVE TO THE DELIVERY BAY", 22, 62, 665, 26, 15, Ui.Mint);
        Ui.Text(book, $"Muzzle ({LocalMuzzle.X:0.00}, {LocalMuzzle.Y:0.00}) m   ·   Tray at {tray.Bottom:0.0} m\n" +
            $"Predicted apex {apex:0.00} m   ·   Free-flight height at tray centre {predicted:0.00} m\n" +
            $"Initial velocity ({vx:0.00}, {vy:0.00}) m/s   ·   Lunar gravity 1.62 m/s²",
            22, 90, 670, 118, 17, Ui.Ivory, true);
        Ui.Text(book, "LAST SHOT  /  FIRST CONTACT", 22, 220, 665, 25, 15, Ui.Mint);
        var last = chapterDelivery.LastShot;
        string result = "No shot has been recorded in this attempt.";
        if (last is { ImpactPoint: { } point })
        {
            double theta = last.Angle * Math.PI / 180, time = last.Elapsed;
            double px = last.Origin.X + last.Speed * Math.Cos(theta) * time;
            double py = last.Origin.Y + last.Speed * Math.Sin(theta) * time - .5 * RoverDrive.Gravity * time * time;
            result = $"Recorded ({point.X:0.00}, {point.Y:0.00}) m at {time:0.00} s\n" +
                $"Ballistic prediction at that time ({px:0.00}, {py:0.00}) m\n{last.Description}";
        }
        else if (last != null) result = "The shot is still in flight.";
        Ui.Text(book, result, 22, 252, 672, 125, 17, Ui.Lavender, true);
        Ui.Button(book, "Back to menu", 22, 407, 676, 45, () => { CloseModal(); PauseMission(); }, true).GrabFocus();
    }
}
