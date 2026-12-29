using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace JustPractise.App.Tuner;

/// <summary>
/// Die große Anzeige des Stimmgeräts, wie ein altes Zeigerinstrument: eine Nadel über einem Kreisbogen von −50 bis
/// +50 Cent mit einem Strich alle 10 Cent. Der saubere Bereich in der Mitte ist grün und an beiden Grenzen mit einem
/// Strich und seiner Zahl markiert; die Nadel hat immer die Farbe der Striche und kommt unten aus einer Abdeckung.
/// </summary>
/// <remarks>
/// Der Bogen ist ein Ausschnitt aus einem großen Kreis, damit er breit sein kann, ohne hoch zu werden. Der Drehpunkt
/// der Nadel ist sein Mittelpunkt und liegt unter dem sichtbaren Bereich; Striche und Nadel haben so immer dieselbe
/// Richtung. Vor dem ersten Ton steht die Nadel in der Mitte.
/// </remarks>
public sealed class TunerGauge : Control
{
    public static readonly StyledProperty<double> DeviationProperty = AvaloniaProperty.Register<TunerGauge, double>(nameof(Deviation));

    public static readonly StyledProperty<IBrush?> InTuneBrushProperty =
        AvaloniaProperty.Register<TunerGauge, IBrush?>(nameof(InTuneBrush));

    public static readonly StyledProperty<IBrush?> OffBrushProperty =
        AvaloniaProperty.Register<TunerGauge, IBrush?>(nameof(OffBrush));

    public static readonly StyledProperty<IBrush?> MarkBrushProperty = AvaloniaProperty.Register<TunerGauge, IBrush?>(nameof(MarkBrush));

    public static readonly StyledProperty<IBrush?> CoverBrushProperty = AvaloniaProperty.Register<TunerGauge, IBrush?>(nameof(CoverBrush));

    private const double Range = TunerScale.HalfRangeCents;

    /// <summary>Bei ±50 Cent steht die Nadel so weit aus der Senkrechten (in Grad).</summary>
    private const double MaxAngle = 35;

    /// <summary>Größer wird der Bogen nicht, auch wenn mehr Platz ist.</summary>
    private const double MaxRadius = 420;

    private const double Band = 22;
    private const double LabelSize = 14;
    private const double LabelSpace = 22;

    /// <summary>Platz für die Zahlen links und rechts vom Bogen.</summary>
    private const double SideSpace = 36;

    /// <summary>So viel ist unter den Enden des Bogens noch von der Nadel zu sehen, im Verhältnis zum Radius und mindestens.</summary>
    private const double NeedleShare = 0.12;
    private const double MinNeedleSpace = 40;

    /// <summary>So weit ragt die Abdeckung über den größten Ausschlag der Nadel hinaus.</summary>
    private const double CoverOverhang = 8;

    /// <summary>Höhe der Abdeckung im Verhältnis zu ihrer halben Breite.</summary>
    private const double CoverShare = 0.14;

    /// <summary>Bei kleinerem Radius stehen nur noch −50, ±5, 0 und +50 am Bogen.</summary>
    private const double MinRadiusForAllLabels = 280;

    /// <summary>Darunter ist neben ±5 kein Platz mehr für ±10.</summary>
    private const double MinRadiusForTen = 370;

    /// <summary>Darunter ist zwischen −5 und +5 kein Platz mehr für die 0.</summary>
    private const double MinRadiusForZero = 260;

    /// <summary>Alle 10 Cent ein Strich, dazu die Grenzen des sauberen Bereichs.</summary>
    private static readonly double[] Ticks = [-50, -40, -30, -20, -10, -TunerViewModel.InTuneCents, 0, TunerViewModel.InTuneCents, 10, 20, 30, 40, 50];

    private static readonly double MaxSine = Math.Sin(MaxAngle * Math.PI / 180);
    private static readonly double MaxCosine = Math.Cos(MaxAngle * Math.PI / 180);

    static TunerGauge() => AffectsRender<TunerGauge>(
        DeviationProperty, InTuneBrushProperty, OffBrushProperty, MarkBrushProperty, CoverBrushProperty, TextElement.FontFamilyProperty);

