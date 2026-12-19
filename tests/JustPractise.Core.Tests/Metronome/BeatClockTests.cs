using JustPractise.Core.Metronome;

namespace JustPractise.Core.Tests.Metronome;

public sealed class BeatClockTests
{
    private const int SampleRate = 48000;

    private static List<Beat> Beats(BeatClock clock, long endFrame)
    {
        var beats = new List<Beat>();
        while (clock.TryNextBeat(endFrame, out var beat))
        {
            beats.Add(beat);
        }

        return beats;
    }

    [Fact]
    public void PlaysBeatsInTheRightFramesWithTheOneAccented()
    {
        var clock = new BeatClock(SampleRate, 120, Meter.FourFour);
        clock.Start(1000);

        var beats = Beats(clock, 1000 + (5 * 24000) + 1);

        Assert.Equal([1000, 25000, 49000, 73000, 97000, 121000], beats.Select(beat => beat.Frame));
        Assert.Equal([0, 1, 2, 3, 0, 1], beats.Select(beat => beat.IndexInBar));
        Assert.Equal([true, false, false, false, true, false], beats.Select(beat => beat.Accented));
    }

    [Fact]
    public void LeavesTheOneUnaccentedWhenSwitchedOff()
    {
        var clock = new BeatClock(SampleRate, 120, Meter.FourFour) { Accents = default };
        clock.Start(0);

        var beats = Beats(clock, (4 * 24000) + 1);

        Assert.All(beats, beat => Assert.False(beat.Accented));
        Assert.Equal([0, 1, 2, 3, 0], beats.Select(beat => beat.IndexInBar));
    }

    [Fact]
    public void AccentsTheChosenBeats()
    {
        var clock = new BeatClock(SampleRate, 120, Meter.FourFour) { Accents = default(BeatAccents).With(1, true).With(3, true) };
        clock.Start(0);

        var beats = Beats(clock, (4 * 24000) + 1);

        Assert.Equal([false, true, false, true, false], beats.Select(beat => beat.Accented));
    }

    [Fact]
    public void PlaysSubdivisionsEvenlyBetweenTheBeats()
    {
        var clock = new BeatClock(SampleRate, 60, new Meter(2, 4));
        clock.SetSubdivisions(3);
        clock.Start(0);

        var clicks = Beats(clock, (2 * SampleRate) + 1);

        Assert.Equal([0, 16000, 32000, 48000, 64000, 80000, 96000], clicks.Select(click => click.Frame));
        Assert.Equal([0, 1, 2, 0, 1, 2, 0], clicks.Select(click => click.Subdivision));
        Assert.Equal([0, 0, 0, 1, 1, 1, 0], clicks.Select(click => click.IndexInBar));
        Assert.Equal([true, false, false, false, false, false, true], clicks.Select(click => click.Accented));
    }

