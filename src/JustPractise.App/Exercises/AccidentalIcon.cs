using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Exercises;

/// <summary>
/// Ein Vorzeichen in der Notenschrift wie im Notensystem, mittig in seiner Fläche, z. B. auf einem Knopf: Die Zeichen
/// von Bravura stehen nicht wie Text auf der Grundlinie, sondern um sie herum.
/// </summary>
public sealed class AccidentalIcon : Control
{
    /// <summary>−1 = ♭, 0 = ♮, +1 = ♯.</summary>
    public static readonly StyledProperty<int> AccidentalProperty =
        AvaloniaProperty.Register<AccidentalIcon, int>(nameof(Accidental));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<AccidentalIcon>();

    static AccidentalIcon() => AffectsRender<AccidentalIcon>(AccidentalProperty, ForegroundProperty);

    public int Accidental
    {
        get => GetValue(AccidentalProperty);
        set => SetValue(AccidentalProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>Ein Zwischenraum ist ein Viertel der Höhe: So ist ein ♯ (knapp drei Zwischenräume) gut zu sehen.</summary>
    protected override Size MeasureOverride(Size availableSize) => new(24, 28);

    public override void Render(DrawingContext context)
    {
        var sp = Bounds.Height / 4;
        var paint = new StaffPainter(context, Foreground ?? Brushes.Black, sp, Bounds.Height / 2);

        // Das ♭ hat seinen Bauch auf der Grundlinie und den Hals darüber: eine halbe Stufe tiefer wirkt es mittig.
        var width = Accidental switch { 0 => 0.68, > 0 => 1.0, _ => 0.9 };
        paint.Glyph(AccidentalGlyph(Accidental), (Bounds.Width / sp / 2) - (width / 2), Accidental < 0 ? MiddleStep - 1 : MiddleStep);
    }
}
