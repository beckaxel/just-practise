using JustPractise.Audio.Graph;
using JustPractise.Audio.Metronome;
using JustPractise.Audio.Player;
using JustPractise.Audio.Tones;
using JustPractise.Audio.Tuner;
using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Tests.Tones;

public sealed class ToneTests
{
    private const int SampleRate = 48000;

    [Fact]
    public void SoundsAtTheRequestedPitchAndFadesInAndOut()
    {
        var samples = ToneSound.Create(SampleRate, ToneSound.Frequency(57)); // A3, 220 Hz

        Assert.Equal((int)(ToneSound.Length.TotalSeconds * SampleRate), samples.Length);
        Assert.True(samples.Max(Math.Abs) <= ToneSound.Amplitude);
        Assert.Equal(0, samples[0], 3);
        Assert.Equal(0, samples[^1], 3);

        var reading = new PitchDetector(SampleRate, 4096).Detect(samples.AsSpan(4800, 4096));
        Assert.True(reading.HasPitch);
        Assert.Equal(220, reading.Frequency, 0.5);
    }

    [Fact]
    public void FollowsTheConcertPitch()
    {
        Assert.Equal(440, ToneSound.Frequency(69), 6);
        Assert.Equal(442, ToneSound.Frequency(69, 442), 6);
        Assert.Equal(261.6256, ToneSound.Frequency(60), 3);
    }

    [Fact]
    public void PlaysThroughTheGraphOnAllChannelsUntilItEnds()
    {
        var commands = new CommandRing<AudioCommand>(8);
        var click = new ClickVoice(new BeatClock(SampleRate, 120, Meter.FourFour), ClickSound.Create(SampleRate));
        var tone = new ToneVoice();
        var graph = new AudioGraph(2, new PlayerVoice(), click, commands, new CommandRing<RetiredTrack>(4), new AudioStatus(), tone);
        var samples = ToneSound.Create(SampleRate, 440);
        var block = new float[480 * 2];

        commands.TryEnqueue(AudioCommand.TonePlay(samples));
        graph.Render(block);
        graph.Render(block);

        Assert.True(tone.IsPlaying);
        Assert.Equal(samples[480 + 100], block[200]);
        Assert.Equal(block[200], block[201]);

        for (var i = 0; i < (samples.Length / 480) + 1; i++)
        {
            graph.Render(block);
        }

        Assert.False(tone.IsPlaying);
        Assert.All(block, value => Assert.Equal(0, value));
    }
}
