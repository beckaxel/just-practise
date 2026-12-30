using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace JustPractise.App.Practice;

/// <summary>
/// Eine dünne Linie, die nach der Antwort von rechts nach links leer läuft, bis die nächste Aufgabe kommt. Ohne Zahl, damit sie
/// nicht vom Nachsehen ablenkt.
/// </summary>
public sealed class CountdownLine : Control
{
    /// <summary>Was noch übrig ist, von 1 bis 0; bei 0 ist nichts zu sehen.</summary>
    public static readonly StyledProperty<double> RemainingProperty = AvaloniaProperty.Register<CountdownLine, double>(nameof(Remaining));

    public static readonly StyledProperty<IBrush?> BrushProperty = AvaloniaProperty.Register<CountdownLine, IBrush?>(nameof(Brush));

    static CountdownLine()
    {
        AffectsRender<CountdownLine>(RemainingProperty, BrushProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<CountdownLine>(false);
    }

    public double Remaining
    {
        get => GetValue(RemainingProperty);
        set => SetValue(RemainingProperty, value);
    }

    public IBrush? Brush
    {
        get => GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Remaining > 0)
        {
            var radius = Bounds.Height / 2;
            context.DrawRectangle(Brush, null, new Rect(0, 0, Bounds.Width * Math.Min(1, Remaining), Bounds.Height), radius, radius);
        }
    }
}
