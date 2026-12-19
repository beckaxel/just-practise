using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Exercises;

/// <summary>
/// Zeichnet eine Tonleiter im Rhythmus als Noten im Violinschlüssel: Zeilen mit Schlüssel und Vorzeichnung, in der
/// ersten der 4/4-Takt, Takte mit Noten, Pausen, Vorzeichen, Hilfslinien, Hälsen, Fähnchen und Balken.
/// </summary>
/// <remarks>
/// Die Zeichen kommen aus der Notenschrift Bravura (SMuFL). Alle Maße stehen in Zwischenräumen (<c>sp</c>), wie in der
/// Spezifikation; die Schriftgröße ist vier Zwischenräume. Die Größe richtet sich nach dem Platz: so groß wie
/// möglich, damit man aus Abstand lesen kann, aber so, dass alle Zeilen hineinpassen.
/// </remarks>
public sealed class ScoreControl : Control
{
    public static readonly StyledProperty<ScaleScore?> ScoreProperty =
        AvaloniaProperty.Register<ScoreControl, ScaleScore?>(nameof(Score));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<ScoreControl>();

    /// <summary>
    /// In einem scrollenden Bereich: in diese Höhe sollen die Noten möglichst passen. Reicht sie auch in der kleinsten
    /// Größe nicht, wird das Control höher, und man scrollt. Ohne Angabe gilt die verfügbare Höhe.
    /// </summary>
    public static readonly StyledProperty<double> FitHeightProperty =
        AvaloniaProperty.Register<ScoreControl, double>(nameof(FitHeight), double.NaN);

    private static readonly FontFamily Bravura = new("avares://just-practise/Assets/Fonts#Bravura");
    private static readonly Typeface BravuraFace = new(Bravura);

    private const string GClef = "";
    private const string TimeSig4 = "";
    private const string NoteheadWhole = "";
    private const string NoteheadHalf = "";
    private const string NoteheadBlack = "";
    private const string Flag8thUp = "";
    private const string Flag8thDown = "";
    private const string AugmentationDot = "";
    private const string RestHalf = "";
    private const string RestQuarter = "";
    private const string Rest8th = "";
    private const string Flat = "";
    private const string Natural = "";
    private const string Sharp = "";
    private const string DoubleSharp = "";
    private const string DoubleFlat = "";

    /// <summary>Maße aus den Metadaten von Bravura, in Zwischenräumen.</summary>
    private const double BlackWidth = 1.18;
    private const double WholeWidth = 1.688;
    private const double StemAttach = 0.168;
    private const double StemThickness = 0.12;
    private const double StemLength = 3.5;
    private const double BeamThickness = 0.5;
    private const double LineThickness = 0.13;
    private const double ThinBarline = 0.16;
    private const double ThickBarline = 0.5;
    private const double LedgerExtension = 0.4;

    /// <summary>Die mittlere Linie (H4) als Stammton, die unterste (E4) und die oberste (F5).</summary>
    private const int MiddleStep = 34;
    private const int BottomLine = 30;
    private const int TopLine = 38;

    /// <summary>Wo Kreuze und Be der Vorzeichnung stehen, in der Reihenfolge F C G D A E H bzw. H E A D G C F.</summary>
    private static readonly int[] SharpSteps = [38, 35, 39, 36, 33, 37, 34];
    private static readonly int[] FlatSteps = [34, 37, 33, 36, 32, 35, 31];

    /// <summary>Höhe einer Zeile und Platz am Taktanfang, in Zwischenräumen.</summary>
    private const double LineHeight = 12.5;
    private const double AboveMiddle = 6.5;
    private const double BarPadding = 1.4;

    /// <summary>Grenzen für die Größe eines Zwischenraums in Pixeln.</summary>
    private const double MinSpace = 7;
    private const double MaxSpace = 18;

    static ScoreControl()
    {
        AffectsRender<ScoreControl>(ScoreProperty, ForegroundProperty);
        AffectsMeasure<ScoreControl>(ScoreProperty, FitHeightProperty);
    }

    public ScaleScore? Score
    {
        get => GetValue(ScoreProperty);
        set => SetValue(ScoreProperty, value);
    }

