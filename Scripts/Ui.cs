using Godot;

namespace TalaRover;

internal static class Ui
{
    public static readonly Color Ivory = new("fff0df"), Mint = new("b9f5d9"), Lavender = new("c5b4d9"),
        Orange = new("ffad66"), Ink = new("181522"), Plum = new("262235"), Line = new("594e68");
    public static StyleBoxFlat Box(Color fill, Color border, int edge = 1, int corner = 2) => new()
    {
        BgColor = fill, BorderColor = border, BorderWidthLeft = edge, BorderWidthRight = edge,
        BorderWidthTop = edge, BorderWidthBottom = edge, CornerRadiusTopLeft = corner,
        CornerRadiusTopRight = corner, CornerRadiusBottomLeft = corner, CornerRadiusBottomRight = corner
    };

    public static T Place<T>(Control parent, T control, float x, float y, float w, float h) where T : Control
    {
        parent.AddChild(control);
        control.Position = new(x, y);
        control.Size = new(w, h);
        return control;
    }

    internal static Label SceneTitle(Control parent, string context, string title, float width)
    {
        var plate = Deck(parent, 30, 26, width, 87, Orange);
        Text(plate, context, 16, 11, width - 32, 23, 14, Lavender);
        return Text(plate, title, 16, 31, width - 32, 44, 31);
    }

    internal static Control Deck(Control parent, float x, float y, float w, float h, Color accent)
    {
        return Place(parent, new DeckFace { Accent = accent, MouseFilter = Control.MouseFilterEnum.Ignore }, x, y, w, h);
    }

    internal static void Rule(Control parent, float x, float y, float w, float h, Color color)
    {
        Place(parent, new ColorRect { Color = color, MouseFilter = Control.MouseFilterEnum.Ignore }, x, y, w, h);
    }

    public static Label Text(Control parent, string text, float x, float y, float w, float h, int size,
        Color? color = null, bool wrap = false)
    {
        var label = new Label { TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Ivory);
        Place(parent, label, x, y, w, h);
        // Give Godot the wrapping width before it calculates a minimum height for the text.
        if (wrap) label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.Text = text;
        return label;
    }

    public static Button Button(Control parent, string name, float x, float y, float w, float h,
        Action? action, bool primary = false, int fontSize = 19)
    {
        var button = new Button { TextureFilter = CanvasItem.TextureFilterEnum.Linear, Text = name, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        button.AddThemeFontSizeOverride("font_size", fontSize);
        button.AddThemeColorOverride("font_color", primary ? Mint : Ivory);
        button.AddThemeColorOverride("font_hover_color", Mint);
        button.AddThemeColorOverride("font_pressed_color", Ivory);
        button.AddThemeColorOverride("font_focus_color", Mint);
        button.AddThemeColorOverride("font_disabled_color", new Color("a597b1"));
        button.AddThemeStyleboxOverride("normal", Box(primary ? new("263a3b") : new("211e2c"), primary ? new("638c84") : Line));
        button.AddThemeStyleboxOverride("hover", Box(new("34434a"), Mint));
        button.AddThemeStyleboxOverride("pressed", Box(new("61452f"), Orange, 2));
        button.AddThemeStyleboxOverride("disabled", Box(new("231d2b"), new("43384f")));
        button.AddThemeStyleboxOverride("focus", Box(Colors.Transparent, Mint, 2));
        if (action != null) button.Pressed += action;
        return Place(parent, button, x, y, w, h);
    }

    public static Panel Panel(Control parent, float x, float y, float w, float h, Color? fill = null) =>
        Place(parent, new Panel { MouseFilter = Control.MouseFilterEnum.Ignore },
            x, y, w, h).WithStyle(Box(fill ?? Ink, Line));

    private static Panel WithStyle(this Panel panel, StyleBox style)
    {
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }
}

internal partial class DeckFace : Control
{
    internal Color Accent { get; init; }

    public override void _Draw()
    {
        const float cut = 14;
        float w = Size.X, h = Size.Y;
        Vector2[] face = [new(0,0), new(w-cut,0), new(w,cut), new(w,h), new(cut,h), new(0,h-cut)];
        DrawColoredPolygon(face, new Color("151321f4"));
        DrawPolyline([.. face, face[0]], Ui.Line, 1);
        DrawRect(new(0, 0, 56, 3), Accent);
    }
}
