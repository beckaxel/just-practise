using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Zwei Elemente in einer Zeile: das erste in der Mitte der ganzen Breite, das zweite am rechten Rand. Wird es eng,
/// rückt das erste nach links, statt unter das zweite zu geraten, und wird zuletzt schmaler.
/// </summary>
public sealed class CenteredTitlePanel : Panel
{
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<CenteredTitlePanel, double>(nameof(Spacing));

    static CenteredTitlePanel() => AffectsMeasure<CenteredTitlePanel>(SpacingProperty);

    /// <summary>Mindestens so viel Platz bleibt zwischen beiden.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (title, end) = (Children[0], Children[1]);
        end.Measure(availableSize);
        title.Measure(availableSize.WithWidth(Math.Max(0, availableSize.Width - Reserved(end))));
        return new Size(title.DesiredSize.Width + Reserved(end), Math.Max(title.DesiredSize.Height, end.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (title, end) = (Children[0], Children[1]);
        var room = Math.Max(0, finalSize.Width - Reserved(end));
        var width = Math.Min(title.DesiredSize.Width, room);
        title.Arrange(new Rect(Math.Min((finalSize.Width - width) / 2, room - width), 0, width, finalSize.Height));
        end.Arrange(new Rect(Math.Max(0, finalSize.Width - end.DesiredSize.Width), 0, end.DesiredSize.Width, finalSize.Height));
        return finalSize;
    }

    private double Reserved(Control end) => end.DesiredSize.Width > 0 ? end.DesiredSize.Width + Spacing : 0;
}
