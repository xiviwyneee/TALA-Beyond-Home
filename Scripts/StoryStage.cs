using Godot;

namespace TalaRover;

internal enum Crew { Tala, Sinag, Engineer, Coordinator, RadioOperator }

public partial class StoryStage : Control
{
    private readonly Dictionary<string, Texture2D> textures = new();
    private static readonly Rect2[] Portraits = [new(43, 40, 382, 397), new(499, 92, 327, 344)];
    private static readonly Rect2[] Bodies = [new(119, 474, 231, 386), new(565, 575, 218, 286), new(0, 0, 126, 188)];
    private static readonly Rect2 EngineerPortrait = new(7, 0, 112, 118);
    private const string CoordinatorSprite = "medical-coordinator-suit";
    private const int RoverFrameWidth = 228, RoverFrameHeight = 120, RoverFrameCount = 9;
    internal Screen View { get; set; }
    internal int Beat { get; set; }
    internal Crew? Speaker { get; set; }
    internal bool ReducedMotion { get; set; }
    internal bool Demonstrating { get; set; }
    internal bool UseChapterRover { get; set; }
    internal double Age { get; set; }
    internal Crew StoryContact => View switch
    {
        Screen.MedicalBriefing or Screen.CampaignFinale => Crew.Coordinator,
        Screen.ChapterEnding when Beat > 0 => Crew.Coordinator,
        _ => Crew.Engineer
    };

    private Texture2D Get(string name)
    {
        if (!textures.TryGetValue(name, out var texture)) textures[name] = texture = Art.Load(name);
        return texture;
    }

    internal static AtlasTexture Portrait(Crew crew)
    {
        var (atlas, region) = crew switch
        {
            Crew.Engineer => (EngineerArt.Sprite, EngineerPortrait),
            Crew.Coordinator => (Art.Load(CoordinatorSprite), new Rect2(0, 0, 98, 108)),
            Crew.RadioOperator => (Art.Load("hiraya-damaged"), new Rect2(320, 485, 97, 101)),
            _ => (Art.Load("chapter-crew"), Portraits[(int)crew])
        };
        return new AtlasTexture { Atlas = atlas, Region = region, FilterClip = true };
    }

    internal static float ActorHeight(Crew crew, float talaHeight) => talaHeight * (crew switch
    {
        Crew.Sinag => .55f,
        Crew.Engineer => 1.05f,
        _ => 1
    });

    internal static string SpeakerName(Crew crew) => crew switch
    {
        Crew.Tala => "TALA",
        Crew.Sinag => "SINAG",
        Crew.Coordinator => "MEDICAL COORDINATOR",
        Crew.RadioOperator => "HIRAYA RADIO",
        _ => "HIRAYA HEAD ENGINEER"
    };

    internal static Color SpeakerColor(Crew crew) => crew switch
    {
        Crew.Tala => new("ffc68f"),
        Crew.Sinag => Ui.Mint,
        _ => new("c0caff")
    };

    public override void _Draw()
    {
        switch (View)
        {
            case Screen.Title:
                DrawTitleVista();
                break;
            case Screen.Story:
                DrawOpening();
                break;
            case Screen.Delivery:
                Backdrop("hiraya-pad");
                Vector2 landingMark = new(FlightView.MoonPadX, FlightView.MoonPadY);
                FlightView.DrawShuttleShadow(this, landingMark, FlightView.LunarRocketHeight);
                FlightView.DrawShuttle(this, Get("rescue-shuttle"), landingMark, FlightView.LunarRocketHeight);
                DrawDelivery();
                break;
            case Screen.Rover:
            case Screen.Complete:
            case Screen.MedicalBriefing:
            case Screen.CampaignFinale:
                DrawRoverYard();
                break;
            case Screen.ChapterIntro:
            case Screen.ChapterEnding:
                Backdrop("training-bay");
                DrawRect(new(0, 0, 1280, 720), new Color("1a122335"));
                DrawApron(495, outside: false, paved: false);
                Person(Crew.Tala, new(315, 549), 189);
                Person(Crew.Sinag, new(421, 549), 189);
                Person(StoryContact, new(551, 549), 189, flip: true);
                break;
            case Screen.Map:
                Backdrop("hiraya-terrain");
                DrawRect(new(0, 0, 1280, 720), new Color("130f2577"));
                break;
            case Screen.CampaignCredits:
                Backdrop("hiraya-colony");
                var shade = new Color("100d1af0");
                var edge = new Color(shade, 0);
                DrawPolygon(new Vector2[] { new(475, 0), new(820, 0), new(820, 720), new(475, 720) },
                    new[] { edge, shade, shade, edge });
                DrawRect(new(820, 0, 460, 720), shade);
                break;
        }
    }

    private void Backdrop(string name) => DrawTextureRect(Get(name), new(0, 0, 1280, 720), false);

