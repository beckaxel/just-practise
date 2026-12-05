using Avalonia;
using Avalonia.Controls;
using JustPractise.Core.Workspace;

namespace JustPractise.App.Workspace;

/// <summary>
/// Das Raster des Arbeitsbereichs: sechs Spalten gleicher Breite, die Zeilen im goldenen Schnitt niedriger als eine
/// Spalte breit. Die Kinder fließen in ihrer Reihenfolge lückenlos hinein (siehe <see cref="TileGrid"/>); ihre Größe
/// steht in <see cref="ColumnSpanProperty"/> und <see cref="RowSpanProperty"/>. Die Höhe wächst mit den Zeilen, die
/// Breite ist immer die verfügbare: Waagerecht wird nie gescrollt. Ist der Bereich für sechs Spalten zu schmal, gibt es
/// drei (im Notfall eine), und die Kacheln werden im selben Verhältnis schmaler.
/// </summary>
public sealed class TileGridPanel : Panel
{
    public static readonly AttachedProperty<int> ColumnSpanProperty =
        AvaloniaProperty.RegisterAttached<TileGridPanel, Control, int>("ColumnSpan", 1);

    public static readonly AttachedProperty<int> RowSpanProperty =
        AvaloniaProperty.RegisterAttached<TileGridPanel, Control, int>("RowSpan", 1);

    /// <summary>Abstand zwischen den Kacheln.</summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<TileGridPanel, double>(nameof(Spacing), 16);

    /// <summary>Schmaler als das wird keine Spalte; sonst rückt das Raster auf eine Spalte zusammen.</summary>
    public static readonly StyledProperty<double> MinColumnWidthProperty =
        AvaloniaProperty.Register<TileGridPanel, double>(nameof(MinColumnWidth), 120);

    static TileGridPanel()
    {
        AffectsParentMeasure<TileGridPanel>(ColumnSpanProperty, RowSpanProperty);
        AffectsMeasure<TileGridPanel>(SpacingProperty, MinColumnWidthProperty);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public double MinColumnWidth
    {
        get => GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    public static int GetColumnSpan(Control control) => (control ?? throw new ArgumentNullException(nameof(control))).GetValue(ColumnSpanProperty);

    public static void SetColumnSpan(Control control, int value) => (control ?? throw new ArgumentNullException(nameof(control))).SetValue(ColumnSpanProperty, value);

    public static int GetRowSpan(Control control) => (control ?? throw new ArgumentNullException(nameof(control))).GetValue(RowSpanProperty);

    public static void SetRowSpan(Control control, int value) => (control ?? throw new ArgumentNullException(nameof(control))).SetValue(RowSpanProperty, value);

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : WorkspaceLayout.Columns * (MinColumnWidth + Spacing);
        var layout = Compute(width);
        for (var i = 0; i < layout.Placements.Count; i++)
        {
            Children[i].Measure(layout.Rect(layout.Placements[i]).Size);
        }

        return new Size(width, layout.Height);
    }

    /// <summary>Spalten beim letzten Anordnen: sechs, in einem schmalen Bereich drei oder eine.</summary>
    public int ColumnCount { get; private set; } = WorkspaceLayout.Columns;

    /// <summary>Breite einer Spalte und Höhe einer Zeile beim letzten Anordnen; zum Ändern der Größe per Ziehen.</summary>
    public Size CellSize { get; private set; }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var layout = Compute(finalSize.Width);
        ColumnCount = layout.Columns;
        CellSize = new Size(layout.ColumnWidth, layout.RowHeight);
        for (var i = 0; i < layout.Placements.Count; i++)
        {
            Children[i].Arrange(layout.Rect(layout.Placements[i]));
        }

        return new Size(finalSize.Width, Math.Max(finalSize.Height, layout.Height));
    }

    private GridLayout Compute(double width)
    {
        var spacing = Spacing;
        var columns = TileGrid.ColumnsFor(width, MinColumnWidth, spacing);
        var columnWidth = Math.Max(0, (width - (columns - 1) * spacing) / columns);
        var rowHeight = columnWidth / WorkspaceLayout.GoldenRatio;
        var (placements, rows) = TileGrid.Place(
            [.. Children.Select(child => columns == WorkspaceLayout.Columns
                ? (GetColumnSpan(child), GetRowSpan(child))
                : (TileGrid.Narrowed(GetColumnSpan(child), columns), GetRowSpan(child)))],
            columns);
        var height = rows == 0 ? 0 : rows * rowHeight + (rows - 1) * spacing;
        return new GridLayout(columns, placements, columnWidth, rowHeight, spacing, height);
    }

    private sealed record GridLayout(
        int Columns,
        IReadOnlyList<TilePlacement> Placements, double ColumnWidth, double RowHeight, double Spacing, double Height)
    {
        public Rect Rect(TilePlacement placement) => new(
            placement.Column * (ColumnWidth + Spacing),
            placement.Row * (RowHeight + Spacing),
            placement.Columns * ColumnWidth + (placement.Columns - 1) * Spacing,
            placement.Rows * RowHeight + (placement.Rows - 1) * Spacing);
    }
}
