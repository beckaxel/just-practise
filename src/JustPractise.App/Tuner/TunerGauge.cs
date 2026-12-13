using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace JustPractise.App.Tuner;

/// <summary>
/// Die große Anzeige des Stimmgeräts, wie ein Tachometer: eine Nadel über einem flachen Bogen von −50 bis +50 Cent mit
/// einem Strich alle 10 Cent. Der saubere Bereich in der Mitte ist grün und von zwei Dreiecken
/// begrenzt; steht die Nadel darin, wird auch sie grün.
/// </summary>
/// <remarks>Der Bogen gehört zu einer halben Ellipse, damit er breit sein kann, ohne hoch zu werden. Ohne Ton fehlt die Nadel.</remarks>
public sealed class TunerGauge : Control
{
    public static readonly StyledProperty<double> DeviationProperty = AvaloniaProperty.Register<TunerGauge, double>(nameof(Deviation));

    public static readonly StyledProperty<bool> HasNoteProperty = AvaloniaProperty.Register<TunerGauge, bool>(nameof(HasNote));

    public static readonly StyledProperty<IBrush?> InTuneBrushProperty =
        AvaloniaProperty.Register<TunerGauge, IBrush?>(nameof(InTuneBrush));

    public static readonly StyledProperty<IBrush?> OffBrushProperty =
        AvaloniaProperty.Register<TunerGauge, IBrush?>(nameof(OffBrush));

    public static readonly StyledProperty<IBrush?> MarkBrushProperty = AvaloniaProperty.Register<TunerGauge, IBrush?>(nameof(MarkBrush));

    public static readonly StyledProperty<bool> IsInTuneProperty = AvaloniaProperty.Register<TunerGauge, bool>(nameof(IsInTune));

    public static readonly StyledProperty<IBrush?> InTuneNeedleBrushProperty =
        AvaloniaProperty.Register<TunerGauge, IBrush?>(nameof(InTuneNeedleBrush));

    private const double Range = TunerScale.HalfRangeCents;

    /// <summary>Bei ±50 Cent steht die Nadel so weit aus der Senkrechten (Parameter der Ellipse, in Grad).</summary>
    private const double MaxAngle = 68;

    private const double Band = 22;
    private const double LabelSize = 14;
    private const double LabelSpace = 22;
    private const double Hub = 9;

    /// <summary>Breiter wird der Bogen nicht, gemessen an seiner Höhe; sonst wirkt er wie eine Linie.</summary>
    private const double MaxAspect = 2.2;

    /// <summary>Darunter stehen nur noch −50, 0 und +50 am Bogen.</summary>
    private const double MinWidthForAllLabels = 190;

    static TunerGauge() => AffectsRender<TunerGauge>(
        DeviationProperty, HasNoteProperty, InTuneBrushProperty, OffBrushProperty, MarkBrushProperty,
        IsInTuneProperty, InTuneNeedleBrushProperty, TextElement.FontFamilyProperty);

    /// <summary>Die Abweichung von −1 (50 Cent zu tief) bis +1 (50 Cent zu hoch).</summary>
    public double Deviation
    {
        get => GetValue(DeviationProperty);
        set => SetValue(DeviationProperty, value);
    }

    public bool HasNote
    {
        get => GetValue(HasNoteProperty);
        set => SetValue(HasNoteProperty, value);
    }

    /// <summary>Der Ton ist sauber; die Nadel nimmt dann die Farbe <see cref="InTuneNeedleBrush"/> an.</summary>
    public bool IsInTune
    {
        get => GetValue(IsInTuneProperty);
        set => SetValue(IsInTuneProperty, value);
    }

    public IBrush? InTuneNeedleBrush
    {
        get => GetValue(InTuneNeedleBrushProperty);
        set => SetValue(InTuneNeedleBrushProperty, value);
    }

    public IBrush? InTuneBrush
    {
        get => GetValue(InTuneBrushProperty);
        set => SetValue(InTuneBrushProperty, value);
    }

    public IBrush? OffBrush
    {
        get => GetValue(OffBrushProperty);
        set => SetValue(OffBrushProperty, value);
    }

