using Godot;

namespace TalaRover;

internal static class EngineerArt
{
    private static readonly Lazy<ImageTexture> composed = new(Compose);
    internal static Texture2D Sprite => composed.Value;

    private static ImageTexture Compose()
    {
        using var helmet = Art.Load("engineer-helmet").GetImage();
        using var aperture = Art.Load("engineer-visor-mask").GetImage();
        using var crewAtlas = Art.Load("chapter-crew").GetImage();
        using var uniform = crewAtlas.GetRegion(new Rect2I(119, 634, 231, 218));
        using var suit = Image.CreateEmpty(126, 188, false, Image.Format.Rgba8);
        var glassShadow = new Color("38334d");
        var reflection = new Color("d0bdd5");
        const float faceScale = 4.16f;
        const int helmetOffset = 19;

        // Clear the last rows of Tala's visor while keeping her original collar, harness and flag.
        uniform.Convert(Image.Format.Rgba8);
        uniform.FillRect(new Rect2I(83, 0, 148, 5), Colors.Transparent);
        uniform.Resize(126, 114, Image.Interpolation.Nearest);
        suit.BlitRect(uniform, new Rect2I(Vector2I.Zero, uniform.GetSize()), new Vector2I(0, 74));
        helmet.Convert(Image.Format.Rgba8);
        suit.BlendRect(helmet, new Rect2I(Vector2I.Zero, helmet.GetSize()), new Vector2I(helmetOffset, 0));

        // Keep a strip of glass visible past the nose and chin without changing the face proportions.
        for (int y = 0; y < aperture.GetHeight(); y++)
        {
            for (int x = 0; x < aperture.GetWidth(); x++)
            {
                Color mask = aperture.GetPixel(x, y);
                if (mask.A == 0) continue;
                int faceX = 1000 + Mathf.RoundToInt((x - 22) * faceScale);
                int faceY = 118 + Mathf.RoundToInt((y - 18) * faceScale);
                Color original = crewAtlas.GetPixel(faceX, faceY);
                Color lining = suit.GetPixel(x + helmetOffset, y);
                Color shaded = original.Lerp(glassShadow, .035f + (1 - mask.R) * .32f);
                shaded.A = 1;
                Color underGlass = lining.Lerp(shaded, original.A * mask.A);
                suit.SetPixel(x + helmetOffset, y, underGlass.Lerp(reflection, mask.G * mask.A * .65f));
            }
        }

        return ImageTexture.CreateFromImage(suit);
    }
}
