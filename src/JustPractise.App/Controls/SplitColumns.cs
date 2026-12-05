using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Zwei Teile nebeneinander, wenn die Breite für zwei Spalten reicht, sonst untereinander. Steht in XAML ein drittes
/// Kind zwischen den beiden, ist es der Strich zwischen den Spalten (z. B. ein schmaler Border); untereinander fällt er weg. So passen sich die Einstellungen eines Werkzeugs an die Breite seiner Kachel an, ohne dass
/// waagerecht gescrollt werden muss.
/// </summary>
public sealed class SplitColumns : Panel
{
    /// <summary>Schmaler als das wird keine der beiden Spalten.</summary>
    public static readonly StyledProperty<double> MinColumnWidthProperty =
        AvaloniaProperty.Register<SplitColumns, double>(nameof(MinColumnWidth), 400);

    /// <summary>Abstand zwischen den Spalten; in seiner Mitte steht der Strich.</summary>
    public static readonly StyledProperty<double> GapProperty =
        AvaloniaProperty.Register<SplitColumns, double>(nameof(Gap), 40);

    /// <summary>Abstand zwischen den Teilen, wenn sie untereinander stehen.</summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<SplitColumns, double>(nameof(Spacing), 14);

    private bool _sideBySide;

    static SplitColumns()
    {
        AffectsMeasure<SplitColumns>(MinColumnWidthProperty, GapProperty, SpacingProperty);
    }

    public double MinColumnWidth
    {
        get => GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    public double Gap
    {
        get => GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (left, divider, right) = Parts();
        _sideBySide = SideBySide(availableSize.Width);
        if (_sideBySide)
        {
            var column = new Size(ColumnWidth(availableSize.Width), availableSize.Height);
            left?.Measure(column);
            right?.Measure(column);
            divider?.Measure(new Size(Gap, availableSize.Height));
            return new Size(availableSize.Width, Math.Max(HeightOf(left), HeightOf(right)));
        }

        var full = new Size(availableSize.Width, double.PositiveInfinity);
        left?.Measure(full);
        right?.Measure(full);
        divider?.Measure(default);
        var both = left is not null && right is not null ? Spacing : 0;
        var width = Math.Max(left?.DesiredSize.Width ?? 0, right?.DesiredSize.Width ?? 0);
        return new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : width, HeightOf(left) + both + HeightOf(right));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (left, divider, right) = Parts();
        if (_sideBySide)
        {
            var width = ColumnWidth(finalSize.Width);
            left?.Arrange(new Rect(0, 0, width, finalSize.Height));
            divider?.Arrange(new Rect(width, 0, Gap, finalSize.Height));
            right?.Arrange(new Rect(width + Gap, 0, width, finalSize.Height));
            return finalSize;
        }

        left?.Arrange(new Rect(0, 0, finalSize.Width, HeightOf(left)));
        divider?.Arrange(default);
        var top = left is null ? 0 : HeightOf(left) + Spacing;
        right?.Arrange(new Rect(0, top, finalSize.Width, HeightOf(right)));
        return finalSize;
    }

    /// <summary>Links, Strich und rechts; mit nur zwei Kindern gibt es keinen Strich. Unsichtbare Teile zählen nicht.</summary>
    private (Control? Left, Control? Divider, Control? Right) Parts()
    {
        static Control? Shown(Control control) => control.IsVisible ? control : null;
        return Children.Count switch
        {
            2 => (Shown(Children[0]), null, Shown(Children[1])),
            3 => (Shown(Children[0]), Children[1], Shown(Children[2])),
            _ => throw new InvalidOperationException("SplitColumns braucht zwei Teile, wahlweise mit einem Strich dazwischen."),
        };
    }

    private static double HeightOf(Control? control) => control?.DesiredSize.Height ?? 0;

    private bool SideBySide(double width) => double.IsFinite(width) && width >= 2 * MinColumnWidth + Gap;

    private double ColumnWidth(double width) => (width - Gap) / 2;
}