    /// <summary>Nadel, Striche und Zahlen.</summary>
    public IBrush? MarkBrush
    {
        get => GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var pivot = new Point(Bounds.Width / 2, Bounds.Height - Hub - 1);
        var space = (Bounds.Width / 2) - LabelSpace;
        var high = Math.Min(pivot.Y - LabelSpace, space); // Nie höher als breit, auch in schmalen Fenstern.
        var wide = Math.Min(space, high * MaxAspect);
        if (high <= Band || wide <= Band || MarkBrush is not { } mark)
        {
            return;
        }

        // Ein Punkt auf der Ellipse, die um „inset“ kleiner ist als der äußere Rand des Bogens.
        Point At(double cents, double inset)
        {
            var angle = cents / Range * MaxAngle * Math.PI / 180;
            return new Point(pivot.X + ((wide - inset) * Math.Sin(angle)), pivot.Y - ((high - inset) * Math.Cos(angle)));
        }

        const double green = TunerViewModel.InTuneCents;
        DrawBand(context, OffBrush, At, -Range, -green);
        DrawBand(context, InTuneBrush, At, -green, green);
        DrawBand(context, OffBrush, At, green, Range);
        DrawLimit(context, mark, At(-green, 1), At(-green, -11));
        DrawLimit(context, mark, At(green, 1), At(green, -11));

        var line = new Pen(mark, 2);
        var typeface = new Typeface(TextElement.GetFontFamily(this));
        for (var cents = -(int)Range; cents <= Range; cents += 10)
        {
            context.DrawLine(cents == 0 ? new Pen(mark, 4) : line, At(cents, 0), At(cents, cents == 0 ? Band + 6 : Band));
            if (wide < MinWidthForAllLabels && cents % (int)Range != 0)
            {
                continue;
            }

            var label = new FormattedText(
                cents > 0 ? $"+{cents}" : cents < 0 ? $"−{-cents}" : "0",
                CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, LabelSize, mark);
            var at = At(cents, -13);
            using (context.PushOpacity(0.75))
            {
                context.DrawText(label, new Point(at.X - (label.Width / 2) + (cents / Range * 8), at.Y - (label.Height / 2)));
            }
        }

        var needle = HasNote && IsInTune ? InTuneNeedleBrush ?? mark : mark;
        if (HasNote)
        {
            DrawNeedle(context, needle, pivot, At(Math.Clamp(Deviation, -1, 1) * Range, 4));
        }

        context.DrawEllipse(needle, null, pivot, Hub, Hub);
    }

    /// <summary>Ein einfarbiges Stück des Bogens.</summary>
    private static void DrawBand(DrawingContext context, IBrush? brush, Func<double, double, Point> at, double from, double to)
    {
        var arc = new StreamGeometry();
        using (var path = arc.Open())
        {
            path.BeginFigure(at(from, 0), isFilled: true);
            for (var cents = from + 1; cents <= to; cents++)
            {
                path.LineTo(at(cents, 0));
            }

            for (var cents = to; cents >= from; cents--)
            {
                path.LineTo(at(cents, Band));
            }

            path.EndFigure(isClosed: true);
        }

        context.DrawGeometry(brush, null, arc);
    }

    /// <summary>Ein Dreieck außen am Bogen, das mit der Spitze auf den Rand des sauberen Bereichs zeigt.</summary>
    private static void DrawLimit(DrawingContext context, IBrush brush, Point tip, Point foot)
    {
        var back = foot - tip;
        var side = new Vector(-back.Y, back.X) * 0.6;
        var triangle = new StreamGeometry();
        using (var path = triangle.Open())
        {
            path.BeginFigure(tip, isFilled: true);
            path.LineTo(foot + side);
            path.LineTo(foot - side);
            path.EndFigure(isClosed: true);
        }

        context.DrawGeometry(brush, null, triangle);
    }

    private static void DrawNeedle(DrawingContext context, IBrush brush, Point pivot, Point tip)
    {
        var direction = tip - pivot;
        var length = Math.Sqrt((direction.X * direction.X) + (direction.Y * direction.Y));
        var side = new Vector(-direction.Y / length, direction.X / length);
        var needle = new StreamGeometry();
        using (var path = needle.Open())
        {
            path.BeginFigure(pivot + (side * 5), isFilled: true);
            path.LineTo(tip + side);
            path.LineTo(tip - side);
            path.LineTo(pivot - (side * 5));
            path.EndFigure(isClosed: true);
        }

        context.DrawGeometry(brush, null, needle);
    }
}
