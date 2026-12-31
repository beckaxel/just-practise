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
        Assert.Equal(220, Pitch(samples), 1);
    }

    // Aufgenommen (48, 60, 93), einen Halbton darüber (49, 61) und darunter (59, 92), die Lagen der Intervallübung.
    [Theory]
    [InlineData(48)]
    [InlineData(49)]
    [InlineData(59)]
    [InlineData(60)]
    [InlineData(61)]
    [InlineData(76)]
    [InlineData(92)]
    [InlineData(93)]
    public void EveryPianoToneIsInTune(int midi)
    {
        var frequency = ToneSound.Frequency(midi);

        var cents = 1200 * Math.Log2(Pitch(ToneSound.Create(SampleRate, frequency)) / frequency);

        Assert.InRange(cents, -3, 3);
    }

    [Fact]
    public void ShiftsTheToneToAnotherConcertPitch()
    {
        var frequency = ToneSound.Frequency(69, 442);

        var cents = 1200 * Math.Log2(Pitch(ToneSound.Create(SampleRate, frequency)) / 442);

        Assert.InRange(cents, -3, 3);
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

    [Fact]
    public void ChangesTheVolumeWithoutAJump()
    {
        var tone = new ToneVoice();
        var samples = new float[4800];
        Array.Fill(samples, 0.5f);
        var block = new float[480];
        tone.Play(samples);
        tone.Render(block, 1);

        tone.SetVolume(-20);
        Array.Clear(block);
        tone.Render(block, 1);
        Assert.Equal(0.5f, block[0]);
        Assert.Equal(0.05f, block[^1], 2);

        Array.Clear(block);
        tone.Render(block, 1);
        Assert.All(block, value => Assert.Equal(0.05f, value, 4));
    }

    [Fact]
    public void AToneCanDampThePreviousOnesWithoutAJump()
    {
        var tone = new ToneVoice();
        var ringing = new float[4800];
        Array.Fill(ringing, 0.5f);
        var block = new float[480];
        tone.Play(ringing);
        tone.Render(block, 1);

        tone.Play(new float[4800], dampingFrames: 960);
        Array.Clear(block);
        tone.Render(block, 1);
        Assert.Equal(0.5f, block[0]);
        Assert.Equal(0.25f, block[^1], 2);

        Array.Clear(block);
        tone.Render(block, 1);
        Assert.Equal(0.25f, block[0], 2);
        Assert.Equal(0f, block[^1], 2);

        Array.Clear(block);
        tone.Render(block, 1);
        Assert.All(block, value => Assert.Equal(0f, value));

        // Ohne Dämpfung klingt der vorige daneben weiter, auch auf einer Stimme, die schon gedämpft war.
        for (var i = 0; i < 6; i++)
        {
            tone.Play(ringing);
        }

        Array.Clear(block);
        tone.Render(block, 1);
        Assert.All(block, value => Assert.Equal(3f, value, 4));
    }

    [Fact]
    public void AChordIsNotLouderThanASingleToneMayBe()
    {
        var samples = ToneSound.Create(SampleRate, [ToneSound.Frequency(60), ToneSound.Frequency(64), ToneSound.Frequency(67), ToneSound.Frequency(71)]);

        Assert.True(samples.Max(Math.Abs) <= ToneSound.Amplitude + 1e-6);
        Assert.True(samples.Max(Math.Abs) > ToneSound.Amplitude / 2);
    }

    // Die Tonhöhe nach dem Anschlag, gemessen wie im Stimmgerät.
    private static double Pitch(float[] samples)
    {
        var reading = new PitchDetector(SampleRate, 4096).Detect(samples.AsSpan(SampleRate / 5, 4096));
        Assert.True(reading.HasPitch);
        return reading.Frequency;
    }
}
