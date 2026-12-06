using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Stellt die sichtbaren Werkzeugkarten nebeneinander, gleich hoch, und teilt die Breite gleichmäßig auf, ohne
/// Lücken. Würde eine Karte schmaler als <see cref="MinCardWidth"/>, kommen die Karten in zwei Zeilen, die sich die
/// Breite ebenso teilen (oben die größere Hälfte). Ohne sichtbare Karte ist das Panel null hoch.
/// </summary>
public sealed class ToolCardPanel : Panel
{
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<ToolCardPanel, double>(nameof(Spacing), 12);

    public static readonly StyledProperty<double> CardHeightProperty =
        AvaloniaProperty.Register<ToolCardPanel, double>(nameof(CardHeight), 168);

    public static readonly StyledProperty<double> MinCardWidthProperty =
        AvaloniaProperty.Register<ToolCardPanel, double>(nameof(MinCardWidth), 300);

    static ToolCardPanel() =>
        AffectsMeasure<ToolCardPanel>(SpacingProperty, CardHeightProperty, MinCardWidthProperty);

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public double CardHeight
    {
        get => GetValue(CardHeightProperty);
        set => SetValue(CardHeightProperty, value);
    }

    public double MinCardWidth
    {
        get => GetValue(MinCardWidthProperty);
        set => SetValue(MinCardWidthProperty, value);
    }

    /// <summary>Wie viele Karten in jeder Zeile stehen: eine Zeile mit allen, oder zwei.</summary>
    public static IReadOnlyList<int> Rows(int cards, double width, double spacing, double minCardWidth)
    {
        if (cards == 0)
        {
            return [];
        }

        var fits = (width - (cards - 1) * spacing) / cards >= minCardWidth;
        return fits || cards == 1 ? [cards] : [(cards + 1) / 2, cards / 2];
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;
        var layout = Layout(width);
        foreach (var child in Children)
        {
            child.Measure(layout.TryGetValue(child, out var rect) ? rect.Size : default);
        }

        return new Size(width, HeightOf(layout));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var layout = Layout(finalSize.Width);
        foreach (var child in Children)
        {
            child.Arrange(layout.TryGetValue(child, out var rect) ? rect : default);
        }

        return new Size(finalSize.Width, HeightOf(layout));
    }

    private static double HeightOf(Dictionary<Control, Rect> layout) =>
        layout.Count == 0 ? 0 : layout.Values.Max(rect => rect.Bottom);

    private Dictionary<Control, Rect> Layout(double width)
    {
        var visible = Children.Where(child => child.IsVisible).ToList();
        var result = new Dictionary<Control, Rect>();
        var index = 0;
        var y = 0.0;
        foreach (var count in Rows(visible.Count, width, Spacing, MinCardWidth))
        {
            var cardWidth = Math.Max(0, (width - (count - 1) * Spacing) / count);
            for (var column = 0; column < count; column++)
            {
                result[visible[index++]] = new Rect(column * (cardWidth + Spacing), y, cardWidth, CardHeight);
            }

            y += CardHeight + Spacing;
        }

        return result;
    }
}
