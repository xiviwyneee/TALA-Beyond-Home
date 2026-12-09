using System.Text.Json;

namespace TalaRover;

internal enum Checkpoint { Earth = 1, Lunar, Complete }
internal sealed record Progress(int Version, Checkpoint Checkpoint, bool StoryViewed, bool StorySkipped)
{
    public bool ModuleDelivered => Checkpoint == Checkpoint.Complete;
    public bool ChapterOneAvailable => ModuleDelivered;
    public static Progress New(bool skipped) => new(1, Checkpoint.Earth, !skipped, skipped);
    public Progress At(Checkpoint checkpoint) => this with { Checkpoint = checkpoint };
}

internal sealed record Settings(float Music = .48f, float Effects = .68f, bool Fullscreen = false,
    bool ReducedShake = false, bool ReducedMotion = false);

internal sealed class ProfileStore(string directory)
{
    private sealed record SettingsFile(int Version, Settings Value);
    public Progress? LoadProgress()
    {
        var save = Read<Progress>("progress.json");
        return save is { Version: 1 } && Enum.IsDefined(save.Checkpoint) &&
            save.StoryViewed != save.StorySkipped ? save : null;
    }

    public Settings LoadSettings()
    {
        var file = Read<SettingsFile>("settings.json");
        return file is { Version: 1, Value: not null } &&
            file.Value.Music is >= 0 and <= 1 && file.Value.Effects is >= 0 and <= 1 ? file.Value : new();
    }

    public bool SaveProgress(Progress save) => Write("progress.json", save);
    public bool SaveSettings(Settings settings) => Write("settings.json", new SettingsFile(1, settings));
    public ChapterProgress LoadChapter() =>
        Read<ChapterProgress>("chapter-one.json") is { } chapter && chapter.IsValid() ? chapter : ChapterProgress.New;
    public bool SaveChapter(ChapterProgress chapter) => chapter.IsValid() && Write("chapter-one.json", chapter);

    private T? Read<T>(string filename) where T : class
    {
        try
        {
            using var stream = new FileStream(Path.Combine(directory, filename), FileMode.Open,
                System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return JsonSerializer.Deserialize<T>(stream);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private bool Write<T>(string filename, T value)
    {
        string path = Path.Combine(directory, filename);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(directory);
            using (var stream = new FileStream(temp, FileMode.CreateNew, System.IO.FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, value);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }
}
