using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering;

namespace JustPractise.App.Controls;

/// <summary>
/// Ein Feld im Quintenzirkel als Knopf: ein Zwölftel des äußeren oder inneren Rings. Es zeichnet sich selbst und
/// reagiert nur innerhalb seines Ausschnitts; sonst verhält es sich wie jeder Knopf, auch mit der Tastatur.
/// </summary>
public sealed class CircleKeyButton : Button, ICustomHitTest
{
    public static readonly StyledProperty<int> PositionProperty = AvaloniaProperty.Register<CircleKeyButton, int>(nameof(Position));
    public static readonly StyledProperty<bool> IsInnerProperty = AvaloniaProperty.Register<CircleKeyButton, bool>(nameof(IsInner));
    public static readonly StyledProperty<bool> IsMarkedProperty = AvaloniaProperty.Register<CircleKeyButton, bool>(nameof(IsMarked));
    public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty.Register<CircleKeyButton, string?>(nameof(Text));
    public static readonly StyledProperty<string?> SignatureProperty = AvaloniaProperty.Register<CircleKeyButton, string?>(nameof(Signature));
    public static readonly StyledProperty<IBrush?> MarkBrushProperty = AvaloniaProperty.Register<CircleKeyButton, IBrush?>(nameof(MarkBrush));

    /// <summary>Die Grenzen der Ringe als Anteil des Radius; in der Mitte bleibt Platz für die gewählte Tonart.</summary>
    public const double InnerEdge = 0.42;
    private const double MiddleEdge = 0.69;

    private const double Step = Math.PI / 6;

    /// <summary>Der halbe Spalt zwischen zwei Feldern.</summary>
    private const double HalfGap = 1.5;

    static CircleKeyButton()
    {
        AffectsRender<CircleKeyButton>(
            PositionProperty, IsInnerProperty, IsMarkedProperty, TextProperty, SignatureProperty, MarkBrushProperty,
            BackgroundProperty, ForegroundProperty, FontSizeProperty, FontWeightProperty, IsFocusedProperty);
    }

    /// <summary>Die Stelle im Uhrzeigersinn, 0 steht oben.</summary>
    public int Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    /// <summary>Im inneren Ring (Moll).</summary>
    public bool IsInner
    {
        get => GetValue(IsInnerProperty);
        set => SetValue(IsInnerProperty, value);
    }

    /// <summary>Umrandet, z. B. für die Tonart der Aufnahme.</summary>
    public bool IsMarked
    {
        get => GetValue(IsMarkedProperty);
        set => SetValue(IsMarkedProperty, value);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Klein unter dem Text: die Vorzeichen.</summary>
    public string? Signature
    {
        get => GetValue(SignatureProperty);
        set => SetValue(SignatureProperty, value);
    }

    /// <summary>Die Farbe der Umrandung.</summary>
    public IBrush? MarkBrush
    {
        get => GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    private double Radius => Math.Min(Bounds.Width, Bounds.Height) / 2;

    private Point Center => new(Bounds.Width / 2, Bounds.Height / 2);

    private (double From, double To) Ring => IsInner ? (InnerEdge * Radius, MiddleEdge * Radius) : (MiddleEdge * Radius, Radius);

    /// <summary>Die Mitte des Felds, z. B. zum Antippen in Tests.</summary>
    public Point Middle => At((Ring.From + Ring.To) / 2, Position * Step);

    public bool HitTest(Point point)
    {
        var offset = point - Center;
        var distance = Math.Sqrt((offset.X * offset.X) + (offset.Y * offset.Y));
        if (distance < Ring.From || distance >= Ring.To)
        {
            return false;
        }

        var angle = Math.Atan2(offset.X, -offset.Y); // 0 oben, im Uhrzeigersinn
        return (((int)Math.Round(angle / Step) % 12) + 12) % 12 == Position;
    }

    public override void Render(DrawingContext context)
    {
        if (Radius <= 0)
        {
            return;
        }

        var isFocused = IsFocused && Classes.Contains(":focus-visible");
        var outline = IsMarked || isFocused ? new Pen(isFocused ? Foreground : MarkBrush, 3) : null;
        context.DrawGeometry(Background, outline, Shape(outline is null ? 0 : 1.5));

        var text = Format(Text, FontSize, FontWeight);
        var signature = Format(Signature, FontSize * 0.65, FontWeight.Normal);
        var height = text.Height + (string.IsNullOrEmpty(Signature) ? 0 : signature.Height);
        var top = Middle.Y - (height / 2);
        context.DrawText(text, new Point(Middle.X - (text.Width / 2), top));
        if (!string.IsNullOrEmpty(Signature))
        {
            using (context.PushOpacity(0.7))
            {
                context.DrawText(signature, new Point(Middle.X - (signature.Width / 2), top + text.Height));
            }
        }
    }

    private FormattedText Format(string? text, double size, FontWeight weight) => new(
        text ?? "", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(FontFamily, FontStyle.Normal, weight), size, Foreground);

    /// <summary>Der Ausschnitt; der Spalt ist überall gleich breit, deshalb ist der Winkel innen etwas kleiner.</summary>
    private StreamGeometry Shape(double inset)
    {
        var (from, to) = (Ring.From + HalfGap + inset, Ring.To - HalfGap - inset);
        var middle = Position * Step;
        var inner = (Step / 2) - ((HalfGap + inset) / from);
        var outer = (Step / 2) - ((HalfGap + inset) / to);
        var shape = new StreamGeometry();
        using var path = shape.Open();
        path.BeginFigure(At(from, middle - inner), isFilled: true);
        path.LineTo(At(to, middle - outer));
        path.ArcTo(At(to, middle + outer), new Size(to, to), 0, isLargeArc: false, SweepDirection.Clockwise);
        path.LineTo(At(from, middle + inner));
        path.ArcTo(At(from, middle - inner), new Size(from, from), 0, isLargeArc: false, SweepDirection.CounterClockwise);
        path.EndFigure(isClosed: true);
        return shape;
    }

    private Point At(double radius, double angle) => Center + new Vector(Math.Sin(angle) * radius, -Math.Cos(angle) * radius);
}
