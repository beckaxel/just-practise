using JustPractise.Core.Trainings;

namespace JustPractise.Core.Tests.Trainings;

public sealed class RhythmLineTests
{
    [Fact]
    public void FillsExactlyOneFourFourBarForEveryRhythm()
    {
        foreach (var rhythm in Rhythms.All)
        {
            var line = RhythmLine.For(rhythm, Phrasing.AllSlurred);
            Assert.Equal(4 * RhythmLine.Quarter, line.Notes.Sum(note => RhythmLine.Length(note.Value)));
        }
    }

    [Fact]
    public void BeamsEighthsByTheBeatAndLeavesQuartersAlone()
    {
        var eighths = RhythmLine.For(Rhythm.Eighths, Phrasing.AllTongued);
        var mixed = RhythmLine.For(Rhythm.QuarterTwoEighths, Phrasing.AllTongued);

        Assert.Equal([0, 0, 1, 1, 2, 2, 3, 3], eighths.Notes.Select(note => note.Beam!.Value));
        Assert.Equal([null, 1, 1, null, 3, 3], mixed.Notes.Select(note => note.Beam));
    }

    [Fact]
    public void SlursTheFirstTwoAndTonguesTheNextTwo()
    {
        var line = RhythmLine.For(Rhythm.Eighths, Phrasing.TwoSlurredTwoTongued);

        Assert.Equal([true, false, false, false, true, false, false, false], line.Notes.Select(note => note.SlurStart));
        Assert.Equal([false, true, false, false, false, true, false, false], line.Notes.Select(note => note.SlurEnd));
        Assert.Equal(Articulation.Staccato, line.Notes[2].Articulation);
        Assert.Equal(Articulation.None, line.Notes[0].Articulation);
    }

    [Fact]
    public void SlursAWholeBarFromTheFirstToTheLastNote()
    {
        var line = RhythmLine.For(Rhythm.Sixteenths, Phrasing.AllSlurred);

        Assert.True(line.Notes[0].SlurStart);
        Assert.True(line.Notes[^1].SlurEnd);
        Assert.Equal(1, line.Notes.Count(note => note.SlurStart));
    }

    [Fact]
    public void AccentsEveryThirdTriplet()
    {
        var line = RhythmLine.For(Rhythm.Triplets, Phrasing.AccentEveryThird);

        Assert.True(line.Triplets);
        Assert.Equal(4, line.Notes.Count(note => note.Articulation == Articulation.Accent));
        Assert.Equal(Articulation.Accent, line.Notes[3].Articulation);
    }

    [Theory]
    [InlineData(Rhythm.Triplets, Phrasing.TwoSlurredTwoTongued, false)]
    [InlineData(Rhythm.Triplets, Phrasing.AccentEveryThird, true)]
    [InlineData(Rhythm.Eighths, Phrasing.AccentEveryThird, false)]
    [InlineData(Rhythm.Eighths, Phrasing.OneTonguedThreeSlurred, true)]
    [InlineData(Rhythm.Quarters, Phrasing.AccentEverySecond, true)]
    [InlineData(Rhythm.QuarterTwoEighths, Phrasing.AccentEveryThird, true)]
    [InlineData(Rhythm.QuarterTwoEighths, Phrasing.TwoSlurredTwoTongued, false)]
    [InlineData(Rhythm.SwingEighths, Phrasing.AllSlurred, true)]
    public void CombinesOnlyWhatFitsTheBeat(Rhythm rhythm, Phrasing phrasing, bool fits)
    {
        Assert.Equal(fits, Rhythms.Fit(rhythm, phrasing));
    }

    [Fact]
    public void EveryRhythmHasAtLeastTheSlurredAndTonguedPhrasing()
    {
        Assert.All(Rhythms.All, rhythm =>
        {
            Assert.True(Rhythms.Fit(rhythm, Phrasing.AllSlurred));
            Assert.True(Rhythms.Fit(rhythm, Phrasing.AllTongued));
        });
    }
}
