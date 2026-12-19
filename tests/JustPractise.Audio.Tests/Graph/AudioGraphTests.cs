using JustPractise.Audio.Graph;
using JustPractise.Audio.Metronome;
using JustPractise.Audio.Player;
using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Tests.Graph;

public sealed class AudioGraphTests
{
    private const int SampleRate = 48000;
    private const int Channels = 2;
    private const int BlockFrames = 480;

    private readonly ClickSound _sound = ClickSound.Create(SampleRate);
    private readonly CommandRing<AudioCommand> _commands = new(64);
    private readonly AudioStatus _status = new();
    private readonly AudioGraph _graph;

    public AudioGraphTests()
    {
        // Alle drei auf 0 dB, damit die Tests die Klänge Sample für Sample vergleichen können.
        var click = new ClickVoice(new BeatClock(SampleRate, 120, Meter.FourFour), _sound);
        click.SetVolume(ClickLevel.Accent, 0);
        click.SetVolume(ClickLevel.Subdivision, 0);
        _graph = new AudioGraph(Channels, new PlayerVoice(), click, _commands, new CommandRing<RetiredTrack>(4), _status);
    }

    /// <summary>Rechnet Blöcke zu 10 ms und liefert den linken Kanal.</summary>
    private float[] Render(int frames)
    {
        var left = new float[frames];
        var block = new float[BlockFrames * Channels];
        for (var done = 0; done < frames; done += BlockFrames)
        {
            _graph.Render(block);
            for (var i = 0; i < BlockFrames && done + i < frames; i++)
            {
                left[done + i] = block[i * Channels];
            }
        }

        return left;
    }

    private void Send(AudioCommand command) => Assert.True(_commands.TryEnqueue(command));

    [Fact]
    public void IsSilentWithoutMetronome()
    {
        Assert.All(Render(SampleRate), sample => Assert.Equal(0f, sample));
        Assert.Equal(SampleRate, _status.RenderedFrames);
    }

    [Fact]
    public void PlaysTheClicksOnTheExactFrames()
    {
        Send(AudioCommand.MetronomeStart());

        var left = Render(SampleRate);

        var accented = _sound.Accented.Span;
        var normal = _sound.Normal.Span;
        Assert.Equal(accented.ToArray(), left.AsSpan(0, accented.Length).ToArray());
        Assert.Equal(normal.ToArray(), left.AsSpan(24000, normal.Length).ToArray());
        Assert.All(left.AsSpan(accented.Length, 24000 - accented.Length).ToArray(), sample => Assert.Equal(0f, sample));
    }

    [Fact]
    public void TheMasterVolumeScalesEverythingWithoutAJump()
    {
        Send(AudioCommand.MasterVolume(double.NegativeInfinity));
        Send(AudioCommand.MetronomeStart());
        var fading = Render(BlockFrames);
        Assert.Contains(fading, sample => sample != 0); // blendet über einen Block aus
        Assert.Equal(0f, fading[^1], 5);
        Assert.All(Render(SampleRate), sample => Assert.Equal(0f, sample));

        Send(AudioCommand.MetronomeStop());
        Send(AudioCommand.MasterVolume(-6));
        _ = Render(BlockFrames);
        Send(AudioCommand.MetronomeStart());
        var quiet = Render(_sound.Accented.Length);
        Assert.Equal(_sound.Accented.ToArray().Max() * Decibels.ToGain(-6), quiet.Max(), 4);
    }

    [Fact]
    public void PlaysSubdivisionsWithTheirOwnClickButReportsOnlyBeats()
    {
        Send(AudioCommand.MetronomeSubdivisions(2));
        Send(AudioCommand.MetronomeStart());

        var left = Render(30000);

        // 120 BPM in Achteln: Schläge bei 0 und 24000, die Achtel dazwischen bei 12000.
        var subdivision = _sound.Subdivision.ToArray();
        Assert.Equal(subdivision, left.AsSpan(12000, subdivision.Length).ToArray());
        Assert.Equal(_sound.Normal.ToArray(), left.AsSpan(24000, _sound.Normal.Length).ToArray());
        Assert.True(subdivision.Length < _sound.Normal.Length);
        Assert.Equal((24000L, 1), (_status.LastBeat?.Frame, _status.LastBeat?.IndexInBar));
    }

