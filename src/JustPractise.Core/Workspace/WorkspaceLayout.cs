namespace JustPractise.Core.Workspace;

/// <summary>
/// Die eingeschalteten Werkzeuge im Arbeitsbereich, in ihrer Reihenfolge. Sie fließen lückenlos in ein Raster aus
/// <see cref="Columns"/> Spalten (siehe <see cref="TileGrid"/>).
/// </summary>
public sealed record WorkspaceLayout
{
    /// <summary>Das Grundraster hat zwei Spalten.</summary>
    public const int Columns = 2;

    /// <summary>Zeilenhöhe im goldenen Schnitt zur Spaltenbreite: Zeilenhöhe = Spaltenbreite ÷ φ.</summary>
    public static readonly double GoldenRatio = (1 + Math.Sqrt(5)) / 2;

    public WorkspaceLayout(IEnumerable<ToolTile> tiles)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        Tiles = Normalize(tiles);
    }

    /// <summary>
    /// Das Grundlayout: oben der Player über beide Spalten, darunter Metronom und Stimmgerät nebeneinander, darunter der
    /// Übetimer.
    /// </summary>
    public static WorkspaceLayout Default { get; } = new([
        new ToolTile(ToolKind.Player, 2, 1),
        new ToolTile(ToolKind.Metronome, 1, 1),
        new ToolTile(ToolKind.Tuner, 1, 1),
        new ToolTile(ToolKind.Timer, 1, 1),
    ]);

    /// <summary>Die Kacheln in ihrer Reihenfolge; jedes Werkzeug höchstens einmal, der Player immer.</summary>
    public IReadOnlyList<ToolTile> Tiles { get; }

    public bool Contains(ToolKind tool) => Tiles.Any(tile => tile.Tool == tool);

    /// <summary>
    /// Jedes Werkzeug nur einmal (das erste zählt), jede Größe im Rahmen, und ohne Player kommt er an den Anfang.
    /// </summary>
    private static List<ToolTile> Normalize(IEnumerable<ToolTile> tiles)
    {
        var result = new List<ToolTile>();
        foreach (var tile in tiles)
        {
            if (Enum.IsDefined(tile.Tool) && result.TrueForAll(other => other.Tool != tile.Tool))
            {
                result.Add(tile.Clamped());
            }
        }

        if (result.TrueForAll(tile => tile.Tool != ToolKind.Player))
        {
            result.Insert(0, new ToolTile(ToolKind.Player, 2, 1));
        }

        return result;
    }
}
