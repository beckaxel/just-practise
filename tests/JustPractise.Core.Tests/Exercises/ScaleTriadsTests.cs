using JustPractise.Core.Exercises;
using JustPractise.Core.Instruments;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Exercises;

public sealed class ScaleTriadsTests
{
    private static IReadOnlyList<ScaleTriad> Triads(int root, ScaleKind kind) =>
        ScaleTriads.Create(ScaleNotes.Up(ScaleKinds.Root(root, ScaleTriads.Source(kind), flatSixth: false), ScaleTriads.Source(kind), Clef.Treble)[0], kind);

    [Theory]
    [InlineData(ScaleKind.Major, "I ii iii IV V vi vii°")]
    [InlineData(ScaleKind.NaturalMinor, "i ii° III iv v VI VII")]
    [InlineData(ScaleKind.HarmonicMinor, "i ii° III+ iv V VI vii°")]
    [InlineData(ScaleKind.Dorian, "i ii III IV v vi° VII")]
    [InlineData(ScaleKind.Blues, "i ii° III iv v VI VII")]
    [InlineData(ScaleKind.BebopDominant, "I ii iii° IV v vi VII")]
    [InlineData(ScaleKind.WholeTone, "I ii iii IV V vi vii°")]
    public void EveryDegreeHasItsTriad(ScaleKind kind, string degrees) =>
        Assert.Equal(degrees, string.Join(' ', Triads(0, kind).Select(triad => triad.Degree)));

    [Fact]
    public void EveryScaleHasSevenTriadsInEveryKeyWrittenLikeTheChord()
    {
        foreach (var kind in ScaleKinds.All)
        {
            for (var root = 0; root < 12; root++)
            {
                var triads = Triads(root, kind);
                Assert.Equal(7, triads.Count);
                Assert.All(triads, triad => Assert.Equal(Chords.Notes(triad.Notes[0], triad.Kind), triad.Notes));
            }
        }
    }

    [Fact]
    public void KeepsTheSpellingOfTheKey() => Assert.Equal(
        ["E♭ G B♭", "F A♭ C", "G B♭ D", "A♭ C E♭", "B♭ D F", "C E♭ G", "D F A♭"],
        Triads(3, ScaleKind.Major).Select(triad => string.Join(' ', triad.Notes.Select(note => note.Spelled.Name(NoteNaming.English)))));
}
