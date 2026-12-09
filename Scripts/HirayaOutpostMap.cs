using Godot;

namespace TalaRover;

internal partial class HirayaOutpostMap : Control
{
    private readonly record struct Landmark(string Name, Vector2 Position, Rect2 Label, bool Blocked = false);

    private static readonly Rect2 TerrainCrop = new(0, 55, 1672, 836);
    private static readonly Landmark[] Landmarks =
    [
        new("Hiraya Base", new(453, 194), new(102, 10, 111, 25)),
        new("Ridge Clinic", new(1354, 187), new(416, 9, 107, 25)),
        new("Field Aid Station", new(325, 542), new(36, 128, 148, 25)),
        new("Repair Yard", new(1212, 502), new(373, 112, 108, 25)),
        new("Bridge out", new(809, 669), new(229, 242, 103, 25), Blocked: true)
    ];
    private Texture2D terrain = null!;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Nearest;
        terrain = Art.Load("hiraya-terrain");
        foreach (var site in Landmarks)
        {
            var tag = site.Label;
            Color fill = site.Blocked ? new("2e202af5") : new("171522eb");
            var plaque = Ui.Panel(this, tag.Position.X, tag.Position.Y, tag.Size.X, tag.Size.Y, fill);
            var label = Ui.Text(plaque, site.Name, 0, 0, tag.Size.X, tag.Size.Y, 15,
                site.Blocked ? Ui.Orange : Ui.Ivory);
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
    }

    public override void _Draw()
    {
        var bounds = new Rect2(Vector2.Zero, Size);
        DrawTextureRectRegion(terrain, bounds, TerrainCrop, new Color("e8e0ec"));
        DrawRect(bounds, Ui.Line, false, 1);
        foreach (var site in Landmarks)
        {
            var anchor = ((site.Position - TerrainCrop.Position) / TerrainCrop.Size * Size).Round();
            var labelEdge = new Vector2(site.Label.GetCenter().X,
                site.Blocked ? site.Label.Position.Y : site.Label.End.Y);
            Color mark = site.Blocked ? Ui.Orange : Ui.Ivory;
            DrawLine(labelEdge, anchor, Ui.Ink, 4);
            DrawLine(labelEdge, anchor, mark, 1.4f);
            DrawCircle(anchor, site.Blocked ? 8 : 5, Ui.Ink);
            if (site.Blocked)
            {
                DrawLine(anchor + new Vector2(-3, -3), anchor + new Vector2(3, 3), mark, 2);
                DrawLine(anchor + new Vector2(3, -3), anchor + new Vector2(-3, 3), mark, 2);
            }
            else DrawCircle(anchor, 2.5f, mark);
        }
    }
}
