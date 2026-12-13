using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Zwei gleich breite Spalten mit einem Trennstrich dazwischen (Kinder: links, Strich, rechts). Würde eine Spalte
/// schmaler als <see cref="MinColumnWidth"/>, stehen sie untereinander, ohne Strich.
/// </summary>
public sealed class TwoColumnPanel : Panel
{
    public static readonly StyledProperty<double> MinColumnWidthProperty =
        AvaloniaProperty.Register<TwoColumnPanel, double>(nameof(MinColumnWidth), 400);

    private const double Gap = 40;
    private const double RowGap = 14;

    static TwoColumnPanel() => AffectsMeasure<TwoColumnPanel>(MinColumnWidthProperty);

    public double MinColumnWidth
    {
        get => GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? (2 * MinColumnWidth) + Gap : availableSize.Width;
        var (left, line, right) = (Children[0], Children[1], Children[2]);
        var column = new Size(ColumnWidth(width), double.PositiveInfinity);
        left.Measure(column);
        right.Measure(column);
        line.Measure(new Size(Gap, 0));
        return new Size(width, IsWide(width)
            ? Math.Max(left.DesiredSize.Height, right.DesiredSize.Height)
            : left.DesiredSize.Height + RowGap + right.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (left, line, right) = (Children[0], Children[1], Children[2]);
        var column = ColumnWidth(finalSize.Width);
        if (IsWide(finalSize.Width))
        {
            left.Arrange(new Rect(0, 0, column, finalSize.Height));
            line.Arrange(new Rect(column, 0, Gap, finalSize.Height));
            right.Arrange(new Rect(column + Gap, 0, column, finalSize.Height));
        }
        else
        {
            left.Arrange(new Rect(0, 0, column, left.DesiredSize.Height));
            line.Arrange(default);
            right.Arrange(new Rect(0, left.DesiredSize.Height + RowGap, column, right.DesiredSize.Height));
        }

        return finalSize;
    }

    private bool IsWide(double width) => width >= (2 * MinColumnWidth) + Gap;

    private double ColumnWidth(double width) => IsWide(width) ? (width - Gap) / 2 : width;
}
