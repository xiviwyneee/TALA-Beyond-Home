using Godot;

namespace TalaRover;

internal partial class MissionAudio : Node
{
    internal enum TitleCue { Arrival, Navigate, Confirm }

    private readonly AudioStreamPlayer music = new(), cue = new(), motor = new();
    private readonly AudioStreamPlayer titleEffects = new() { Name = "TitleEffects" };
    private bool audible;
    private readonly AudioStreamWav click = Sound(13230, false, (t, envelope) =>
        .15 * envelope * (Math.Sin(t * 530 * Math.Tau) + .40 * Math.Sin(t * 795 * Math.Tau)));
    private readonly AudioStreamWav rumble = Sound(22050, true, (t, _) =>
        .18 * (Math.Sin(t * 52 * Math.Tau) + .3 * Math.Sin(t * 74 * Math.Tau) +
            .20 * Math.Sin(t * 103 * Math.Tau)) * (.86 + .14 * Math.Cos(t * 3 * Math.Tau)));
    private readonly AudioStreamWav lunarTone = Sound(22050, true, (t, _) =>
        .10 * (Math.Sin(t * 84 * Math.Tau) + .22 * Math.Sin(t * 168 * Math.Tau)));

    private readonly AudioStreamWav[] cargoCues =
    [
        Sound(4100, false, (t, e) => .31 * e * Math.Sin(Math.Tau * (155 * t - 460 * t * t))),
        Sound(5400, false, (t, e) => .24 * e * (Math.Sin(Math.Tau * 120 * t) + .2 * Math.Sin(Math.Tau * 241 * t))),
        Sound(9500, false, (t, e) => .18 * e * (Math.Sin(Math.Tau * 480 * t) + .6 * Math.Sin(Math.Tau * 720 * t)))
    ];

    private readonly AudioStreamWav[] titleCues =
    [
        TitleTone("Title arrival", 11900, (t, e) =>
            e * (.20 * Chime(t, 392) + .18 * Chime(t - .14, 587.33))),
        TitleTone("Title navigation", 1764, (t, e) =>
            .11 * e * Math.Sin(Math.Tau * (470 * t - 750 * t * t))),
        TitleTone("Title confirmation", 6290, (t, e) =>
            e * (.20 * Chime(t, 523.25) + .16 * Chime(t - .052, 659.25)))
    ];

    public override void _Ready()
    {
        AddChild(music);
        AddChild(cue);
        AddChild(motor);
        AddChild(titleEffects);
        audible = DisplayServer.GetName() != "headless";
        if (!audible) return;
        cue.Stream = click;
        music.Stream = Sound(22050 * 16, true, (t, _) =>
        {
            int chord = (int)(t / 4);
            int[] fundamentals = [110, 98, 88, 98];
            int hz = fundamentals[chord];
            double phase = t % 4;
            double fade = Math.Pow(Math.Sin(phase * Math.PI / 4), .85);
            return .11 * fade * (Math.Sin(phase * hz * Math.Tau) + .42 * Math.Sin(phase * hz * 1.5 * Math.Tau)
                + .27 * Math.Sin(phase * hz * 2 * Math.Tau));
        });
        music.Play();
    }

    internal void SetVolumes(float musicVolume, float effects)
    {
        music.VolumeDb = Decibels(musicVolume) - 12;
        cue.VolumeDb = Decibels(effects) - 12;
        motor.VolumeDb = Decibels(effects) - 8;
        titleEffects.VolumeDb = Decibels(effects) - 6;
        if (effects == 0) titleEffects.Stop();
    }

    internal void PlayTitleCue(TitleCue sound)
    {
        if (!audible || titleEffects.VolumeDb <= -80) return;
        titleEffects.Stream = titleCues[(int)sound];
        titleEffects.Play();
    }

    internal void PlayCue()
    {
        if (!audible) return;
        cue.Stream = click;
        cue.Play();
    }

    internal void PlayChapterCue(int index)
    {
        if (!audible) return;
        cue.Stream = cargoCues[index];
        cue.Play();
    }

    internal void Engine(bool active, bool moon)
    {
        if (!audible) return;
        if (!active)
        {
            if (motor.Playing) motor.Stop();
            return;
        }
        var stream = moon ? lunarTone : rumble;
        if (motor.Playing && motor.Stream == stream) return;
        motor.Stream = stream;
        motor.Play();
    }

    private static float Decibels(float linear) => linear == 0 ? -80 : Mathf.LinearToDb(linear);

    private static AudioStreamWav TitleTone(string name, int samples, Func<double, double, double> sample)
    {
        var stream = Sound(samples, false, sample);
        stream.ResourceName = name;
        return stream;
    }

    private static double Chime(double time, double pitch)
    {
        if (time < 0) return 0;
        double decay = Math.Min(time / .008, 1) * Math.Exp(-9 * time);
        double phase = Math.Tau * pitch * time;
        return decay * (Math.Sin(phase) + .24 * Math.Sin(phase * 2));
    }

    private static AudioStreamWav Sound(int samples, bool loop, Func<double, double, double> sample)
    {
        const int rate = 22050;
        byte[] data = new byte[samples * 2];
        for (int i = 0; i < samples; i++)
        {
            var value = (short)(short.MaxValue * sample((double)i / rate, Math.Sin(Math.PI * i / samples)));
            data[2 * i] = (byte)value;
            data[2 * i + 1] = (byte)(value >> 8);
        }
        return new AudioStreamWav
        {
            Data = data, MixRate = rate, Format = AudioStreamWav.FormatEnum.Format16Bits,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled, LoopEnd = samples
        };
    }
}