    /// <summary>Die Abweichung von −1 (50 Cent zu tief) bis +1 (50 Cent zu hoch).</summary>
    public double Deviation
    {
        get => GetValue(DeviationProperty);
        set => SetValue(DeviationProperty, value);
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

    /// <summary>Die Abdeckung, unter der die Nadel verschwindet; deckend.</summary>
    public IBrush? CoverBrush
    {
        get => GetValue(CoverBrushProperty);
        set => SetValue(CoverBrushProperty, value);
    }

    /// <summary>Nur so groß wie der Bogen, damit daneben und darunter kein leerer Platz entsteht.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var radius = RadiusFor(availableSize.Width);
        return new Size(
            2 * ((radius * MaxSine) + SideSpace),
            LabelSpace + (radius * (1 - MaxCosine)) + Math.Max(MinNeedleSpace, radius * NeedleShare));
    }

    /// <summary>Ab diesem Radius steht die Zahl am Strich; die Grenzen des sauberen Bereichs und die Enden immer.</summary>
    private static double MinRadiusFor(double cents) => Math.Abs(cents) switch
    {
        0 => MinRadiusForZero,
        TunerViewModel.InTuneCents or Range => 0,
        10 => MinRadiusForTen,
        _ => MinRadiusForAllLabels,
    };

    private static double RadiusFor(double width) => Math.Clamp(((width / 2) - SideSpace) / MaxSine, 0, MaxRadius);

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var radius = RadiusFor(Bounds.Width);
        var pivot = new Point(Bounds.Width / 2, LabelSpace + radius);
        if (radius <= Band || MarkBrush is not { } mark)
        {
            return;
        }

        // Ein Punkt auf der Linie vom Drehpunkt zum äußeren Rand des Bogens, um „inset“ vor diesem Rand.
        Point At(double cents, double inset)
        {
            var angle = cents / Range * MaxAngle * Math.PI / 180;
            return new Point(pivot.X + ((radius - inset) * Math.Sin(angle)), pivot.Y - ((radius - inset) * Math.Cos(angle)));
        }

        const double green = TunerViewModel.InTuneCents;
        DrawBand(context, OffBrush, At, -Range, -green);
        DrawBand(context, InTuneBrush, At, -green, green);
        DrawBand(context, OffBrush, At, green, Range);

        var line = new Pen(mark, 2);
        var typeface = new Typeface(TextElement.GetFontFamily(this));
        foreach (var cents in Ticks)
        {
            context.DrawLine(line, At(cents, 0), At(cents, Band));
            if (radius < MinRadiusFor(cents))
            {
                continue;
            }

            var label = new FormattedText(
                cents.ToString("+0;−0;0", CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, LabelSize, mark);
            var at = At(cents, -13);
            using (context.PushOpacity(0.75))
            {
                context.DrawText(label, new Point(at.X - (label.Width / 2) + (cents / Range * 8), at.Y - (label.Height / 2)));
            }
        }

        // Die Nadel endet knapp über dem unteren Rand, sonst schaut sie vergrößert unter der Abdeckung hervor.
        using (context.PushClip(new Rect(0, 0, Bounds.Width, Math.Max(0, Bounds.Height - 2))))
        {
            DrawNeedle(context, mark, pivot, At(Math.Clamp(Deviation, -1, 1) * Range, 4));
        }

        DrawCover(context, pivot);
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

    /// <summary>Die Abdeckung unten, aus der die Nadel kommt: ein Kreisabschnitt, so breit wie ihr Ausschlag.</summary>
    private void DrawCover(DrawingContext context, Point pivot)
    {
        var bottom = Bounds.Height;
        var half = ((pivot.Y - bottom) * MaxSine / MaxCosine) + CoverOverhang;
        var height = half * CoverShare;
        var radius = ((half * half) + (height * height)) / (2 * height);
        var cover = new StreamGeometry();
        using (var path = cover.Open())
        {
            path.BeginFigure(new Point(pivot.X - half, bottom), isFilled: true);
            path.ArcTo(new Point(pivot.X + half, bottom), new Size(radius, radius), 0, isLargeArc: false, SweepDirection.Clockwise);
            path.EndFigure(isClosed: true);
        }

        context.DrawGeometry(CoverBrush, null, cover);
    }

    private static void DrawNeedle(DrawingContext context, IBrush brush, Point pivot, Point tip)
    {
        var direction = tip - pivot;
        var length = Math.Sqrt((direction.X * direction.X) + (direction.Y * direction.Y));
        var side = new Vector(-direction.Y / length, direction.X / length);
        var needle = new StreamGeometry();
        using (var path = needle.Open())
        {
            path.BeginFigure(pivot + (side * 10), isFilled: true);
            path.LineTo(tip + side);
            path.LineTo(tip - side);
            path.LineTo(pivot - (side * 10));
            path.EndFigure(isClosed: true);
        }

        context.DrawGeometry(brush, null, needle);
    }
}
