namespace TalaRover;

[Flags]
internal enum DrivingBadges { None = 0, NoRetries = 1, ControlledLanding = 2, CleanArrival = 4 }
internal enum DriveSavePoint { Start, BeforeGap, AfterGap, Delivery, SlopeCheckpoint, Handoff }

internal sealed record RelayResult(int Stars, int Shots, DrivingBadges Badges, int AttemptRestarts = 0,
    int BestPoints = 0, int BestMissionStars = 0)
{
    internal int StarRating
    {
        get
        {
            if (BestMissionStars > 0) return BestMissionStars;
            // Historical points identify runs that cleared the fast goal or collected all three chips.
            int fromPoints = BestPoints switch { 1250 => 3, 950 or 1050 or 1100 or 1150 => 2, _ => 1 };
            return Math.Max(fromPoints, Stars == 3 && AttemptRestarts == 0 ? 2 : 1);
        }
    }
}
internal sealed record MissionResume(string MissionId, DriveSavePoint Point,
    double ParkedX = 0, int CheckpointRetries = 0, bool ControlledLanding = false, bool CleanArrival = false,
    RelayDeliverySnapshot? Delivery = null, bool CargoLoaded = false, MissionRunSnapshot? Run = null,
    bool ScanActive = false, int Handoffs = 0);

internal sealed record RelayMission(string Id, string Title, string Outpost, int Allowance, bool Medical = false)
{
    internal static readonly RelayMission[] All =
    [
        new("first-connection", "First Connection", "Outpost A", 5),
        new("across-the-crater", "Across the Crater", "Outpost B", 6),
        new("higher-ground", "Higher Ground", "Outpost C", 7),
        new("emergency-supplies", "Emergency Supplies", "Field Aid Route", 5, true),
        new("over-the-ridge", "Over the Ridge", "Ridge Clinic", 4, true),
        new("the-last-delivery", "The Last Delivery", "Home Beacon", 7)
    ];

    internal static int Find(string id) => Array.FindIndex(All, mission => mission.Id == id);
}

internal sealed record ChapterProgress(int Version, bool IntroSeen, RelayResult? A, RelayResult? B,
    RelayResult? C, MissionResume? Active, RelayResult? D = null, RelayResult? E = null, RelayResult? F = null,
    bool MedicalIntroSeen = false)
{
    internal static ChapterProgress New => new(1, false, null, null, null, null);
    internal bool SignalRestored => A != null && B != null && C != null;
    internal bool Finished => SignalRestored && D != null && E != null && F != null;
    internal RelayResult? Record(int level) => level switch { 0 => A, 1 => B, 2 => C, 3 => D, 4 => E, 5 => F, _ => null };
    internal bool Unlocked(int level) => level >= 0 && level < RelayMission.All.Length &&
        (level == 0 || Record(level - 1) != null);

    internal ChapterProgress Complete(int level, RelayResult result)
    {
        if (!Unlocked(level)) return this;
        if (Record(level) is { } old)
        {
            bool better = result.AttemptRestarts < old.AttemptRestarts || result.AttemptRestarts == old.AttemptRestarts &&
                (result.Stars > old.Stars || result.Stars == old.Stars && result.Shots < old.Shots);
            var best = better ? result : old;
            result = best with
            {
                Badges = old.Badges | result.Badges,
                BestPoints = Math.Max(old.BestPoints, result.BestPoints),
                BestMissionStars = Math.Max(old.StarRating, result.StarRating)
            };
        }
        return level switch
        {
            0 => this with { A = result, Active = null },
            1 => this with { B = result, Active = null },
            2 => this with { C = result, Active = null },
            3 => this with { D = result, Active = null },
            4 => this with { E = result, Active = null },
            _ => this with { F = result, Active = null }
        };
    }

    internal bool IsValid()
    {
        if (Version != 1) return false;
        for (int level = 0; level < RelayMission.All.Length; level++)
            if (Record(level) is { } result && (!Unlocked(level) || result.Stars is < 1 or > 3 ||
                result.Shots < 1 || result.Shots > RelayMission.All[level].Allowance ||
                ((int)result.Badges & ~7) != 0 || result.AttemptRestarts < 0 ||
                result.BestPoints is < 0 or > 1250 || result.BestMissionStars is < 0 or > 3)) return false;
        if (Active is not { } active) return true;
        int mission = RelayMission.Find(active.MissionId);
        if (!Unlocked(mission)) return false;
        var definition = RelayMission.All[mission];
        int stops = definition.Medical ? MedicalRoute.For(mission).Stops.Count : 0;
        bool validHandoffs = active.Point switch
        {
            DriveSavePoint.Handoff => definition.Medical && active.Handoffs > 0 && active.Handoffs < stops && active.CargoLoaded,
            DriveSavePoint.Delivery when mission == 3 => active.Handoffs is 1 or 2 && active.CargoLoaded,
            DriveSavePoint.Delivery when definition.Medical => active.Handoffs == stops && active.CargoLoaded,
            _ => active.Handoffs == 0
        };
        return Enum.IsDefined(active.Point) && active.CheckpointRetries >= 0 &&
            double.IsFinite(active.ParkedX) && (active.Point is not DriveSavePoint.Delivery || active.Delivery != null) &&
            validHandoffs &&
            (active.Run is null || active.Run.IsValid()) &&
            (!active.ScanActive || active.Point == DriveSavePoint.Delivery && active.Run is { HasSpentScan: true }) &&
            (active.Point is not (DriveSavePoint.BeforeGap or DriveSavePoint.AfterGap) || mission == 1) &&
            (active.Point != DriveSavePoint.SlopeCheckpoint || mission is 2 or 4) && (active.Delivery is not { } shot ||
                ((active.Point == DriveSavePoint.Delivery || mission == 3 && active.Point == DriveSavePoint.Handoff && shot.Gate != null) &&
                shot.ShotsUsed >= 0 &&
                shot.ShotsUsed <= definition.Allowance && shot.AttemptRestarts >= 0 &&
                (shot.Gate == null || mission == 3 && shot.Received == 1 && !shot.AwaitingReload) &&
                shot.Received >= 0 && shot.Received <= (mission == 5 || shot.Gate != null ? 1 : 0) &&
                shot.Received <= shot.ShotsUsed));
    }
}
