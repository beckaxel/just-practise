using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using JustPractise.Core.Trainings;

namespace JustPractise.App.Trainings;

/// <summary>
/// Zeichnet einen Takt Rhythmus mit Phrasierung auf einer Linie: Notenköpfe, Hälse, Balken, Punkte, Akzente,
/// Bögen, bei Triolen die 3, bei Swing ein Hinweis davor, und Wiederholungszeichen, weil sich das Muster wiederholt.
/// </summary>
/// <remarks>
/// Die Zeichen kommen aus der Notenschrift Bravura (SMuFL). Alle Maße stehen in Zwischenräumen (<c>sp</c>), wie in der
/// Spezifikation; die Schriftgröße ist vier Zwischenräume. Die Hälse zeigen nach oben, Punkte, Akzente und Bögen
/// stehen deshalb unter den Köpfen.
/// </remarks>
public sealed class RhythmLineControl : Control
{
    public static readonly StyledProperty<RhythmLine?> LineProperty =
        AvaloniaProperty.Register<RhythmLineControl, RhythmLine?>(nameof(Line));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<RhythmLineControl>();

    private static readonly FontFamily Bravura = new("avares://just-practise/Assets/Fonts#Bravura");

    private const string NoteheadBlack = "";
    private const string AugmentationDot = "";
    private const string StaccatoBelow = "";
    private const string AccentBelow = "";
    private const string Tuplet3 = "";

    /// <summary>Maße aus den Metadaten von Bravura, in Zwischenräumen.</summary>
    private const double NoteheadWidth = 1.18;
    private const double StemAttach = 0.168;
    private const double StemThickness = 0.12;
    private const double StemLength = 3.5;
    private const double BeamThickness = 0.5;
    private const double BeamGap = 0.25;
    private const double LineThickness = 0.13;
    private const double SlurThickness = 0.22;
    private const double StaccatoWidth = 0.336;
    private const double AccentWidth = 1.356;
    private const double TupletWidth = 1.2;

    /// <summary>
    /// Platz vor der ersten Note und hinter dem Kopf der letzten, in Zwischenräumen: Das Wiederholungszeichen braucht
    /// rund 2, dazu Luft zu den Noten.
    /// </summary>
    private const double Lead = 4;
    private const double Tail = 3.2;

    /// <summary>So viel Platz braucht der Takt über und unter der Linie, in Zwischenräumen.</summary>
    private const double Above = 6;
    private const double Below = 4;

    static RhythmLineControl()
    {
        AffectsRender<RhythmLineControl>(LineProperty, ForegroundProperty);
    }

    public RhythmLine? Line
    {
        get => GetValue(LineProperty);
        set => SetValue(LineProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Line is not { Notes.Count: > 0 } line || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        var brush = Foreground ?? Brushes.Black;
        var advances = line.Notes.Select(note => Advance(note.Value)).ToArray();
        var units = Lead + advances[..^1].Sum() + NoteheadWidth + Tail;
        var sp = Math.Min(Bounds.Height / (Above + Below), Bounds.Width / units);
        var left = (Bounds.Width - (units * sp)) / 2;
        var y = Above * sp + ((Bounds.Height - ((Above + Below) * sp)) / 2);

        var x = new double[line.Notes.Count];
        var position = left + (Lead * sp);
        for (var i = 0; i < x.Length; i++)
        {
            x[i] = position;
            position += advances[i] * sp;
        }

        var lineEnd = x[^1] + ((NoteheadWidth + Tail) * sp);
        var pen = new Pen(brush, LineThickness * sp);
        context.DrawLine(pen, new Point(left, y), new Point(lineEnd, y));
        DrawRepeat(context, brush, left, y, sp, start: true);
        DrawRepeat(context, brush, lineEnd, y, sp, start: false);

        if (line.Swing)
        {
            // Wie eine Tempoangabe über dem Anfang des Takts.
            var swing = new FormattedText("Swing", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default, FontStyle.Italic, FontWeight.SemiBold), 1.6 * sp, brush);
            context.DrawText(swing, new Point(left, y - (Above * sp)));
        }

        var stemTop = y - (StemLength * sp);
        for (var i = 0; i < line.Notes.Count; i++)
        {
            var note = line.Notes[i];
            DrawGlyph(context, NoteheadBlack, x[i], y, sp, brush);
            var stemX = x[i] + ((NoteheadWidth - (StemThickness / 2)) * sp);
            context.DrawLine(new Pen(brush, StemThickness * sp), new Point(stemX, y - (StemAttach * sp)), new Point(stemX, stemTop));

            if (note.Value == NoteValue.DottedEighth)
            {
                DrawGlyph(context, AugmentationDot, x[i] + ((NoteheadWidth + 0.35) * sp), y - (0.5 * sp), sp, brush);
            }

            switch (note.Articulation)
            {
                case Articulation.Staccato:
                    DrawGlyph(context, StaccatoBelow, x[i] + (((NoteheadWidth - StaccatoWidth) / 2) * sp), y + (1.1 * sp), sp, brush);
                    break;
                case Articulation.Accent:
                    DrawGlyph(context, AccentBelow, x[i] + (((NoteheadWidth - AccentWidth) / 2) * sp), y + (1.1 * sp), sp, brush);
                    break;
            }
        }

        DrawBeams(context, line, x, stemTop, sp, brush);
        DrawSlurs(context, line, x, y, sp, brush);
    }