    [Theory]
    [InlineData(0.5, 24000)]
    [InlineData(0.6, 28800)]
    [InlineData(0.75, 36000)]
    public void SwingsTheOffbeatOfEighths(double swing, long offbeat)
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour) { Swing = swing };
        clock.SetSubdivisions(2);
        clock.Start(0);

        Assert.Equal([0, offbeat, 48000, 48000 + offbeat], Beats(clock, 96000).Select(click => click.Frame));
    }

    [Fact]
    public void SwingsTheSecondSixteenthOfEachEighth()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour) { Swing = 0.6 };
        clock.SetSubdivisions(4);
        clock.Start(0);

        Assert.Equal([0, 14400, 24000, 38400, 48000], Beats(clock, 48001).Select(click => click.Frame));
    }

    [Fact]
    public void SwingOnlyAffectsEighthsAndSixteenths()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour) { Swing = 0.75 };
        clock.SetSubdivisions(3);
        clock.Start(0);

        Assert.Equal([0, 16000, 32000, 48000], Beats(clock, 48001).Select(click => click.Frame));
        Assert.Equal(0.75, new BeatClock(SampleRate, 60, Meter.FourFour) { Swing = 2 }.Swing);
    }

    [Fact]
    public void ChangesTheSubdivisionWhileRunning()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour);
        clock.SetSubdivisions(4);
        clock.Start(0);
        Beats(clock, 36001); // Schlag und drei Sechzehntel: 0, 12000, 24000, 36000

        clock.SetSubdivisions(2); // die nächste wäre die vierte, die passt nicht mehr: weiter mit dem Schlag

        Assert.Equal([48000, 72000, 96000], Beats(clock, 96001).Select(click => click.Frame));
    }

    [Fact]
    public void SubdivisionsFollowANewTempoFromTheLastBeat()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour);
        clock.SetSubdivisions(2);
        clock.Start(0);
        Beats(clock, 1);

        clock.SetTempo(120, 100);

        Assert.Equal([12000, 24000, 36000], Beats(clock, 36001).Select(click => click.Frame));
    }

    [Fact]
    public void CountsThreeBeatsInThreeFour()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.ThreeFour);
        clock.Start(0);

        Assert.Equal([0, 1, 2, 0, 1], Beats(clock, (4 * SampleRate) + 1).Select(beat => beat.IndexInBar));
    }

    [Fact]
    public void DoesNotDriftWithFractionalBeatLengths()
    {
        // 70 BPM bei 48 kHz sind 41142,857… Samples pro Schlag. Nach 700 Schlägen (10 Minuten)
        // muss der Schlag genau auf Sample 28 800 000 liegen.
        var clock = new BeatClock(SampleRate, 70, Meter.FourFour);
        clock.Start(0);

        var beats = Beats(clock, 28_800_001);

        Assert.Equal(701, beats.Count);
        Assert.Equal(28_800_000, beats[^1].Frame);
    }

    [Fact]
    public void GivesTheSameBeatsBlockByBlock()
    {
        var whole = new BeatClock(44100, 97, Meter.ThreeFour);
        whole.Start(0);
        var expected = Beats(whole, 10 * 44100);

        var blockwise = new BeatClock(44100, 97, Meter.ThreeFour);
        blockwise.Start(0);
        var actual = new List<Beat>();
        for (long blockStart = 0; blockStart < 10 * 44100; blockStart += 441)
        {
            actual.AddRange(Beats(blockwise, blockStart + 441));
        }

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void AppliesANewTempoFromTheLastBeat()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour);
        clock.Start(0);
        Assert.Single(Beats(clock, 10000));

        clock.SetTempo(120, 10000);

        Assert.Equal([24000, 48000], Beats(clock, 48001).Select(beat => beat.Frame));
    }

    [Fact]
    public void PlaysTheNextBeatAtOnceIfTheNewTempoIsAlreadyDue()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour);
        clock.Start(0);
        Assert.Single(Beats(clock, 30000));

        clock.SetTempo(120, 30000);

        Assert.Equal([30000, 54000], Beats(clock, 54001).Select(beat => beat.Frame));
    }

    [Fact]
    public void KeepsTheFirstBeatIfTheTempoChangesBeforeIt()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour);
        clock.Start(5000);

        clock.SetTempo(120, 0);

        Assert.Equal([5000, 29000], Beats(clock, 29001).Select(beat => beat.Frame));
    }

    [Fact]
    public void ContinuesTheBarCountAfterATempoChange()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour);
        clock.Start(0);
        Beats(clock, SampleRate + 1);

        clock.SetTempo(120, SampleRate + 1);

        Assert.Equal([2, 3, 0], Beats(clock, SampleRate + 1 + (3 * 24000)).Select(beat => beat.IndexInBar));
    }

    [Fact]
    public void StartsANewBarIfTheMeterGetsShorter()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.FourFour);
        clock.Start(0);
        Beats(clock, (2 * SampleRate) + 1);

        clock.SetMeter(Meter.ThreeFour);

        Assert.Equal([0, 1, 2, 0], Beats(clock, (7 * SampleRate) - 1).Select(beat => beat.IndexInBar));
    }

    [Fact]
    public void KeepsCountingIfTheMeterGetsLonger()
    {
        var clock = new BeatClock(SampleRate, 60, Meter.ThreeFour);
        clock.Start(0);
        Beats(clock, SampleRate + 1);

        clock.SetMeter(Meter.FourFour);

        Assert.Equal([2, 3, 0], Beats(clock, (5 * SampleRate) - 1).Select(beat => beat.IndexInBar));
    }

    [Fact]
    public void PlaysNothingWhenStoppedAndStartsWithTheOneAgain()
    {
        var clock = new BeatClock(SampleRate, 120, Meter.FourFour);
        Assert.Empty(Beats(clock, SampleRate));

        clock.Start(0);
        Beats(clock, 30000);
        clock.Stop();
        Assert.Empty(Beats(clock, 10 * SampleRate));

        clock.Start(10 * SampleRate);
        var beat = Assert.Single(Beats(clock, (10 * SampleRate) + 1));
        Assert.Equal(new Beat(10 * SampleRate, 0, true), beat);
    }

    [Fact]
    public void ClampsTheTempo()
    {
        Assert.Equal(BeatClock.MaxBpm, new BeatClock(SampleRate, 1000, Meter.FourFour).Bpm);
        Assert.Equal(BeatClock.MinBpm, new BeatClock(SampleRate, 0, Meter.FourFour).Bpm);
    }

    [Fact]
    public void AllocatesNothingWhileRunning()
    {
        var clock = new BeatClock(SampleRate, 250, Meter.ThreeFour);

        // Einmal zum Aufwärmen, damit alle Wege kompiliert sind. Danach muss mindestens ein Durchgang ganz ohne
        // Allokation laufen: Ein echtes Leck legt in jedem Durchgang Speicher an, die Laufzeitumgebung (z. B. beim
        // Nachkompilieren) nur ab und zu (auf macOS in der CI einmal gut 5 KB).
        Run();
        var allocated = new List<long>();
        for (var attempt = 0; attempt < 5 && (allocated.Count == 0 || allocated[^1] != 0); attempt++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            Run();
            allocated.Add(GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, allocated[^1]);

        void Run()
        {
            clock.Start(0);
            clock.SetTempo(250, 0);
            clock.SetMeter(Meter.ThreeFour);
            clock.SetSubdivisions(4);
            RunBlocks(clock, 0, 10_000);
            clock.SetTempo(100, 10_000 * 480);
            clock.SetMeter(Meter.FourFour);
            clock.SetSubdivisions(1);
            RunBlocks(clock, 10_000 * 480, 10_000);
        }
    }

    private static void RunBlocks(BeatClock clock, long start, int blocks)
    {
        for (var i = 0; i < blocks; i++)
        {
            while (clock.TryNextBeat(start + ((i + 1) * 480L), out _))
            {
            }
        }
    }

    [Fact]
    public void SkipsWholeBeatsButNeverInTheFirstBar()
    {
        var clock = new BeatClock(SampleRate, 120, Meter.ThreeFour) { SkipChance = 1 };
        clock.SetSubdivisions(2);
        for (var start = 0; start < 2; start++)
        {
            clock.Start(0);
            var beats = Beats(clock, 6 * 24000);

            Assert.Equal(12, beats.Count); // die Zählung läuft weiter
            Assert.Equal([0, 1, 2, 0, 1, 2], beats.Where(beat => !beat.IsSubdivision).Select(beat => beat.IndexInBar));
            Assert.All(beats[..6], beat => Assert.False(beat.Skipped));
            Assert.All(beats[6..], beat => Assert.True(beat.Skipped)); // auch die Unterteilungen
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.2)]
    [InlineData(0.75)]
    public void SkipsAsManyBeatsAsAskedFor(double chance)
    {
        var clock = new BeatClock(SampleRate, 120, Meter.FourFour, new Random(1)) { SkipChance = chance };
        clock.Start(0);

        var beats = Beats(clock, 10_000L * 24000);

        Assert.Equal(chance, beats.Count(beat => beat.Skipped) / (double)beats.Count, 0.02);
    }

    [Fact]
    public void GivesTheTempoBeforeSkippingInABarOfOneBeat()
    {
        var clock = new BeatClock(SampleRate, 120, new Meter(1, 4)) { SkipChance = 1 };
        clock.Start(0);

        Assert.Equal([false, false, true, true], Beats(clock, 4 * 24000).Select(beat => beat.Skipped));
    }
}
