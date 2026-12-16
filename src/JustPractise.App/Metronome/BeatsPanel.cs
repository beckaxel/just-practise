using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Metronome;

/// <summary>
/// Ordnet die Punkte der Schlaganzeige möglichst in einer Reihe an; dafür rücken sie bis auf <see cref="MinFieldWidth"/>
/// zusammen. Reicht das nicht, stehen genau acht in einer Reihe, nie sieben.
/// </summary>
public sealed class BeatsPanel : Panel
{
    public const int BeatsPerRow = 8;
    public const double MinFieldWidth = 26;
    private const double NormalFieldWidth = 36;
    private const double NormalFieldHeight = 40;
    private const double LargeScale = 1.75;

    public static readonly StyledProperty<bool> IsLargeProperty =
        AvaloniaProperty.Register<BeatsPanel, bool>(nameof(IsLarge));

    /// <summary>Steht seit dem Messen fest, damit gerundete Breiten beim Anordnen nichts umbrechen.</summary>
    private int _columns = 1;

    static BeatsPanel() => AffectsMeasure<BeatsPanel>(IsLargeProperty);

    /// <summary>Die Punkte sind etwas größer, wenn die Breite reicht.</summary>
    public bool IsLarge
    {
        get => GetValue(IsLargeProperty);
        set => SetValue(IsLargeProperty, value);
    }

    private double FieldWidth => NormalFieldWidth * (IsLarge ? LargeScale : 1);

    /// <summary>Rücken die Felder zusammen, werden sie auch niedriger, aber nie schlechter zu treffen als zugeklappt.</summary>
    private static double HeightFor(double width) => Math.Max(NormalFieldHeight, width * NormalFieldHeight / NormalFieldWidth);

    protected override Size MeasureOverride(Size availableSize)
    {
        var count = Children.Count;
        if (count == 0)
        {
            return default;
        }

        _columns = count * MinFieldWidth <= availableSize.Width ? count : Math.Min(count, BeatsPerRow);
        var width = Math.Min(FieldWidth, availableSize.Width / _columns);
        var height = HeightFor(width);
        foreach (var child in Children)
        {
            child.Measure(new Size(width, height));
        }

        return new Size(width * _columns, height * Math.Ceiling((double)count / _columns));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var width = Math.Min(FieldWidth, finalSize.Width / _columns);
        var height = HeightFor(width);
        for (var i = 0; i < Children.Count; i++)
        {
            Children[i].Arrange(new Rect(i % _columns * width, i / _columns * height, width, height));
        }

        return finalSize;
    }
}
