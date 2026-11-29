using JustPractise.Core.Metronome;

namespace JustPractise.Core.Tests.Metronome;

public sealed class TempoTrainerTests
{
    /// <summary>Spielt <paramref name="beats"/> Schläge im 4/4 ab Schlag 0 und liefert die Tempi, die der Trainer meldet.</summary>
    private static List<int> Play(TempoTrainer trainer, int beats, int bpm = 100, int bars = 4, int step = 4, int beatsPerBar = 4)
    {
        var changes = new List<int>();
        for (var beat = 0; beat < beats; beat++)
        {
            if (trainer.Observe(beat * 1000L, beat % beatsPerBar, bpm, bars, step) is { } next)
            {
                bpm = next;
                changes.Add(next);
            }
        }

        return changes;
    }

    [Fact]
    public void RaisesTheTempoOnTheOneAfterEveryFourBars()
    {
        var trainer = new TempoTrainer();

        // Die Eins von Takt 5 ist Schlag 16, die von Takt 9 Schlag 32.
        Assert.Empty(Play(trainer, 16));
        Assert.Equal([104], Play(new TempoTrainer(), 17));
        Assert.Equal([104, 108], Play(new TempoTrainer(), 33));
    }

    [Fact]
    public void UsesTheChosenBarsAndStep()
    {
        Assert.Equal([110, 120], Play(new TempoTrainer(), 9, bars: 1, step: 10, beatsPerBar: 4));
        Assert.Equal([102, 104, 106], Play(new TempoTrainer(), 7, bars: 2, step: 2, beatsPerBar: 1));
    }

    [Fact]
    public void StopsAtTheFastestTempo()
    {
        Assert.Equal([250], Play(new TempoTrainer(), 40, bpm: 248, bars: 1));
    }

    [Fact]
    public void CountsABarEvenWhenTheOneWasMissed()
    {
        var trainer = new TempoTrainer();
        trainer.Observe(0, 0, 100, 1, 4);
        trainer.Observe(2000, 2, 100, 1, 4);

        Assert.Equal(104, trainer.Observe(5000, 1, 100, 1, 4)); // die Eins bei 4000 kam nie an
    }

    [Fact]
    public void IgnoresTheSameBeatTwiceAndStartsOver()
    {
        var trainer = new TempoTrainer();
        Play(trainer, 15);

        Assert.Null(trainer.Observe(14000, 2, 100, 4, 4));
        trainer.Restart();
        Assert.Empty(Play(trainer, 16));
    }
}
