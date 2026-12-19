using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace JustPractise.App.Controls;

/// <summary>Die Rückseite einer Spielkarte: heller Rand und Rautenmuster, für einen Stapel, der verdeckt daliegt.</summary>
public sealed class CardBack : Control
{
    public static readonly StyledProperty<IBrush?> BrushProperty = AvaloniaProperty.Register<CardBack, IBrush?>(nameof(Brush));

    /// <summary>So viele Rauten liegen nebeneinander.</summary>
    private const int Columns = 4;

    private static readonly IBrush Paper = Brushes.White;

    static CardBack() => AffectsRender<CardBack>(BrushProperty);

    /// <summary>Die Farbe des Musters.</summary>
    public IBrush? Brush
    {
        get => GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var card = new Rect(Bounds.Size).Deflate(0.5);
        if (card.Width <= 0 || card.Height <= 0)
        {
            return;
        }

        var radius = card.Width * 0.12;
        context.DrawRectangle(Paper, new Pen(new SolidColorBrush(Colors.Black, 0.35)), card, radius, radius);

        var inner = card.Deflate(Math.Max(2, card.Width * 0.09));
        context.DrawRectangle(Brush, null, inner, radius / 2, radius / 2);
        using var clip = context.PushClip(new RoundedRect(inner, radius / 2));
        var step = inner.Width / Columns;
        var line = new Pen(new SolidColorBrush(Colors.White, 0.7), Math.Max(1, card.Width * 0.025));
        for (var x = inner.Left - inner.Height - step; x < inner.Right + step; x += step)
        {
            context.DrawLine(line, new Point(x, inner.Top), new Point(x + inner.Height, inner.Bottom));
            context.DrawLine(line, new Point(x, inner.Bottom), new Point(x + inner.Height, inner.Top));
        }
    }
}
