namespace JustPractise.Core.Workspace;

/// <summary>
/// Die eingeschalteten Werkzeuge im Arbeitsbereich, in ihrer Reihenfolge. Sie fließen lückenlos in ein Raster aus
/// <see cref="Columns"/> Spalten (siehe <see cref="TileGrid"/>).
/// </summary>
public sealed record WorkspaceLayout
{
    /// <summary>
    /// Das Raster hat sechs Spalten: So gehen Hälften, Drittel und die ganze Breite, und drei Werkzeuge passen
    /// nebeneinander.
    /// </summary>
    public const int Columns = 6;

    /// <summary>Zeilenhöhe im goldenen Schnitt zur Spaltenbreite: Zeilenhöhe = Spaltenbreite ÷ φ.</summary>
    public static readonly double GoldenRatio = (1 + Math.Sqrt(5)) / 2;

    public WorkspaceLayout(IEnumerable<ToolTile> tiles)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        Tiles = Normalize(tiles);
    }

    /// <summary>
    /// Das Grundlayout: oben der Player über die ganze Breite und vier Zeilen hoch, darunter Metronom, Stimmgerät und
    /// Übetimer nebeneinander, je 2 × 2.
    /// </summary>
    public static WorkspaceLayout Default { get; } = new([
        new ToolTile(ToolKind.Player, 6, 4),
        new ToolTile(ToolKind.Metronome, 2, 2),
        new ToolTile(ToolKind.Tuner, 2, 2),
        new ToolTile(ToolKind.Timer, 2, 2),
    ]);

    /// <summary>Die Größe eines Werkzeugs im Grundlayout; damit kommt es beim ersten Einschalten.</summary>
    public static ToolTile DefaultTile(ToolKind tool) =>
        Default.Tiles.FirstOrDefault(tile => tile.Tool == tool) ?? ToolTile.Minimum(tool);

    /// <summary>Die Kacheln in ihrer Reihenfolge; jedes Werkzeug höchstens einmal, der Player immer.</summary>
    public IReadOnlyList<ToolTile> Tiles { get; }

    public bool Contains(ToolKind tool) => Tiles.Any(tile => tile.Tool == tool);

    /// <summary>Das Layout aus <c>device.json</c>; ohne gespeichertes Layout das Grundlayout.</summary>
    public static WorkspaceLayout From(WorkspaceState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Tiles is { } tiles ? new WorkspaceLayout(tiles.Select(tile => tile.ToTile()).OfType<ToolTile>()) : Default;
    }

    /// <summary>Schaltet ein Werkzeug ein: Es kommt ans Ende. Ist es schon an, bleibt alles, wie es ist.</summary>
    public WorkspaceLayout With(ToolTile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        return Contains(tile.Tool) ? this : new WorkspaceLayout([.. Tiles, tile]);
    }

    /// <summary>Schaltet ein Werkzeug aus; der Player bleibt immer.</summary>
    public WorkspaceLayout Without(ToolKind tool) =>
        tool == ToolKind.Player || !Contains(tool) ? this : new WorkspaceLayout(Tiles.Where(tile => tile.Tool != tool));

    /// <summary>
    /// Für <c>device.json</c>; <paramref name="off"/> sind die zuletzt benutzten Größen ausgeschalteter Werkzeuge. Das
    /// Grundlayout ohne abweichende Größen wird nicht gespeichert.
    /// </summary>
    public WorkspaceState ToState(IEnumerable<ToolTile> off)
    {
        var offStates = off.Where(tile => !Contains(tile.Tool) && tile != DefaultTile(tile.Tool)).Select(TileState.From).ToList();
        return new WorkspaceState
        {
            Tiles = Tiles.SequenceEqual(Default.Tiles) ? null : [.. Tiles.Select(TileState.From)],
            Off = offStates,
        };
    }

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
            result.Insert(0, new ToolTile(ToolKind.Player, Columns, 4));
        }

        return result;
    }
}
