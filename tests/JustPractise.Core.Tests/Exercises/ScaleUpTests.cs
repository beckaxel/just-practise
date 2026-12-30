using JustPractise.Core.Exercises;
using JustPractise.Core.Instruments;
using JustPractise.Core.Keys;

namespace JustPractise.Core.Tests.Exercises;

/// <summary>Die Tonleiter im Quintenzirkel: eine Oktave aufwärts im Schlüssel des Instruments.</summary>
public sealed class ScaleUpTests
{
    private static IReadOnlyList<WrittenNote> Up(int root, ScaleKind kind, Clef clef = Clef.Treble, NoteRange? range = null) =>
        ScaleNotes.Up(ScaleKinds.Root(root, kind, flatSixth: false), kind, clef, range);

    [Theory]
    [InlineData(0, ScaleKind.Major, "C D E F G A B C")]
    [InlineData(3, ScaleKind.Major, "E♭ F G A♭ B♭ C D E♭")]
    [InlineData(8, ScaleKind.HarmonicMinor, "G♯ A♯ B C♯ D♯ E F♯♯ G♯")]
    [InlineData(9, ScaleKind.MinorPentatonic, "A C D E G A")]
    public void GoesUpFromRootToRoot(int root, ScaleKind kind, string expected) =>
        Assert.Equal(expected, string.Join(' ', Up(root, kind).Select(note => note.Spelled.Name(Core.Tuner.NoteNaming.English))));

    [Theory]
    [InlineData(Clef.Treble, 28)] // C4 mit einer Hilfslinie
    [InlineData(Clef.Bass, 28)] // das C3 zählt hier wie das C4
    [InlineData(Clef.Alto, 21)] // hoch und tief gleich viele, also tief: das C3 der Bratsche
    [InlineData(Clef.Tenor, 28)]
    public void StandsWhereItNeedsTheFewestLedgerLines(Clef clef, int step) => Assert.Equal(step, Up(0, ScaleKind.Major, clef)[0].Step);

    [Fact]
    public void StaysInTheRangeWhereItFits()
    {
        Assert.Equal(59, Up(11, ScaleKind.Major)[0].Midi);
        Assert.Equal(71, Up(11, ScaleKind.Major, range: new NoteRange(60, 96))[0].Midi); // die Flöte hat kein H3
        Assert.Equal(59, Up(11, ScaleKind.Major, Clef.Bass, new NoteRange(40, 72))[0].Midi); // das H2 der Posaune
    }

    [Fact]
    public void EveryScaleHasOneRootAtEachEnd()
    {
        foreach (var kind in ScaleKinds.All)
        {
            foreach (var root in KeyDeck.Circle)
            {
                var notes = Up(root, kind);
                Assert.Equal(12, notes[^1].Midi - notes[0].Midi);
                Assert.Equal(notes.OrderBy(note => note.Midi), notes);
            }
        }
    }

    [Theory]
    [InlineData(ScaleKind.Major, false)]
    [InlineData(ScaleKind.NaturalMinor, true)]
    [InlineData(ScaleKind.Dorian, true)]
    [InlineData(ScaleKind.Blues, true)]
    [InlineData(ScaleKind.Mixolydian, false)]
    [InlineData(ScaleKind.Altered, false)]
    [InlineData(ScaleKind.Chromatic, false)]
    public void BelongsToTheMajorOrTheMinorRing(ScaleKind kind, bool minor) => Assert.Equal(minor, ScaleKinds.IsMinor(kind));

    [Fact]
    public void SavesTheScaleOnlyIfItIsNotCMajor()
    {
        var scale = new ScaleTask(3, ScaleKind.Dorian);
        var saved = CircleOfFifthsSettings.Default.WithScale(scale);
        Assert.Equal(("Eb dorian", scale), (saved.Scale, saved.EffectiveScale));
        Assert.True(saved.WithScale(new ScaleTask(0, ScaleKind.Major)).IsDefault);
        Assert.Equal(new ScaleTask(0, ScaleKind.Major), (saved with { Scale = "X unknown" }).EffectiveScale);
    }
}
