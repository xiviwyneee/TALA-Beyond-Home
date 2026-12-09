using Godot;

namespace TalaRover;

public partial class Prologue
{
    private ChapterProgress chapter = ChapterProgress.New;
    private int missionIndex;
    private bool replayBriefing;
    private RelayResult? lastRelayResult;

    private static readonly (string Title, Crew Crew, string Words, int Scene)[] Briefing =
    [
        ("The relays are dark", Crew.Engineer, "Hiraya can transmit again. The outposts are still dark, and the crater bridge is down.", 0),
        ("The damaged routes", Crew.Sinag, "I’ve marked three receivers. The last one slides along a rail on the upper terrace.", 1),
        ("Prepare the rover", Crew.Engineer, "Take a relay battery and two repair modules. The rover’s launcher can send them across the gaps.", 2),
        ("Find the receivers", Crew.Sinag, "Their emergency lights are on. Park on firm ground before you aim.", 3),
        ("Accept the mission", Crew.Tala, "Get the relays talking and reopen the road. One stop at a time.", 4)
    ];

    private static readonly (string Name, Crew Crew, string Words)[] SignalRestored =
    [
        ("HIRAYA CONTROL", Crew.Engineer, "All three relays are back. The repaired bridge is open for rescue traffic."),
        ("MEDICAL COORDINATOR", Crew.Coordinator, "Hiraya, do you read us? Two field crews and the ridge clinic need supplies."),
        ("TALA", Crew.Tala, "We hear you. Help is coming.")
    ];

    private void WriteChapter()
    {
        if (!store.SaveChapter(chapter)) saveProblem = true;
    }

    private void OpeningBriefing(bool replay)
    {
        replayBriefing = replay;
        beat = 0;
        Enter(Screen.ChapterIntro);
    }

    private void FinishBriefing()
    {
        if (replayBriefing)
        {
            Enter(Screen.Map);
            return;
        }
        PrepareMission(0, resume: false);
    }

    private void BuildBriefing()
    {
        var line = Briefing[beat];
        stage.View = line.Scene switch { 2 => Screen.Rover, 1 or 3 => Screen.Map, _ => Screen.ChapterIntro };
        stage.Beat = line.Scene;
        stage.UseChapterRover = line.Scene == 2;
        Ui.SceneTitle(page, "CHAPTER 1  /  RESTORE THE SIGNAL", line.Title, 433);
        if (line.Scene is 0 or 4)
            PlaceRelayNetwork(false, page, 663, 175, 491, 237);
        if (line.Scene == 1)
            AddMissionSurvey(false);
        if (line.Scene == 3)
            AddMissionSurvey(true);
        if (line.Scene == 4)
        {
            var goal = Ui.Deck(page, 660, 399, 520, 70, Ui.Mint);
            Ui.Text(goal, "Restore the relays and reopen the crossing.", 17, 11, 488, 49, 22);
        }
        Dialogue(line.Crew, line.Words, beat == Briefing.Length - 1 ? "Accept mission" : "Continue", () =>
        {
            if (beat == Briefing.Length - 1) FinishBriefing();
            else NextBeat(Screen.ChapterIntro);
        }, "Skip briefing", FinishBriefing);
    }

    private void AddMissionSurvey(bool receivers)
    {
        for (int i = 0; i < 3; i++)
        {
            var mission = RelayMission.All[i];
            float x = 58 + i * 401;
            var card = Ui.Deck(page, x, 173, 360, 313, Ui.Mint);
            Ui.Text(card, mission.Outpost.ToUpperInvariant(), 18, 12, 325, 31, 17, Ui.Mint);
            Ui.Text(card, receivers ? "Emergency locator online" : mission.Title, 18, 232, 324, 60, 18, Ui.Ivory, true);
            Ui.Place(card, new RelaySurvey { Level = i, ReceiverOnly = receivers, MouseFilter = MouseFilterEnum.Ignore },
                18, 58, 324, 160);
        }
    }

    private void OpenMission(int level, bool resume = false, bool showControls = true)
    {
        if (!chapter.Unlocked(level)) return;
        if (level == 0 && !chapter.IntroSeen) { OpeningBriefing(false); return; }
        if (level == 3 && !chapter.MedicalIntroSeen)
        {
            medicalBriefingResume = resume;
            beat = 0;
            Enter(Screen.MedicalBriefing);
            return;
        }
        PrepareMission(level, resume, showControls);
    }

