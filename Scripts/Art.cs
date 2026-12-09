using Godot;

namespace TalaRover;

internal static class Art
{
    public static Texture2D Load(string name) => GD.Load<Texture2D>("res://Assets/Art/" + name + ".png");
}
