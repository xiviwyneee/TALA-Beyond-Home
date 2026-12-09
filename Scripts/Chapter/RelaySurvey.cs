using Godot;

namespace TalaRover;

internal partial class RelaySurvey : Control
{
    internal int Level { get; init; }
    internal bool ReceiverOnly { get; init; }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("1a1829"));
        var route = RelayCourse.For(Level);
        float metres = (Size.X - 40) / (float)route.WorldEnd;
        Vector2 At(double x, double y) => new(20 + (float)x * metres, Size.Y - 22 - 9 * (float)y);
        for (int i = 35; i < Size.X; i += 33)
            DrawLine(new Vector2(i, 5), new Vector2(i, Size.Y - 11), new Color("302a44"));
        foreach (var strip in route.Terrain)
            DrawPolyline(strip.Select(point => At(point.X, point.Y)).ToArray(), Ui.Lavender, 2);
        if (!ReceiverOnly)
        {
            foreach (var obstacle in route.Obstacles)
            {
                var bounds = obstacle.Bounds;
                Vector2 top = At(bounds.Left, bounds.Top), bottom = At(bounds.Right, bounds.Bottom);
                DrawRect(new Rect2(top, bottom - top), Ui.Lavender, false, 1);
            }
        }
        var target = route.Receiver;
        Vector2 left = At(target.Left, target.Top), right = At(target.Right, target.Top);
        DrawLine(left + new Vector2(-8, -7), left + new Vector2(0, 7), Ui.Orange, 3);
        DrawLine(left + new Vector2(0, 7), right + new Vector2(0, 7), Ui.Mint, 3);
        DrawLine(right + new Vector2(0, 7), right + new Vector2(8, -7), Ui.Orange, 3);
        DrawCircle((left + right) / 2 + new Vector2(0, -10), 3, Ui.Mint);
    }
}
