namespace TalaRover;

internal static class CargoPull
{
    internal const float DeadZone = 8, FullPull = 148;

    internal static bool TryRead(double dx, double dy, out double angle, out double speed)
    {
        double length = Math.Sqrt(dx * dx + dy * dy);
        angle = Math.Atan2(dy, -dx) * 180 / Math.PI;
        speed = RelayDelivery.MinSpeed + Math.Clamp((length - DeadZone) / (FullPull - DeadZone), 0, 1) *
            (RelayDelivery.MaxSpeed - RelayDelivery.MinSpeed);
        return double.IsFinite(length) && length >= DeadZone && dx < 0 &&
            angle >= RelayDelivery.MinAngle - 1e-5 && angle <= RelayDelivery.MaxAngle + 1e-5;
    }
}
