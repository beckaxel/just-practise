using JustPractise.Core.Workspace;

namespace JustPractise.Core.Tests.Workspace;

public sealed class TileGridTests
{
    [Fact]
    public void PlacesTheDefaultLayoutRowByRow()
    {
        var (placements, rows) = TileGrid.Place(Sizes(WorkspaceLayout.Default), 2);

        Assert.Equal(
            [new(0, 0, 2, 1), new(1, 0, 1, 1), new(1, 1, 1, 1), new(2, 0, 1, 1)],
            placements);
        Assert.Equal(3, rows);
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
}