    private void PrepareMission(int level, bool resume, bool showControls = true)
    {
        if (showControls && !resume && level is 0 or 3)
            ShowControlsGuide(level == 0 ? ControlsSection.Relay : ControlsSection.Medical,
                $"Start Level {level + 1}", Start, beforePlay: true);
        else Start();

        void Start()
        {
            missionIndex = level;
            if (level == 0) chapter = chapter with { IntroSeen = true };
            if (level == 3) chapter = chapter with { MedicalIntroSeen = true };
            if (!resume || chapter.Active?.MissionId != RelayMission.All[level].Id)
                chapter = chapter with { Active = new MissionResume(RelayMission.All[level].Id, DriveSavePoint.Start) };
            WriteChapter();
            Enter(Screen.ChapterMission);
        }
    }

    private void SelectMapMission(int level, bool resume)
    {
        if (chapter.Active is { } active && active.MissionId != RelayMission.All[level].Id &&
            (active.Point != DriveSavePoint.Start || active.CargoLoaded || active.CheckpointRetries > 0))
        {
            string current = RelayMission.All[RelayMission.Find(active.MissionId)].Title;
            var dialog = OpenModal(600, 219);
            Ui.Text(dialog, "Switch missions?", 23, 19, 548, 45, 28);
            Ui.Text(dialog, $"Starting this mission replaces your checkpoint in {current}.",
                23, 71, 548, 75, 19, Ui.Lavender, true);
            Ui.Button(dialog, "Switch mission", 23, 156, 270, 42, () => OpenMission(level, resume));
            Ui.Button(dialog, "Keep checkpoint", 307, 156, 270, 42, CloseModal, true).GrabFocus();
            return;
        }
        OpenMission(level, resume);
    }

    private void BuildCampaignMap()
    {
        Ui.SceneTitle(page, "HIRAYA  /  CAMPAIGN", "Chapter Map", 410);
        Button? primary = null;
        for (int group = 0; group < 2; group++)
        {
            int completed = Enumerable.Range(group * 3, 3).Count(i => chapter.Record(i) != null);
            var board = Ui.Deck(page, 30 + 620 * group, 149, 600, 424, group == 0 ? Ui.Mint : Ui.Orange);
            Ui.Text(board, $"CHAPTER {group + 1}  ·  {completed}/3 MISSIONS COMPLETE", 23, 16, 550, 24, 15, Ui.Lavender);
            Ui.Text(board, group == 0 ? "Restore the Signal" : "Hiraya Together", 23, 43, 550, 43, 31);
            for (int row = 0; row < 3; row++)
            {
                int index = group * 3 + row;
                var mission = RelayMission.All[index];
                var result = chapter.Record(index);
                int y = 101 + 101 * row;
                Ui.Rule(board, 23, y, 553, 1, Ui.Line);
                Ui.Text(board, $"{index + 1}  ·  {mission.Title}", 23, y + 12, 337, 31, 21);
                Ui.Text(board, mission.Outpost, 23, y + 49, 320, 25, 16, result != null ? Ui.Mint : Ui.Lavender);
                if (result != null)
                {
                    Ui.Place(board, new MissionStarsView { Earned = result.StarRating, MouseFilter = MouseFilterEnum.Ignore },
                        396, y + 65, 77, 21);
                    Ui.Text(board, $"Best {result.StarRating}/3", 484, y + 64, 90, 24, 14, MissionStarsView.Gold);
                }
                bool resume = chapter.Active?.MissionId == mission.Id;
                var button = Ui.Button(board, !chapter.Unlocked(index) ? "Locked" : resume ? "Resume" : result == null ? "Start mission" : "Replay",
                    396, y + 15, 180, 43, () => SelectMapMission(index, resume), resume || result == null, 17);
                button.Disabled = !chapter.Unlocked(index);
                if (!button.Disabled && (primary == null || resume || result == null && chapter.Active == null)) primary = button;
            }
        }
        Ui.Button(page, "Replay briefing", 30, 625, 211, 48, () => OpeningBriefing(true));
        Ui.Button(page, "Back to prologue", 255, 625, 211, 48, () => Enter(Screen.Complete));
        if (chapter.Finished)
            Ui.Button(page, "Replay ending", 1039, 625, 211, 48, StartCampaignEnding);
        primary?.GrabFocus();
    }

