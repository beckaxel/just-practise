using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace JustPractise.App.Tuner;

/// <summary>
/// Die Anzeige des Stimmgeräts als Balken von −50 bis +50 Cent, darüber alle 10 Cent ein beschrifteter Strich. Der
/// gespielte Ton ist ein Strich im Balken; die Fläche von 0 bis zu ihm ist grün, wenn er sauber ist, sonst rot.
/// </summary>
/// <remarks>
/// Links ist zu tief, rechts zu hoch. Zwei Dreiecke über dem Balken, zwischen den Strichen, begrenzen den sauberen Bereich; so ist auch ohne
/// Farben zu sehen, ob der Ton sauber ist.
/// </remarks>
public sealed class TunerScale : Control
{
    public static readonly StyledProperty<double> DeviationProperty = AvaloniaProperty.Register<TunerScale, double>(nameof(Deviation));

    public static readonly StyledProperty<bool> HasNoteProperty = AvaloniaProperty.Register<TunerScale, bool>(nameof(HasNote));

    public static readonly StyledProperty<IBrush?> InTuneBrushProperty =
        AvaloniaProperty.Register<TunerScale, IBrush?>(nameof(InTuneBrush));

    public static readonly StyledProperty<IBrush?> OffBrushProperty =
        AvaloniaProperty.Register<TunerScale, IBrush?>(nameof(OffBrush));

    public static readonly StyledProperty<IBrush?> EmptyBrushProperty = AvaloniaProperty.Register<TunerScale, IBrush?>(nameof(EmptyBrush));

    public static readonly StyledProperty<IBrush?> MarkBrushProperty = AvaloniaProperty.Register<TunerScale, IBrush?>(nameof(MarkBrush));

    internal const double HalfRangeCents = 50;
    private const double CornerRadius = 6;
    private const double LineWidth = 4;
    private const double TickWidth = 2;
    private const double LabelSize = 13;

    /// <summary>Über dem Balken: die Zahlen und darunter die Striche.</summary>
    private const double TickHeight = 6;
    private const double ScaleHeight = 17 + TickHeight;

    /// <summary>Die Dreiecke zwischen den Strichen.</summary>
    private const double LimitHeight = 7;

    /// <summary>Stehen die Striche enger, sind außer den Dreiecken nur noch −50, 0 und +50 beschriftet.</summary>
    private const double MinLabelDistance = 48;

    /// <summary>Stehen die Dreiecke enger an der 0, überlappen sich ihre Zahlen; dann steht dort nur die 0.</summary>
    private const double MinLimitDistance = 10;

    /// <summary>Stehen die Dreiecke enger an der 0, fällt deren Zahl weg.</summary>
    private const double MinZeroDistance = 16;

    static TunerScale() => AffectsRender<TunerScale>(
        DeviationProperty, HasNoteProperty, InTuneBrushProperty, OffBrushProperty, EmptyBrushProperty, MarkBrushProperty,
        TextElement.FontFamilyProperty);

    /// <summary>Die Abweichung von −1 (50 Cent zu tief) bis +1 (50 Cent zu hoch).</summary>
    public double Deviation
    {
        get => GetValue(DeviationProperty);
        set => SetValue(DeviationProperty, value);
    }

