using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace JustPractise.App.Controls;

/// <summary>
/// Ein Regler mit drei Knöpfen auf einer gemeinsamen Skala, z. B. für die Lautstärken von Unterteilung, Schlag und
/// Betonung: <see cref="Low"/>, <see cref="Middle"/> und <see cref="High"/>. Sie unterscheiden sich vor allem in der
/// Farbe und nur leicht in der Größe.
/// </summary>
/// <remarks>
/// Die Knöpfe bleiben in ihrer Reihenfolge, keiner überholt den nächsten. Liegen mehrere aufeinander, entscheidet die
/// erste Bewegung: nach links der untere, nach rechts der obere. Ein inaktiver Knopf (z. B. Unterteilung, solange es
/// keine gibt) ist blass, lässt sich aber trotzdem verschieben.
/// </remarks>
public sealed class LevelSlider : Control
{
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<LevelSlider, double>(nameof(Minimum));

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<LevelSlider, double>(nameof(Maximum), 1);

    public static readonly StyledProperty<double> StepProperty =
        AvaloniaProperty.Register<LevelSlider, double>(nameof(Step), 0.5);

    public static readonly StyledProperty<double> LowProperty =
        AvaloniaProperty.Register<LevelSlider, double>(nameof(Low), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> MiddleProperty =
        AvaloniaProperty.Register<LevelSlider, double>(nameof(Middle), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> HighProperty =
        AvaloniaProperty.Register<LevelSlider, double>(nameof(High), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsLowActiveProperty =
        AvaloniaProperty.Register<LevelSlider, bool>(nameof(IsLowActive), true);

    public static readonly StyledProperty<bool> IsHighActiveProperty =
        AvaloniaProperty.Register<LevelSlider, bool>(nameof(IsHighActive), true);

    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<LevelSlider, IBrush?>(nameof(TrackBrush), Brushes.Gray);

    public static readonly StyledProperty<IBrush?> LowBrushProperty =
        AvaloniaProperty.Register<LevelSlider, IBrush?>(nameof(LowBrush), Brushes.LightGray);

    public static readonly StyledProperty<IBrush?> KnobBrushProperty =
        AvaloniaProperty.Register<LevelSlider, IBrush?>(nameof(KnobBrush), Brushes.White);

    public static readonly StyledProperty<IBrush?> HighBrushProperty =
        AvaloniaProperty.Register<LevelSlider, IBrush?>(nameof(HighBrush), Brushes.Orange);

    /// <summary>Halbmesser der Knöpfe: klein, mittel, groß.</summary>
    public static readonly double[] Radii = [11, 12, 13];

    /// <summary>So weit neben einem Knopf greift man ihn noch, auch mit dem Finger.</summary>
    private const double Reach = 22;

    private const double InactiveOpacity = 0.35;

    /// <summary>Ein zarter Rand, damit sich deckende Knöpfe unterscheiden lassen.</summary>
    private static readonly ImmutablePen Outline = new(new ImmutableSolidColorBrush(Colors.Black, 0.25), 1);

    private IPointer? _pointer;
    private int _knob = -1;
    private int[] _candidates = [];
    private double _grabOffset;
    private double _pressX;

    static LevelSlider()
    {
        AffectsRender<LevelSlider>(
            MinimumProperty, MaximumProperty, LowProperty, MiddleProperty, HighProperty, IsLowActiveProperty,
            IsHighActiveProperty, TrackBrushProperty, LowBrushProperty, KnobBrushProperty, HighBrushProperty);
    }

    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Die Knöpfe rasten in diesen Schritten ein.</summary>
    public double Step
    {
        get => GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    /// <summary>Der kleine Knopf, immer höchstens <see cref="Middle"/>.</summary>
    public double Low
    {
        get => GetValue(LowProperty);
        set => SetValue(LowProperty, value);
    }

    public double Middle
    {
        get => GetValue(MiddleProperty);
        set => SetValue(MiddleProperty, value);
    }

    /// <summary>Der große Knopf, immer mindestens <see cref="Middle"/>.</summary>
    public double High
    {
        get => GetValue(HighProperty);
        set => SetValue(HighProperty, value);
    }

    public bool IsLowActive
    {
        get => GetValue(IsLowActiveProperty);
        set => SetValue(IsLowActiveProperty, value);
    }

    public bool IsHighActive
    {
        get => GetValue(IsHighActiveProperty);
        set => SetValue(IsHighActiveProperty, value);
    }

    public IBrush? TrackBrush
    {
        get => GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    /// <summary>Die Farbe des unteren Knopfs, z. B. ein helles Grau für die Unterteilung.</summary>
    public IBrush? LowBrush
    {
        get => GetValue(LowBrushProperty);
        set => SetValue(LowBrushProperty, value);
    }

    /// <summary>Die Farbe des mittleren Knopfs.</summary>
    public IBrush? KnobBrush
    {
        get => GetValue(KnobBrushProperty);
        set => SetValue(KnobBrushProperty, value);
    }

    /// <summary>Die Farbe des großen Knopfs, z. B. die Akzentfarbe für die Betonung.</summary>
    public IBrush? HighBrush
    {
        get => GetValue(HighBrushProperty);
        set => SetValue(HighBrushProperty, value);
    }

    private static double Padding => Radii[^1] + 2;

    private double X(double value)
    {
        var range = Math.Max(1e-9, Maximum - Minimum);
        return Padding + (Math.Clamp((value - Minimum) / range, 0, 1) * Math.Max(0, Bounds.Width - (2 * Padding)));
    }

    private double Value(double x)
    {
        var width = Math.Max(1, Bounds.Width - (2 * Padding));
        return Minimum + ((x - Padding) / width * (Maximum - Minimum));
    }

    private double Get(int knob) => knob switch { 0 => Low, 1 => Middle, _ => High };

    private void Set(int knob, double value)
    {
        switch (knob)
        {
            case 0:
                Low = value;
                break;
            case 1:
                Middle = value;
                break;
            default:
                High = value;
                break;
        }
    }

    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        context.FillRectangle(Brushes.Transparent, new Rect(size)); // überall treffbar
        var middle = size.Height / 2;
        if (TrackBrush is { } track)
        {
            context.DrawRectangle(track, null, new RoundedRect(new Rect(Padding, middle - 2, Math.Max(0, size.Width - (2 * Padding)), 4), 2));
        }

        // Der große zuerst, damit der kleine obenauf liegt, wenn sie sich decken.
        DrawKnob(context, 2, HighBrush, IsHighActive, middle);
        DrawKnob(context, 1, KnobBrush, true, middle);
        DrawKnob(context, 0, LowBrush, IsLowActive, middle);
    }

    private void DrawKnob(DrawingContext context, int knob, IBrush? brush, bool active, double middle)
    {
        if (brush is null)
        {
            return;
        }

        var radius = Radii[knob];
        using (context.PushOpacity(active ? 1 : InactiveOpacity))
        {
            context.DrawEllipse(brush, Outline, new Point(X(Get(knob)), middle), radius, radius);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_pointer is not null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var x = e.GetPosition(this).X;
        var nearest = Enumerable.Range(0, 3).OrderBy(knob => Math.Abs(X(Get(knob)) - x)).First();
        if (Math.Abs(X(Get(nearest)) - x) > Reach)
        {
            return;
        }

        // Alle Knöpfe, die auf dem nächsten liegen: Welcher es ist, entscheidet die erste Bewegung.
        _candidates = [.. Enumerable.Range(0, 3).Where(knob => Math.Abs(X(Get(knob)) - X(Get(nearest))) < 1)];
        _knob = _candidates.Length == 1 ? nearest : -1;
        _grabOffset = Get(nearest) - Value(x);
        _pressX = x;
        _pointer = e.Pointer;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer != _pointer)
        {
            return;
        }

        e.Handled = true;
        var x = e.GetPosition(this).X;
        if (_knob < 0)
        {
            if (Math.Abs(x - _pressX) < 1)
            {
                return;
            }

            _knob = x < _pressX ? _candidates.Min() : _candidates.Max();
        }

        var low = _knob == 0 ? Minimum : Get(_knob - 1);
        var high = _knob == 2 ? Maximum : Get(_knob + 1);
        var value = Value(x) + _grabOffset;
        if (Step > 0)
        {
            value = Math.Round(value / Step) * Step;
        }

        Set(_knob, Math.Clamp(value, low, high));
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Pointer == _pointer)
        {
            e.Handled = true;
            _pointer = null;
            _knob = -1;
            e.Pointer.Capture(null);
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Pointer == _pointer)
        {
            _pointer = null;
            _knob = -1;
        }
    }
}
