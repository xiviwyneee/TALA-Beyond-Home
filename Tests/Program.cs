using TalaRover;

const double Dt = 1.0 / 120;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
bool Near(double a, double b) => Math.Abs(a - b) < 1e-7;
var flight = new FlightLesson();
for (int i = 0; i < 120; i++) flight.Step(Dt, false);
Check(flight.Height == 0 && flight.Vertical == 0, "launchpad support");
for (int i = 0; i < 120; i++) flight.Step(Dt, true);
Check(Near(flight.Vertical, 4.19) && Near(flight.Height, 2.095), "Earth powered acceleration");
for (int i = 0; i < 1200 && !flight.ReleasePrompt; i++) flight.Step(Dt, true);
Check(flight.ReleasePrompt && flight.Height >= FlightLesson.PromptHeight &&
    flight.Height < FlightLesson.PromptHeight + 1 && flight.Engine, "the higher release prompt does not cut thrust");
var crossing = flight.Height;
flight.Step(Dt, true);
Check(flight.Height > crossing && flight.Engine, "continued held thrust");
double y = flight.Height, v = flight.Vertical;
flight.Step(Dt, false);
Check(flight.Height > y && Near(flight.Vertical, v - 9.81 * Dt) && !flight.Engine, "coast preserves motion");
for (int i = 0; i < 90; i++) flight.Step(Dt, false);
flight.Step(Dt, true);
Check(flight.CoastSeconds == 0, "refiring resets continuous coast");
for (int i = 0; i < 241; i++) flight.Step(Dt, false);
Check(flight.Phase == FlightPhase.Transfer && flight.Height > FlightLesson.PromptHeight + 50 && flight.Vertical > 0,
    "continuous coast reaches transfer while the rocket is still climbing");
flight.ResetEarth();
for (int i = 0; i < 2000 && flight.IsFlying; i++) flight.Step(Dt, true);
Check(flight.Phase == FlightPhase.Failed && flight.Outcome == LandingOutcome.OutOfBounds &&
    flight.Height > FlightLesson.EarthCeiling, "holding thrust past the Earth flight boundary prompts a retry");
flight.ResetEarth();
for (int i = 0; i < 120; i++) flight.Step(Dt, true);
for (int i = 0; i < 300; i++) flight.Step(Dt, false);
Check(flight.Phase == FlightPhase.Pad && !flight.ReleasePrompt, "early release allows another launch");
flight.StartLanding();
Check(flight.Height == 40 && flight.Vertical == -3 && flight.X == 4 && flight.Horizontal == 0, "lunar checkpoint");
flight.Step(Dt, false);
Check(Near(flight.Vertical, -3 - 1.62 * Dt) && flight.Horizontal < 0, "lunar gravity and bounded alignment");
while (flight.IsFlying) flight.Step(Dt, false);
Check(flight.Outcome == LandingOutcome.Hard && Near(flight.TouchVertical, -Math.Sqrt(9 + 2 * 1.62 * 40)), "hard contact uses pre-contact velocity");
flight.StartLanding();
while (flight.IsFlying) flight.Step(Dt, flight.Vertical < -3.8);
Check(flight.Outcome == LandingOutcome.Safe && flight.Vertical == 0 && flight.TouchVertical < 0, "braked touchdown and secured vehicle");
Check(FlightLesson.Judge(23, -2, 0) == LandingOutcome.OffPad &&
    FlightLesson.Judge(0, -2, 3.01) == LandingOutcome.Drift &&
    FlightLesson.Judge(22, -5, 3) == LandingOutcome.Safe, "pad and speed limits");
double braking = 9 / (2 * (4 - 1.62));
Check(braking > 1.8 && braking < 1.9, "lunar initial braking distance");
RoverDriveChecks.Run();
RelayDeliveryChecks.Run(Check);
FinalDeliveryChecks.Run(Check);
FinaleDriveChecks.Run(Check);
MissionRunChecks.Run(Check);
Check(CargoPull.TryRead(-60, 45, out var pullAngle, out var pullSpeed) &&
    Near(pullAngle, Math.Atan2(45, 60) * 180 / Math.PI) && pullSpeed is > 6 and < 9,
    "pulling back and down sets the opposite launch direction and proportional speed");
Check(!CargoPull.TryRead(-2, 3, out _, out _) && !CargoPull.TryRead(50, 30, out _, out _) &&
    !CargoPull.TryRead(-70, -10, out _, out _), "a tap, forward pull, or upward pull cannot spend a capsule");
Check(CargoPull.TryRead(-160, 120, out _, out var cappedSpeed) && Near(cappedSpeed, RelayDelivery.MaxSpeed),
    "long pulls reach a visible power limit");
Check(Enumerable.Range(0, 3).All(level => DriveCourse.For(level).HeightAt(-4) == DriveCourse.For(level).HeightAt(0)
    && DriveCourse.For(level).HeightAt(-4) != null), "rover departure grounds continue behind the loading point");

