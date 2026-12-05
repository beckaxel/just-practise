namespace JustPractise.Core.Workspace;

/// <summary>Wo eine Kachel im Raster liegt: Zeile und Spalte ihrer linken oberen Ecke, dazu ihre Größe.</summary>
public readonly record struct TilePlacement(int Row, int Column, int Columns, int Rows);

/// <summary>
/// Legt Kacheln lückenlos in ein Raster mit fester Spaltenzahl: der Reihe nach, zeilenweise von links nach rechts,
/// jede an die erste Stelle, an der sie Platz hat. Eine spätere, schmale Kachel rückt so in eine Lücke nach, die eine
/// breite davor gelassen hat. Ist das Raster schmaler als eine Kachel, wird sie auf die Spaltenzahl begrenzt.
/// </summary>
public static class TileGrid
{
    /// <summary>
    /// Die Spaltenzahl für eine Breite: sechs, solange jede Spalte mindestens <paramref name="minColumnWidth"/> breit
    /// ist, sonst drei, im Notfall eine.
    /// </summary>
    public static int ColumnsFor(double width, double minColumnWidth, double spacing)
    {
        foreach (var columns in (int[])[WorkspaceLayout.Columns, WorkspaceLayout.Columns / 2])
        {
            if ((width - (columns - 1) * spacing) / columns >= minColumnWidth)
            {
                return columns;
            }
        }

        return 1;
    }

    /// <summary>
    /// Eine Breite aus dem vollen Raster in einem schmaleren: Sie schrumpft im selben Verhältnis wie die Spaltenzahl
    /// (aufgerundet). Die Zeilen bleiben, denn mit breiteren Spalten sind sie auch höher; so werden Kacheln in einem
    /// schmalen Fenster nicht winzig.
    /// </summary>
    public static int Narrowed(int span, int columns) =>
        Math.Max(1, (int)Math.Ceiling((double)span * columns / WorkspaceLayout.Columns));

    /// <summary>Die Lage jeder Kachel in derselben Reihenfolge, dazu die Zahl der belegten Zeilen.</summary>
    public static (IReadOnlyList<TilePlacement> Placements, int RowCount) Place(
        IReadOnlyList<(int Columns, int Rows)> tiles, int columns)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);

        var occupied = new List<bool[]>();
        var placements = new List<TilePlacement>(tiles.Count);
        var rowCount = 0;
        foreach (var (wanted, height) in tiles)
        {
            var width = Math.Clamp(wanted, 1, columns);
            var rows = Math.Max(height, 1);
            var (row, column) = FirstFree(occupied, columns, width, rows);
            for (var r = row; r < row + rows; r++)
            {
                while (occupied.Count <= r)
                {
                    occupied.Add(new bool[columns]);
                }

                Array.Fill(occupied[r], true, column, width);
            }

            placements.Add(new TilePlacement(row, column, width, rows));
            rowCount = Math.Max(rowCount, row + rows);
        }

        return (placements, rowCount);
    }

    private static (int Row, int Column) FirstFree(List<bool[]> occupied, int columns, int width, int rows)
    {
        for (var row = 0; ; row++)
        {
            for (var column = 0; column + width <= columns; column++)
            {
                if (Fits(occupied, row, column, width, rows))
                {
                    return (row, column);
                }
            }
        }
    }

    private static bool Fits(List<bool[]> occupied, int row, int column, int width, int rows)
    {
        for (var r = row; r < row + rows && r < occupied.Count; r++)
        {
            for (var c = column; c < column + width; c++)
            {
                if (occupied[r][c])
                {
                    return false;
                }
            }
        }

        return true;
    }
}
