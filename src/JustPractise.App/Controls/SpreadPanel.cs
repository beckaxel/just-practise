using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Verteilt Gruppen von Bedienelementen gleichmäßig über die Breite. Passen nicht alle in eine Reihe, stehen sie in halb
/// so vielen Spalten, im schmalsten Fall untereinander. Kinder vom Typ <see cref="Border"/> sind keine Gruppen, sondern
/// die senkrechten Trenner dazwischen; übrige bleiben unsichtbar.
/// </summary>
public sealed class SpreadPanel : Panel
{
    private const double Gap = 28;
    private const double RowGap = 10;

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(Size.Infinity);
        }

        var groups = Groups();
        var columns = Columns(groups, availableSize.Width);
        var rows = groups.Chunk(columns.Length).ToList();
        var height = rows.Sum(RowHeight) + (RowGap * Math.Max(0, rows.Count - 1));
        var needed = NeededWidth(columns);
        return new Size(double.IsInfinity(availableSize.Width) ? needed : availableSize.Width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var dividers = new Queue<Border>(Children.OfType<Border>());
        var groups = Groups();
        var columns = Columns(groups, finalSize.Width);
        var extra = Math.Max(0, finalSize.Width - NeededWidth(columns)) / columns.Length;
        var y = 0.0;
        foreach (var row in groups.Chunk(columns.Length))
        {
            var height = RowHeight(row);
            var x = 0.0;
            for (var i = 0; i < row.Length; i++)
            {
                if (i > 0 && dividers.TryDequeue(out var divider))
                {
                    divider.Arrange(new Rect(Math.Round(x - (Gap / 2)), y, 1, height));
                }

                // In der Mitte ihrer Spalte, aber alle Gruppen einer Spalte beginnen an derselben Stelle.
                row[i].Arrange(new Rect(x + (extra / 2), y, columns[i], height));
                x += columns[i] + extra + Gap;
            }

            y += height + RowGap;
        }

        foreach (var unused in dividers)
        {
            unused.Arrange(default);
        }

        return finalSize;
    }

    private Control[] Groups() => [.. Children.Where(child => child.IsVisible && child is not Border)];

    private static double RowHeight(Control[] row) => row.Max(group => group.DesiredSize.Height);

    private static double NeededWidth(double[] columns) => columns.Sum() + (Gap * Math.Max(0, columns.Length - 1));

    /// <summary>Die Breiten der Spalten: so viele, wie nebeneinander passen.</summary>
    private static double[] Columns(Control[] groups, double width)
    {
        var count = Math.Max(1, groups.Length);
        while (true)
        {
            var columns = new double[count];
            for (var i = 0; i < groups.Length; i++)
            {
                columns[i % count] = Math.Max(columns[i % count], groups[i].DesiredSize.Width);
            }

            if (count == 1 || NeededWidth(columns) <= width)
            {
                return columns;
            }

            count = (count + 1) / 2;
        }
    }
}