var root = Path.Combine(Path.GetTempPath(), "tala-check-" + Guid.NewGuid());
try
{
    var store = new ProfileStore(root);
    Check(store.LoadProgress() is null, "missing save");
    Check(store.SaveProgress(Progress.New(false)) && store.LoadProgress() is { Checkpoint: Checkpoint.Earth }, "Earth save round trip");
    Check(store.SaveProgress(Progress.New(true).At(Checkpoint.Lunar)) && store.LoadProgress() is { StorySkipped: true, Checkpoint: Checkpoint.Lunar }, "lunar save round trip");
    var complete = Progress.New(false).At(Checkpoint.Complete);
    Check(store.SaveProgress(complete) && store.LoadProgress() is { ChapterOneAvailable: true, ModuleDelivered: true }, "completed save and chapter flag");
    Check(store.SaveSettings(new Settings(.2f, .4f, true, true, true)) && store.LoadSettings() == new Settings(.2f, .4f, true, true, true), "settings round trip");
    File.WriteAllText(Path.Combine(root, "progress.json"), "{broken");
    Check(store.LoadProgress() is null, "corrupt save rejected");
    var chapter = ChapterProgress.New;
    Check(chapter.Unlocked(0) && !chapter.Unlocked(1), "Chapter 1 unlocks in order");
    chapter = chapter.Complete(0, new RelayResult(3, 1, DrivingBadges.CleanArrival));
    chapter = chapter.Complete(0, new RelayResult(1, 5, DrivingBadges.NoRetries));
    Check(chapter.A is { Stars: 3, Shots: 1, Badges: DrivingBadges.CleanArrival | DrivingBadges.NoRetries } &&
        chapter.Unlocked(1) && !chapter.Unlocked(2), "Replay preserves best score and earned badges");
    var attempted = ChapterProgress.New.Complete(0, new RelayResult(2, 2, DrivingBadges.None));
    attempted = attempted.Complete(0, new RelayResult(3, 1, DrivingBadges.None, 1));
    var introduced = ChapterProgress.New.Complete(0, new RelayResult(3, 1, DrivingBadges.None, 1));
    Check(attempted.A is { Stars: 2, AttemptRestarts: 0 } && introduced.Unlocked(1) &&
        introduced.A is { AttemptRestarts: 1 }, "refilled attempts are recorded without replacing a clean mission best");
    chapter = chapter with { IntroSeen = true, Active = new MissionResume("across-the-crater", DriveSavePoint.AfterGap) };
    Check(store.SaveChapter(chapter) && store.LoadChapter() == chapter, "Versioned chapter and driving checkpoint round trip");
    var legacyFinish = chapter.Complete(1, new RelayResult(3, 1, DrivingBadges.None))
        .Complete(2, new RelayResult(2, 2, DrivingBadges.None));
    Check(store.SaveChapter(legacyFinish) && store.LoadChapter() is { SignalRestored: true, Finished: false } migrated &&
        migrated.Unlocked(3) && !migrated.Unlocked(4), "Completing the original three missions unlocks Level 4 without marking the campaign finished");
    var handoff = legacyFinish with
    {
        MedicalIntroSeen = true,
        Active = new MissionResume("emergency-supplies", DriveSavePoint.Handoff, CargoLoaded: true, Handoffs: 1)
    };
    Check(store.SaveChapter(handoff) && store.LoadChapter() == handoff &&
        !(handoff with { Active = handoff.Active! with { Handoffs = 2 } }).IsValid() &&
        !(handoff with { Active = handoff.Active! with { CargoLoaded = false } }).IsValid(),
        "Medical handoff checkpoint round trips and rejects invalid cargo counts");
    var medicalLaunch = handoff with
    {
        Active = handoff.Active! with
        {
            Point = DriveSavePoint.Delivery, ParkedX = 60, Handoffs = 2,
            Delivery = new RelayDeliverySnapshot(1, 0, false, false, true)
        }
    };
    Check(store.SaveChapter(medicalLaunch) && store.LoadChapter() == medicalLaunch &&
        (medicalLaunch with { Active = medicalLaunch.Active! with { Handoffs = 1, ParkedX = 27.5 } }).IsValid() &&
        !(medicalLaunch with { Active = medicalLaunch.Active! with { Handoffs = 0 } }).IsValid(),
        "Level 4 can launch after Field Aid and accepts the previous version's parked saves");
    var campaign = handoff.Complete(3, new RelayResult(3, 2, DrivingBadges.None))
        .Complete(4, new RelayResult(3, 1, DrivingBadges.None))
        .Complete(5, new RelayResult(3, 1, DrivingBadges.None));
    Check(store.SaveChapter(campaign) && store.LoadChapter() is { Finished: true, Active: null } done &&
        Enumerable.Range(0, 6).All(done.Unlocked), "Six missions and a completed campaign persist together");
    Check(store.LoadProgress() is null, "Chapter save leaves the independent prologue profile alone");
}
finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
