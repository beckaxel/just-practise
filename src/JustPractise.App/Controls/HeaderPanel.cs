using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Drei Blöcke in einer Reihe: der erste ganz links, der zweite genau in der Mitte, der dritte ganz rechts. Ein Block mit
/// <see cref="Layoutable.MaxWidth"/> ist so breit; wird es eng, geben diese Blöcke bis zu ihrer
/// <see cref="Layoutable.MinWidth"/> nach. Reicht auch das nicht, rückt der mittlere zur Seite.
/// </summary>
public sealed class HeaderPanel : Panel
{
    private const double Gap = 12;

    protected override Size MeasureOverride(Size availableSize)
    {
        var widths = Widths(availableSize.Width);
        for (var i = 0; i < Children.Count; i++)
        {
            Children[i].Measure(new Size(widths[i], availableSize.Height));
        }

        return new Size(
            double.IsInfinity(availableSize.Width) ? Needed(widths) : availableSize.Width,
            Children.Select(child => child.DesiredSize.Height).DefaultIfEmpty().Max());
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var widths = Widths(finalSize.Width);
        var right = finalSize.Width - widths[2];
        var middle = Math.Max(widths[0] + Gap, Math.Min((finalSize.Width - widths[1]) / 2, right - Gap - widths[1]));
        Children[0].Arrange(new Rect(0, 0, widths[0], finalSize.Height));
        Children[1].Arrange(new Rect(middle, 0, widths[1], finalSize.Height));
        Children[2].Arrange(new Rect(right, 0, widths[2], finalSize.Height));
        return finalSize;
    }

    /// <summary>So breit muss die Reihe sein, damit der mittlere Block in der Mitte Platz hat.</summary>
    private static double Needed(double[] widths) => widths[1] + (2 * (Gap + Math.Max(widths[0], widths[2])));

    private double[] Widths(double available)
    {
        var widest = new double[Children.Count];
        var narrowest = new double[Children.Count];
        for (var i = 0; i < widest.Length; i++)
        {
            var child = Children[i];
            if (double.IsInfinity(child.MaxWidth))
            {
                child.Measure(Size.Infinity);
                widest[i] = narrowest[i] = child.DesiredSize.Width;
            }
            else
            {
                (widest[i], narrowest[i]) = (child.MaxWidth, child.MinWidth);
            }
        }

        var (most, least) = (Needed(widest), Needed(narrowest));
        var share = most <= available || most <= least ? 0 : Math.Min(1, (most - available) / (most - least));
        return [.. widest.Zip(narrowest, (wide, narrow) => wide - (share * (wide - narrow)))];
    }
}
