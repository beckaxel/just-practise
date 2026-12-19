using JustPractise.Audio.Tones;

namespace JustPractise.Audio.Tests.Tones;

public sealed class KeyVoiceTests
{
    private const int SampleRate = 48000;
    private static readonly float[] Ones = [.. Enumerable.Repeat(1f, SampleRate * 2)];

    private static float[] Render(KeyVoice voice, double seconds)
    {
        var buffer = new float[(int)(seconds * SampleRate) * 2];
        voice.Render(buffer, 2);
        return buffer;
    }

    [Fact]
    public void SoundsWhileTheKeyIsHeldAndFadesAfterwards()
    {
        var voice = new KeyVoice(SampleRate);
        voice.Press(60, 127, Ones, 1);

        Assert.Equal(ToneSound.Amplitude, Render(voice, 0.5)[^1], 4);

        voice.ReleaseKey(61);
        Assert.Equal(ToneSound.Amplitude, Render(voice, 0.1)[^1], 4);

        voice.ReleaseKey(60);
        Assert.InRange(Render(voice, KeyVoice.Release.TotalSeconds / 2)[^1], 0.19f, 0.21f);
        _ = Render(voice, KeyVoice.Release.TotalSeconds);
        Assert.All(Render(voice, 0.01), sample => Assert.Equal(0, sample));
    }

    [Fact]
    public void AHeldKeyFadesOutAtTheEndOfTheRecording()
    {
        var voice = new KeyVoice(SampleRate);
        voice.Press(60, 127, Ones, 1);

        var samples = Render(voice, 2.1);

        Assert.Equal(0, samples[^1]);
        Assert.True(samples.Zip(samples.Skip(2), (a, b) => Math.Abs(a - b)).Max() < 0.01f); // nichts knackt
    }

    [Fact]
    public void AStrongerTouchIsLouder()
    {
        Assert.Equal(1, KeyVoice.VelocityGain(127));
        Assert.InRange(KeyVoice.VelocityGain(64), 0.3f, 0.4f);
        Assert.True(KeyVoice.VelocityGain(1) > 0);
    }

    [Fact]
    public void PlaysWithoutAllocatingEvenWithMoreKeysThanVoices()
    {
        var voice = new KeyVoice(SampleRate);
        var buffer = new float[960];
        voice.Press(0, 100, Ones, 1);
        voice.Render(buffer, 2);

        // Wie in BeatClockTests: Ein echtes Leck legt in jedem Durchgang Speicher an, die Laufzeitumgebung (z. B. beim
        // Nachkompilieren) nur ab und zu. Mindestens ein Durchgang muss also ganz ohne Allokation laufen.
        var allocated = new List<long>();
        for (var attempt = 0; attempt < 5 && (allocated.Count == 0 || allocated[^1] != 0); attempt++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var key = 0; key < 40; key++)
            {
                voice.Press(key, 100, Ones, 1.1);
                voice.Render(buffer, 2);
            }

            voice.ReleaseAll();
            allocated.Add(GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, allocated[^1]);
    }
}
