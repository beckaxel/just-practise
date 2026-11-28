using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using JustPractise.Core.Pieces;

namespace JustPractise.App.Player;

/// <summary>
/// Die Abschnittsleiste unter der Wellenform: die Übeabschnitte in ihren Farben, dazu die Griffe der Übemarker.
/// Ein Tipp auf einen Abschnitt oder Griff meldet ihn, Ziehen an einem Griff verschiebt den Marker fein.
/// </summary>
/// <remarks>
/// Die Leiste ist zweigeteilt: In der oberen Hälfte wählt ein Tipp immer den Abschnitt genau an dieser Stelle, auch
/// wenn er nur wenige Pixel breit ist. Die Griffe sitzen in der unteren Hälfte und sind nur dort zu greifen, dafür
/// großzügig, damit es auch mit dem Finger geht.
/// Beim Ziehen entspricht die ganze Breite <see cref="WaveformControl.MagnifierSeconds"/>, so wie in der Lupe: Ein
/// Pixel sind wenige Millisekunden, und der Marker in der Lupe bleibt unter Maus oder Finger. Hält man den Zeiger beim
/// Ziehen links oder rechts außerhalb der Leiste, wandert der Marker weiter, je weiter draußen, desto schneller; die
/// Lupe scrollt mit.
/// </remarks>
public sealed class SectionBar : Control
{
    public static readonly StyledProperty<PracticeSections?> SectionsProperty =
        AvaloniaProperty.Register<SectionBar, PracticeSections?>(nameof(Sections));

    public static readonly StyledProperty<double> DurationProperty =
        AvaloniaProperty.Register<SectionBar, double>(nameof(Duration));

    public static readonly StyledProperty<int> SelectedMarkerProperty =
        AvaloniaProperty.Register<SectionBar, int>(nameof(SelectedMarker), -1);

    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        AvaloniaProperty.Register<SectionBar, IBrush?>(nameof(Background));

    public static readonly StyledProperty<IBrush?> HandleBrushProperty =
        AvaloniaProperty.Register<SectionBar, IBrush?>(nameof(HandleBrush), Brushes.White);

    public static readonly StyledProperty<IBrush?> SelectedHandleBrushProperty =
        AvaloniaProperty.Register<SectionBar, IBrush?>(nameof(SelectedHandleBrush), Brushes.Orange);

    /// <summary>So weit neben einem Griff trifft ein Tipp ihn noch, auch mit dem Finger.</summary>
    private const double HandleReach = 18;

    /// <summary>Ab diesem Anteil der Höhe beginnt unten der Bereich der Griffe.</summary>
    private const double HandleArea = 0.5;

    /// <summary>Erst ab dieser Bewegung wird aus einem Tipp auf einen Griff ein Ziehen.</summary>
    private const double DragThreshold = 4;

    private IPointer? _pointer;
    private int _pressedMarker = -1;
    private int _pressedSection = -1;
    /// <summary>So schnell wandert der Marker höchstens, wenn der Zeiger außerhalb der Leiste steht, in Sekunden pro Sekunde.</summary>
    private const double MaxEdgeSpeed = 3;

    /// <summary>So weit außerhalb wird die höchste Geschwindigkeit erreicht.</summary>
    private const double EdgeSpeedDistance = 80;

    private static readonly TimeSpan EdgeInterval = TimeSpan.FromMilliseconds(30);

    private DispatcherTimer? _edgeTimer;
    private double _pressX;
    private double _pressSeconds;
    private double _pointerX;
    private bool _dragging;

    static SectionBar()
    {
        AffectsRender<SectionBar>(
            SectionsProperty, DurationProperty, SelectedMarkerProperty, BackgroundProperty, HandleBrushProperty,
            SelectedHandleBrushProperty);
        ClipToBoundsProperty.OverrideDefaultValue<SectionBar>(true);
    }

    /// <summary>Ein Abschnitt wurde angetippt.</summary>
    public event EventHandler<SectionBarEventArgs>? SectionTapped;

