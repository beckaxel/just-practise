using JustPractise.Core.Exercises;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Exercises;

public sealed class ScaleKindsTests
{
    [Theory]
    [InlineData(0, ScaleKind.Major, "C")]
    [InlineData(10, ScaleKind.Major, "B♭")]
    [InlineData(8, ScaleKind.NaturalMinor, "G♯")]
    [InlineData(10, ScaleKind.NaturalMinor, "B♭")]
    [InlineData(1, ScaleKind.HarmonicMinor, "C♯")]
    [InlineData(1, ScaleKind.Major, "D♭")]
    [InlineData(6, ScaleKind.Major, "F♯")]
    [InlineData(3, ScaleKind.NaturalMinor, "D♯")]
    [InlineData(5, ScaleKind.Locrian, "F")]
    [InlineData(4, ScaleKind.Phrygian, "E")]
    [InlineData(10, ScaleKind.Dorian, "B♭")]
    [InlineData(8, ScaleKind.Mixolydian, "A♭")]
    [InlineData(6, ScaleKind.Lydian, "G♭")]
    [InlineData(3, ScaleKind.Blues, "D♯")]
    public void SpellsTheRootAsInTheKeyWithTheFewestAccidentals(int root, ScaleKind kind, string expected)
    {
        Assert.Equal(expected, ScaleKinds.Root(root, kind, flatSixth: false).Name(NoteNaming.English));
    }

    [Fact]
    public void LetsTheChoiceOfFSharpOrGFlatDecideATie()
    {
        Assert.Equal("G♭", ScaleKinds.Root(6, ScaleKind.Major, flatSixth: true).Name(NoteNaming.English));
        Assert.Equal("E♭", ScaleKinds.Root(3, ScaleKind.NaturalMinor, flatSixth: true).Name(NoteNaming.English));
    }

    [Fact]
    public void WritesGermanNames()
    {
        Assert.Equal("B", ScaleKinds.Root(10, ScaleKind.Major, flatSixth: false).Name(NoteNaming.German));
        Assert.Equal("H", ScaleKinds.Root(11, ScaleKind.Major, flatSixth: false).Name(NoteNaming.German));
        Assert.Equal("E♭", ScaleKinds.Root(3, ScaleKind.Major, flatSixth: false).Name(NoteNaming.German));
    }

    [Fact]
    public void SpellsEverySharpAndFlat()
    {
        Assert.Equal(5, new SpelledNote(2, 1).Pitch);
        Assert.Equal("E♯", new SpelledNote(2, 1).Name(NoteNaming.English));
        Assert.Equal("C♭", SpelledNote.On(0, 11).Name(NoteNaming.English));
        Assert.Equal("F♯♯", new SpelledNote(3, 2).Name(NoteNaming.English));
    }
}
