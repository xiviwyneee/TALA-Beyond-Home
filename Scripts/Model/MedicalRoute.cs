namespace TalaRover;

internal sealed record MedicalStop(string Name, double MinX, double MaxX, double Grade)
{
    public double Center => (MinX + MaxX) / 2;
    public double HandoffSpeed { get; init; } = .20;
}

internal sealed record MedicalRoute(double CrateMass, IReadOnlyList<MedicalStop> Stops)
{
    private static readonly MedicalRoute Relief = new(35, Array.AsReadOnly<MedicalStop>(
        [new("Field Aid Station", 24.25, 30.75, .6), new("Survey Crew", 57.65, 62.35, .6) { HandoffSpeed = .18 }]));
    private static readonly MedicalRoute Ridge = new(95, Array.AsReadOnly<MedicalStop>(
        [new("Sheltered Garage", 56.2, 60.8, 1.8) { HandoffSpeed = .16 }]));

    internal static MedicalRoute For(int level) => level switch
    {
        3 => Relief,
        4 => Ridge,
        _ => throw new ArgumentOutOfRangeException(nameof(level))
    };
}
