using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace JustPractise.App.Tuner;

/// <summary>
/// Die Anzeige des Stimmgeräts als Balken von −50 bis +50 Cent. Fest stehen über und unter ihm ein kurzer Strich bei
/// 0 Cent und je zwei Dreiecke, die den sauberen Bereich begrenzen. Im Balken wandert der gespielte Ton: ein Strich
/// über die ganze Höhe, um ihn herum grün, was als sauber gilt, daneben rot.
/// </summary>
/// <remarks>
/// Links ist zu tief, rechts zu hoch. Sauber ist der Ton, wenn sein Strich zwischen den Dreiecken steht; das ist auch
/// ohne Farben zu sehen.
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

    static TunerScale() => AffectsRender<TunerScale>(
        DeviationProperty, HasNoteProperty, InTuneBrushProperty, OffBrushProperty, EmptyBrushProperty, MarkBrushProperty);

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

    /// <summary>Der Balken ohne Ton.</summary>
    public IBrush? EmptyBrush
    {
        get => GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    /// <summary>Striche und Dreiecke.</summary>
    public IBrush? MarkBrush
    {
        get => GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var mark = Math.Clamp(Bounds.Height * 0.18, 8, 24);
        var bar = new Rect(0, mark, Bounds.Width, Math.Max(0, Bounds.Height - (2 * mark)));
        var center = bar.Width / 2;
        var position = center + (Math.Clamp(Deviation, -1, 1) * center);

        var perCent = center / HalfRangeCents;

        using (context.PushClip(new RoundedRect(bar, CornerRadius)))
        {
            context.FillRectangle((HasNote ? OffBrush : EmptyBrush) ?? Brushes.Transparent, bar);
            if (HasNote && InTuneBrush is { } good && MarkBrush is { } line)
            {
                var half = TunerViewModel.InTuneCents * perCent;
                context.FillRectangle(good, new Rect(position - half, bar.Top, 2 * half, bar.Height));
                context.FillRectangle(line, new Rect(position - (LineWidth / 2), bar.Top, LineWidth, bar.Height));
            }
        }

        if (MarkBrush is { } tick)
        {
            context.FillRectangle(tick, new Rect(center - (TickWidth / 2), 0, TickWidth, mark - 1));
            context.FillRectangle(tick, new Rect(center - (TickWidth / 2), bar.Bottom + 1, TickWidth, mark - 1));
        }

        foreach (var x in new[] { center - (TunerViewModel.InTuneCents * perCent), center + (TunerViewModel.InTuneCents * perCent) })
        {
            DrawTriangle(context, new Point(x, bar.Top), -mark);
            DrawTriangle(context, new Point(x, bar.Bottom), mark);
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