    [Fact]
    public void GivesEachKindOfClickItsOwnVolume()
    {
        Send(AudioCommand.MetronomeSubdivisions(2));
        Send(AudioCommand.MetronomeVolume(ClickLevel.Accent, 4));
        Send(AudioCommand.MetronomeVolume(ClickLevel.Beat, -2));
        Send(AudioCommand.MetronomeVolume(ClickLevel.Subdivision, -10));
        Send(AudioCommand.MetronomeStart());

        var left = Render(30000);

        Assert.Equal(_sound.Accented.Span[10] * Decibels.ToGain(4), left[10]);
        Assert.Equal(_sound.Subdivision.Span[10] * Decibels.ToGain(-10), left[12010]);
        Assert.Equal(_sound.Normal.Span[10] * Decibels.ToGain(-2), left[24010]);
    }

    [Fact]
    public void SwitchesTheSoundSet()
    {
        var woodblock = ClickSound.Create(SampleRate, ClickSet.Woodblock);
        Send(AudioCommand.MetronomeSound(woodblock));
        Send(AudioCommand.MetronomeStart());

        var left = Render(SampleRate);

        Assert.Equal(woodblock.Accented.ToArray(), left.AsSpan(0, woodblock.Accented.Length).ToArray());
    }

    [Fact]
    public void LetsLongSoundsRingUnderTheNextClick()
    {
        var cowbell = ClickSound.Create(SampleRate, ClickSet.Cowbell);
        Send(AudioCommand.MetronomeSound(cowbell));
        Send(AudioCommand.MetronomeSubdivisions(2));
        Send(AudioCommand.MetronomeStart());

        var left = Render(13000);

        // Die Achtel bei 12000 kommt dazu, die Cowbell der Eins klingt darunter weiter.
        Assert.True(cowbell.Accented.Length > 13000);
        Assert.Equal(cowbell.Accented.Span[12500] + cowbell.Subdivision.Span[500], left[12500], 5);
    }

    [Fact]
    public void PreviewsAccentSubdivisionAndBeatWhileStopped()
    {
        Send(AudioCommand.MetronomePreview());

        var left = Render(SampleRate);

        Assert.Equal(_sound.Accented.ToArray(), left.AsSpan(0, _sound.Accented.Length).ToArray());
        Assert.Equal(_sound.Subdivision.ToArray(), left.AsSpan(12000, _sound.Subdivision.Length).ToArray());
        Assert.Equal(_sound.Normal.ToArray(), left.AsSpan(24000, _sound.Normal.Length).ToArray());
        Assert.All(left.AsSpan(24000 + _sound.Normal.Length).ToArray(), sample => Assert.Equal(0f, sample));
    }

    [Fact]
    public void PreviewsNothingWhileRunning()
    {
        Send(AudioCommand.MetronomeTempo(60));
        Send(AudioCommand.MetronomeStart());
        Render(BlockFrames);
        Send(AudioCommand.MetronomePreview());

        var left = Render(SampleRate - BlockFrames);

        Assert.All(left.AsSpan(_sound.Accented.Length).ToArray(), sample => Assert.Equal(0f, sample)); // nächster Schlag erst nach 1 s
    }

    [Fact]
    public void PlaysTheSameOnBothChannels()
    {
        Send(AudioCommand.MetronomeStart());
        var block = new float[BlockFrames * Channels];

        _graph.Render(block);

        for (var i = 0; i < BlockFrames; i++)
        {
            Assert.Equal(block[i * 2], block[(i * 2) + 1]);
        }
    }