    /// <summary>Wie weit eine Note nach rechts rückt, in Zwischenräumen: längere Noten bekommen etwas mehr Platz.</summary>
    private static double Advance(NoteValue value) =>
        2.4 + (1.5 * Math.Sqrt(RhythmLine.Length(value) / 3.0));

    private static void DrawBeams(DrawingContext context, RhythmLine line, double[] x, double stemTop, double sp, IBrush brush)
    {
        var groups = line.Notes.Select((note, index) => (note, index))
            .Where(item => item.note.Beam is not null)
            .GroupBy(item => item.note.Beam!.Value);
        foreach (var group in groups)
        {
            var items = group.ToList();
            var first = StemX(x[items[0].index], sp);
            var last = StemX(x[items[^1].index], sp);
            if (items.Count == 1)
            {
                continue;
            }

            context.FillRectangle(brush, new Rect(first - (StemThickness / 2 * sp), stemTop, last - first + (StemThickness * sp), BeamThickness * sp));

            // Zweiter Balken für Sechzehntel: durchgehend zwischen benachbarten, sonst ein kurzer Stummel zur Nachbarnote.
            var secondTop = stemTop + ((BeamThickness + BeamGap) * sp);
            for (var k = 0; k < items.Count; k++)
            {
                if (items[k].note.Value != NoteValue.Sixteenth)
                {
                    continue;
                }

                var stem = StemX(x[items[k].index], sp);
                if (k + 1 < items.Count && items[k + 1].note.Value == NoteValue.Sixteenth)
                {
                    var next = StemX(x[items[k + 1].index], sp);
                    context.FillRectangle(brush, new Rect(stem - (StemThickness / 2 * sp), secondTop, next - stem + (StemThickness * sp), BeamThickness * sp));
                }
                else if (k == 0 || items[k - 1].note.Value != NoteValue.Sixteenth)
                {
                    var stub = 1.1 * sp;
                    var from = k > 0 ? stem - stub : stem;
                    context.FillRectangle(brush, new Rect(from - (k > 0 ? 0 : StemThickness / 2 * sp), secondTop, stub + (StemThickness / 2 * sp), BeamThickness * sp));
                }
            }

            if (line.Triplets)
            {
                var middle = (first + last) / 2;
                DrawGlyph(context, Tuplet3, middle - (TupletWidth / 2 * sp), stemTop - (0.5 * sp), sp, brush);
            }
        }
    }

    private static void DrawSlurs(DrawingContext context, RhythmLine line, double[] x, double y, double sp, IBrush brush)
    {
        var start = -1;
        for (var i = 0; i < line.Notes.Count; i++)
        {
            if (line.Notes[i].SlurStart)
            {
                start = i;
            }

            if (line.Notes[i].SlurEnd && start >= 0)
            {
                DrawSlur(context, x[start] + (NoteheadWidth / 2 * sp), x[i] + (NoteheadWidth / 2 * sp), y + (1.0 * sp), sp, brush);
                start = -1;
            }
        }
    }

    /// <summary>Ein Bogen unter den Köpfen: in der Mitte dicker, an den Enden spitz.</summary>
    private static void DrawSlur(DrawingContext context, double from, double to, double y, double sp, IBrush brush)
    {
        var width = to - from;
        var depth = Math.Min(2.2 * sp, (0.8 * sp) + (0.12 * width));
        var inner = depth - (SlurThickness * sp);
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(new Point(from, y), true);
            path.CubicBezierTo(new Point(from + (width * 0.2), y + (depth * 1.33)), new Point(to - (width * 0.2), y + (depth * 1.33)), new Point(to, y));
            path.CubicBezierTo(new Point(to - (width * 0.2), y + (inner * 1.33)), new Point(from + (width * 0.2), y + (inner * 1.33)), new Point(from, y));
            path.EndFigure(true);
        }

        context.DrawGeometry(brush, null, geometry);
    }

    /// <summary>Wiederholungszeichen: dicker und dünner Strich mit zwei Punkten zur Musik hin.</summary>
    private static void DrawRepeat(DrawingContext context, IBrush brush, double edge, double y, double sp, bool start)
    {
        var top = y - (2 * sp);
        var height = 4 * sp;
        var thick = 0.5 * sp;
        var thin = 0.16 * sp;
        var gap = 0.4 * sp;
        var thickX = start ? edge : edge - thick;
        var thinX = start ? edge + thick + gap : edge - thick - gap - thin;
        context.FillRectangle(brush, new Rect(thickX, top, thick, height));
        context.FillRectangle(brush, new Rect(thinX, top, thin, height));
        var dotX = start ? thinX + thin + gap + (0.2 * sp) : thinX - gap - (0.2 * sp);
        var radius = 0.2 * sp;
        foreach (var dy in new[] { -0.5, 0.5 })
        {
            context.DrawEllipse(brush, null, new Point(dotX, y + (dy * sp)), radius, radius);
        }
    }

    private static double StemX(double noteX, double sp) => noteX + ((NoteheadWidth - (StemThickness / 2)) * sp);

    /// <summary>Zeichnet ein Zeichen aus Bravura mit seiner Grundlinie auf <paramref name="baseline"/>.</summary>
    private static void DrawGlyph(DrawingContext context, string glyph, double x, double baseline, double sp, IBrush brush)
    {
        var text = new FormattedText(glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Bravura), 4 * sp, brush);
        context.DrawText(text, new Point(x, baseline - text.Baseline));
    }
}
