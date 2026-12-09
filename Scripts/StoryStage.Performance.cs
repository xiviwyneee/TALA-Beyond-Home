using Godot;

namespace TalaRover;

public partial class StoryStage
{
    internal bool IsPerforming => (View == Screen.Title && Age is >= 1.7 and < 3.3) ||
        Speaker.HasValue && View is Screen.Story or Screen.Delivery or Screen.Rover or Screen.ChapterIntro or
            Screen.ChapterEnding or Screen.MedicalBriefing or Screen.CampaignFinale;
    private bool EngineerAtRadio => View == Screen.Story && Beat == 1;
    internal float RadioReach => ReducedMotion || !EngineerAtRadio ? 0 : Cue(.23f, .82f, 2.44f, 2.95f);
    internal bool RadioTransmitting => EngineerAtRadio && (ReducedMotion || Age is >= .82 and < 2.44);

    private void DrawDistressCall()
    {
        var frame = new Rect2(0, 0, 1280, 720);
        var art = Get("hiraya-damaged");
        var canvas = new Rect2(Vector2.Zero, art.GetSize());
        DrawTextureRect(art, frame, false);
        if (ReducedMotion) return;

        // The radio call is an establishing shot. Give the listening operator a single blink.
        float blink = Cue(1.05f, 1.11f, 1.16f, 1.22f);
        if (blink > 0) DrawCompressedFeature(art, canvas, frame, new(480, 532, 29, 18), 4, 10, 1 - blink * .78f, Colors.White);
        float receive = Cue(.55f, .72f, 2.38f, 2.55f);
        var lamp = MapRegion(canvas, frame, new(503, 573, 13, 4));
        DrawRect(new Rect2(lamp.Position.Round(), lamp.Size.Round()), new Color(.56f, .83f, 1, receive * .67f));
    }

    private void DrawHeadEngineer()
    {
        DrawTextureRectRegion(Get("training-bay"), new(0, 0, 1280, 720), new(260, 91, 1328, 747), new Color("867994"));
        DrawObservationWindow(new(441, 146, 632, 212), lunar: true);
        DrawApron(498, outside: false, paved: false);
        DrawColoredPolygon([new(608,442), new(896,442), new(948,523), new(936,568), new(601,568), new(584,524)], new Color("20172c"));
        DrawColoredPolygon([new(615,445), new(892,445), new(938,520), new(594,520)], new Color("5c4a67"));
        DrawLine(new(617, 449), new(895, 449), new Color("75617f"), 3);
        DrawLine(new(606, 505), new(925, 505), new Color("4c3c57"), 2);
        DrawColoredPolygon([new(599,528), new(933,528), new(926,568), new(609,568)], new Color("3c3049"));
        DrawLine(new(596, 523), new(936, 523), new Color("a0879d"), 4);
        DrawColoredPolygon([new(717,405), new(855,405), new(890,482), new(711,482)], new Color("1e192e"));
        DrawColoredPolygon([new(724,412), new(849,412), new(874,473), new(720,473)], new Color("302f4c"));
        DrawRect(new(730, 421, 54, 3), new Color("9284a6"));
        DrawLine(new(740, 453), new(850, 453), new Color("575372"), 2);
        Color meter = RadioTransmitting ? new Color("a1e7ce") : new Color("4c646d");
        DrawPolyline([new(740,453),new(757,453),new(762,449),new(771,459),new(781,436),new(791,463),
            new(801,447),new(812,453),new(849,453)], meter, 2);
        DrawRect(new(734, 489, 106, 10), new Color("33283f"));
        DrawRect(new(740, 491, 18, 3), new Color("b193a9"));
        DrawRect(new(764, 491, 18, 3), new Color("967d9b"));
        DrawRect(new(788, 491, 18, 3), new Color("967d9b"));
        DrawRect(new(817, 491, 16, 3), meter);
        DrawRect(new(660, 468, 34, 5), new Color("cba1a7"));
        DrawPolyline([new(676,468), new(684,419), new(671,390), new(639,381)], new Color("251b2e"), 8);
        DrawPolyline([new(674,467), new(681,419), new(668,393), new(639,383)], new Color("9b8199"), 2);
        DrawLine(new(640, 382), new(627, 377), new Color("39334b"), 10);
        DrawRect(new(632, 379, 6, 3), meter);
        DrawRect(new(630, 469, 24, 9), new Color("272236"));
        DrawRect(new(634, 470, 15, 3), meter);
        Person(Crew.Engineer, new(513, 605), 321);
    }

    private void DrawActor(Texture2D texture, Rect2 source, Rect2 body, Vector2 feet, bool flip, Crew actor, Color grade)
    {
        float facing = flip ? -1 : 1;
        DrawSetTransform(feet, 0, new Vector2(facing, 1));
        if (ReducedMotion || !IsPerforming)
        {
            DrawTextureRectRegion(texture, body, source, grade);
            return;
        }

        DrawArticulatedActor(texture, source, body, feet, facing, actor, grade);
    }

    private void DrawCompressedFeature(Texture2D texture, Rect2 source, Rect2 target, Rect2 patch,
        float top, float height, float amount, Color tint)
    {
        var dest = MapRegion(source, target, patch);
        float scale = dest.Size.Y / patch.Size.Y;
        float inset = height * (1 - amount) / 2;
        DrawStrip(0, top, 0, top + inset);
        DrawStrip(top, height, top + inset, height * amount);
        DrawStrip(top + height, patch.Size.Y - top - height, top + height - inset, patch.Size.Y - top - height + inset);

        void DrawStrip(float y, float h, float destY, float destH) => DrawTextureRectRegion(texture,
            new(dest.Position.X, dest.Position.Y + destY * scale, dest.Size.X, destH * scale),
            new(patch.Position.X, patch.Position.Y + y, patch.Size.X, h), tint);
    }

    private static Rect2 MapRegion(Rect2 source, Rect2 target, Rect2 detail)
    {
        Vector2 scale = target.Size / source.Size;
        return new(target.Position + (detail.Position - source.Position) * scale, detail.Size * scale);
    }

    private float Ease(float start, float end) => Mathf.SmoothStep(0, 1, Mathf.Clamp(((float)Age - start) / (end - start), 0, 1));

    private float Cue(float start, float arrive, float release, float settle) => Ease(start, arrive) - Ease(release, settle);
}
