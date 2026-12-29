using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using JustPractise.Core.Exercises;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Exercises;

/// <summary>
/// Ein Notenschlüssel auf einem kurzen Stück Notensystem, z. B. in einer Liste. Die Linien gehören dazu: Alt- und
/// Tenorschlüssel sind dasselbe Zeichen auf verschiedenen Linien.
/// </summary>
public sealed class ClefIcon : Control
{
    /// <summary>Der Schlüssel (<see cref="Core.Exercises.Clef"/>) als Zahl, wie ihn eine <see cref="Practice.OptionChoice"/> trägt.</summary>
    public static readonly StyledProperty<int> ClefProperty =
        AvaloniaProperty.Register<ClefIcon, int>(nameof(Clef));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<ClefIcon>();

    private const double Space = 5.5;

    static ClefIcon() => AffectsRender<ClefIcon>(ClefProperty, ForegroundProperty);

    public int Clef
    {
        get => GetValue(ClefProperty);
        set => SetValue(ClefProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>Der Violinschlüssel ragt oben und unten gut einen Zwischenraum über die Linien hinaus.</summary>
    protected override Size MeasureOverride(Size availableSize) => new(4.2 * Space, 8 * Space);

    public override void Render(DrawingContext context)
    {
        var brush = Foreground ?? Brushes.Black;
        var paint = new StaffPainter(context, brush, Space, Bounds.Height / 2);
        paint.Lines(Bounds.Width);
        var (glyph, line) = ClefGlyph((Clef)Clef);
        paint.Glyph(glyph, 0.6, line);
    }
}
