using JustPractise.App.Keys;
using JustPractise.Core.Exercises;
using JustPractise.Core.Tuner;

namespace JustPractise.App.Tests.Keys;

public sealed class StaffDegreesTests
{
    [Fact]
    public void ShowsOnlyAccidentalsMissingFromTheSignature()
    {
        // c-Moll harmonisch: Nur das H weicht von drei Be ab, in III, V und VII jedes Mal neu.
        var root = new WrittenNote(28, 0);
        var staff = StaffDegrees.Create(ScaleTriads.Create(root, ScaleKind.HarmonicMinor).Select(triad => triad.Notes), Clef.Treble, -3);

        Assert.Equal(7, staff.Chords.Count);
        Assert.Equal([2, 4, 6], staff.Chords.Index().Where(chord => chord.Item.Any(note => note.Accidental == 0)).Select(chord => chord.Index));
        Assert.All(staff.Chords.SelectMany(chord => chord), note => Assert.True(note.Accidental is null or 0));
    }

    [Theory]
    [InlineData(0, 370)]
    [InlineData(-6, 370)]
    [InlineData(4, 700)]
    public void ChordsStandUnderTheNotesOfTheScale(int fifths, double width)
    {
        var columns = StaffColumns.Create(fifths, StaffDegrees.Columns, width);

        Assert.True(columns.HeadX(0) > columns.Left);
        Assert.Equal(columns.Slot, columns.HeadX(3) - columns.HeadX(2), 6);
        Assert.True((columns.HeadX(7) + 1.7) * columns.Space < width);
    }
}
