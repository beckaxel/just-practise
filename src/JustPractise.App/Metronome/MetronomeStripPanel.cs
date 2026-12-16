using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Metronome;

/// <summary>
/// Der Metronomstreifen (Kinder: Tempo, Schlaganzeige, Start/Stopp). Die Schlaganzeige steht in der Mitte und rückt nur
/// zur Seite, wenn sie sonst an die Knöpfe stieße. Passen dazwischen keine acht Punkte, steht sie darüber.
/// </summary>
public sealed class MetronomeStripPanel : Panel
{
    private const double Gap = 12;
    private const double RowGap = 8;

    private Control Tempo => Children[0];

    private Control Beats => Children[1];

    private Control Play => Children[2];

    /// <summary>Was links neben der Schlaganzeige frei bleiben muss; aufgeklappt steht dort nichts.</summary>
    private double TempoWidth => Tempo.IsVisible ? Tempo.DesiredSize.Width + Gap : 0;

    private double PlayWidth => Play.DesiredSize.Width + Gap;

    private double ButtonHeight => Math.Max(Tempo.DesiredSize.Height, Play.DesiredSize.Height);

    protected override Size MeasureOverride(Size availableSize)
    {
        Tempo.Measure(Size.Infinity);
        Play.Measure(Size.Infinity);
        var width = double.IsInfinity(availableSize.Width) ? 1200 : availableSize.Width;
        if (HasBeatsBetween(width))
        {
            Beats.Measure(new Size(width - TempoWidth - PlayWidth, double.PositiveInfinity));
            return new Size(width, Math.Max(ButtonHeight, Beats.DesiredSize.Height));
        }

        Beats.Measure(new Size(width, double.PositiveInfinity));
        return new Size(width, Beats.DesiredSize.Height + RowGap + ButtonHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var width = finalSize.Width;
        var centered = (width - Beats.DesiredSize.Width) / 2;
        var playX = width - Play.DesiredSize.Width;
        if (HasBeatsBetween(width))
        {
            var x = Math.Max(TempoWidth, Math.Min(centered, width - PlayWidth - Beats.DesiredSize.Width));
            Place(Tempo, 0, 0, finalSize.Height);
            Place(Beats, x, 0, finalSize.Height);
            Place(Play, playX, 0, finalSize.Height);
            return finalSize;
        }

        var y = Beats.DesiredSize.Height + RowGap;
        Place(Beats, centered, 0, Beats.DesiredSize.Height);
        Place(Tempo, 0, y, ButtonHeight);
        Place(Play, playX, y, ButtonHeight);
        return finalSize;
    }

    /// <summary>Hängt nicht von der Zahl der Schläge ab, damit beim Umstellen nichts springt.</summary>
    private bool HasBeatsBetween(double width) =>
        width >= TempoWidth + PlayWidth + (BeatsPanel.BeatsPerRow * BeatsPanel.MinFieldWidth);

    /// <summary>Stellt das Kind in seiner Breite an die Stelle, senkrecht in die Mitte der Reihe.</summary>
    private static void Place(Control child, double x, double y, double rowHeight) =>
        child.Arrange(new Rect(x, y + ((rowHeight - child.DesiredSize.Height) / 2), child.DesiredSize.Width, child.DesiredSize.Height));
}
