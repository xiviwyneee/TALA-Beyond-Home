using Godot;

namespace TalaRover;

internal partial class MarsOutpostView : Control
{
    private Texture2D backdrop = null!;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Nearest;
        backdrop = Art.Load("mars-outpost");
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (backdrop != null)
            DrawTextureRect(backdrop, new Rect2(0, 0, 1280, 720), false);
    }
}