    private void DrawOpening()
    {
        if (Beat == 0)
        {
            DrawDistressCall();
            return;
        }
        if (Beat == 1)
        {
            DrawHeadEngineer();
            return;
        }

        if (Beat == 2)
            Backdrop("training-bay");
        else
            DrawTextureRectRegion(Get("training-bay"), new(0, 0, 1280, 720), new(156, 99, 1440, 810));
        DrawRect(new(0, 0, 1280, 720), new Color("2115323a"));
        DrawObservationWindow(Beat == 2 ? new Rect2(333, 170, 648, 186) : new Rect2(186, 138, 766, 219));
        DrawApron(518, outside: false, paved: false);
        if (Beat == 2)
        {
            Person(Crew.Tala, new(489, 555), 228);
            DrawWorkStand(new(665, 557));
            Person(Crew.Sinag, new(839, 550), 228, flip: true);
        }
        else
        {
            Person(Crew.Tala, new(365, 550), 269);
            DrawWorkStand(new(565, 554), 1.18f, ReducedMotion || Age >= 1.28);
            Person(Crew.Sinag, new(777, 552), 269, flip: true);
        }
    }

    private void DrawObservationWindow(Rect2 window, bool lunar = false)
    {
        var surround = window.Grow(12);
        DrawRect(surround, new Color("181322"));
        DrawRect(window.Grow(6), new Color("6c5977"));
        if (lunar)
            DrawTextureRectRegion(Get("hiraya-damaged"), window, new(827, 70, 789, 326), new Color("c3b1be"));
        else
            DrawTextureRectRegion(Get("earth-pad"), window, new(770, 152, 883, 304), new Color("9e9bb2"));
        DrawRect(new(window.Position, new(window.Size.X, 4)), new Color("81738d"));
        foreach (float fraction in new[] { .33f, .67f })
        {
            float x = window.Position.X + window.Size.X * fraction;
            DrawRect(new(x - 4, window.Position.Y, 8, window.Size.Y), new Color("332744"));
            DrawRect(new(x - 4, window.Position.Y, 2, window.Size.Y), new Color("655670"));
        }
        DrawRect(new(window.Position.X - 9, window.End.Y + 5, window.Size.X + 18, 3), new Color("bd876e"));
    }

