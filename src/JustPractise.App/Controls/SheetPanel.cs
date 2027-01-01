using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Ein Inhalt (erstes Kind) und darunter ein Blatt, das auf- und zugeht (zweites). Ist genug Höhe da, rückt der Inhalt
/// nach oben; sonst liegt das Blatt über seinem unteren Teil, und der Inhalt bleibt, wie er ist. Das Blatt hat dann die
/// Klasse <c>over</c>.
/// </summary>
public sealed class SheetPanel : Panel
{
    /// <summary>So viel Höhe muss dem Inhalt neben dem Blatt bleiben.</summary>
    public const double MinContentHeight = 420;

    private Control Content => Children[0];

    private Control Sheet => Children[1];

    protected override Size MeasureOverride(Size availableSize)
    {
        Sheet.Measure(availableSize);
        var besides = Besides(availableSize.Height);
        Sheet.Classes.Set("over", besides == 0);
        Content.Measure(availableSize.WithHeight(availableSize.Height - besides));
        return new Size(
            Math.Max(Content.DesiredSize.Width, Sheet.DesiredSize.Width),
            Math.Max(Content.DesiredSize.Height + besides, Sheet.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Content.Arrange(new Rect(finalSize.WithHeight(finalSize.Height - Besides(finalSize.Height))));
        var height = Math.Min(Sheet.DesiredSize.Height, finalSize.Height);
        Sheet.Arrange(new Rect(0, finalSize.Height - height, finalSize.Width, height));
        return finalSize;
    }

    /// <summary>Die Höhe, die das Blatt dem Inhalt nimmt: 0, wenn es über ihm liegt oder zu ist.</summary>
    private double Besides(double height) =>
        height - Sheet.DesiredSize.Height >= MinContentHeight ? Sheet.DesiredSize.Height : 0;
}
