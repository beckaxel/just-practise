using JustPractise.Core.Instruments;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Instruments;

public sealed class InstrumentTests
{
    [Fact]
    public void TemplatesHaveUniqueIdsAndAUsableRange()
    {
        var ids = InstrumentTemplate.All.Select(template => template.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(InstrumentTemplate.All, template =>
            Assert.True(template.Lowest >= Instrument.MinNote && template.Highest <= Instrument.MaxNote && template.Highest - template.Lowest >= 12, template.Id));
    }

    [Fact]
    public void EveryTuningHasItsOwnName()
    {
        Assert.Equal(
            ["C", "D♭", "D", "E♭", "E", "F", "G♭", "G", "A♭", "A", "B", "C♭"],
            TuningName.All.Select(semitones => TuningName.Display(semitones, NoteNaming.German)));
        Assert.All(InstrumentTemplate.All, template => Assert.Contains(template.TransposeSemitones, TuningName.All));
    }

    [Fact]
    public void ComesFromATemplate()
    {
        var alto = Instrument.Create("1", InstrumentTemplate.All.Single(template => template.Id == "altoSax"));

        Assert.Equal((9, 58, 89), (alto.EffectiveTransposeSemitones, alto.EffectiveLowest, alto.EffectiveHighest));
        Assert.Null(alto.Name);
    }

    [Fact]
    public void KeepsLowestBelowHighest()
    {
        var instrument = Instrument.Create("1", null).WithHighest(62).WithLowest(70);
        Assert.Equal((62, 62), (instrument.EffectiveLowest, instrument.EffectiveHighest));

        var broken = new Instrument { Lowest = 80, Highest = 20 };
        Assert.Equal((80, 80), (broken.EffectiveLowest, broken.EffectiveHighest));
    }

    [Fact]
    public void BlankNameMeansTheTemplatesName()
    {
        Assert.Null(new Instrument { Name = "Alt" }.WithName("  ").Name);
        Assert.Equal("Yamaha", new Instrument().WithName(" Yamaha ").Name);
    }
}
