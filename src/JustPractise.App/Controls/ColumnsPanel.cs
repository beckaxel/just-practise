using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Verteilt seine Kinder abwechselnd auf zwei Spalten, wenn jede mindestens <see cref="MinColumnWidth"/> breit wird,
/// sonst stehen sie untereinander. Jede Spalte rückt für sich auf, es entstehen also keine Lücken.
/// </summary>
public sealed class ColumnsPanel : Panel
{
    private const double Gap = 32;
    private const double RowGap = 24;

    public static readonly StyledProperty<double> MinColumnWidthProperty =
        AvaloniaProperty.Register<ColumnsPanel, double>(nameof(MinColumnWidth), 360);

    static ColumnsPanel() => AffectsMeasure<ColumnsPanel>(MinColumnWidthProperty);

    public double MinColumnWidth
    {
        get => GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? MinColumnWidth : availableSize.Width;
        var column = ColumnWidth(width);
        foreach (var child in Children)
        {
            child.Measure(new Size(column, double.PositiveInfinity));
        }

        return new Size(width, Place(width, null));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Place(finalSize.Width, (child, bounds) => child.Arrange(bounds));
        return finalSize;
    }

    private int Columns(double width) => width >= (2 * MinColumnWidth) + Gap ? 2 : 1;

    private double ColumnWidth(double width) => Columns(width) == 2 ? (width - Gap) / 2 : width;

    /// <summary>Geht die Kinder durch und sagt, wo jedes steht; gibt die Höhe der längsten Spalte zurück.</summary>
    private double Place(double width, Action<Control, Rect>? place)
    {
        var column = ColumnWidth(width);
        var bottoms = new double[Columns(width)];
        var index = 0;
        foreach (var child in Children.Where(child => child.IsVisible))
        {
            var at = index++ % bottoms.Length;
            var top = bottoms[at] > 0 ? bottoms[at] + RowGap : 0;
            place?.Invoke(child, new Rect(at * (column + Gap), top, column, child.DesiredSize.Height));
            bottoms[at] = top + child.DesiredSize.Height;
        }

        return bottoms.Max();
    }
}
