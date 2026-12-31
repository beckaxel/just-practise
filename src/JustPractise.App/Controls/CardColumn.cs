using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Stellt Karten untereinander. Eine davon (<see cref="Filler"/>) nimmt alle Höhe, die die anderen von
/// <see cref="ViewportHeight"/> übrig lassen; die anderen sind so hoch wie ihr Inhalt.
/// </summary>
/// <remarks>
/// Bleibt weniger als <see cref="MinFillHeight"/> übrig, wird die Spalte höher als der sichtbare Bereich. Sie gehört
/// deshalb in einen ScrollViewer, dessen Höhe <see cref="ViewportHeight"/> angibt.
/// </remarks>
public sealed class CardColumn : Panel
{
    public static readonly StyledProperty<Control?> FillerProperty = AvaloniaProperty.Register<CardColumn, Control?>(nameof(Filler));

    public static readonly StyledProperty<double> ViewportHeightProperty = AvaloniaProperty.Register<CardColumn, double>(nameof(ViewportHeight));

    public const double MinFillHeight = 240;

    static CardColumn() => AffectsMeasure<CardColumn>(FillerProperty, ViewportHeightProperty);

    public Control? Filler
    {
        get => GetValue(FillerProperty);
        set => SetValue(FillerProperty, value);
    }

    public double ViewportHeight
    {
        get => GetValue(ViewportHeightProperty);
        set => SetValue(ViewportHeightProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var used = 0.0;
        var width = 0.0;
        foreach (var child in Children.Where(child => child != Filler))
        {
            child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
            used += child.DesiredSize.Height;
            width = Math.Max(width, child.DesiredSize.Width);
        }

        var fill = FillHeight(ViewportHeight, used);
        Filler?.Measure(new Size(availableSize.Width, fill));
        return new Size(Math.Max(width, Filler?.DesiredSize.Width ?? 0), used + fill);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var fill = FillHeight(finalSize.Height, Children.Where(child => child != Filler).Sum(child => child.DesiredSize.Height));
        var y = 0.0;
        foreach (var child in Children)
        {
            var height = child == Filler ? fill : child.DesiredSize.Height;
            child.Arrange(new Rect(0, y, finalSize.Width, height));
            y += height;
        }

        return finalSize;
    }

    private double FillHeight(double height, double used) => Filler is null ? 0 : Math.Max(MinFillHeight, height - used);
}