    [Fact]
    public void ContinuesAClickAcrossTheBlockBoundary()
    {
        Send(AudioCommand.MetronomeTempo(97));
        Send(AudioCommand.MetronomeStart());

        var left = Render(3 * SampleRate);

        // 97 BPM: Schlag 2 beginnt bei Sample 29691 (gerundet), mitten in einem Block.
        var beat = (int)Math.Round(60.0 * SampleRate / 97);
        Assert.NotEqual(0, beat % BlockFrames);
        Assert.Equal(_sound.Normal.ToArray(), left.AsSpan(beat, _sound.Normal.Length).ToArray());
    }

    [Fact]
    public void AccentsTheOneInThreeFour()
    {
        Send(AudioCommand.MetronomeMeter(Meter.ThreeFour));
        Send(AudioCommand.MetronomeStart());

        var left = Render(2 * SampleRate);

        Assert.Equal(_sound.Accented.ToArray(), left.AsSpan(3 * 24000, _sound.Accented.Length).ToArray());
    }

    [Fact]
    public void AppliesTheVolume()
    {
        Send(AudioCommand.MetronomeVolume(ClickLevel.Accent, -6));
        Send(AudioCommand.MetronomeStart());

        var left = Render(BlockFrames);

        var expected = _sound.Accented.Span[10] * Decibels.ToGain(-6);
        Assert.Equal(expected, left[10]);
        Assert.InRange(Decibels.ToGain(-6), 0.50f, 0.51f);
    }

    [Fact]
    public void StopsImmediatelyAndReportsIt()
    {
        Send(AudioCommand.MetronomeStart());
        Render(BlockFrames);
        Assert.True(_status.MetronomeRunning);
        Assert.Equal(new BeatInfo(0, 0), _status.LastBeat);

        Send(AudioCommand.MetronomeStop());
        var left = Render(SampleRate);

        // Der laufende Klick wird in 5 ms (240 Frames) ausgeblendet, danach ist es still.
        Assert.True(Math.Abs(left[230]) < 0.02f);
        Assert.All(left.AsSpan(240).ToArray(), sample => Assert.Equal(0f, sample));
        Assert.False(_status.MetronomeRunning);
        Assert.Null(_status.LastBeat);
    }

    [Fact]
    public void ReportsTheLastBeat()
    {
        Send(AudioCommand.MetronomeStart());

        Render(SampleRate + BlockFrames);

        Assert.Equal(new BeatInfo(48000, 2), _status.LastBeat);
    }

    [Fact]
    public void StartsWithTheOneAtTheNextBlock()
    {
        Render(10 * BlockFrames);
        Send(AudioCommand.MetronomeStart());

        Render(BlockFrames);

        Assert.Equal(new BeatInfo(10 * BlockFrames, 0), _status.LastBeat);
    }

    [Fact]
    public void RendersWithoutAllocating()
    {
        var block = new float[BlockFrames * Channels];
        Send(AudioCommand.MetronomeStart());
        for (var i = 0; i < 200; i++)
        {
            _graph.Render(block);
        }

        Send(AudioCommand.MetronomeTempo(200));
        Send(AudioCommand.MetronomeMeter(Meter.ThreeFour));
        Send(AudioCommand.MetronomeVolume(ClickLevel.Beat, -3));
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 2000; i++)
        {
            _graph.Render(block);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void SkippedBeatsAreSilentButReported()
    {
        Send(AudioCommand.MetronomeSkipChance(1));
        Send(AudioCommand.MetronomeStart());

        var left = Render(5 * 24000);

        Assert.Contains(left[(3 * 24000)..(4 * 24000)], sample => sample != 0);
        Assert.All(left[(4 * 24000)..], sample => Assert.Equal(0f, sample));
        Assert.Equal(new BeatInfo(4 * 24000, 0, Skipped: true), _status.LastBeat);
    }
}