    public double FitHeight
    {
        get => GetValue(FitHeightProperty);
        set => SetValue(FitHeightProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Score is not { Bars.Count: > 0 } score || double.IsInfinity(availableSize.Width))
        {
            return default;
        }

        if (!double.IsNaN(FitHeight))
        {
            var space = Space(score, new Size(availableSize.Width, FitHeight));
            return new Size(availableSize.Width, Math.Max(FitHeight, Lines(score, availableSize.Width / space).Count * LineHeight * space));
        }

        // Die Fläche bleibt gleich groß, auch wenn die nächste Tonleiter weniger Zeilen braucht.
        var sp = Space(score, availableSize);
        var height = Math.Max(Reserved(score), Lines(score, availableSize.Width / sp).Count) * LineHeight * sp;
        return new Size(availableSize.Width, double.IsInfinity(availableSize.Height) ? height : Math.Max(height, availableSize.Height));
    }

    public override void Render(DrawingContext context)
    {
        if (Score is not { Bars.Count: > 0 } score || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        var brush = Foreground ?? Brushes.Black;
        var sp = Space(score, Bounds.Size);
        var width = Bounds.Width / sp;
        var lines = Lines(score, width);
        var top = Math.Max(0, (Bounds.Height - (lines.Count * LineHeight * sp)) / 2);
        for (var i = 0; i < lines.Count; i++)
        {
            var middle = top + (((i * LineHeight) + AboveMiddle) * sp);
            DrawLine(context, new Painter(context, brush, sp, middle), score, lines[i], width);
        }
    }

    /// <summary>
    /// Die Größe eines Zwischenraums hängt nur vom Platz und vom Umfang ab, nicht vom Rhythmus: so groß, wie die Breite
    /// hergibt, und so, dass zwei Zeilen je Oktave in die Höhe passen. Nur wenn eine Tonleiter einmal mehr Zeilen
    /// braucht, wird sie kleiner.
    /// </summary>
    private static double Space(ScaleScore score, Size available)
    {
        var sp = Math.Clamp(available.Width / 64, MinSpace, MaxSpace);
        if (double.IsInfinity(available.Height))
        {
            return sp;
        }

        sp = Math.Max(MinSpace, Math.Min(sp, Math.Floor(2 * available.Height / (Reserved(score) * LineHeight)) / 2));
        while (sp > MinSpace && Lines(score, available.Width / sp).Count * LineHeight * sp > available.Height)
        {
            sp -= 0.5;
        }

        return sp;
    }

    /// <summary>Wie viele Zeilen Platz bekommen: zwei für bis zu acht Töne je Richtung (eine Oktave), sonst vier oder sechs.</summary>
    private static int Reserved(ScaleScore score)
    {
        var up = score.Bars.Take(score.DownBar).Sum(bar => bar.Events.Count(item => !item.IsRest));
        return up > 16 ? 6 : up > 8 ? 4 : 2;
    }

    /// <summary>Eine Zeile: welche Takte darin stehen.</summary>
    private sealed record Line(int First, int Count);

    /// <summary>
    /// Verteilt die Takte auf Zeilen. Passt die Tonleiter nicht in eine Zeile, beginnt die Abwärtsbewegung immer eine
    /// neue; jede Richtung kommt in so wenige Zeilen wie möglich, mit gleich vielen Takten je Zeile, wo es aufgeht.
    /// </summary>
    private static List<Line> Lines(ScaleScore score, double width)
    {
        var inner = Inner(score, width);
        if (Fits(score, 0, score.Bars.Count, inner))
        {
            return [new Line(0, score.Bars.Count)];
        }

        var lines = new List<Line>();
        foreach (var (start, end) in new[] { (0, score.DownBar), (score.DownBar, score.Bars.Count) })
        {
            var bars = end - start;
            for (var count = 1; count <= bars; count++)
            {
                var split = new List<Line>();
                var first = start;
                for (var i = 0; i < count; i++)
                {
                    var inLine = (bars / count) + (i < bars % count ? 1 : 0);
                    split.Add(new Line(first, inLine));
                    first += inLine;
                }

                if (count == bars || split.TrueForAll(line => Fits(score, line.First, line.First + line.Count, inner)))
                {
                    lines.AddRange(split);
                    break;
                }
            }
        }

        return lines;
    }

    /// <summary>Platz für die Takte einer Zeile, in Zwischenräumen.</summary>
    private static double Inner(ScaleScore score, double width) => width - 0.2 - Header(score);

    private static bool Fits(ScaleScore score, int first, int end, double inner) =>
        Enumerable.Range(first, end - first).Sum(index => NarrowestWidth(score.Bars[index])) <= inner;

    /// <summary>
    /// Wie breit die Takte einer Zeile werden; zusammen füllen sie die Zeile. Wo jeder Takt in ein gleich großes Fach
    /// passt, bekommen alle gleich viel Platz: so stehen die Taktstriche untereinander, wenn Zeilen gleich viele Takte
    /// haben. Sonst bekommt jeder Platz nach seinem Inhalt.
    /// </summary>
    private static double[] BarWidths(ScaleScore score, Line line, double inner)
    {
        var bars = Enumerable.Range(line.First, line.Count).Select(index => score.Bars[index]).ToList();
        var slot = inner / line.Count;
        if (bars.TrueForAll(bar => NarrowestWidth(bar) <= slot))
        {
            return [.. bars.Select(_ => slot)];
        }

        var natural = bars.Sum(BarWidth);
        return [.. bars.Select(bar => inner * BarWidth(bar) / natural)];
    }

    /// <summary>
    /// Platz für Schlüssel, Vorzeichnung und Taktangabe am Zeilenanfang; in allen Zeilen gleich, damit die Taktstriche
    /// untereinander stehen.
    /// </summary>
    private static double Header(ScaleScore score) =>
        0.6 + 3.2 + (Math.Min(Math.Abs(score.Fifths), 7) * 1.05) + 2.4 + 0.8;

    private static double BarWidth(ScoreBar bar) => BarPadding + bar.Events.Sum(item => AccidentalSpace(item) + Advance(item.Length));

    /// <summary>Wie schmal ein Takt werden darf: die Abstände etwas enger, die Vorzeichen so breit, wie sie sind.</summary>
    private static double NarrowestWidth(ScoreBar bar) => BarPadding + bar.Events.Sum(item => AccidentalSpace(item) + (0.8 * Advance(item.Length)));

    /// <summary>Wie weit eine Note oder Pause nach rechts rückt: längere bekommen mehr Platz, aber nicht doppelt so viel.</summary>
    private static double Advance(int length) => 2.0 + (1.7 * Math.Sqrt(length));

    private static double AccidentalSpace(ScoreEvent item) => item.Accidental is { } accidental ? AccidentalWidth(accidental) + 0.3 : 0;

    private static double AccidentalWidth(int accidental) => accidental switch
    {
        0 => 0.68,
        1 => 1.0,
        -1 => 0.9,
        2 => 1.0,
        _ => 1.65,
    };

    private static void DrawLine(DrawingContext context, Painter paint, ScaleScore score, Line line, double width)
    {
        var header = Header(score);
        var end = width - 0.2;
        var widths = BarWidths(score, line, Inner(score, width));
        for (var i = 0; i < 5; i++)
        {
            var y = paint.Y(BottomLine + (2 * i));
            context.FillRectangle(paint.Brush, new Rect(0, y - (LineThickness * paint.Sp / 2), end * paint.Sp, LineThickness * paint.Sp));
        }

        paint.Glyph(GClef, 0.6, 32);
        var x = 0.6 + 3.2;
        var steps = score.Fifths >= 0 ? SharpSteps : FlatSteps;
        for (var i = 0; i < Math.Min(Math.Abs(score.Fifths), 7); i++)
        {
            paint.Glyph(score.Fifths > 0 ? Sharp : Flat, x, steps[i]);
            x += 1.05;
        }

        if (line.First == 0)
        {
            x += 0.2;
            paint.Glyph(TimeSig4, x, 36);
            paint.Glyph(TimeSig4, x, 32);
        }

        var right = header;
        for (var n = 0; n < line.Count; n++)
        {
            var index = line.First + n;
            DrawBar(context, paint, score.Bars[index], right, widths[n]);
            right += widths[n];
            if (index == score.Bars.Count - 1)
            {
                paint.Barline(right - ThickBarline, ThickBarline);
                paint.Barline(right - ThickBarline - 0.4 - ThinBarline, ThinBarline);
            }
            else
            {
                paint.Barline(right - ThinBarline, ThinBarline);
            }
        }
    }

    /// <summary>
    /// Zeichnet einen Takt ab <paramref name="left"/> in die Breite <paramref name="width"/>: die Abstände wachsen
    /// gleichmäßig, die Vorzeichen bleiben so breit, wie sie sind.
    /// </summary>
    private static void DrawBar(DrawingContext context, Painter paint, ScoreBar bar, double left, double width)
    {
        var accidentals = bar.Events.Sum(AccidentalSpace);
        var stretch = (width - accidentals) / (BarWidth(bar) - accidentals);
        var x = left + (BarPadding * stretch);
        var heads = new double[bar.Events.Count];
        for (var i = 0; i < bar.Events.Count; i++)
        {
            var item = bar.Events[i];
            x += AccidentalSpace(item);
            heads[i] = x;
            x += Advance(item.Length) * stretch;
        }

        for (var i = 0; i < bar.Events.Count; i++)
        {
            var item = bar.Events[i];
            if (item.Note is not { } note)
            {
                DrawRest(paint, item.Length, heads[i]);
                continue;
            }

            DrawNote(paint, item, note, heads[i]);
            if (item.Length >= 8)
            {
                continue;
            }

            if (item.BeamedWithNext && i + 1 < bar.Events.Count && bar.Events[i + 1] is { Note: { } other } second)
            {
                // Die zweite Achtel bekommt Kopf und Vorzeichen hier, ihren Hals der Balken.
                DrawNote(paint, second, other, heads[i + 1]);
                DrawBeamedPair(context, paint, note.Step, heads[i], other.Step, heads[i + 1]);
                i++;
                continue;
            }

            var up = note.Step < MiddleStep;
            var stemEnd = Stem(paint, note.Step, heads[i], up, StemEnd(note.Step, up));
            if (item.Length == 1)
            {
                paint.Glyph(up ? Flag8thUp : Flag8thDown, StemX(heads[i], up) - (StemThickness / 2), stemEnd, rawY: true);
            }
        }
    }

    /// <summary>Vorzeichen und Kopf einer Note, ohne Hals.</summary>
    private static void DrawNote(Painter paint, ScoreEvent item, WrittenNote note, double x)
    {
        if (item.Accidental is { } accidental)
        {
            paint.Glyph(AccidentalGlyph(accidental), x - AccidentalWidth(accidental) - 0.25, note.Step);
        }

        DrawHead(paint, note.Step, item.Length, x);
    }

    private static void DrawHead(Painter paint, int step, int length, double x)
    {
        var glyph = length switch { >= 8 => NoteheadWhole, >= 4 => NoteheadHalf, _ => NoteheadBlack };
        var headWidth = length >= 8 ? WholeWidth : BlackWidth;
        paint.Glyph(glyph, x, step);

        // Hilfslinien unter und über dem System.
        for (var s = BottomLine - 2; s >= step; s -= 2)
        {
            paint.Ledger(x, headWidth, s);
        }

        for (var s = TopLine + 2; s <= step; s += 2)
        {
            paint.Ledger(x, headWidth, s);
        }

        if (length is 3 or 6)
        {
            // Der Punkt steht im Zwischenraum, bei einer Note auf der Linie also eine halbe Stufe höher.
            var dotStep = step % 2 == 0 ? step + 1 : step;
            paint.Glyph(AugmentationDot, x + headWidth + 0.35, dotStep);
        }
    }

    private static void DrawRest(Painter paint, int length, double x)
    {
        var glyph = length switch { >= 4 => RestHalf, 2 => RestQuarter, _ => Rest8th };
        paint.Glyph(glyph, x, MiddleStep);
    }

    /// <summary>Zwei Achtel mit Balken: gemeinsame Halsrichtung nach dem Ton, der weiter von der Mitte weg ist.</summary>
    private static void DrawBeamedPair(DrawingContext context, Painter paint, int firstStep, double firstX, int secondStep, double secondX)
    {
        var far = Math.Abs(firstStep - MiddleStep) >= Math.Abs(secondStep - MiddleStep) ? firstStep : secondStep;
        var up = far < MiddleStep;
        var sign = up ? -1 : 1;

        // Die Balkenenden in Zwischenräumen ab der Mittellinie (nach unten positiv), höchstens 1 Zwischenraum schräg.
        var a = StepOffset(firstStep) + (sign * StemLength);
        var b = StepOffset(secondStep) + (sign * StemLength);
        if (Math.Abs(b - a) > 1)
        {
            b = a + (Math.Sign(b - a) * 1);
        }

        // Kein Hals kürzer als 3 Zwischenräume und keiner endet vor der Mittellinie.
        var shift = 0.0;
        foreach (var (step, end) in new[] { (firstStep, a), (secondStep, b) })
        {
            var needed = StepOffset(step) + (sign * 3.0);
            shift = up ? Math.Min(shift, Math.Min(needed - end, -end)) : Math.Max(shift, Math.Max(needed - end, -end));
        }

        a += shift;
        b += shift;
        var x1 = StemX(firstX, up);
        var x2 = StemX(secondX, up);
        Stem(paint, firstStep, firstX, up, a);
        Stem(paint, secondStep, secondX, up, b);

        var thickness = BeamThickness * paint.Sp * (up ? 1 : -1);
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            var left = (x1 - (StemThickness / 2)) * paint.Sp;
            var right = (x2 + (StemThickness / 2)) * paint.Sp;
            var y1 = paint.Middle + (a * paint.Sp);
            var y2 = paint.Middle + (b * paint.Sp);
            path.BeginFigure(new Point(left, y1), true);
            path.LineTo(new Point(right, y2));
            path.LineTo(new Point(right, y2 + thickness));
            path.LineTo(new Point(left, y1 + thickness));
            path.EndFigure(true);
        }

        context.DrawGeometry(paint.Brush, null, geometry);
    }

