using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using JustPractise.Core.Pieces;
using JustPractise.Core.Waveform;

namespace JustPractise.App.Player;

/// <summary>
/// Zeichnet die Wellenform des ganzen Stücks mit der Abspielposition, eingefärbt nach Übeabschnitten: Der gewählte
/// Abschnitt ist voll zu sehen, die anderen gedimmt, der schon gespielte Teil kräftiger. Tippen oder Ziehen mit Maus
/// oder Finger springt an die Stelle, wie beim Fortschrittsbalken; ein Doppelklick oder Doppeltipp meldet die Stelle
/// zusätzlich über <see cref="MarkerRequested"/>, um dort einen Übemarker zu setzen.
/// </summary>
/// <remarks>
/// Solange ein Übemarker gezogen wird (<see cref="MagnifierStart"/>), zeigt sie als Lupe nur einen festen Ausschnitt
/// von <see cref="MagnifierSeconds"/> um ihn, und der gezogene Marker (<see cref="SelectedMarker"/>) wandert darin. Die Form der Wellenform wird nur neu berechnet, wenn sich der gezeigte Ausschnitt, die Größe
/// oder die Spitzen ändern; die Abspielposition ändert nur, wo die Farbe wechselt.
/// </remarks>
public sealed class WaveformControl : Control
{
    public static readonly StyledProperty<WaveformPeaks?> PeaksProperty =
        AvaloniaProperty.Register<WaveformControl, WaveformPeaks?>(nameof(Peaks));

    public static readonly StyledProperty<double> DurationProperty =
        AvaloniaProperty.Register<WaveformControl, double>(nameof(Duration));

