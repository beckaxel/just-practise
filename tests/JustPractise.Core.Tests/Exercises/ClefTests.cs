using JustPractise.Core.Exercises;
using JustPractise.Core.Instruments;

namespace JustPractise.Core.Tests.Exercises;

public sealed class ClefTests
{
    [Fact]
    public void LowInstrumentsStartInTheBassClef()
    {
        Assert.Equal(Clef.Treble, Clefs.For(null));
        foreach (var id in new[] { "cello", "doubleBass", "bassGuitar", "trombone", "altoTrombone", "tuba", "bassoon", "euphonium", "timpani", "baritone", "bass" })
        {
            Assert.Equal((id, Clef.Bass), (id, Of(id)));
        }

        foreach (var id in new[] { "altoSax", "bassSax", "bassClarinet", "violin", "guitar", "piano", "harpsichord", "horn", "alto" })
        {
            Assert.Equal((id, Clef.Treble), (id, Of(id)));
        }

        Assert.Equal((Clef.Alto, Clef.Alto), (Of("viola"), Of("tenorViol")));

        static Clef Of(string id) => Clefs.For(Instrument.Create("1", InstrumentTemplate.All.Single(template => template.Id == id)).Range, id);
    }

    /// <summary>Welcher Ton auf der Mittellinie steht: H, D, C und A.</summary>
    [Theory]
    [InlineData(Clef.Treble, 6)]
    [InlineData(Clef.Bass, 1)]
    [InlineData(Clef.Alto, 0)]
    [InlineData(Clef.Tenor, 5)]
    public void TheMiddleLineHasTheRightNote(Clef clef, int letter) => Assert.Equal(letter, Clefs.MiddleStep(clef) % 7);

    [Fact]
    public void ReadsWhatItWrites()
    {
        Assert.All(Clefs.All, clef => Assert.Equal(clef, Clefs.Read(Clefs.Write(clef))));
        Assert.Null(Clefs.Read("soprano"));
        Assert.Null(Clefs.Read(null));
        Assert.False((ExerciseSettings.Default with { Clef = "bass" }).IsDefault);
    }
}