    /// <summary>Wo der Hals endet, in Zwischenräumen ab der Mittellinie: 3,5 Zwischenräume lang, aber mindestens bis zur Mittellinie.</summary>
    private static double StemEnd(int step, bool up) => up
        ? Math.Min(StepOffset(step) - StemLength, 0)
        : Math.Max(StepOffset(step) + StemLength, 0);

    /// <summary>Abstand einer Stufe von der Mittellinie in Zwischenräumen, nach unten positiv.</summary>
    private static double StepOffset(int step) => (MiddleStep - step) / 2.0;

    private static double StemX(double head, bool up) => up ? head + BlackWidth - (StemThickness / 2) : head + (StemThickness / 2);

    /// <summary>Zeichnet einen Hals bis <paramref name="end"/> (Zwischenräume ab der Mittellinie) und gibt das Ende in Pixeln zurück.</summary>
    private static double Stem(Painter paint, int step, double head, bool up, double end)
    {
        var endY = paint.Middle + (end * paint.Sp);
        var startY = paint.Y(step) + ((up ? -StemAttach : StemAttach) * paint.Sp);
        var x = StemX(head, up) * paint.Sp;
        paint.Context.DrawLine(new Pen(paint.Brush, StemThickness * paint.Sp), new Point(x, startY), new Point(x, endY));
        return endY;
    }