    /// <summary>Ein Griff wurde angetippt, ohne zu ziehen.</summary>
    public event EventHandler<SectionBarEventArgs>? MarkerTapped;

    public event EventHandler<SectionBarEventArgs>? MarkerDragStarted;

    /// <summary>Der gezogene Marker soll an die Stelle <see cref="SectionBarEventArgs.Seconds"/>.</summary>
    public event EventHandler<SectionBarEventArgs>? MarkerDragged;

    public event EventHandler<SectionBarEventArgs>? MarkerDragEnded;

    public PracticeSections? Sections
    {
        get => GetValue(SectionsProperty);
        set => SetValue(SectionsProperty, value);
    }

    /// <summary>Die Länge des Stücks in Sekunden.</summary>
    public double Duration
    {
        get => GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    /// <summary>Der gewählte Übemarker, −1 ohne.</summary>
    public int SelectedMarker
    {
        get => GetValue(SelectedMarkerProperty);
        set => SetValue(SelectedMarkerProperty, value);
    }

    public IBrush? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public IBrush? HandleBrush
    {
        get => GetValue(HandleBrushProperty);
        set => SetValue(HandleBrushProperty, value);
    }

    public IBrush? SelectedHandleBrush
    {
        get => GetValue(SelectedHandleBrushProperty);
        set => SetValue(SelectedHandleBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        context.FillRectangle(Background ?? Brushes.Transparent, new Rect(size));
        if (Sections is not { } sections || Duration <= 0 || size.Width <= 0)
        {
            return;
        }

        for (var i = 0; i < sections.Count; i++)
        {
            var left = X(sections.StartMs(i) / 1000.0);
            var right = sections.EndMs(i) is { } end ? X(end / 1000.0) : size.Width;
            var opacity = sections.Selected is not { } selected ? 0.75 : selected == i ? 1 : 0.25;
            using (context.PushOpacity(opacity))
            {
                context.FillRectangle(SectionColors.For(i), new Rect(left, 0, Math.Max(0, right - left), size.Height));
            }
        }

        for (var i = 0; i < sections.Markers.Count; i++)
        {
            var x = X(sections.Markers[i] / 1000.0);
            var isSelected = i == SelectedMarker;
            if ((isSelected ? SelectedHandleBrush : HandleBrush) is not { } brush)
            {
                continue;
            }

            // Ein dünner Strich über die ganze Höhe und ein Griff in der unteren Hälfte; der gewählte ist breiter.
            var grip = isSelected ? 16 : 10;
            var top = size.Height * HandleArea;
            context.FillRectangle(brush, new Rect(x - 1, 0, 2, size.Height));
            context.DrawRectangle(brush, null, new RoundedRect(new Rect(x - (grip / 2), top + 2, grip, size.Height - top - 6), 4));
        }
    }

    private double X(double seconds) => Math.Clamp(seconds / Duration, 0, 1) * Bounds.Width;

    private double Seconds(double x) => Math.Clamp(x / Math.Max(1, Bounds.Width), 0, 1) * Duration;

    /// <summary>Der Griff, der dieser Stelle am nächsten liegt, wenn er nah genug ist; sonst −1.</summary>
    private int MarkerNear(double x)
    {
        var found = -1;
        var distance = HandleReach;
        var markers = Sections?.Markers ?? [];
        for (var i = 0; i < markers.Count; i++)
        {
            var d = Math.Abs(X(markers[i] / 1000.0) - x);
            if (d <= distance)
            {
                found = i;
                distance = d;
            }
        }

        return found;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_pointer is not null || Sections is not { } sections || Duration <= 0 ||
            !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var point = e.GetPosition(this);
        var x = point.X;
        _pointer = e.Pointer;
        _pressX = x;
        _dragging = false;
        _pressedMarker = point.Y >= Bounds.Height * HandleArea ? MarkerNear(x) : -1;
        _pressedSection = _pressedMarker < 0 ? sections.SectionAt(Seconds(x) * 1000) : -1;
        _pressSeconds = _pressedMarker >= 0 ? sections.Markers[_pressedMarker] / 1000.0 : 0;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer != _pointer || _pressedMarker < 0)
        {
            return;
        }

        e.Handled = true;
        _pointerX = e.GetPosition(this).X;
        var dx = _pointerX - _pressX;
        if (!_dragging && Math.Abs(dx) >= DragThreshold)
        {
            _dragging = true;
            MarkerDragStarted?.Invoke(this, new SectionBarEventArgs(_pressedMarker, _pressSeconds));
        }

        if (_dragging)
        {
            Drag();
            UpdateEdgeTimer();
        }
    }

    /// <summary>Meldet die Stelle, an die der Marker zum Zeiger gehört.</summary>
    private void Drag()
    {
        var seconds = _pressSeconds + ((_pointerX - _pressX) * WaveformControl.MagnifierSeconds / Math.Max(1, Bounds.Width));
        MarkerDragged?.Invoke(this, new SectionBarEventArgs(_pressedMarker, seconds));
    }

    /// <summary>Wie weit der Zeiger links (negativ) oder rechts (positiv) außerhalb der Leiste steht, 0 innerhalb.</summary>
    private double Overshoot() =>
        _pointerX < 0 ? _pointerX : _pointerX > Bounds.Width ? _pointerX - Bounds.Width : 0;

    private void UpdateEdgeTimer()
    {
        if (Overshoot() == 0)
        {
            _edgeTimer?.Stop();
            return;
        }

        if (_edgeTimer is null)
        {
            _edgeTimer = new DispatcherTimer { Interval = EdgeInterval };
            _edgeTimer.Tick += (_, _) => DragAtEdge();
        }

        _edgeTimer.Start();
    }

    /// <summary>Steht der Zeiger außerhalb, rückt der Marker ein Stück weiter, als wäre er dorthin gezogen worden.</summary>
    private void DragAtEdge()
    {
        var overshoot = Overshoot();
        if (!_dragging || overshoot == 0 || Sections is not { } sections || _pressedMarker >= sections.Markers.Count)
        {
            _edgeTimer?.Stop();
            return;
        }

        // Vom tatsächlichen Stand aus weiter, damit ein Nachbar, an dem der Marker anstößt, nichts aufstaut.
        var offset = (_pointerX - _pressX) * WaveformControl.MagnifierSeconds / Math.Max(1, Bounds.Width);
        var speed = Math.Sign(overshoot) * MaxEdgeSpeed * Math.Min(1, Math.Abs(overshoot) / EdgeSpeedDistance);
        _pressSeconds = (sections.Markers[_pressedMarker] / 1000.0) - offset + (speed * EdgeInterval.TotalSeconds);
        Drag();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Pointer != _pointer)
        {
            return;
        }

        e.Handled = true;
        var marker = _pressedMarker;
        var section = _pressedSection;
        var dragging = _dragging;
        var inside = new Rect(Bounds.Size).Contains(e.GetPosition(this));
        Reset();
        e.Pointer.Capture(null);

        if (dragging)
        {
            MarkerDragEnded?.Invoke(this, new SectionBarEventArgs(marker, 0));
        }
        else if (marker >= 0)
        {
            MarkerTapped?.Invoke(this, new SectionBarEventArgs(marker, 0));
        }
        else if (section >= 0 && inside)
        {
            SectionTapped?.Invoke(this, new SectionBarEventArgs(section, 0));
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Pointer != _pointer)
        {
            return;
        }

        var marker = _pressedMarker;
        var dragging = _dragging;
        Reset();
        if (dragging)
        {
            MarkerDragEnded?.Invoke(this, new SectionBarEventArgs(marker, 0));
        }
    }

    private void Reset()
    {
        _edgeTimer?.Stop();
        _pointer = null;
        _pressedMarker = -1;
        _pressedSection = -1;
        _dragging = false;
    }
}

/// <summary>Welcher Abschnitt oder Übemarker gemeint ist, beim Ziehen mit der neuen Stelle in Sekunden.</summary>
public sealed class SectionBarEventArgs(int index, double seconds) : EventArgs
{
    public int Index { get; } = index;

    public double Seconds { get; } = seconds;
}
