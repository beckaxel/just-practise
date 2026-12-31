using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using JustPractise.Core.Exercises;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Exercises;

/// <summary>
/// Zeichnet eine Tonleiter im Rhythmus als Noten: Zeilen mit Schlüssel und Vorzeichnung, in der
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

    /// <summary>
    /// Mit dieser Angabe stehen die Noten in höchstens zwei Zeilen, aufwärts und abwärts, und sind bei jeder Tonleiter
    /// gleich groß: Die Größe richtet sich nur nach dieser Fläche. Lange Zeilen rücken dafür enger zusammen; geht das
    /// nicht mehr, wird das Control breiter, und man scrollt. Eine unendliche Höhe heißt: Nur die Breite zählt.
    /// </summary>
    public static readonly StyledProperty<Size?> TwoLineAreaProperty = AvaloniaProperty.Register<ScoreControl, Size?>(nameof(TwoLineArea));

    public static readonly StyledProperty<Clef> ClefProperty = AvaloniaProperty.Register<ScoreControl, Clef>(nameof(Clef));

    /// <summary>Welche Achtel der Noten gerade dran ist, ab 0; sie wird hinterlegt. <c>null</c>: keine.</summary>
    public static readonly StyledProperty<int?> PositionProperty = AvaloniaProperty.Register<ScoreControl, int?>(nameof(Position));

    /// <summary>Womit die Note hinterlegt wird, die dran ist.</summary>
    public static readonly StyledProperty<IBrush?> PositionBrushProperty = AvaloniaProperty.Register<ScoreControl, IBrush?>(nameof(PositionBrush));

    /// <summary>Höhe einer Zeile und Platz am Taktanfang, in Zwischenräumen.</summary>
    private const double LineHeight = 12.5;
    private const double AboveMiddle = 6.5;
    private const double BarPadding = 1.4;

    /// <summary>Grenzen für die Größe eines Zwischenraums in Pixeln.</summary>
    private const double MinSpace = 7;
    private const double MaxSpace = 18;

    /// <summary>In zwei Zeilen: So viele Zwischenräume breit ist die Fläche, solange die Noten dabei lesbar bleiben.</summary>
    private const double TwoLineWidth = 84;
    private const double MaxTwoLineSpace = 18;

    /// <summary>So eng dürfen Takte in zwei Zeilen werden; Achtel brauchen Platz für ihr Fähnchen.</summary>
    private const double Tightest = 0.46;
    private const double TightestEighths = 0.55;

    static ScoreControl()
    {
        AffectsRender<ScoreControl>(ScoreProperty, ForegroundProperty, ClefProperty, PositionProperty, PositionBrushProperty);
        AffectsMeasure<ScoreControl>(ScoreProperty, FitHeightProperty, TwoLineAreaProperty);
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

    public Size? TwoLineArea
    {
        get => GetValue(TwoLineAreaProperty);
        set => SetValue(TwoLineAreaProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public Clef Clef
    {
        get => GetValue(ClefProperty);
        set => SetValue(ClefProperty, value);
    }

    public int? Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    public IBrush? PositionBrush
    {
        get => GetValue(PositionBrushProperty);
        set => SetValue(PositionBrushProperty, value);
    }

    /// <summary>Kommt eine neue Zeile oder in zwei Zeilen ein neuer Takt dran, der nicht ganz zu sehen ist, scrollt er ins Bild.</summary>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property != PositionProperty || Position is not { } position || Score is not { Bars.Count: > 0 } score || Bounds.Width <= 0)
        {
            return;
        }

        var (sp, lines, top) = Layout(score);
        var old = change.GetOldValue<int?>();
        var line = LineAt(lines, position);
        if (TwoLineArea is { } area)
        {
            var bar = position / ScaleRhythm.Bar;
            if (line >= 0 && bar != old / ScaleRhythm.Bar)
            {
                var (left, right) = BarSpan(score, lines[line], bar, Bounds.Width / sp, area.Width / sp);
                var all = lines.Count * LineHeight * sp;
                this.BringIntoView(all <= area.Height && double.IsFinite(area.Height)
                    ? new Rect(left * sp, top, (right - left) * sp, all)
                    : new Rect(left * sp, top + (line * LineHeight * sp), (right - left) * sp, LineHeight * sp));
            }
        }
        else if (line != (old is { } before ? LineAt(lines, before) : -1))
        {
            this.BringIntoView(new Rect(0, top + (line * LineHeight * sp), Bounds.Width, LineHeight * sp));
        }
    }

    /// <summary>Wo ein Takt steht, möglichst mit dem nächsten, damit man vorauslesen kann; beim ersten mit dem Schlüssel.</summary>
    private static (double Left, double Right) BarSpan(ScaleScore score, Line line, int bar, double width, double visible)
    {
        var widths = BarWidths(score, line, Inner(score, width));
        var index = bar - line.First;
        var start = Header(score) + widths.Take(index).Sum();
        var left = index == 0 ? 0 : start;
        var right = start + widths[index];
        var ahead = index + 1 < widths.Length ? right + widths[index + 1] : right;
        return (left, ahead - left <= visible ? ahead : right);
    }

    private static int LineAt(List<Line> lines, int position) =>
        lines.FindIndex(line => position / ScaleRhythm.Bar < line.First + line.Count);

    /// <summary>Wie groß die Noten sind, welche Takte in welcher Zeile stehen und wo die erste beginnt, in Pixeln.</summary>
    private (double Space, List<Line> Lines, double Top) Layout(ScaleScore score)
    {
        var sp = TwoLineArea is { } area ? TwoLineSpace(area) : Space(score, Bounds.Size);
        var lines = TwoLineArea is null ? Lines(score, Bounds.Width / sp) : TwoLines(score);
        return (sp, lines, Math.Max(0, (Bounds.Height - (lines.Count * LineHeight * sp)) / 2));
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Score is not { Bars.Count: > 0 } score)
        {
            return default;
        }

        if (TwoLineArea is { } area)
        {
            var space = TwoLineSpace(area);
            var lines = TwoLines(score);
            var needed = 0.2 + Header(score) + lines.Max(line => Enumerable.Range(line.First, line.Count).Sum(index => TightestWidth(score.Bars[index])));
            return new Size(Math.Max(area.Width, needed * space), lines.Count * LineHeight * space);
        }

        if (double.IsInfinity(availableSize.Width))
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
        var (sp, lines, top) = Layout(score);
        for (var i = 0; i < lines.Count; i++)
        {
            var middle = top + (((i * LineHeight) + AboveMiddle) * sp);
            DrawLine(context, new StaffPainter(context, brush, sp, middle), score, lines[i], Bounds.Width / sp);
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

    private static double TwoLineSpace(Size area) =>
        Math.Clamp(Math.Floor(2 * Math.Min(area.Width / TwoLineWidth, area.Height / (2 * LineHeight))) / 2, MinSpace, MaxTwoLineSpace);

    /// <summary>Eine Zeile: welche Takte darin stehen.</summary>
    private sealed record Line(int First, int Count);

    /// <summary>Eine Zeile aufwärts, eine abwärts.</summary>
    private static List<Line> TwoLines(ScaleScore score) =>
        [.. new[] { new Line(0, score.DownBar), new Line(score.DownBar, score.Bars.Count - score.DownBar) }.Where(line => line.Count > 0)];

    private static double TightestWidth(ScoreBar bar)
    {
        var accidentals = bar.Events.Sum(AccidentalSpace);
        return accidentals + ((BarWidth(bar) - accidentals) * (bar.Events.Any(item => item.Length == 1) ? TightestEighths : Tightest));
    }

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
    /// haben. Sonst bekommt jeder Platz nach seinem Inhalt, und die Abstände sind in allen gleich eng.
    /// </summary>
    private static double[] BarWidths(ScaleScore score, Line line, double inner)
    {
        var bars = Enumerable.Range(line.First, line.Count).Select(index => score.Bars[index]).ToList();
        var slot = inner / line.Count;
        if (bars.TrueForAll(bar => NarrowestWidth(bar) <= slot))
        {
            return [.. bars.Select(_ => slot)];
        }

        var accidentals = bars.Sum(bar => bar.Events.Sum(AccidentalSpace));
        var stretch = (inner - accidentals) / (bars.Sum(BarWidth) - accidentals);
        return [.. bars.Select(bar =>
        {
            var fixedWidth = bar.Events.Sum(AccidentalSpace);
            return fixedWidth + ((BarWidth(bar) - fixedWidth) * stretch);
        })];
    }

    /// <summary>
    /// Platz für Schlüssel, Vorzeichnung und Taktangabe am Zeilenanfang; in allen Zeilen gleich, damit die Taktstriche
    /// untereinander stehen.
    /// </summary>
    private static double Header(ScaleScore score) =>
        0.6 + 3.2 + (Math.Min(Math.Abs(score.Fifths), 7) * SignatureAdvance) + 2.4 + 0.8;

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

    private void DrawLine(DrawingContext context, StaffPainter paint, ScaleScore score, Line line, double width)
    {
        var header = Header(score);
        var end = width - 0.2;
        var widths = BarWidths(score, line, Inner(score, width));
        for (var i = 0; i < 5; i++)
        {
            var y = paint.Y(BottomLine + (2 * i));
            context.FillRectangle(paint.Brush, new Rect(0, y - (LineThickness * paint.Sp / 2), end * paint.Sp, LineThickness * paint.Sp));
        }

        var (clef, clefLine) = ClefGlyph(Clef);
        paint.Glyph(clef, 0.6, clefLine);
        var x = 0.6 + 3.2;
        x = paint.Signature(Clef, score.Fifths, x);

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
            DrawBar(context, paint, Shifted(score.Bars[index]), right, widths[n], Position - (index * ScaleRhythm.Bar));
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

    /// <summary>Gezeichnet wird wie im Violinschlüssel; in anderen Schlüsseln stehen die Noten dafür höher.</summary>
    private ScoreBar Shifted(ScoreBar bar) => Clef == Clef.Treble
        ? bar
        : new ScoreBar([.. bar.Events.Select(item => item.Note is { } note ? item with { Note = note with { Step = note.Step + Shift(Clef) } } : item)]);

    /// <summary>
    /// Zeichnet einen Takt ab <paramref name="left"/> in die Breite <paramref name="width"/>: die Abstände wachsen
    /// gleichmäßig, die Vorzeichen bleiben so breit, wie sie sind.
    /// </summary>
    private void DrawBar(DrawingContext context, StaffPainter paint, ScoreBar bar, double left, double width, int? position)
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
            if (position >= item.Start && position < item.Start + item.Length && PositionBrush is { } highlight)
            {
                // Hinter der ganzen Zeile, damit man auch hohe und tiefe Noten sofort findet.
                context.DrawRectangle(
                    highlight, null, new Rect((heads[i] - 0.7) * paint.Sp, paint.Middle - (5.5 * paint.Sp), (BlackWidth + 1.4) * paint.Sp, 11 * paint.Sp), paint.Sp / 2, paint.Sp / 2);
            }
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
    private static void DrawNote(StaffPainter paint, ScoreEvent item, WrittenNote note, double x)
    {
        if (item.Accidental is { } accidental)
        {
            paint.Glyph(AccidentalGlyph(accidental), x - AccidentalWidth(accidental) - 0.25, note.Step);
        }

        DrawHead(paint, note.Step, item.Length, x);
    }

    private static void DrawHead(StaffPainter paint, int step, int length, double x)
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

    private static void DrawRest(StaffPainter paint, int length, double x)
    {
        var glyph = length switch { >= 4 => RestHalf, 2 => RestQuarter, _ => Rest8th };
        paint.Glyph(glyph, x, MiddleStep);
    }

    /// <summary>Zwei Achtel mit Balken: gemeinsame Halsrichtung nach dem Ton, der weiter von der Mitte weg ist.</summary>
    private static void DrawBeamedPair(DrawingContext context, StaffPainter paint, int firstStep, double firstX, int secondStep, double secondX)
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

    private static double StemX(double head, bool up) => up ? head + BlackWidth - (StemThickness / 2) : head + (StemThickness / 2);

    /// <summary>Zeichnet einen Hals bis <paramref name="end"/> (Zwischenräume ab der Mittellinie) und gibt das Ende in Pixeln zurück.</summary>
    private static double Stem(StaffPainter paint, int step, double head, bool up, double end)
    {
        var endY = paint.Middle + (end * paint.Sp);
        var startY = paint.Y(step) + ((up ? -StemAttach : StemAttach) * paint.Sp);
        var x = StemX(head, up) * paint.Sp;
        paint.Context.DrawLine(new Pen(paint.Brush, StemThickness * paint.Sp), new Point(x, startY), new Point(x, endY));
        return endY;
    }
}
