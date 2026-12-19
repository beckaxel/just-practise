using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using JustPractise.Core.Tuner;

namespace JustPractise.App.Tuner;

/// <summary>
/// Die ganze Aufzeichnung als schmaler Balken: Wo ein Ton war, ist er gefüllt, sauber oder daneben; ein Rahmen zeigt
/// den Ausschnitt im Verlauf (<see cref="PitchHistoryChart"/>). Antippen oder Ziehen bringt ihn an eine andere Stelle.
/// </summary>
public sealed class PitchOverview : Control
{
    public static readonly StyledProperty<PitchTrace> TraceProperty =
        AvaloniaProperty.Register<PitchOverview, PitchTrace>(nameof(Trace), PitchTrace.Empty);

    public static readonly StyledProperty<TimeSpan> PositionProperty =
        AvaloniaProperty.Register<PitchOverview, TimeSpan>(nameof(Position), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<IBrush?> InTuneBrushProperty =
        AvaloniaProperty.Register<PitchOverview, IBrush?>(nameof(InTuneBrush));

    public static readonly StyledProperty<IBrush?> OffBrushProperty =
        AvaloniaProperty.Register<PitchOverview, IBrush?>(nameof(OffBrush));

    public static readonly StyledProperty<IBrush?> EmptyBrushProperty =
        AvaloniaProperty.Register<PitchOverview, IBrush?>(nameof(EmptyBrush));

    public static readonly StyledProperty<IBrush?> MarkBrushProperty =
        AvaloniaProperty.Register<PitchOverview, IBrush?>(nameof(MarkBrush));

    /// <summary>Der Balken ist schmaler als die Fläche, die auf Finger und Maus reagiert.</summary>
    private const double BarHeight = 14;
    private const double CornerRadius = 4;

    /// <summary>So breit ist ein Stück des Balkens; es steht für alles, was darin gespielt wurde.</summary>
    private const double ColumnWidth = 2;

    /// <summary>Auch in einer langen Aufzeichnung bleibt der Rahmen zu sehen.</summary>
    private const double MinFrameWidth = 8;

    private IPointer? _pointer;

    static PitchOverview() => AffectsRender<PitchOverview>(
        TraceProperty, PositionProperty, InTuneBrushProperty, OffBrushProperty, EmptyBrushProperty, MarkBrushProperty);

    public PitchTrace Trace
    {
        get => GetValue(TraceProperty);
        set => SetValue(TraceProperty, value);
    }

    /// <summary>Die Zeit am rechten Rand des Ausschnitts.</summary>
    public TimeSpan Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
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

    public IBrush? EmptyBrush
    {
        get => GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    /// <summary>Der Rahmen um den Ausschnitt.</summary>
    public IBrush? MarkBrush
    {
        get => GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size)); // damit die ganze Höhe reagiert
        var trace = Trace;
        if (trace.Duration <= TimeSpan.Zero || Bounds.Width <= 0)
        {
            return;
        }

        var bar = new Rect(0, (Bounds.Height - BarHeight) / 2, Bounds.Width, BarHeight);
        using (context.PushClip(new RoundedRect(bar, CornerRadius)))
        {
            context.FillRectangle(EmptyBrush ?? Brushes.Transparent, bar);
            DrawColumns(context, trace, bar);
        }

        if (MarkBrush is { } mark)
        {
            var width = Math.Min(bar.Width, Math.Max(MinFrameWidth, PitchTrace.Window / trace.Duration * bar.Width));
            var left = Math.Clamp((trace.Clamp(Position) / trace.Duration * bar.Width) - width, 0, bar.Width - width);
            context.DrawRectangle(null, new Pen(mark, 2), new Rect(left, bar.Y - 2, width, bar.Height + 4).Deflate(1), CornerRadius, CornerRadius);
        }
    }

    private void DrawColumns(DrawingContext context, PitchTrace trace, Rect bar)
    {
        var points = trace.Points;
        for (var i = 0; i < points.Count;)
        {
            var column = Column(points[i]);
            var (count, inTune) = (0, 0);
            for (; i < points.Count && Column(points[i]) == column; i++)
            {
                count++;
                inTune += Math.Abs(points[i].Cents) <= TunerViewModel.InTuneCents ? 1 : 0;
            }

            context.FillRectangle(
                (inTune * 2 >= count ? InTuneBrush : OffBrush) ?? Brushes.Transparent,
                new Rect(column * ColumnWidth, bar.Y, Math.Max(ColumnWidth, PointWidth()), bar.Height));
        }

        int Column(PitchPoint point) => (int)(point.At / trace.Duration * bar.Width / ColumnWidth);

        // In einer kurzen Aufzeichnung liegen die Messungen weiter auseinander als ein Stück breit ist.
        double PointWidth() => Audio.Tuner.PitchTracker.Interval / trace.Duration * bar.Width * 1.5;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerPressed(e);
        if (_pointer is null && Trace.CanScroll && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pointer = e.Pointer;
            e.Pointer.Capture(this);
            e.PreventGestureRecognition();
            e.Handled = true;
            MoveTo(e.GetPosition(this).X);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerMoved(e);
        if (e.Pointer == _pointer)
        {
            e.Handled = true;
            MoveTo(e.GetPosition(this).X);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerReleased(e);
        if (e.Pointer == _pointer)
        {
            e.Handled = true;
            _pointer = null;
            e.Pointer.Capture(null);
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pointer = null;
    }

    /// <summary>Die Mitte des Ausschnitts kommt unter den Finger.</summary>
    private void MoveTo(double x)
    {
        var trace = Trace;
        if (trace.CanScroll)
        {
            SetCurrentValue(PositionProperty, trace.Clamp((x / Bounds.Width * trace.Duration) + (PitchTrace.Window / 2)));
        }
    }
}