    /// <summary>Es gibt einen Ton; sonst bleibt der Balken leer.</summary>
    public bool HasNote
    {
        get => GetValue(HasNoteProperty);
        set => SetValue(HasNoteProperty, value);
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

    /// <summary>Der Hintergrund des Balkens.</summary>
    public IBrush? EmptyBrush
    {
        get => GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    /// <summary>Striche, Zahlen und Dreiecke.</summary>
    public IBrush? MarkBrush
    {
        get => GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var bar = new Rect(0, ScaleHeight, Bounds.Width, Math.Max(0, Bounds.Height - ScaleHeight));
        var center = bar.Width / 2;
        var perCent = center / HalfRangeCents;

        using (context.PushClip(new RoundedRect(bar, CornerRadius)))
        {
            context.FillRectangle(EmptyBrush ?? Brushes.Transparent, bar);
            if (HasNote)
            {
                var cents = Math.Clamp(Deviation, -1, 1) * HalfRangeCents;
                var position = center + (cents * perCent);
                if ((Math.Abs(cents) <= TunerViewModel.InTuneCents ? InTuneBrush : OffBrush) is { } fill)
                {
                    context.FillRectangle(fill, new Rect(Math.Min(center, position), bar.Top, Math.Abs(position - center), bar.Height));
                }

                if (MarkBrush is { } line)
                {
                    // Am Rand bleibt der Strich ganz im Balken.
                    var left = Math.Clamp(position - (LineWidth / 2), 0, Math.Max(0, bar.Width - LineWidth));
                    context.FillRectangle(line, new Rect(left, bar.Top, LineWidth, bar.Height));
                }
            }
        }

        DrawScale(context, center, perCent);
        DrawTriangle(context, new Point(center - (TunerViewModel.InTuneCents * perCent), bar.Top - 1), -LimitHeight);
        DrawTriangle(context, new Point(center + (TunerViewModel.InTuneCents * perCent), bar.Top - 1), -LimitHeight);
    }

    /// <summary>Alle 10 Cent ein Strich mit seiner Zahl; die äußeren rücken nach innen, damit nichts abgeschnitten wird.</summary>
    private void DrawScale(DrawingContext context, double center, double perCent)
    {
        if (MarkBrush is not { } mark)
        {
            return;
        }

        var showsLimits = TunerViewModel.InTuneCents * perCent >= MinLimitDistance;
        var showsAll = 10 * perCent >= MinLabelDistance;
        for (var cents = -(int)HalfRangeCents; cents <= HalfRangeCents; cents += 10)
        {
            var x = center + (cents * perCent);
            var left = Math.Clamp(x - (TickWidth / 2), 0, Math.Max(0, Bounds.Width - TickWidth));
            context.FillRectangle(mark, new Rect(left, ScaleHeight - TickHeight - 1, TickWidth, TickHeight));
            var isShown = showsAll ||
                (cents == 0 ? !showsLimits || TunerViewModel.InTuneCents * perCent >= MinZeroDistance : Math.Abs(cents) == (int)HalfRangeCents);
            if (isShown)
            {
                DrawLabel(context, mark, cents, x);
            }
        }

        if (!showsLimits)
        {
            return;
        }

        // Was als sauber gilt, steht über den Dreiecken.
        foreach (var limit in new[] { -TunerViewModel.InTuneCents, TunerViewModel.InTuneCents })
        {
            DrawLabel(context, mark, limit, center + (limit * perCent));
        }
    }

    private void DrawLabel(DrawingContext context, IBrush brush, double cents, double x)
    {
        var label = new FormattedText(
            cents.ToString("+0;−0;0", CultureInfo.InvariantCulture),
            CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(TextElement.GetFontFamily(this)), LabelSize, brush);
        using (context.PushOpacity(0.75))
        {
            context.DrawText(label, new Point(Math.Clamp(x - (label.Width / 2), 0, Math.Max(0, Bounds.Width - label.Width)), 0));
        }
    }

    /// <summary>Ein Dreieck mit der Spitze bei <paramref name="tip"/>; die Grundseite liegt um <paramref name="height"/> darunter, negativ darüber.</summary>
    private void DrawTriangle(DrawingContext context, Point tip, double height)
    {
        var half = Math.Abs(height) * 0.6;
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(tip, isFilled: true);
            path.LineTo(new Point(tip.X + half, tip.Y + height));
            path.LineTo(new Point(tip.X - half, tip.Y + height));
            path.EndFigure(isClosed: true);
        }

        context.DrawGeometry(MarkBrush, null, geometry);
    }
}