    private void DrawWorkStand(Vector2 feet, float scale = 1, bool moduleReady = true)
    {
        DrawContact(feet, 86 * scale);
        DrawSetTransform(feet.Round(), 0, Vector2.One * scale);
        DrawColoredPolygon([new(-68,-75),new(68,-75),new(63,-12),new(52,0),new(-55,0),new(-63,-12)],
            new Color("241b30"));
        DrawColoredPolygon([new(-60,-69),new(60,-69),new(54,-15),new(47,-6),new(-50,-6),new(-54,-15)],
            new Color("50425a"));
        DrawRect(new(-68, -76, 136, 8), new Color("9b8090"));
        DrawRect(new(-63, -74, 126, 3), new Color("ce997e"));
        DrawRect(new(-43, -50, 86, 24), new Color("35283d"));
        DrawRect(new(-31, -45, 24, 2), new Color("9b7890"));
        DrawRect(new(28, -44, 7, 4), moduleReady ? Ui.Mint : Ui.Orange);
        DrawCase(new(0,-111), 104, 76);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawRoverYard()
    {
        DrawTextureRectRegion(Get("relay-valley"), new(0, 0, 1280, 720), new(0, 63, 1244, 700),
            new Color("b9adb9"));
        DrawApron(476, outside: true, paved: true);
        float deployment = Demonstrating ? DemoAmount(Age) : 0;
        RoverAt(new(766, 548), 508, deployment);
        Person(Crew.Tala, new(356, 551), 146);
        Person(Crew.Sinag, new(460, 549), 146);
        Person(StoryContact, new(1089, 549), 146, flip: true);
    }

    private void DrawApron(float y, bool outside, bool paved)
    {
        Vector2[] lip = [new(0,y+46), new(285,y+10), new(564,y), new(952,y+6), new(1280,y+47)];
        Vector2[] apron = [.. lip, new(1280,720), new(0,720)];
        var uv = apron.Select(point => new Vector2(point.X / 1280, .78f + .20f * (point.Y-y) / (720-y))).ToArray();
        var floor = Get(outside ? "hiraya-pad" : "training-bay");
        Color[] tint = [outside ? new Color("796c89") : new Color("655873")];
        DrawPolygon(apron, tint, uv, floor);

        if (!paved) return;
        Vector2[] pavement = [new(84,570),new(399,485),new(931,486),new(1225,570)];
        DrawColoredPolygon(pavement, new Color("403648b3"));
        DrawLine(new(115,562), new(1194,562), new Color("7f637286"), 2);
        DrawDashedLine(new(326,517), new(1037,517), new Color("cfa584a1"), 2, 28);
        DrawLine(new(101,569), new(407,489), new Color("211a31b0"), 3);
        DrawLine(new(938,489), new(1223,569), new Color("211a31b0"), 3);
    }

    private void DrawTitleVista()
    {
        DrawSetTransform(new Vector2(1280, 0), 0, new Vector2(-1, 1));
        DrawTextureRectRegion(Get("relay-valley"), new Rect2(0, 0, 1280, 720),
            new Rect2(0, 0, 1510, 763), new Color("c4b9d2"));
        DrawSetTransform(Vector2.Zero);

        var shadow = new Color("110e20dc");
        var clear = new Color(shadow, 0);
        DrawRect(new Rect2(0, 0, 218, 720), shadow);
        DrawPolygon([new(218, 0), new(665, 0), new(665, 720), new(218, 720)],
            [shadow, clear, clear, shadow]);
        DrawPolygon([new(0, 535), new(1280, 535), new(1280, 720), new(0, 720)],
            [clear, clear, new Color("120f22a3"), new Color("120f22a3")]);

        RoverAt(new(1048, 572), 336, 0);
        Person(Crew.Tala, new(777, 622), 218);
        Person(Crew.Sinag, new(896, 629), 211);
    }

    private void Person(Crew person, Vector2 feet, float talaHeight, bool flip = false)
    {
        float height = ActorHeight(person, talaHeight);
        var sprite = person switch
        {
            Crew.Engineer => EngineerArt.Sprite,
            Crew.Coordinator => Get(CoordinatorSprite),
            _ => Get("chapter-crew")
        };
        var region = person == Crew.Coordinator ? new Rect2(Vector2.Zero, sprite.GetSize()) : Bodies[(int)person];
        float width = Mathf.Round(height * region.Size.X / region.Size.Y);
        DrawContact(feet, width * .42f);
        Color grade = Speaker.HasValue && Speaker != person ? new Color("b9afc8") : Colors.White;
        DrawActor(sprite, region, new(-width / 2, -height, width, height), feet.Round(), flip, person, grade);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawContact(Vector2 feet, float width)
    {
        DrawSetTransform(feet, 0, new Vector2(1, .18f));
        DrawCircle(Vector2.Zero, width, new Color("21182eab"));
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawDelivery()
    {
        Person(Crew.Tala, new(483, 554), 137);
        Person(Crew.Sinag, new(393, 554), 137);
        Person(Crew.Engineer, new(787, 547), 137, flip: true);
        float handoff = Beat == 0 && !ReducedMotion ? Ease(.23f, 1.65f) : 1;
        float cartX = Mathf.Round(Mathf.Lerp(533, 727, handoff));
        DrawContact(new(cartX, 551), 42);
        DrawCircle(new(cartX - 28, 544), 7, new Color("272034"));
        DrawCircle(new(cartX + 27, 544), 7, new Color("272034"));
        DrawCircle(new(cartX - 28, 544), 3, new Color("96809a"));
        DrawCircle(new(cartX + 27, 544), 3, new Color("96809a"));
        DrawRect(new(cartX - 41, 525, 82, 11), new Color("4d405a"));
        DrawRect(new(cartX - 41, 525, 82, 3), new Color("ad91a0"));
        DrawCase(new(cartX, 501), 72, 52);
        if (Beat > 0 || handoff >= 1)
        {
            DrawRect(new(1131, 197, 6, 6), Ui.Mint);
            DrawRect(new(1007, 313, 6, 5), Ui.Mint);
            DrawRect(new(1052, 321, 6, 5), Ui.Mint);
        }
    }

    private void DrawCase(Vector2 center, float w, float h) => DrawTextureRectRegion(Get("cargo-equipment"),
        new(center.X - w / 2, center.Y - h / 2, w, h), new(130, 583, 498, 365));

    private float DemoAmount(double seconds)
    {
        if (ReducedMotion) return 1;
        return Mathf.SmoothStep(0, 1, Mathf.Clamp((float)(seconds - 1.1) / 1.3f, 0, 1));
    }

    private void RoverAt(Vector2 feet, float width, float deploy)
    {
        float scale = width / RoverFrameWidth;
        var origin = (feet - new Vector2(width / 2, 113 * scale)).Round();
        int frame = Mathf.Clamp(Mathf.RoundToInt(deploy * (RoverFrameCount - 1)), 0, RoverFrameCount - 1);
        DrawContact(feet, width * .47f);
        if (UseChapterRover)
        {
            DrawTextureRect(Get("chapter-rover-story"), new(origin, new(width, RoverFrameHeight * scale)), false);
            return;
        }
        DrawTextureRectRegion(Get("hiraya-rover"), new(origin, new(width, RoverFrameHeight * scale)),
            new(frame * RoverFrameWidth, 0, RoverFrameWidth, RoverFrameHeight));
    }

}
