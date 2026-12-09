namespace TalaRover;

internal static class FlightMath
{
    internal static (double Position, double Velocity) Step(
        double position, double velocity, double acceleration, double dt) =>
        (position + velocity * dt + .5 * acceleration * dt * dt, velocity + acceleration * dt);
}
