using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using JustPractise.Core.Tuner;

namespace JustPractise.App.Tuner;

/// <summary>
/// Der Verlauf der Tonhöhe: eine Linie von −50 bis +50 Cent um den jeweils gespielten Ton, das Neueste rechts. Der
/// saubere Bereich ist ein grünes Band. Wechselt der Ton, beginnt die Linie neu, und oben steht sein Name.
/// </summary>
/// <remarks>
/// Messungen kommen nur 25-mal pro Sekunde. Damit die Linie nicht ruckelt, läuft sie mit jedem Bild weiter, knapp
/// hinter der jüngsten Messung. Nach dem Stopp steht sie, und der Ausschnitt lässt sich bis zum Anfang zurückziehen.
/// </remarks>
public sealed class PitchHistoryChart : Control
{
    public static readonly StyledProperty<PitchTrace> TraceProperty =
        AvaloniaProperty.Register<PitchHistoryChart, PitchTrace>(nameof(Trace), PitchTrace.Empty);

    public static readonly StyledProperty<TimeSpan> PositionProperty =
        AvaloniaProperty.Register<PitchHistoryChart, TimeSpan>(nameof(Position), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<IBrush?> InTuneBrushProperty =
        AvaloniaProperty.Register<PitchHistoryChart, IBrush?>(nameof(InTuneBrush));

    public static readonly StyledProperty<IBrush?> EmptyBrushProperty =
        AvaloniaProperty.Register<PitchHistoryChart, IBrush?>(nameof(EmptyBrush));

    public static readonly StyledProperty<IBrush?> MarkBrushProperty =
        AvaloniaProperty.Register<PitchHistoryChart, IBrush?>(nameof(MarkBrush));

    private const double Range = TunerScale.HalfRangeCents;
    private const double CornerRadius = 6;
    private const double LabelSize = 13;
    private const double NameSize = 15;

    /// <summary>Links stehen die Cent, oben die Namen der Töne.</summary>
    private const double LabelWidth = 34;
    private const double NameHeight = 24;

    /// <summary>Kürzere Töne bekommen keinen Namen, das sind meist nur Übergänge (Anzahl der Messungen).</summary>
    private const int MinNamedPoints = 4;

    /// <summary>Fehlt länger als so eine Messung, ist die Linie unterbrochen.</summary>
    private static readonly TimeSpan MaxGap = TimeSpan.FromMilliseconds(150);

    /// <summary>So weit läuft die Anzeige der jüngsten Messung nach, damit immer schon die nächste da ist (Sekunden).</summary>
    private const double Lag = 0.12;

    /// <summary>Wie stark sie schneller oder langsamer wird, wenn der Abstand nicht stimmt (pro Sekunde).</summary>
    private const double Correction = 2;

    /// <summary>Liegt die Anzeige weiter zurück, springt sie nach vorn, statt aufzuholen.</summary>
    private static readonly TimeSpan MaxLag = TimeSpan.FromSeconds(1);

    /// <summary>So weit geht es mit einer Raste des Mausrads.</summary>
    private static readonly TimeSpan WheelStep = TimeSpan.FromSeconds(1);

    private IPointer? _pointer;
    private double _pressX;
    private TimeSpan _pressPosition;
    private TimeSpan? _lastFrame;
    private bool _isAnimating;

    static PitchHistoryChart() => AffectsRender<PitchHistoryChart>(
        TraceProperty, PositionProperty, InTuneBrushProperty, EmptyBrushProperty, MarkBrushProperty, TextElement.FontFamilyProperty);

    public PitchTrace Trace
    {
        get => GetValue(TraceProperty);
        set => SetValue(TraceProperty, value);
    }

    /// <summary>Die Zeit am rechten Rand.</summary>
    public TimeSpan Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    /// <summary>Das Band des sauberen Bereichs.</summary>
    public IBrush? InTuneBrush
    {
        get => GetValue(InTuneBrushProperty);
        set => SetValue(InTuneBrushProperty, value);
    }

    /// <summary>Der Hintergrund.</summary>
    public IBrush? EmptyBrush
    {
        get => GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    /// <summary>Linie, Hilfslinien und Texte.</summary>
    public IBrush? MarkBrush
    {
        get => GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == TraceProperty)
        {
            var (old, trace) = change.GetOldAndNewValue<PitchTrace>();
            Cursor = trace.CanScroll ? new Cursor(StandardCursorType.SizeWestEast) : null;
            if (trace.IsRunning)
            {
                Follow();
            }
            else
            {
                // Gerade gestoppt: ans Ende. Sonst bleibt die Stelle, z. B. wenn nur die Tonnamen wechseln.
                MoveTo(old.IsRunning || old.Points.Count == 0 ? trace.Duration : Position);
            }
        }
    }

    private void MoveTo(TimeSpan position) => SetCurrentValue(PositionProperty, Trace.Clamp(position));

    /// <summary>Stößt das Weiterlaufen an, wenn es neuere Messungen gibt als die gezeigten.</summary>
    private void Follow()
    {
        var newest = Trace.Duration;
        if (Position > newest || newest - Position > MaxLag || !IsEffectivelyVisible)
        {
            SetCurrentValue(PositionProperty, newest); // Neu begonnen, gerade erst sichtbar oder zu weit zurück: gleich ans Ende.
        }

        if (!_isAnimating && Position < newest && TopLevel.GetTopLevel(this) is { } top)
        {
            _isAnimating = true;
            _lastFrame = null;
            top.RequestAnimationFrame(OnFrame);
        }
    }

    private void OnFrame(TimeSpan time)
    {
        _isAnimating = false;
        if (!Trace.IsRunning || TopLevel.GetTopLevel(this) is not { } top)
        {
            return;
        }

        var newest = Trace.Duration;
        if (_lastFrame is { } last)
        {
            var speed = Math.Max(0.5, 1 + (Correction * ((newest - Position).TotalSeconds - Lag)));
            var next = Position + ((time - last) * speed);
            SetCurrentValue(PositionProperty, next < newest ? next : newest);
        }

        if (Position < newest && IsEffectivelyVisible)
        {
            _lastFrame = time;
            _isAnimating = true;
            top.RequestAnimationFrame(OnFrame);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerPressed(e);
        if (_pointer is null && Trace.CanScroll && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pointer = e.Pointer;
            _pressX = e.GetPosition(this).X;
            _pressPosition = Position;
            e.Pointer.Capture(this);
            e.PreventGestureRecognition();
            e.Handled = true;
        }
    }

    /// <summary>Die Linie bleibt unter dem Finger: Nach rechts ziehen geht zurück.</summary>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerMoved(e);
        if (e.Pointer == _pointer && Trace.CanScroll && Bounds.Width > LabelWidth)
        {
            e.Handled = true;
            MoveTo(_pressPosition - ((e.GetPosition(this).X - _pressX) / (Bounds.Width - LabelWidth) * PitchTrace.Window));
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

    /// <summary>Nach oben oder links drehen geht zurück.</summary>
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerWheelChanged(e);
        if (Trace.CanScroll)
        {
            e.Handled = true;
            MoveTo(Position - ((e.Delta.X + e.Delta.Y) * WheelStep));
        }
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size)); // damit die ganze Fläche reagiert
        if (MarkBrush is not { } mark || Bounds.Width <= LabelWidth || Bounds.Height <= NameHeight)
        {
            return;
        }

        var area = new Rect(LabelWidth, 0, Bounds.Width - LabelWidth, Bounds.Height);
        double Y(double cents) => NameHeight + ((area.Height - NameHeight) * (Range - Math.Clamp(cents, -Range, Range)) / (2 * Range));

        using (context.PushClip(new RoundedRect(area, CornerRadius)))
        {
            using (context.PushOpacity(0.5))
            {
                context.FillRectangle(EmptyBrush ?? Brushes.Transparent, area);
            }

            var top = Y(TunerViewModel.InTuneCents);
            context.FillRectangle(
                InTuneBrush ?? Brushes.Transparent, new Rect(area.X, top, area.Width, Y(-TunerViewModel.InTuneCents) - top));
            using (context.PushOpacity(0.2))
            {
                foreach (var cents in new[] { Range, Range / 2, 0, -Range / 2 })
                {
                    context.DrawLine(new Pen(mark), new Point(area.X, Y(cents)), new Point(area.Right, Y(cents)));
                }
            }

            DrawTrace(context, mark, area, Y);
        }

        using (context.PushOpacity(0.75))
        {
            foreach (var cents in new[] { Range, 0, -Range })
            {
                var label = Text(cents.ToString("+0;−0;0", CultureInfo.InvariantCulture), LabelSize, mark);
                var y = Math.Clamp(Y(cents) - (label.Height / 2), 0, Bounds.Height - label.Height);
                context.DrawText(label, new Point(LabelWidth - 6 - label.Width, y));
            }
        }
    }

