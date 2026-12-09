namespace TalaRover;

public partial class Prologue
{
    private MedicalStop? NextMedicalStop => medicalRoute != null && medicalHandoffs < medicalRoute.Stops.Count
        ? medicalRoute.Stops[medicalHandoffs] : null;

    private string MedicalHandoffReason(MedicalStop stop)
    {
        if (relayCourse.OpensServiceGate && medicalHandoffs > 0 && rover.GateClosed)
            return "Power the service gate before continuing to Survey Crew.";
        if (rover.FrontWheel.X > stop.MaxX) return $"Reverse until both wheels are inside the bay at {stop.Name}.";
        if (rover.FrontWheel.X < stop.MinX) return $"Drive to the marked bay at {stop.Name}.";
        if (rover.RearWheel.X < stop.MinX) return $"Bring both wheels inside the bay at {stop.Name}.";
        if (!rover.Grounded || Math.Abs(rover.Pitch) > RoverDrive.ParkPitch) return "Let both wheels settle in the bay.";
        if (rover.Velocity.Length() > stop.HandoffSpeed) return $"Brake to {stop.HandoffSpeed:0.00} m/s or less for handoff.";
        return "";
    }

    private void HandoffMedicine()
    {
        if (NextMedicalStop is not { } stop) return;
        string reason = MedicalHandoffReason(stop);
        if (reason.Length > 0)
        {
            missionNotice = reason;
            return;
        }

        double arrivalSpeed = Math.Abs(rover.Speed);
        rover.Secure();
        medicalHandoffs++;
        rover.PayloadMass = medicalRoute!.CrateMass * (medicalRoute.Stops.Count - medicalHandoffs);
        audio?.Engine(false, true);
        audio?.PlayChapterCue(2);
        if (NextMedicalStop is not { } next)
        {
            cleanArrival = arrivalSpeed <= .23;
            if (relayCourse.OpensServiceGate)
            {
                FinishRelay();
                OpenMissionResults();
            }
            else DeployLauncher();
        }
        else if (relayCourse.OpensServiceGate)
        {
            DeployLauncher();
        }
        else
        {
            missionNotice = $"Crate received · Next stop {next.Name}.";
            drivePoint = DriveSavePoint.Handoff;
            SaveMission();
            ClearChapterInput();
        }
    }
}
