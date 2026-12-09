using System.Numerics;

namespace TalaRover;

internal readonly record struct RouteReward(int Bit, double X);

internal readonly record struct MissionRating(bool Delivered, bool Efficient, bool Surveyed)
{
    public int Stars => (Delivered ? 1 : 0) + (Efficient ? 1 : 0) + (Surveyed ? 1 : 0);
}

internal sealed record MissionRunSnapshot(int CollectedMask, int ScanCharges, double PeakSpeed,
    double PeakAcceleration, double PeakBraking, double DriveSeconds)
{
    internal int PickupCount => BitOperations.PopCount((uint)CollectedMask);
    internal bool HasSpentScan => ScanCharges < PickupCount;

    internal bool IsValid() => (CollectedMask & ~MissionRun.AllRewardBits) == 0 &&
        ScanCharges >= 0 && ScanCharges <= PickupCount &&
        double.IsFinite(PeakSpeed) && PeakSpeed >= 0 &&
        double.IsFinite(PeakAcceleration) && PeakAcceleration >= 0 &&
        double.IsFinite(PeakBraking) && PeakBraking >= 0 && PeakBraking <= PeakAcceleration &&
        double.IsFinite(DriveSeconds) && DriveSeconds >= 0;
}

internal sealed class MissionRun
{
    internal const int RewardsPerRoute = 3, AllRewardBits = (1 << RewardsPerRoute) - 1;
    private const double ChipContactRadius = .45;
    private static readonly IReadOnlyList<RouteReward>[] Rewards =
    [
        Array.AsReadOnly<RouteReward>([new(1, 9), new(2, 20), new(4, 31)]),
        Array.AsReadOnly<RouteReward>([new(1, 11), new(2, 25), new(4, 44.5)]),
        Array.AsReadOnly<RouteReward>([new(1, 12.5), new(2, 29.5), new(4, 45.5)]),
        Array.AsReadOnly<RouteReward>([new(1, 11), new(2, 19), new(4, 52)]),
        Array.AsReadOnly<RouteReward>([new(1, 11.5), new(2, 26), new(4, 46.5)]),
        Array.AsReadOnly<RouteReward>([new(1, 9), new(2, 19), new(4, 30)])
    ];

    public MissionRun(MissionRunSnapshot? restored = null)
    {
        if (restored is null) return;
        CollectedMask = restored.CollectedMask;
        ScanCharges = restored.ScanCharges;
        PeakSpeed = restored.PeakSpeed;
        PeakAcceleration = restored.PeakAcceleration;
        PeakBraking = restored.PeakBraking;
        DriveSeconds = restored.DriveSeconds;
    }

    public int CollectedMask { get; private set; }
    public int PickupCount => BitOperations.PopCount((uint)CollectedMask);
    public int ScanCharges { get; private set; }
    public double PeakSpeed { get; private set; }
    public double PeakAcceleration { get; private set; }
    public double PeakBraking { get; private set; }
    public double DriveSeconds { get; private set; }

    public static IReadOnlyList<RouteReward> RouteRewards(int level) => Rewards[level];

    public MissionRunSnapshot Snapshot() => new(CollectedMask, ScanCharges, PeakSpeed,
        PeakAcceleration, PeakBraking, DriveSeconds);

    public void Observe(RoverDrive rover, double dt)
    {
        double speed = rover.Speed;
        double acceleration = rover.Acceleration.X;
        DriveSeconds += dt;
        PeakSpeed = Math.Max(PeakSpeed, Math.Abs(speed));
        PeakAcceleration = Math.Max(PeakAcceleration, Math.Abs(acceleration));
        if (Math.Abs(speed) > .05 && speed * acceleration < 0)
            PeakBraking = Math.Max(PeakBraking, Math.Abs(acceleration));
    }

    public int Collect(int level, double previousX, RoverDrive rover)
    {
        if (rover.Failure is not null || !rover.RearContact && !rover.FrontContact) return 0;
        double left = Math.Min(previousX, rover.Position.X) - ChipContactRadius;
        double right = Math.Max(previousX, rover.Position.X) + ChipContactRadius;
        int gained = 0;
        foreach (var chip in RouteRewards(level))
        {
            if ((CollectedMask & chip.Bit) != 0 || chip.X < left || chip.X > right) continue;
            CollectedMask |= chip.Bit;
            gained++;
        }
        ScanCharges += gained;
        return gained;
    }

    public bool UseScan()
    {
        if (ScanCharges == 0) return false;
        ScanCharges--;
        return true;
    }

    public static int QuickDeliveryLimit(int level) => level == 0 ? 1 : 2;

    public MissionRating Rate(int level, bool delivered, int shots, int attemptRestarts) => new(delivered,
        delivered && attemptRestarts == 0 && shots > 0 && shots <= QuickDeliveryLimit(level),
        delivered && PickupCount == RewardsPerRoute);

}
