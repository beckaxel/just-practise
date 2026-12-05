using JustPractise.Core.Workspace;

namespace JustPractise.Core.Tests.Workspace;

public sealed class WorkspaceLayoutTests
{
    [Fact]
    public void TheDefaultLayoutHasThePlayerOnTopAndAllTools()
    {
        var tiles = WorkspaceLayout.Default.Tiles;

        Assert.Equal([ToolKind.Player, ToolKind.Metronome, ToolKind.Tuner, ToolKind.Timer], tiles.Select(tile => tile.Tool));
        Assert.Equal(new ToolTile(ToolKind.Player, 6, 4), tiles[0]);
    }

    [Fact]
    public void AddsThePlayerWhenItIsMissing()
    {
        var layout = new WorkspaceLayout([new ToolTile(ToolKind.Timer, 1, 1)]);

        Assert.Equal([ToolKind.Player, ToolKind.Timer], layout.Tiles.Select(tile => tile.Tool));
    }

    [Fact]
    public void KeepsOnlyTheFirstTileOfATool()
    {
        var layout = new WorkspaceLayout([
            new ToolTile(ToolKind.Player, 6, 4),
            new ToolTile(ToolKind.Metronome, 2, 3),
            new ToolTile(ToolKind.Metronome, 3, 2),
        ]);

        Assert.Equal([new ToolTile(ToolKind.Player, 6, 4), new ToolTile(ToolKind.Metronome, 2, 3)], layout.Tiles);
    }

    [Theory]
    [InlineData(ToolKind.Player, 1, 0, 4, 3)]
    [InlineData(ToolKind.Metronome, 7, 1, 6, 2)]
    [InlineData(ToolKind.Tuner, 0, -1, 2, 2)]
    [InlineData(ToolKind.Timer, 3, 1, 3, 1)]
    public void KeepsSizesWithinTheGridAndTheToolsMinimum(ToolKind tool, int columns, int rows, int expectedColumns, int expectedRows)
    {
        var tile = new ToolTile(tool, columns, rows);
        var layout = new WorkspaceLayout(tool == ToolKind.Player ? [tile] : [new ToolTile(ToolKind.Player, 6, 4), tile]);

        Assert.Equal(new ToolTile(tool, expectedColumns, expectedRows), layout.Tiles[^1]);
    }

    [Fact]
    public void DropsUnknownTools()
    {
        var layout = new WorkspaceLayout([new ToolTile((ToolKind)99, 1, 1)]);

        Assert.Equal([ToolKind.Player], layout.Tiles.Select(tile => tile.Tool));
    }

    [Fact]
    public void AddsAToolAtTheEndAndRemovesItAgain()
    {
        var layout = WorkspaceLayout.Default.Without(ToolKind.Metronome);
        Assert.Equal([ToolKind.Player, ToolKind.Tuner, ToolKind.Timer], layout.Tiles.Select(tile => tile.Tool));

        layout = layout.With(new ToolTile(ToolKind.Metronome, 3, 3));
        Assert.Equal(new ToolTile(ToolKind.Metronome, 3, 3), layout.Tiles[^1]);
        Assert.Same(layout, layout.With(new ToolTile(ToolKind.Metronome, 2, 2)));
    }

    [Fact]
    public void ThePlayerCannotBeRemoved() =>
        Assert.Same(WorkspaceLayout.Default, WorkspaceLayout.Default.Without(ToolKind.Player));

    [Fact]
    public void TheDefaultLayoutIsNotStored()
    {
        var state = WorkspaceLayout.Default.ToState([]);

        Assert.True(state.IsDefault);
        Assert.Same(WorkspaceLayout.Default, WorkspaceLayout.From(state));
    }

    [Fact]
    public void StoresOrderSizesAndTheSizesOfToolsThatAreOff()
    {
        var layout = new WorkspaceLayout([new ToolTile(ToolKind.Player, 6, 5), new ToolTile(ToolKind.Timer, 2, 1)]);

        var state = layout.ToState([new ToolTile(ToolKind.Metronome, 3, 2), new ToolTile(ToolKind.Tuner, 2, 2), new ToolTile(ToolKind.Timer, 2, 2)]);

        Assert.Equal(["player", "timer"], state.Tiles!.Select(tile => tile.Tool));
        Assert.Equal(5, state.Tiles![0].Rows);
        Assert.Equal([new TileState { Tool = "metronome", Columns = 3, Rows = 2 }], state.Off);
        Assert.Equal(layout.Tiles, WorkspaceLayout.From(state).Tiles);
    }

    [Fact]
    public void DropsUnknownToolNamesFromAStoredLayout()
    {
        var state = new WorkspaceState { Tiles = [new TileState { Tool = "notes", Columns = 2 }, new TileState { Tool = "tuner", Columns = 3, Rows = 2 }] };

        Assert.Equal([new ToolTile(ToolKind.Player, 6, 4), new ToolTile(ToolKind.Tuner, 3, 2)], WorkspaceLayout.From(state).Tiles);
    }
}
