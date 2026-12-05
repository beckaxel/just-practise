namespace JustPractise.Core.Workspace;

/// <summary>Ein Werkzeug als Kachel: so viele Spalten breit und Zeilen hoch.</summary>
public sealed record ToolTile(ToolKind Tool, int Columns, int Rows)
{
    /// <summary>Die kleinste Kachel, die das Werkzeug erlaubt; der Player braucht wegen der Wellenform zwei Spalten.</summary>
    public static ToolTile Minimum(ToolKind tool) => new(tool, tool == ToolKind.Player ? 2 : 1, 1);

    /// <summary>Hält die Größe im Raster und über der Mindestgröße des Werkzeugs.</summary>
    public ToolTile Clamped()
    {
        var minimum = Minimum(Tool);
        var columns = Math.Clamp(Columns, minimum.Columns, WorkspaceLayout.Columns);
        var rows = Math.Max(Rows, minimum.Rows);
        return columns == Columns && rows == Rows ? this : this with { Columns = columns, Rows = rows };
    }
}
