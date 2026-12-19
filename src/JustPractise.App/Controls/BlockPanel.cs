using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Stellt Blöcke in eine Reihe: der erste ganz links, der letzte ganz rechts, dazwischen überall derselbe Abstand. Ein
/// Block mit <see cref="Layoutable.MaxWidth"/> ist so breit; wird es eng, geben diese Blöcke bis zu ihrer
/// <see cref="Layoutable.MinWidth"/> nach. Ausgeblendete zählen nicht mit.
/// </summary>
public sealed class BlockPanel : Panel
{
    private const double MinGap = 12;

    protected override Size MeasureOverride(Size availableSize)
    {
        var blocks = Blocks();
        var widths = Widths(blocks, availableSize.Width);
        for (var i = 0; i < blocks.Length; i++)
        {
            blocks[i].Measure(new Size(widths[i], availableSize.Height));
        }

        return new Size(
            double.IsInfinity(availableSize.Width) ? Needed(widths) : availableSize.Width,
            blocks.Select(block => block.DesiredSize.Height).DefaultIfEmpty().Max());
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var blocks = Blocks();
        var widths = Widths(blocks, finalSize.Width);
        var gap = Math.Max(MinGap, (finalSize.Width - widths.Sum()) / Math.Max(1, blocks.Length - 1));
        var x = 0.0;
        for (var i = 0; i < blocks.Length; i++)
        {
            blocks[i].Arrange(new Rect(x, 0, widths[i], finalSize.Height));
            x += widths[i] + gap;
        }

        return finalSize;
    }

    private Control[] Blocks() => [.. Children.Where(child => child.IsVisible)];

    private static double Needed(double[] widths) => widths.Sum() + (MinGap * Math.Max(0, widths.Length - 1));

    private static double[] Widths(Control[] blocks, double available)
    {
        var widths = new double[blocks.Length];
        for (var i = 0; i < blocks.Length; i++)
        {
            if (double.IsInfinity(blocks[i].MaxWidth))
            {
                blocks[i].Measure(Size.Infinity);
                widths[i] = blocks[i].DesiredSize.Width;
            }
            else
            {
                widths[i] = blocks[i].MaxWidth;
            }
        }

        var flexible = blocks.Where(block => !double.IsInfinity(block.MaxWidth)).Sum(block => block.MaxWidth - block.MinWidth);
        var share = flexible <= 0 ? 0 : Math.Clamp((Needed(widths) - available) / flexible, 0, 1);
        for (var i = 0; i < blocks.Length; i++)
        {
            if (!double.IsInfinity(blocks[i].MaxWidth))
            {
                widths[i] -= share * (blocks[i].MaxWidth - blocks[i].MinWidth);
            }
        }

        return widths;
    }
}
