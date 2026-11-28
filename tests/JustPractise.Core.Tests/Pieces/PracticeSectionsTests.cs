using JustPractise.Core.Pieces;

namespace JustPractise.Core.Tests.Pieces;

public sealed class PracticeSectionsTests
{
    private const int Duration = 60_000;

    private static PracticeSections Markers(params int[] markers) =>
        markers.Aggregate(PracticeSections.None, (sections, marker) => sections.AddMarker(marker, Duration));

    [Fact]
    public void WithoutMarkersThereIsOneSectionThatCannotBeSelected()
    {
        var sections = PracticeSections.None.Select(0);

        Assert.Equal(1, sections.Count);
        Assert.Null(sections.Selected);
        Assert.Equal(0, sections.StartMs(0));
        Assert.Null(sections.EndMs(0));
    }

    [Fact]
    public void MarkersSplitThePieceInOrder()
    {
        var sections = Markers(30_000, 10_000, 45_000);

        Assert.Equal([10_000, 30_000, 45_000], sections.Markers);
        Assert.Equal(4, sections.Count);
        Assert.Equal((10_000, 30_000), (sections.StartMs(1), sections.EndMs(1)));
        Assert.Null(sections.EndMs(3));
        Assert.Equal(0, sections.SectionAt(9_999));
        Assert.Equal(1, sections.SectionAt(10_000));
        Assert.Equal(3, sections.SectionAt(59_000));
    }

    [Fact]
    public void IgnoresMarkersTooCloseToAnotherOrToTheEnds()
    {
        var sections = Markers(10_000);

        Assert.Same(sections, sections.AddMarker(10_050, Duration));
        Assert.Same(sections, sections.AddMarker(50, Duration));
        Assert.Same(sections, sections.AddMarker(Duration - 50, Duration));
        Assert.NotSame(sections, sections.AddMarker(Duration - 50, durationMs: null)); // Länge noch unbekannt
    }

    [Fact]
    public void SplittingTheSelectedSectionSelectsThePartWhereItPlays()
    {
        var sections = Markers(10_000, 30_000).Select(1);

        Assert.Equal(2, sections.AddMarker(20_000, Duration).Selected);
        Assert.Equal(1, sections.AddMarker(40_000, Duration).Selected);
        Assert.Equal(2, sections.AddMarker(5_000, Duration).Selected);
    }

    [Fact]
    public void RemovingAMarkerMergesItsNeighbours()
    {
        var sections = Markers(10_000, 30_000, 45_000);

        Assert.Equal([10_000, 45_000], sections.RemoveMarker(1).Markers);
        Assert.Equal(1, sections.Select(2).RemoveMarker(1).Selected);
        Assert.Equal(1, sections.Select(1).RemoveMarker(1).Selected);
        Assert.Equal(2, sections.Select(3).RemoveMarker(1).Selected);
        Assert.Equal(0, sections.Select(0).RemoveMarker(1).Selected);
    }

    [Fact]
    public void RemovingTheLastMarkerSelectsTheWholePiece()
    {
        var sections = Markers(10_000).Select(1).RemoveMarker(0);

        Assert.Empty(sections.Markers);
        Assert.Null(sections.Selected);
    }

    [Fact]
    public void MovingAMarkerStopsShortOfItsNeighbours()
    {
        var sections = Markers(10_000, 30_000).Select(1);

        Assert.Equal([10_000, 12_345], sections.MoveMarker(1, 12_345, Duration).Markers);
        Assert.Equal([10_000, 10_000 + PracticeSections.MinLengthMs], sections.MoveMarker(1, 5_000, Duration).Markers);
        Assert.Equal([PracticeSections.MinLengthMs, 30_000], sections.MoveMarker(0, -500, Duration).Markers);
        Assert.Equal([10_000, Duration - PracticeSections.MinLengthMs], sections.MoveMarker(1, 99_000, Duration).Markers);
        Assert.Equal(1, sections.MoveMarker(1, 12_345, Duration).Selected);
    }

    [Fact]
    public void ReadsSectionsSortedAndWithoutNonsense()
    {
        var settings = new FileSettings
        {
            Sections = [new() { StartMs = 0 }, new() { StartMs = 30_000 }, new() { StartMs = 10_000 }, new() { StartMs = 10_000 }, new() { StartMs = -5 }],
            Selected = 7,
        };

        var sections = PracticeSections.From(settings);

        Assert.Equal([10_000, 30_000], sections.Markers);
        Assert.Null(sections.Selected);
    }
}
