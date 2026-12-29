using Avalonia;
using Avalonia.Controls;
using JustPractise.App.Controls;

namespace JustPractise.App.Tuner;

/// <summary>
/// Das aufgeklappte Stimmgerät (Kinder: Ton mit Tachometer, aufgezeichneter Verlauf, Pegel), von links nach rechts. Ist es zu schmal,
/// steht der Verlauf unter dem Tachometer; der Pegel steht immer rechts daneben, über die ganze Höhe. Ohne Verlauf
/// stehen Tachometer und Pegel in der Mitte. Ist mehr Höhe da als nötig, wächst der Tachometer, neben ihm auch der Verlauf;
/// steht der Verlauf darunter, bekommt er die Höhe.
/// </summary>
public sealed class TunerDisplayPanel : Panel
{
    private const double Gap = 28;
    private const double RowGap = 10;

    /// <summary>So breit soll der Tachometer neben dem Verlauf mindestens sein: Dann stehen fast alle Zahlen daran.</summary>
    private const double MinGaugeWidth = 400;
    private const double MaxGaugeWidth = 554;

    private const double MinHistoryWidth = 240;
    private const double HistoryHeight = 170;

    /// <summary>So weit wächst der Tachometer höchstens.</summary>
    private const double MaxScale = 2;

    private Control Gauge => Children[0];

    private Control History => Children[1];

    private Control Level => Children[2];

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 1200 : availableSize.Width;
        Level.Measure(Size.Infinity);
        var free = FreeWidth(width);
        var gauge = GaugeWidth(free);
        Gauge.Measure(new Size(gauge, double.PositiveInfinity));
        var height = Gauge.DesiredSize.Height;
        if (!History.IsVisible)
        {
            return new Size(width, height);
        }

        if (IsSideBySide(free))
        {
            History.Measure(new Size(free - gauge - Gap, height));
            return new Size(width, height);
        }

        History.Measure(new Size(free, HistoryHeight));
        return new Size(width, height + RowGap + HistoryHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var free = FreeWidth(finalSize.Width);
        var level = Level.DesiredSize.Width;
        var height = Gauge.DesiredSize.Height;
        if (!History.IsVisible)
        {
            var scale = Growing.ScaleFor(Gauge.DesiredSize, new Size(free, finalSize.Height), MaxScale);
            var gauge = Math.Min(Gauge.DesiredSize.Width * scale, free);
            var left = (free - gauge) / 2;
            Growing.ArrangeCentered(Gauge, new Rect(left, 0, gauge, finalSize.Height), scale);
            Level.Arrange(new Rect(left + gauge + Gap, (finalSize.Height - (height * scale)) / 2, level, height * scale));
            return finalSize;
        }

        if (IsSideBySide(free))
        {
            var gauge = GaugeWidth(free);
            var room = new Rect(0, 0, gauge, finalSize.Height);
            Growing.ArrangeCentered(Gauge, room, Growing.ScaleFor(Gauge.DesiredSize, room.Size, MaxScale));
            History.Arrange(new Rect(gauge + Gap, 0, free - gauge - Gap, finalSize.Height));
        }
        else
        {
            Growing.ArrangeCentered(Gauge, new Rect(0, 0, free, height), 1);
            History.Arrange(new Rect(0, height + RowGap, free, Math.Max(HistoryHeight, finalSize.Height - height - RowGap)));
        }

        Level.Arrange(new Rect(free + Gap, 0, level, finalSize.Height));
        return finalSize;
    }

    /// <summary>Was neben dem Pegel für Tachometer und Verlauf bleibt.</summary>
    private double FreeWidth(double width) => Math.Max(0, width - Level.DesiredSize.Width - Gap);

    private static bool IsSideBySide(double free) => free >= MinGaugeWidth + Gap + MinHistoryWidth;

    private double GaugeWidth(double free) => History.IsVisible && IsSideBySide(free)
        ? Math.Clamp((free - Gap) / 2, MinGaugeWidth, MaxGaugeWidth)
        : Math.Min(MaxGaugeWidth, free);
}
