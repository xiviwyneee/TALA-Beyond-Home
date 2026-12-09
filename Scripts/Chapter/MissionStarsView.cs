using Godot;

namespace TalaRover;

internal partial class MissionStarsView : Control
{
    private static readonly Vector2[] Outline = Enumerable.Range(0, 10).Select(point =>
        Vector2.FromAngle(-Mathf.Pi / 2 + point * Mathf.Pi / 5) * (point % 2 == 0 ? 1f : .45f)).ToArray();
    internal static readonly Color Gold = new("ffca80");

    internal int Earned { get; init; }

    public override void _Draw()
    {
        float slot = Size.X / 3;
        float radius = Math.Min(slot, Size.Y) * .43f;
        for (int index = 0; index < 3; index++)
        {
            var center = new Vector2(slot * (index + .5f), Size.Y * .5f);
            var star = Outline.Select(point => (center + point * radius).Round()).ToArray();
            bool earned = index < Earned;
            DrawColoredPolygon(star, earned ? Gold : Ui.Plum);
            DrawPolyline([.. star, star[0]], earned ? new Color("ffe2a3") : Ui.Lavender, 1, true);
        }
    }
}
