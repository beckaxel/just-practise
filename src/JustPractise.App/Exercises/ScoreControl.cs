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
        AffectsMeasure<ScoreControl>(ScoreProperty);
    }

    public ScaleScore? Score
    {
        get => GetValue(ScoreProperty);
        set => SetValue(ScoreProperty, value);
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

        var sp = Space(score, availableSize);
        return new Size(availableSize.Width, Lines(score, availableSize.Width / sp).Count * LineHeight * sp);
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
            // Vor der Abwärtsbewegung endet die Zeile wie die letzte: sie wird nicht über die Maßen gedehnt.
            var line = lines[i];
            var last = i == lines.Count - 1 || line.First + line.Count == score.DownBar;
            DrawLine(context, new Painter(context, brush, sp, middle), score, line, width, last);
        }
    }

    /// <summary>Die größte Größe, bei der alle Zeilen in die Höhe passen, aber nicht größer, als die Breite hergibt.</summary>
    private static double Space(ScaleScore score, Size available)
    {
        var sp = Math.Clamp(available.Width / 64, MinSpace, MaxSpace);
        if (double.IsInfinity(available.Height))
        {
            return sp;
        }

        while (sp > MinSpace && Lines(score, available.Width / sp).Count * LineHeight * sp > available.Height)
        {
            sp -= 0.5;
        }

        return sp;
    }

    /// <summary>Eine Zeile: welche Takte darin stehen.</summary>
    private sealed record Line(int First, int Count, bool HasTime);

    /// <summary>
    /// Verteilt die Takte auf Zeilen. Passt die Tonleiter nicht in eine Zeile, beginnt die Abwärtsbewegung immer eine
    /// neue; reicht auch das nicht, kommen in jede Zeile so viele Takte, wie hineinpassen.
    /// </summary>
    private static List<Line> Lines(ScaleScore score, double width)
    {
        var all = Fill(score, width, 0, score.Bars.Count);
        if (all.Count == 1)
        {
            return all;
        }

        var lines = Fill(score, width, 0, score.DownBar);
        lines.AddRange(Fill(score, width, score.DownBar, score.Bars.Count));
        return lines;
    }

    /// <summary>Die Takte von <paramref name="first"/> bis vor <paramref name="end"/>, so viele in eine Zeile, wie hineinpassen.</summary>
    private static List<Line> Fill(ScaleScore score, double width, int first, int end)
    {
        var lines = new List<Line>();
        while (first < end)
        {
            var hasTime = first == 0;
            var used = Header(score, hasTime);
            var count = 0;
            while (first + count < end)
            {
                var bar = BarWidth(score.Bars[first + count]);
                if (count > 0 && used + bar > width)
                {
                    break;
                }

                used += bar;
                count++;
            }

            lines.Add(new Line(first, count, hasTime));
            first += count;
        }

        return lines;
    }

    /// <summary>Platz für Schlüssel, Vorzeichnung und Taktangabe am Zeilenanfang.</summary>
    private static double Header(ScaleScore score, bool hasTime) =>
        0.6 + 3.2 + (Math.Min(Math.Abs(score.Fifths), 7) * 1.05) + (hasTime ? 2.4 : 0) + 0.8;

    private static double BarWidth(ScoreBar bar) => BarPadding + bar.Events.Sum(item => AccidentalSpace(item) + Advance(item.Length));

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

    private static void DrawLine(DrawingContext context, Painter paint, ScaleScore score, Line line, double width, bool last)
    {
        var header = Header(score, line.HasTime);
        var natural = Enumerable.Range(line.First, line.Count).Sum(index => BarWidth(score.Bars[index]));

        // Volle Zeilen gehen bis zum rechten Rand; die letzte nur, wenn sie nicht zu sehr gedehnt würde.
        var stretch = (width - header - 0.2) / natural;
        if (last && stretch > 1.5)
        {
            stretch = 1;
        }

        var end = header + (natural * stretch);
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

        if (line.HasTime)
        {
            x += 0.2;
            paint.Glyph(TimeSig4, x, 36);
            paint.Glyph(TimeSig4, x, 32);
        }

        x = header;
        for (var index = line.First; index < line.First + line.Count; index++)
        {
            var bar = score.Bars[index];
            x = DrawBar(context, paint, bar, x, stretch);
            if (index == score.Bars.Count - 1)
            {
                paint.Barline(x - ThickBarline, ThickBarline);
                paint.Barline(x - ThickBarline - 0.4 - ThinBarline, ThinBarline);
            }
            else
            {
                paint.Barline(x - ThinBarline, ThinBarline);
            }
        }
    }

    /// <summary>Zeichnet einen Takt ab <paramref name="left"/> und gibt sein rechtes Ende zurück.</summary>
    private static double DrawBar(DrawingContext context, Painter paint, ScoreBar bar, double left, double stretch)
    {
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

        return x;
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
