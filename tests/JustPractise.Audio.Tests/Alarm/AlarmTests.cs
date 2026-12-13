using JustPractise.Audio.Alarm;
using JustPractise.Core.Timer;

namespace JustPractise.Audio.Tests.Alarm;

public sealed class AlarmTests
{
    private const int SampleRate = 48000;

    [Theory]
    [InlineData(TimerSound.AlarmClock)]
    [InlineData(TimerSound.Gong)]
    [InlineData(TimerSound.Bell)]
    public void EverySoundHasTheSamePeakAndFadesOut(TimerSound sound)
    {
        var samples = AlarmSound.Create(SampleRate, sound);

        Assert.Equal(AlarmSound.Amplitude, samples.Max(Math.Abs), 4);
        Assert.Equal(0, samples[^1], 4);
        Assert.InRange((double)samples.Length / SampleRate, 2, 8);
        Assert.True(Rms(samples, 0.1, 0.6) > 0.03, "der Anfang ist zu hören");
        Assert.True(Rms(samples, ((double)samples.Length / SampleRate) - 0.3, 0.3) < Rms(samples, 0.1, 0.6) / 4, "am Ende ist er verklungen");
    }

    [Fact]
    public void VoiceFadesOutInsteadOfBreakingOff()
    {
        var voice = new AlarmVoice(SampleRate);
        var samples = new float[SampleRate];
        Array.Fill(samples, 0.5f);
        voice.Play(samples);
        Assert.Equal(0.5f, Render(voice)[^1], 4);

        voice.Play(null);
        var fading = Render(voice);
        Assert.InRange(fading[^1], 0.3f, 0.49f);
        for (var block = 0; block < 10; block++)
        {
            fading = Render(voice);
        }

        Assert.False(voice.IsPlaying);
        Assert.All(fading, sample => Assert.Equal(0, sample));
    }

    [Fact]
    public void VolumeChangesWhilePlaying()
    {
        var voice = new AlarmVoice(SampleRate);
        var samples = new float[SampleRate];
        Array.Fill(samples, 0.5f);
        voice.Play(samples);
        voice.SetVolume(-6.0206);
        Render(voice);
        Assert.Equal(0.25f, Render(voice)[^1], 3);
    }

    private static float[] Render(AlarmVoice voice)
    {
        var buffer = new float[480 * 2];
        voice.Render(buffer, 2);
        return buffer;
    }

    private static double Rms(float[] samples, double from, double seconds)
    {
        var part = samples.AsSpan((int)(from * SampleRate), (int)(seconds * SampleRate)).ToArray();
        return Math.Sqrt(part.Average(sample => (double)sample * sample));
    }
}