    private static string AccidentalGlyph(int accidental) => accidental switch
    {
        0 => Natural,
        1 => Sharp,
        -1 => Flat,
        2 => DoubleSharp,
        _ => DoubleFlat,
    };

    /// <summary>Zeichnet in einer Zeile: x in Zwischenräumen ab dem linken Rand, y als Stufe im System.</summary>
    private sealed class Painter(DrawingContext context, IBrush brush, double sp, double middle)
    {
        public DrawingContext Context { get; } = context;

        public IBrush Brush { get; } = brush;

        public double Sp { get; } = sp;

        /// <summary>Die Mittellinie in Pixeln.</summary>
        public double Middle { get; } = middle;

        public double Y(int step) => Middle + (StepOffset(step) * Sp);

        /// <summary>Ein Zeichen mit seiner Grundlinie auf der Stufe, oder bei <paramref name="rawY"/> auf dieser Höhe in Pixeln.</summary>
        public void Glyph(string glyph, double x, double y, bool rawY = false)
        {
            var text = new FormattedText(glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, BravuraFace, 4 * Sp, Brush);
            var baseline = rawY ? y : Y((int)y);
            Context.DrawText(text, new Point(x * Sp, baseline - text.Baseline));
        }

        public void Ledger(double x, double headWidth, int step)
        {
            var y = Y(step);
            Context.FillRectangle(Brush, new Rect((x - LedgerExtension) * Sp, y - (LineThickness * Sp), (headWidth + (2 * LedgerExtension)) * Sp, 2 * LineThickness * Sp));
        }

        public void Barline(double x, double width) =>
            Context.FillRectangle(Brush, new Rect(x * Sp, Y(TopLine), width * Sp, 4 * Sp));
    }
}