    public static readonly StyledProperty<double> PositionProperty =
        AvaloniaProperty.Register<WaveformControl, double>(nameof(Position), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<PracticeSections?> SectionsProperty =
        AvaloniaProperty.Register<WaveformControl, PracticeSections?>(nameof(Sections));

    public static readonly StyledProperty<int> SelectedMarkerProperty =
        AvaloniaProperty.Register<WaveformControl, int>(nameof(SelectedMarker), -1);

    public static readonly StyledProperty<double> MagnifierStartProperty =
        AvaloniaProperty.Register<WaveformControl, double>(nameof(MagnifierStart), double.NaN);

    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        AvaloniaProperty.Register<WaveformControl, IBrush?>(nameof(Background));

    public static readonly StyledProperty<IBrush?> WaveBrushProperty =
        AvaloniaProperty.Register<WaveformControl, IBrush?>(nameof(WaveBrush), Brushes.Gray);

    public static readonly StyledProperty<IBrush?> MarkerBrushProperty =
        AvaloniaProperty.Register<WaveformControl, IBrush?>(nameof(MarkerBrush), Brushes.Gray);

    public static readonly StyledProperty<IBrush?> MagnifierBrushProperty =
        AvaloniaProperty.Register<WaveformControl, IBrush?>(nameof(MagnifierBrush), Brushes.Orange);

    public static readonly StyledProperty<IBrush?> PositionBrushProperty =
        AvaloniaProperty.Register<WaveformControl, IBrush?>(nameof(PositionBrush), Brushes.White);

    private float[] _min = [];
    private float[] _max = [];
    private StreamGeometry? _shape;
    /// <summary>Die ganze Breite der Lupe in Sekunden.</summary>
    public const double MagnifierSeconds = 3;

    private const double PlayedOpacity = 1;
    private const double UnplayedOpacity = 0.5;
    private const double DimmedOpacity = 0.25;

    private (WaveformPeaks? Peaks, double Start, double Span, Size Size) _shapeKey;
    private IPointer? _pointer;

    static WaveformControl()
    {
        AffectsRender<WaveformControl>(
            PeaksProperty, DurationProperty, PositionProperty, SectionsProperty, SelectedMarkerProperty, MagnifierStartProperty, BackgroundProperty,
            WaveBrushProperty, MarkerBrushProperty, MagnifierBrushProperty, PositionBrushProperty);
        ClipToBoundsProperty.OverrideDefaultValue<WaveformControl>(true);
    }

    public WaveformPeaks? Peaks
    {
        get => GetValue(PeaksProperty);
        set => SetValue(PeaksProperty, value);
    }

    /// <summary>Die Länge des Stücks in Sekunden, soweit schon decodiert.</summary>
    public double Duration
    {
        get => GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    /// <summary>Die Abspielposition in Sekunden. Tippen oder Ziehen setzt sie.</summary>
    public double Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    /// <summary>Doppelklick oder Doppeltipp: An dieser Stelle (<see cref="SectionEventArgs.Seconds"/>) soll ein Übemarker hin.</summary>
    public event EventHandler<SectionEventArgs>? MarkerRequested;

    public PracticeSections? Sections
    {
        get => GetValue(SectionsProperty);
        set => SetValue(SectionsProperty, value);
    }

    /// <summary>Der gewählte bzw. gezogene Übemarker, −1 ohne.</summary>
    public int SelectedMarker
    {
        get => GetValue(SelectedMarkerProperty);
        set => SetValue(SelectedMarkerProperty, value);
    }

    /// <summary>Der Anfang der Lupe in Sekunden; <see cref="double.NaN"/> zeigt das ganze Stück.</summary>
    public double MagnifierStart
    {
        get => GetValue(MagnifierStartProperty);
        set => SetValue(MagnifierStartProperty, value);
    }

    public IBrush? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public IBrush? WaveBrush
    {
        get => GetValue(WaveBrushProperty);
        set => SetValue(WaveBrushProperty, value);
    }

    /// <summary>Die Striche der Übemarker.</summary>
    public IBrush? MarkerBrush
    {
        get => GetValue(MarkerBrushProperty);
        set => SetValue(MarkerBrushProperty, value);
    }

    /// <summary>Rahmen der Lupe und der gezogene Übemarker darin.</summary>
    public IBrush? MagnifierBrush
    {
        get => GetValue(MagnifierBrushProperty);
        set => SetValue(MagnifierBrushProperty, value);
    }

    public IBrush? PositionBrush
    {
        get => GetValue(PositionBrushProperty);
        set => SetValue(PositionBrushProperty, value);
    }

    private bool IsMagnified => double.IsFinite(MagnifierStart);

    /// <summary>Der gezeigte Ausschnitt in Sekunden: das ganze Stück oder die Umgebung des gezogenen Markers.</summary>
    private (double Start, double Span) View() =>
        IsMagnified ? (MagnifierStart, MagnifierSeconds) : (0, Duration);

    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;

        // Auch ohne Hintergrund überall treffbar, damit Tippen neben der Kurve wirkt.
        context.FillRectangle(Background ?? Brushes.Transparent, new Rect(size));
        if (size.Width <= 0 || size.Height <= 0)
        {
            return;
        }

        var (start, span) = View();
        double X(double seconds) => span > 0 ? (seconds - start) / span * size.Width : 0;

        var positionX = Math.Clamp(X(Position), 0, size.Width);
        if (Shape(size, start, span) is { } shape)
        {
            var sections = Sections ?? PracticeSections.None;
            for (var i = 0; i < sections.Count; i++)
            {
                var left = Math.Clamp(X(sections.StartMs(i) / 1000.0), 0, size.Width);
                var right = Math.Clamp(sections.EndMs(i) is { } end ? X(end / 1000.0) : size.Width, 0, size.Width);
                if (right <= left)
                {
                    continue;
                }

                // Die Lupe zeigt alles voll, damit man beim Verschieben auch neben dem gewählten Abschnitt genau sieht.
                var brush = SectionColors.For(i);
                if (IsMagnified)
                {
                    DrawPart(context, shape, brush, left, right, size.Height, 1);
                    continue;
                }

                var dim = sections.Selected is { } selected && selected != i ? DimmedOpacity : 1;
                var played = Math.Clamp(positionX, left, right);
                DrawPart(context, shape, brush, left, played, size.Height, dim * PlayedOpacity);
                DrawPart(context, shape, brush, played, right, size.Height, dim * UnplayedOpacity);
            }
        }
        else if (WaveBrush is { } waveBrush)
        {
            context.FillRectangle(waveBrush, new Rect(0, (size.Height / 2) - 0.5, size.Width, 1));
        }

        if (Sections is { } markers && MarkerBrush is { } markerBrush)
        {
            foreach (var marker in markers.Markers)
            {
                var x = X(marker / 1000.0);
                if (x >= -1 && x <= size.Width + 1)
                {
                    context.FillRectangle(markerBrush, new Rect(x - 0.75, 0, 1.5, size.Height));
                }
            }
        }

        if (Duration > 0 && PositionBrush is { } positionBrush && Position >= start && Position <= start + span)
        {
            context.FillRectangle(positionBrush, new Rect(positionX - 1, 0, 2, size.Height));
        }

        if (IsMagnified && MagnifierBrush is { } magnifierBrush)
        {
            // Ein Rahmen als Zeichen der Lupe, dazu der gezogene Marker mit seiner Stelle auf die Millisekunde.
            context.DrawRectangle(null, new Pen(magnifierBrush, 2), new Rect(1, 1, size.Width - 2, size.Height - 2));
            if (Sections is { } dragged && SelectedMarker >= 0 && SelectedMarker < dragged.Markers.Count)
            {
                var seconds = dragged.Markers[SelectedMarker] / 1000.0;
                var x = X(seconds);
                context.FillRectangle(magnifierBrush, new Rect(x - 1.5, 0, 3, size.Height));
                var text = new FormattedText(
                    FormatMarker(seconds), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 16, magnifierBrush);
                var textX = x + 8 + text.Width <= size.Width ? x + 8 : x - 8 - text.Width; // am rechten Rand links daneben
                context.DrawText(text, new Point(textX, 6));
            }
        }
    }

    /// <summary><c>m:ss.mmm</c>, damit man beim Verschieben die Millisekunden sieht.</summary>
    private static string FormatMarker(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return time.ToString(time.TotalHours >= 1 ? @"h\:mm\:ss\.fff" : @"m\:ss\.fff", CultureInfo.InvariantCulture);
    }

    private static void DrawPart(DrawingContext context, Geometry shape, IBrush brush, double left, double right, double height, double opacity)
    {
        if (right <= left)
        {
            return;
        }

        using (context.PushClip(new Rect(left, 0, right - left, height)))
        using (context.PushOpacity(opacity))
        {
            context.DrawGeometry(brush, null, shape);
        }
    }

    /// <summary>Die Form der Wellenform als eine Fläche: oben die größten Werte, unten die kleinsten.</summary>
    private StreamGeometry? Shape(Size size, double start, double span)
    {
        if (Peaks is not { } peaks || Duration <= 0 || span <= 0)
        {
            return null;
        }

        var key = (peaks, start, span, size);
        if (_shape is not null && _shapeKey == key)
        {
            return _shape;
        }

        var columns = Math.Max(1, (int)Math.Ceiling(size.Width));
        if (_min.Length != columns)
        {
            _min = new float[columns];
            _max = new float[columns];
        }

        peaks.Envelope(start * peaks.SampleRate, span * peaks.SampleRate / columns, _min, _max);

        var middle = size.Height / 2;
        var scale = middle * 0.95;
        var step = size.Width / columns;
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(0, middle - Top(0)), isFilled: true);
            for (var i = 0; i < columns; i++)
            {
                context.LineTo(new Point((i + 0.5) * step, middle - Top(i)));
            }

            context.LineTo(new Point(size.Width, middle - Top(columns - 1)));
            context.LineTo(new Point(size.Width, middle - Bottom(columns - 1)));
            for (var i = columns - 1; i >= 0; i--)
            {
                context.LineTo(new Point((i + 0.5) * step, middle - Bottom(i)));
            }

            context.LineTo(new Point(0, middle - Bottom(0)));
            context.EndFigure(isClosed: true);
        }

        _shape = geometry;
        _shapeKey = key;
        return geometry;

        // Mindestens ein Pixel hoch, damit auch Stille als Linie zu sehen ist.
        double Top(int i) => Math.Max(_max[i] * scale, (_min[i] * scale) + 1);
        double Bottom(int i) => _min[i] * scale;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_pointer is not null || Duration <= 0 || IsMagnified || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _pointer = e.Pointer;
        e.Pointer.Capture(this);
        e.Handled = true;
        SeekTo(e.GetPosition(this).X);
        if (e.ClickCount == 2)
        {
            MarkerRequested?.Invoke(this, new SectionEventArgs(-1, Position));
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer == _pointer)
        {
            e.Handled = true;
            SeekTo(e.GetPosition(this).X);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Pointer == _pointer)
        {
            e.Handled = true;
            e.Pointer.Capture(null);
            _pointer = null;
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Pointer == _pointer)
        {
            _pointer = null;
        }
    }

    private void SeekTo(double x) => Position = Math.Clamp(x / Math.Max(1, Bounds.Width), 0, 1) * Duration;
}
