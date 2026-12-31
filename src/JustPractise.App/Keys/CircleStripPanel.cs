using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Keys;

/// <summary>
/// Der aufgeklappte Quintenzirkel (Kinder: Zirkel mit seinen Knöpfen, Tabs mit Noten und Akkorden). Die Tabs stehen neben
/// dem Zirkel, in schmalen Fenstern darunter. Der Zirkel nutzt die sichtbare Höhe, wird aber nie so klein, dass man die Felder nicht mehr trifft.
/// Ist er ausgeblendet, gehört die ganze Fläche den Noten.
/// </summary>
public sealed class CircleStripPanel : Panel
{
    public static readonly StyledProperty<double> ViewportHeightProperty = AvaloniaProperty.Register<CircleStripPanel, double>(nameof(ViewportHeight));

    /// <summary>
    /// Was neben dem Zirkel steht, bekommt nur die sichtbare Höhe und scrollt selbst, was nicht hineinpasst; sonst wird
    /// es so hoch, wie es ist, und die ganze Karte scrollt.
    /// </summary>
    public static readonly StyledProperty<bool> KeepsHeightProperty = AvaloniaProperty.Register<CircleStripPanel, bool>(nameof(KeepsHeight));

    /// <summary>Platz links und rechts vom Zirkel, damit die Knöpfe in seinen Ecken kein Feld verdecken.</summary>
    public static readonly Thickness CornerRoom = new(12, 0);

    private const double MinSide = 290;
    private const double MaxSide = 420;

    /// <summary>So viel brauchen Noten und Akkorde neben dem Zirkel mindestens.</summary>
    private const double MinDetails = 360;

    /// <summary>So hoch sind die Noten ohne den Zirkel mindestens: Einstellungen und eine Zeile.</summary>
    private const double MinEnlarged = 150;
    private const double ColumnGap = 16;
    private const double RowGap = 8;

    static CircleStripPanel() => AffectsMeasure<CircleStripPanel>(ViewportHeightProperty, KeepsHeightProperty);

    public double ViewportHeight
    {
        get => GetValue(ViewportHeightProperty);
        set => SetValue(ViewportHeightProperty, value);
    }

    public bool KeepsHeight
    {
        get => GetValue(KeepsHeightProperty);
        set => SetValue(KeepsHeightProperty, value);
    }

    private double VisibleHeight => double.IsFinite(ViewportHeight) ? Math.Max(ViewportHeight, MinSide) : MinSide;

    private static double Corners => CornerRoom.Left + CornerRoom.Right;

    private static bool IsBeside(double width) => width >= MinSide + Corners + ColumnGap + MinDetails;

    private double Side(double width) => IsBeside(width)
        ? Math.Clamp(ViewportHeight, MinSide, Math.Min(MaxSide, width - Corners - ColumnGap - MinDetails))
        : Math.Min(width - Corners, MinSide);

    private Control Circle => Children[0];

    private Control Details => Children[1];

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 1000 : availableSize.Width;
        if (!Circle.IsVisible)
        {
            var height = double.IsFinite(ViewportHeight) ? Math.Max(ViewportHeight, MinEnlarged) : MinSide;
            Details.Measure(new Size(width, height));
            return new Size(width, height);
        }

        var side = Side(width);
        Circle.Measure(new Size(side + Corners, side));
        Details.Measure(new Size(IsBeside(width) ? width - side - Corners - ColumnGap : width, KeepsHeight ? VisibleHeight : double.PositiveInfinity));
        var details = Details.DesiredSize.Height;
        return new Size(width, IsBeside(width) ? Math.Max(side, details) : side + RowGap + details);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (!Circle.IsVisible)
        {
            Details.Arrange(new Rect(finalSize));
            return finalSize;
        }

        var side = Side(finalSize.Width);
        var details = Details.DesiredSize.Height;
        if (IsBeside(finalSize.Width))
        {
            // Beides beginnt oben, damit die Tabs beim Wechseln nicht springen.
            var top = Math.Max(0, (finalSize.Height - Math.Max(side, details)) / 2);
            var x = side + Corners + ColumnGap;
            Circle.Arrange(new Rect(0, top, side + Corners, side));
            Details.Arrange(new Rect(x, top, finalSize.Width - x, details));
        }
        else
        {
            Circle.Arrange(new Rect((finalSize.Width - side - Corners) / 2, 0, side + Corners, side));
            Details.Arrange(new Rect(0, side + RowGap, finalSize.Width, details));
        }

        return finalSize;
    }
}
