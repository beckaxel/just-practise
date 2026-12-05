using JustPractise.Core.Workspace;

namespace JustPractise.Core.Tests.Workspace;

public sealed class TileGridTests
{
    [Fact]
    public void PlacesTheDefaultLayoutRowByRow()
    {
        var (placements, rows) = TileGrid.Place(Sizes(WorkspaceLayout.Default), 6);

        Assert.Equal(
            [new(0, 0, 6, 4), new(4, 0, 2, 2), new(4, 2, 2, 2), new(4, 4, 2, 2)],
            placements);
        Assert.Equal(6, rows);
    }

    [Fact]
    public void LetsANarrowTileMoveUpIntoAGapLeftByAWideOne()
    {
        var (placements, rows) = TileGrid.Place([(1, 1), (2, 1), (1, 1)], 2);

        Assert.Equal([new(0, 0, 1, 1), new(1, 0, 2, 1), new(0, 1, 1, 1)], placements);
        Assert.Equal(2, rows);
    }

    [Fact]
    public void KeepsSpaceForTilesSeveralRowsHigh()
    {
        var (placements, rows) = TileGrid.Place([(1, 2), (1, 1), (1, 1), (1, 1)], 2);

        Assert.Equal([new(0, 0, 1, 2), new(0, 1, 1, 1), new(1, 1, 1, 1), new(2, 0, 1, 1)], placements);
        Assert.Equal(3, rows);
    }

    [Fact]
    public void NarrowsWideTilesToASingleColumn()
    {
        var (placements, rows) = TileGrid.Place([(2, 1), (1, 1), (1, 2)], 1);

        Assert.Equal([new(0, 0, 1, 1), new(1, 0, 1, 1), new(2, 0, 1, 2)], placements);
        Assert.Equal(4, rows);
    }

    [Fact]
    public void AnEmptyGridHasNoRows()
    {
        var (placements, rows) = TileGrid.Place([], 2);

        Assert.Empty(placements);
        Assert.Equal(0, rows);
    }

    private static List<(int, int)> Sizes(WorkspaceLayout layout) =>
        [.. layout.Tiles.Select(tile => (tile.Columns, tile.Rows))];

    [Theory]
    [InlineData(1500, 6)]
    [InlineData(800, 6)]
    [InlineData(799, 3)]
    [InlineData(392, 3)]
    [InlineData(391, 1)]
    public void FallsBackToThreeColumnsAndThenOne(double width, int columns) =>
        Assert.Equal(columns, TileGrid.ColumnsFor(width, 120, 16));

    [Theory]
    [InlineData(6, 3, 3)]
    [InlineData(4, 3, 2)]
    [InlineData(2, 3, 1)]
    [InlineData(1, 3, 1)]
    [InlineData(6, 1, 1)]
    public void NarrowsWidthsInTheSameRatio(int span, int columns, int narrowed) =>
        Assert.Equal(narrowed, TileGrid.Narrowed(span, columns));
}