    /// <summary>Ein Stück Linie pro Ton, am Anfang eine feine senkrechte Linie mit dem Namen.</summary>
    private void DrawTrace(DrawingContext context, IBrush mark, Rect area, Func<double, double> y)
    {
        var trace = Trace;
        var points = trace.Points;
        var position = Position;

        // Nur der Ausschnitt: ab dem Anfang des Tons, der am linken Rand liegt oder gerade hinausgeschoben wurde.
        var first = PitchRecording.FirstFrom(points, position - PitchTrace.Window - MaxLag);
        while (first > 0 && first < points.Count && Continues(points, first))
        {
            first--;
        }

        if (first == points.Count)
        {
            return;
        }

        double X(PitchPoint point) => area.Right - ((position - point.At) / PitchTrace.Window * area.Width);

        var line = new Pen(mark, 2.5, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        var nextName = double.NegativeInfinity;
        for (var start = first; start < points.Count && points[start].At <= position;)
        {
            var end = start + 1;
            while (end < points.Count && Continues(points, end))
            {
                end++;
            }

            var part = new StreamGeometry();
            using (var path = part.Open())
            {
                path.BeginFigure(new Point(X(points[start]), y(points[start].Cents)), isFilled: false);
                for (var i = start + 1; i < end; i++)
                {
                    path.LineTo(new Point(X(points[i]), y(points[i].Cents)));
                }

                path.EndFigure(isClosed: false);
            }

            context.DrawGeometry(null, line, part);
            if (end - start >= MinNamedPoints)
            {
                // Am linken Rand bleibt der Name stehen, bis ihn der nächste Ton hinausschiebt.
                var name = Text(trace.NameOf(points[start].Midi), NameSize, mark);
                var x = X(points[start]);
                if (x < area.X)
                {
                    x = Math.Min(area.X, X(points[end - 1]) - name.Width - 10);
                }
                else if (x < nextName)
                {
                    start = end;
                    continue;
                }

                using (context.PushOpacity(0.3))
                {
                    context.DrawLine(new Pen(mark), new Point(x, 0), new Point(x, area.Bottom));
                }

                context.DrawText(name, new Point(x + 5, (NameHeight - name.Height) / 2));
                nextName = x + name.Width + 10;
            }

            start = end;
        }
    }

    /// <summary>Der Punkt gehört zum selben Ton wie der davor.</summary>
    private static bool Continues(IReadOnlyList<PitchPoint> points, int index) =>
        points[index].Midi == points[index - 1].Midi && points[index].At - points[index - 1].At <= MaxGap;

    private FormattedText Text(string text, double size, IBrush brush) => new(
        text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(TextElement.GetFontFamily(this)), size, brush);
}
