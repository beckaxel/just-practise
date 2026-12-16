using JustPractise.Core.Metronome;

namespace JustPractise.Core.Tests.Metronome;

public sealed class TempoNameTests
{
    [Theory]
    [InlineData(30, "Grave")]
    [InlineData(39, "Grave")]
    [InlineData(40, "Largo")]
    [InlineData(60, "Larghetto")]
    [InlineData(66, "Adagio")]
    [InlineData(75, "Adagio")]
    [InlineData(76, "Andante")]
    [InlineData(107, "Andante")]
    [InlineData(108, "Moderato")]
    [InlineData(120, "Allegro")]
    [InlineData(155, "Allegro")]
    [InlineData(156, "Vivace")]
    [InlineData(176, "Presto")]
    [InlineData(200, "Prestissimo")]
    [InlineData(250, "Prestissimo")]
    public void NamesTheTempo(int bpm, string name) => Assert.Equal(name, TempoName.For(bpm));

    [Fact]
    public void MiddleTempoBelongsToItsName()
    {
        Assert.Equal([35, 50, 63, 71, 92, 114, 138, 166, 188, 225], Enumerable.Range(0, TempoName.All.Count).Select(TempoName.MiddleBpm));
        Assert.All(Enumerable.Range(0, TempoName.All.Count), index => Assert.Equal(TempoName.All[index], TempoName.For(TempoName.MiddleBpm(index))));
    }
}
