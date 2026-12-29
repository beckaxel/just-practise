using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using JustPractise.Core.Pieces;

namespace JustPractise.App.Player;

/// <summary>
/// Der Fortschritt des Stücks als Balken, für den reduzierten Player: Gespieltes ist voll, der Rest blass. Gibt es
/// Übeabschnitte, stehen sie in ihren Farben, unter dem gewählten ein Strich. Tippen oder Ziehen springt an die Stelle.
/// </summary>
public sealed class PlayerProgressBar : Control
{
    public static readonly StyledProperty<double> DurationProperty =
        AvaloniaProperty.Register<PlayerProgressBar, double>(nameof(Duration));

    public static readonly StyledProperty<double> PositionProperty =
        AvaloniaProperty.Register<PlayerProgressBar, double>(nameof(Position), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<PracticeSections?> SectionsProperty =
        AvaloniaProperty.Register<PlayerProgressBar, PracticeSections?>(nameof(Sections));

    /// <summary>Der leere Balken.</summary>
    public static readonly StyledProperty<IBrush?> EmptyBrushProperty =
        AvaloniaProperty.Register<PlayerProgressBar, IBrush?>(nameof(EmptyBrush));

    /// <summary>Das Gespielte, solange es keine Übeabschnitte gibt.</summary>
    public static readonly StyledProperty<IBrush?> FillBrushProperty =
        AvaloniaProperty.Register<PlayerProgressBar, IBrush?>(nameof(FillBrush));

    /// <summary>Die Stelle und der Strich unter dem gewählten Abschnitt.</summary>
    public static readonly StyledProperty<IBrush?> MarkBrushProperty =
        AvaloniaProperty.Register<PlayerProgressBar, IBrush?>(nameof(MarkBrush));

    private const double BarHeight = 12;
    private const double PositionWidth = 4;
    private const double RestOpacity = 0.35;

    /// <summary>So weit ragt die Stelle über den Balken hinaus; darunter liegt der Strich des gewählten Abschnitts.</summary>
    private const double Overhang = 5;

    private IPointer? _pointer;

    static PlayerProgressBar() => AffectsRender<PlayerProgressBar>(
        DurationProperty, PositionProperty, SectionsProperty, EmptyBrushProperty, FillBrushProperty, MarkBrushProperty);

    /// <summary>Die Länge des Stücks in Sekunden.</summary>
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

    public PracticeSections? Sections
    {
        get => GetValue(SectionsProperty);
        set => SetValue(SectionsProperty, value);
    }

    public IBrush? EmptyBrush
    {
        get => GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    public IBrush? FillBrush
    {
        get => GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    public IBrush? MarkBrush
    {
        get => GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        // Auch über und unter dem Balken lässt sich tippen.
        var size = Bounds.Size;
        context.FillRectangle(Brushes.Transparent, new Rect(size));
        var top = (size.Height - BarHeight) / 2;
        if (Duration <= 0 || size.Width <= 0)
        {
            DrawPart(context, EmptyBrush, 0, size.Width, top, 1);
            return;
        }

        var position = X(Position);
        if (Sections is { Markers.Count: > 0 } sections)
        {
            for (var i = 0; i < sections.Count; i++)
            {
                var left = X(sections.StartMs(i) / 1000.0);
                var right = sections.EndMs(i) is { } end ? X(end / 1000.0) : size.Width;
                var played = Math.Clamp(position, left, Math.Max(left, right));
                DrawPart(context, SectionColors.For(i), left, played, top, 1);
                DrawPart(context, SectionColors.For(i), played, right, top, RestOpacity);
                if (sections.Selected == i && right > left)
                {
                    context.DrawRectangle(MarkBrush, null, new Rect(left, top + BarHeight + 2, right - left, 2));
                }
            }
        }
        else
        {
            DrawPart(context, FillBrush, 0, position, top, 1);
            DrawPart(context, EmptyBrush, position, size.Width, top, 1);
        }

        var x = Math.Clamp(position - (PositionWidth / 2), 0, Math.Max(0, size.Width - PositionWidth));
        context.DrawRectangle(MarkBrush, null, new RoundedRect(new Rect(x, top - Overhang, PositionWidth, BarHeight + (2 * Overhang)), 2));
    }

    private static void DrawPart(DrawingContext context, IBrush? brush, double left, double right, double top, double opacity)
    {
        if (right <= left)
        {
            return;
        }

        using (context.PushOpacity(opacity))
        {
            context.DrawRectangle(brush, null, new Rect(left, top, right - left, BarHeight));
        }
    }

    private double X(double seconds) => Math.Clamp(seconds / Duration, 0, 1) * Bounds.Width;

    private void SeekTo(double x) => Position = Math.Clamp(x / Math.Max(1, Bounds.Width), 0, 1) * Duration;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_pointer is null && Duration > 0 && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pointer = e.Pointer;
            e.Pointer.Capture(this);
            e.Handled = true;
            SeekTo(e.GetPosition(this).X);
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
}
