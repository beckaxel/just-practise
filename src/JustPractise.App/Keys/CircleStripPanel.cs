using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Keys;

/// <summary>
/// Der aufgeklappte Quintenzirkel (Kinder: Zirkel, Knöpfe, Noten und Akkorde). Knöpfe und Noten stehen neben dem Zirkel;
/// in schmalen Fenstern steht alles untereinander, die Knöpfe zuerst. Der Zirkel nutzt die sichtbare Höhe, wird aber nie so klein, dass man die Felder nicht mehr trifft.
/// </summary>
public sealed class CircleStripPanel : Panel
{
    public static readonly StyledProperty<double> ViewportHeightProperty = AvaloniaProperty.Register<CircleStripPanel, double>(nameof(ViewportHeight));

    private const double MinSide = 290;
    private const double MaxSide = 420;

    /// <summary>So viel brauchen Noten und Akkorde neben dem Zirkel mindestens.</summary>
    private const double MinDetails = 360;
    private const double ColumnGap = 24;
    private const double RowGap = 8;

    static CircleStripPanel() => AffectsMeasure<CircleStripPanel>(ViewportHeightProperty);

    public double ViewportHeight
    {
        get => GetValue(ViewportHeightProperty);
        set => SetValue(ViewportHeightProperty, value);
    }

    private static bool IsBeside(double width) => width >= MinSide + ColumnGap + MinDetails;

    private double Side(double width) => IsBeside(width)
        ? Math.Clamp(ViewportHeight, MinSide, Math.Min(MaxSide, width - ColumnGap - MinDetails))
        : Math.Min(width, MinSide);

    private Control Circle => Children[0];

    private Control Buttons => Children[1];

    private Control Details => Children[2];

    /// <summary>So hoch sind Knöpfe und Noten zusammen.</summary>
    private double ColumnHeight => Buttons.DesiredSize.Height + RowGap + Details.DesiredSize.Height;

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 1000 : availableSize.Width;
        var side = Side(width);
        var column = new Size(IsBeside(width) ? width - side - ColumnGap : width, double.PositiveInfinity);
        Circle.Measure(new Size(side, side));
        Buttons.Measure(column);
        Details.Measure(column);
        return new Size(width, IsBeside(width) ? Math.Max(side, ColumnHeight) : side + RowGap + ColumnHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var side = Side(finalSize.Width);
        var (buttons, details) = (Buttons.DesiredSize.Height, Details.DesiredSize.Height);
        if (IsBeside(finalSize.Width))
        {
            // Beides beginnt oben, damit die Knöpfe beim Wechseln der Tonart nicht springen.
            var top = Math.Max(0, (finalSize.Height - Math.Max(side, ColumnHeight)) / 2);
            var x = side + ColumnGap;
            Circle.Arrange(new Rect(0, top, side, side));
            Buttons.Arrange(new Rect(x, top, finalSize.Width - x, buttons));
            Details.Arrange(new Rect(x, top + buttons + RowGap, finalSize.Width - x, details));
        }
        else
        {
            Buttons.Arrange(new Rect(0, 0, finalSize.Width, buttons));
            Circle.Arrange(new Rect((finalSize.Width - side) / 2, buttons + RowGap, side, side));
            Details.Arrange(new Rect(0, buttons + side + (2 * RowGap), finalSize.Width, details));
        }

        return finalSize;
    }
}
