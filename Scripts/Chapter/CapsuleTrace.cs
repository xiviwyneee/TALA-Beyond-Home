using Godot;

namespace TalaRover;

internal partial class CapsuleTrace : Control
{
    internal RelayShot Shot { get; init; } = null!;

    public override void _Draw()
    {
        var points = Shot.Path;
        if (points.Count < 2) return;
        float low = Math.Min(Shot.Origin.Y, points.Min(point => point.Y));
        float high = Math.Max(low + .25f, points.Max(point => point.Y));
        const float margin = 11;
        Vector2 At(float x, float y) => new(
            margin + (float)((x - Shot.Origin.X) / Math.Max(Shot.Range, .1) * (Size.X - margin * 2)),
            Size.Y - margin - (y - low) / (high - low) * (Size.Y - margin * 2));

        DrawRect(new Rect2(Vector2.Zero, Size), new Color("171321"));
        float zero = At(Shot.Origin.X, Shot.Origin.Y).Y;
        DrawDashedLine(new Vector2(margin, zero), new Vector2(Size.X - margin, zero), Ui.Line, 1, 6);
        var trace = points.Select(point => At(point.X, point.Y)).ToArray();
        DrawPolyline(trace, Ui.Mint, 2, true);
        DrawCircle(trace[0], 3, Ui.Lavender, antialiased: true);
        DrawCircle(trace[^1], 4, Ui.Orange, antialiased: true);
    }
}