    private void PlaceRelayNetwork(bool useProgress, Control parent, int x, int y, int width, int height)
    {
        var panel = Ui.Deck(parent, x, y, width, height, Ui.Mint);
        Ui.Text(panel, "HIRAYA RELAY NETWORK", 18, 9, width - 36, 27, 14, Ui.Lavender);
        int half = width / 3;
        var network = new RelayNetwork { MouseFilter = MouseFilterEnum.Ignore,
            Online = Enumerable.Range(0, 3).Select(i => useProgress && chapter.Record(i) != null).ToArray() };
        Ui.Place(panel, network, 0, 39, width, height - 72);
        for (int i = 0; i < 3; i++)
        {
            var label = Ui.Text(panel, $"Outpost {(char)('A' + i)} · {(network.Online[i] ? "Online" : "Offline")}",
                i * half + 2, height - 35, half, 25, 15, network.Online[i] ? Ui.Mint : Ui.Lavender);
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
    }

    private void BuildRelayResults()
    {
        var mission = RelayMission.All[missionIndex];
        var result = lastRelayResult!;
        stage.View = missionIndex >= 3 ? Screen.MedicalBriefing : Screen.Rover;
        stage.UseChapterRover = true;
        string title = missionIndex switch
        {
            0 => "Relay A online",
            1 => "Crossing reopened",
            2 => "Relay C online",
            3 => "Field crews supplied",
            4 => "Clinic supplied",
            _ => "Home beacon lit"
        };
        Ui.SceneTitle(page, mission.Outpost.ToUpperInvariant(), title, 425);
        string message = missionIndex switch
        {
            0 => "Outpost A’s beacon is back. We can hear the bridge crew now.",
            1 => "The module brought the bridge controls back online. The span is open.",
            2 => "The last relay is answering. The rescue crews have a clear route.",
            3 => "The power cell opened the service gate, and both crews have their crates. The clinic is next.",
            4 => "The capsule made it under the canopy. The clinic has everything it needs.",
            _ => "We have your cell. The beacon is up and the road home is lit."
        };
        if (beat == 0)
        {
            Dialogue(stage.StoryContact, message, "Continue",
                () => NextBeat(Screen.ChapterResults));
            return;
        }

        stage.View = Screen.Map;
        var rating = CurrentMissionRating();
        var deck = Ui.Deck(page, 30, 189, 1220, 501, Ui.Mint);
        Ui.Place(deck, new MissionStarsView { Earned = rating.Stars, MouseFilter = MouseFilterEnum.Ignore },
            24, 14, 164, 50);
        Ui.Text(deck, $"{rating.Stars} / 3 stars", 207, 14, 242, 50, 31, MissionStarsView.Gold);
        string count = $"{result.Shots} {(result.Shots == 1 ? "shot" : "shots")} used";
        Ui.Text(deck, count, 485, 18, 315, 42, 22);
        Ui.Text(deck, $"Best rating  {chapter.Record(missionIndex)!.StarRating}/3 stars", 852, 19, 340, 42, 19);

        string fastGoal = MissionRun.QuickDeliveryLimit(missionIndex) == 1 ? "1 shot" : "2 shots max";
        Ui.Text(deck, mission.Medical ? "Supplies delivered" : missionIndex == 5 ? "Both beacon docks powered" : "Cargo delivered",
            25, 69, 320, 26, 17, Ui.Mint);
        string bonus = mission.Medical ? (rating.Efficient ? "Clean-run star earned" : "Clean run · No retries or refill · 2 shots max") :
            rating.Efficient ? "Quick-delivery star earned" : $"Quick delivery · {fastGoal} with no refill";
        Ui.Text(deck, bonus,
            390, 69, 450, 26, 17, rating.Efficient ? Ui.Mint : Ui.Lavender);
        Ui.Text(deck, $"Survey chips  {missionRun.PickupCount}/{MissionRun.RewardsPerRoute}",
            852, 69, 330, 26, 17, rating.Surveyed ? Ui.Mint : Ui.Lavender);
        Ui.Rule(deck, 24, 109, 1170, 1, Ui.Line);

        Ui.Text(deck, "ROVER MEASUREMENTS", 24, 126, 320, 28, 15, Ui.Mint);
        ReportMetric(deck, "Peak horizontal speed", $"{missionRun.PeakSpeed:0.00} m/s", 24, 164, 326);
        ReportMetric(deck, "Peak |horizontal accel.|", $"{missionRun.PeakAcceleration:0.00} m/s²", 24, 202, 326);
        ReportMetric(deck, "Peak braking", $"{missionRun.PeakBraking:0.00} m/s²", 24, 240, 326);
        ReportMetric(deck, "Time in drive mode", $"{missionRun.DriveSeconds:0.00} s", 24, 278, 326);
        Ui.Rule(deck, 370, 139, 1, 202, Ui.Line);

        if (medicalRoute != null)
        {
            Ui.Text(deck, "HANDOFF LOG", 390, 126, 355, 28, 15, Ui.Mint);
            for (int i = 0; i < medicalRoute.Stops.Count; i++)
                ReportMetric(deck, medicalRoute.Stops[i].Name, "Received", 390, 164 + i * 38, 355);
            ReportMetric(deck, "Crate mass delivered", $"{medicalRoute.CrateMass * medicalHandoffs:0} kg", 390, 240, 355);
            ReportMetric(deck, "Checkpoint retries", $"{driveRetries}", 390, 278, 355);
            Ui.Rule(deck, 765, 139, 1, 202, Ui.Line);
            var shot = chapterDelivery.LastShot!;
            Ui.Text(deck, relayCourse.OpensServiceGate ? "POWER CELL FLIGHT" : "CAPSULE FLIGHT",
                787, 126, 400, 28, 15, Ui.Mint);
            ReportMetric(deck, "Launch speed and angle", $"{shot.Speed:0.00} m/s · {shot.Angle:0.0}°", 787, 164, 400);
            ReportMetric(deck, "Flight time and range", $"{shot.Elapsed:0.00} s · {shot.Range:0.00} m", 787, 202, 400);
            Ui.Place(deck, new CapsuleTrace { Shot = shot, MouseFilter = MouseFilterEnum.Ignore },
                788, 246, 400, 95);
        }
        else BuildFlightReport(deck, chapterDelivery.LastShot!, missionIndex == 5);

        Ui.Rule(deck, 24, 352, 1170, 1, Ui.Line);
        Ui.Text(deck, BadgeSummary(result.Badges), 24, 365, 1170, 31, 16, Ui.Mint);
        if (medicalRoute == null)
            Ui.Text(deck, $"Checkpoint retries {driveRetries}  ·  Delivery attempt restarts {chapterDelivery.AttemptRestarts}",
                24, 432, 580, 47, 15, Ui.Lavender);
        else
            Ui.Text(deck, missionIndex == 3 ? "The cell cleared the gate and landed in its receiver. Loose dust increased braking distance on the way to Survey Crew." :
                "Trim torque changed the rover’s pitch. The capsule’s launch angle set how high it travelled beneath the canopy.",
                24, 427, 595, 46, 16, Ui.Lavender, true);
        string next = missionIndex switch { 2 => "Signal restored", 5 => "Finish story", _ => "Next mission" };
        Ui.Button(deck, next, 1000, 430, 195, 46, () =>
        {
            if (missionIndex == 2) { beat = 0; Enter(Screen.ChapterEnding); }
            else if (missionIndex == 5) StartCampaignEnding();
            else OpenMission(missionIndex + 1);
        }, true).GrabFocus();
        Ui.Button(deck, "Chapter Map", 819, 430, 171, 46, () =>
        {
            if (missionIndex == 2) { beat = 0; Enter(Screen.ChapterEnding); }
            else Enter(Screen.Map);
        });
        Ui.Button(deck, "Replay mission", 630, 430, 179, 46, () => OpenMission(missionIndex));
    }

    private static void BuildFlightReport(Control deck, RelayShot shot, bool upperDock)
    {
        Ui.Text(deck, upperDock ? "UPPER DOCK SHOT" : "SUCCESSFUL DELIVERY", 390, 126, 355, 28, 15, Ui.Mint);
        ReportMetric(deck, "Launch speed and angle", $"{shot.Speed:0.00} m/s · {shot.Angle:0.0}°", 390, 159, 355);
        ReportMetric(deck, "Initial velocity (x, y)", $"({shot.InitialVelocity.X:0.00}, {shot.InitialVelocity.Y:0.00}) m/s", 390, 195, 355);
        ReportMetric(deck, "Vertical acceleration", $"−{RelayDelivery.Gravity:0.00} m/s²", 390, 231, 355);
        ReportMetric(deck, "Speed on receipt", $"{shot.ImpactSpeed.GetValueOrDefault():0.00} m/s", 390, 267, 355);
        ReportMetric(deck, "Time in flight", $"{shot.Elapsed:0.00} s", 390, 303, 355);
        Ui.Rule(deck, 765, 139, 1, 202, Ui.Line);

        Ui.Text(deck, "FLIGHT PATH", 787, 126, 400, 28, 15, Ui.Mint);
        Ui.Place(deck, new CapsuleTrace { Shot = shot, MouseFilter = MouseFilterEnum.Ignore }, 788, 162, 400, 140);
        Ui.Text(deck, $"Range {shot.Range:0.00} m   ·   Peak +{shot.ApexAboveMuzzle:0.00} m above muzzle",
            787, 307, 410, 31, 15, Ui.Lavender);

    }

    private static void ReportMetric(Control deck, string label, string value, int x, int y, int width)
    {
        Ui.Text(deck, label, x, y, width / 2, 27, 15, Ui.Lavender);
        var number = Ui.Text(deck, value, x + width / 2, y, width - width / 2, 27, 17);
        number.HorizontalAlignment = HorizontalAlignment.Right;
    }

    private static string BadgeSummary(DrivingBadges badges)
    {
        var names = new List<string>();
        if (badges.HasFlag(DrivingBadges.NoRetries)) names.Add("No checkpoint retries");
        if (badges.HasFlag(DrivingBadges.ControlledLanding)) names.Add("Controlled landing");
        if (badges.HasFlag(DrivingBadges.CleanArrival)) names.Add("Clean arrival");
        return names.Count == 0 ? "Driving badges: none this run" : string.Join("  ·  ", names);
    }

    private void BuildChapterEnding()
    {
        Ui.SceneTitle(page, "CHAPTER 1 COMPLETE", "Signal restored", 449);
        PlaceRelayNetwork(true, page, 687, 180, 497, 240);
        if (beat < SignalRestored.Length)
        {
            var line = SignalRestored[beat];
            Dialogue(line.Crew, line.Words, "Continue", () => NextBeat(Screen.ChapterEnding), speakerName: line.Name);
            return;
        }
        var deck = Ui.Deck(page, 30, 573, 1220, 117, Ui.Mint);
        Ui.Text(deck, "The rescue route is open.", 21, 13, 510, 39, 26);
        Ui.Text(deck, "Chapter 2  ·  Hiraya Together", 21, 63, 515, 30, 17, Ui.Lavender);
        Ui.Button(deck, "Chapter Map", 765, 33, 203, 49, () => Enter(Screen.Map));
        Ui.Button(deck, "Emergency Supplies", 981, 33, 217, 49,
            () => OpenMission(3, chapter.Active?.MissionId == RelayMission.All[3].Id), true).GrabFocus();
    }
}

internal partial class RelayNetwork : Control
{
    internal bool[] Online { get; init; } = new bool[3];
    public override void _Draw()
    {
        float y = Size.Y * .61f;
        Vector2 NodeAt(int i) => new(Size.X * (i * 2 + 1) / 6, y);
        for (int i = 0; i < 2; i++)
        {
            Color color = Online[i] && Online[i + 1] ? Ui.Mint : Ui.Line;
            DrawLine(NodeAt(i) + new Vector2(26, 0), NodeAt(i + 1) - new Vector2(26, 0), color, 2);
        }
        for (int i = 0; i < 3; i++)
        {
            Vector2 node = NodeAt(i);
            Color color = Online[i] ? Ui.Mint : Ui.Lavender;
            DrawLine(node + new Vector2(-21, 19), node + new Vector2(0, -29), color, 3);
            DrawLine(node + new Vector2(21, 19), node + new Vector2(0, -29), color, 3);
            DrawLine(node + new Vector2(-16, 8), node + new Vector2(13, -3), color, 2);
            DrawLine(node + new Vector2(16, 8), node + new Vector2(-13, -3), color, 2);
            DrawLine(node + new Vector2(-25, 20), node + new Vector2(25, 20), color, 2);
            if (Online[i]) DrawCircle(node + new Vector2(0, -35), 4, Ui.Mint);
            else
            {
                DrawLine(node + new Vector2(-5, -40), node + new Vector2(5, -30), Ui.Orange, 2);
                DrawLine(node + new Vector2(5, -40), node + new Vector2(-5, -30), Ui.Orange, 2);
            }
        }
    }
}
