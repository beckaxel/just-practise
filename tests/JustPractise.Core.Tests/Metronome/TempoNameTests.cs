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
}
