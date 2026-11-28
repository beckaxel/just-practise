using JustPractise.Core.Metronome;

namespace JustPractise.Core.Tests.Metronome;

public sealed class TapTempoTests
{
    private static int? TapEvery(TapTempo tap, double seconds, int taps, double start = 0)
    {
        int? bpm = null;
        for (var i = 0; i < taps; i++)
        {
            bpm = tap.Tap(TimeSpan.FromSeconds(start + (i * seconds)));
        }

        return bpm;
    }

    [Fact]
    public void GivesATempoFromTheSecondTap()
    {
        var tap = new TapTempo();

        Assert.Null(tap.Tap(TimeSpan.Zero));
        Assert.Equal(120, tap.Tap(TimeSpan.FromSeconds(0.5)));
    }

    [Fact]
    public void AveragesTheIntervalsAndRounds()
    {
        var tap = new TapTempo();
        tap.Tap(TimeSpan.FromSeconds(0));
        tap.Tap(TimeSpan.FromSeconds(0.48));
        tap.Tap(TimeSpan.FromSeconds(1.02));

        Assert.Equal(118, tap.Tap(TimeSpan.FromSeconds(1.53))); // 0,51 s im Mittel
    }

    [Fact]
    public void CountsOnlyTheLastSixTaps()
    {
        var tap = new TapTempo();
        TapEvery(tap, 1.0, 6); // 60 BPM

        // Fünf Tipps im Abstand von 0,5 s: Die letzten sechs reichen von 5 s bis 7,5 s, nur noch Abstände von 0,5 s.
        var bpm = TapEvery(tap, 0.5, 6, start: 5.0);

        Assert.Equal(120, bpm);
    }

    [Fact]
    public void StartsAgainAfterAPause()
    {
        var tap = new TapTempo();
        TapEvery(tap, 1.0, 4);

        Assert.Null(tap.Tap(TimeSpan.FromSeconds(10)));
        Assert.Equal(100, tap.Tap(TimeSpan.FromSeconds(10.6)));
    }

    [Fact]
    public void ReachesTheSlowestTempoAndClampsTheFastest()
    {
        Assert.Equal(BeatClock.MinBpm, TapEvery(new TapTempo(), 2.0, 3));
        Assert.Equal(BeatClock.MaxBpm, TapEvery(new TapTempo(), 0.1, 3));
    }
}
