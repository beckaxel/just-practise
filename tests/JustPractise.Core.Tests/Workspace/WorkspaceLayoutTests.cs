using JustPractise.Core.Workspace;

namespace JustPractise.Core.Tests.Workspace;

public sealed class WorkspaceLayoutTests
{
    [Fact]
    public void TheDefaultLayoutHasThePlayerOnTopAndAllTools()
    {
        var tiles = WorkspaceLayout.Default.Tiles;

        Assert.Equal([ToolKind.Player, ToolKind.Metronome, ToolKind.Tuner, ToolKind.Timer], tiles.Select(tile => tile.Tool));
        Assert.Equal(new ToolTile(ToolKind.Player, 2, 1), tiles[0]);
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
            new ToolTile(ToolKind.Player, 2, 1),
            new ToolTile(ToolKind.Metronome, 1, 2),
            new ToolTile(ToolKind.Metronome, 2, 1),
        ]);

        Assert.Equal([new ToolTile(ToolKind.Player, 2, 1), new ToolTile(ToolKind.Metronome, 1, 2)], layout.Tiles);
    }

    [Theory]
    [InlineData(ToolKind.Player, 1, 0, 2, 1)]
    [InlineData(ToolKind.Metronome, 3, 2, 2, 2)]
    [InlineData(ToolKind.Tuner, 0, -1, 1, 1)]
    public void KeepsSizesWithinTheGridAndTheToolsMinimum(ToolKind tool, int columns, int rows, int expectedColumns, int expectedRows)
    {
        var layout = new WorkspaceLayout([new ToolTile(ToolKind.Player, 2, 1), new ToolTile(tool, columns, rows)]);

        Assert.Equal(new ToolTile(tool, expectedColumns, expectedRows), layout.Tiles[^1]);
    }

    [Fact]
    public void DropsUnknownTools()
    {
        var layout = new WorkspaceLayout([new ToolTile((ToolKind)99, 1, 1)]);

        Assert.Equal([ToolKind.Player], layout.Tiles.Select(tile => tile.Tool));
    }
}
