using System.Globalization;
using Avalonia;
using Avalonia.Media;
using JustPractise.Core.Exercises;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Exercises;

/// <summary>
/// Was alle Notensysteme gemeinsam haben: die Zeichen der Notenschrift Bravura (SMuFL), ihre Maße in Zwischenräumen
/// und wo im Violinschlüssel die Linien liegen. Stufen zählen wie <see cref="Core.Exercises.WrittenNote.Step"/>.
/// </summary>
internal static class Staff
{
    public static readonly FontFamily Bravura = new("avares://just-practise/Assets/Fonts#Bravura");
    public static readonly Typeface BravuraFace = new(Bravura);

    public const string GClef = "";
    public const string FClef = "";
    public const string CClef = "";
    public const string TimeSig4 = "";
    public const string NoteheadWhole = "";
    public const string NoteheadHalf = "";
    public const string NoteheadBlack = "";
    public const string Flag8thUp = "";
    public const string Flag8thDown = "";
    public const string AugmentationDot = "";
    public const string RestHalf = "";
    public const string RestQuarter = "";
    public const string Rest8th = "";
    public const string Flat = "";
    public const string Natural = "";
    public const string Sharp = "";
    public const string DoubleSharp = "";
    public const string DoubleFlat = "";

    /// <summary>Maße aus den Metadaten von Bravura, in Zwischenräumen.</summary>
    public const double BlackWidth = 1.18;
    public const double WholeWidth = 1.688;
    public const double StemAttach = 0.168;
    public const double StemThickness = 0.12;
    public const double StemLength = 3.5;
    public const double BeamThickness = 0.5;
    public const double LineThickness = 0.13;
    public const double ThinBarline = 0.16;
    public const double ThickBarline = 0.5;
    public const double LedgerExtension = 0.4;

    /// <summary>Die mittlere Linie (H4) als Stammton, die unterste (E4) und die oberste (F5).</summary>
    public const int MiddleStep = 34;
    public const int BottomLine = 30;
    public const int TopLine = 38;

    /// <summary>Abstand einer Stufe von der Mittellinie in Zwischenräumen, nach unten positiv.</summary>
    public static double StepOffset(int step) => (MiddleStep - step) / 2.0;

    /// <summary>Jeder Schlüssel sitzt auf der Linie seines Tons: G4, F3 oder C4, der Altschlüssel in der Mitte, der Tenorschlüssel eine höher.</summary>
    public static (string Glyph, int Line) ClefGlyph(Clef clef) => clef switch
    {
        Clef.Bass => (FClef, TopLine - 2),
        Clef.Alto => (CClef, MiddleStep),
        Clef.Tenor => (CClef, TopLine - 2),
        _ => (GClef, BottomLine + 2),
    };

    /// <summary>So weit rückt jedes Zeichen der Vorzeichnung nach rechts.</summary>
    public const double SignatureAdvance = 1.05;

    /// <summary>Wo Kreuze und Be der Vorzeichnung stehen, in der Reihenfolge F C G D A E H bzw. H E A D G C F.</summary>
    private static readonly int[] TrebleSharps = [38, 35, 39, 36, 33, 37, 34];
    private static readonly int[] TrebleFlats = [34, 37, 33, 36, 32, 35, 31];

    /// <summary>Im Tenorschlüssel stiegen die Kreuze sonst über das System hinaus.</summary>
    private static readonly int[] TenorSharps = [32, 36, 33, 37, 34, 38, 35];

    /// <summary>Wo die Zeichen der Vorzeichnung stehen, als Stufen im gezeichneten System.</summary>
    public static IEnumerable<int> SignatureSteps(Clef clef, int fifths)
    {
        var shift = clef switch { Clef.Bass => -2, Clef.Alto => -1, Clef.Tenor => 1, _ => 0 };
        var steps = fifths < 0 ? TrebleFlats.Select(step => step + shift)
            : clef == Clef.Tenor ? TenorSharps
            : TrebleSharps.Select(step => step + shift);
        return steps.Take(Math.Abs(fifths));
    }

    /// <summary>So breit ist im Akkord eine Spalte versetzter einfacher Vorzeichen.</summary>
    public const double AccidentalColumn = 1.2;

    public static double AccidentalWidth(int alter) => alter == -2 ? 1.65 : alter == 0 ? 0.68 : 1.0;

    /// <summary>Gezeichnet wird immer wie im Violinschlüssel; um so viele Stufen stehen die Noten eines Schlüssels dafür höher.</summary>
    public static int Shift(Clef clef) => MiddleStep - Clefs.MiddleStep(clef);

    public static string AccidentalGlyph(int accidental) => accidental switch
    {
        0 => Natural,
        1 => Sharp,
        -1 => Flat,
        2 => DoubleSharp,
        _ => DoubleFlat,
    };
}

/// <summary>Zeichnet in einem Notensystem: x in Zwischenräumen ab dem linken Rand, y als Stufe im System.</summary>
internal sealed class StaffPainter(DrawingContext context, IBrush brush, double sp, double middle)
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

    /// <summary>Die fünf Linien vom linken Rand an, <paramref name="width"/> Pixel breit.</summary>
    public void Lines(double width)
    {
        for (var line = BottomLine; line <= TopLine; line += 2)
        {
            Context.FillRectangle(Brush, new Rect(0, Y(line) - (LineThickness * Sp / 2), width, LineThickness * Sp));
        }
    }

    /// <summary>Die Linien mit Schlüssel und Vorzeichnung, wie im Quintenzirkel.</summary>
    public void Header(Clef clef, int fifths, double width)
    {
        Lines(width);
        var (glyph, line) = ClefGlyph(clef);
        Glyph(glyph, 0.6, line);
        Signature(clef, fifths, Keys.StaffColumns.ClefWidth);
    }

    /// <summary>Die Vorzeichnung ab <paramref name="x"/>; gibt zurück, wo es danach weitergeht.</summary>
    public double Signature(Clef clef, int fifths, double x)
    {
        foreach (var step in SignatureSteps(clef, fifths))
        {
            Glyph(fifths > 0 ? Sharp : Flat, x, step);
            x += SignatureAdvance;
        }

        return x;
    }

    /// <summary>
    /// Ganze Noten übereinander wie ein Akkord, mit Vorzeichen und Hilfslinien: Bei einer Sekunde steht die obere Note
    /// rechts neben der unteren, die Vorzeichen stehen von oben nach unten versetzt, wo sie sich sonst berührten.
    /// </summary>
    /// <param name="chord">die Noten mit ihrer Stufe im gezeichneten System, ihrem Vorzeichen (<c>null</c> = keines, 0 = Auflösungszeichen) und ihrer Farbe</param>
    public void Chord(IReadOnlyList<(int Step, int? Accidental, IBrush Brush)> chord, double x)
    {
        var sorted = chord.OrderBy(item => item.Step).ToList();
        var shifted = new bool[sorted.Count];
        for (var i = 1; i < sorted.Count; i++)
        {
            shifted[i] = sorted[i].Step - sorted[i - 1].Step <= 1 && !shifted[i - 1];
        }

        // Vorzeichen von oben nach unten in die erste Spalte, in der keines näher als sechs Stufen steht.
        // Eine Spalte ist so breit wie ihr breitestes Vorzeichen; Doppel-Be brauchen mehr Platz.
        var columns = new List<List<int>>();
        var widths = new List<double>();
        var column = new int[sorted.Count];
        for (var i = sorted.Count - 1; i >= 0; i--)
        {
            if (sorted[i] is not (var step, { } alter, _))
            {
                continue;
            }

            var index = columns.FindIndex(steps => steps.TrueForAll(other => Math.Abs(other - step) >= 6));
            if (index < 0)
            {
                columns.Add([]);
                widths.Add(AccidentalColumn);
                index = columns.Count - 1;
            }

            columns[index].Add(step);
            column[i] = index;
            widths[index] = Math.Max(widths[index], AccidentalWidth(alter) + AccidentalColumn - 1.0);
        }

        for (var i = 0; i < sorted.Count; i++)
        {
            var (step, accidental, color) = sorted[i];
            var paint = new StaffPainter(Context, color, Sp, Middle);
            if (accidental is { } alter)
            {
                paint.Glyph(AccidentalGlyph(alter), x - 0.35 - AccidentalWidth(alter) - widths.Take(column[i]).Sum(), step);
            }

            var head = shifted[i] ? x + WholeWidth - 0.1 : x;
            paint.Glyph(NoteheadWhole, head, step);
            for (var s = BottomLine - 2; s >= step; s -= 2)
            {
                paint.Ledger(head, WholeWidth, s);
            }

            for (var s = TopLine + 2; s <= step; s += 2)
            {
                paint.Ledger(head, WholeWidth, s);
            }
        }
    }

    public void Ledger(double x, double headWidth, int step)
    {
        var y = Y(step);
        Context.FillRectangle(Brush, new Rect((x - LedgerExtension) * Sp, y - (LineThickness * Sp), (headWidth + (2 * LedgerExtension)) * Sp, 2 * LineThickness * Sp));
    }

    public void Barline(double x, double width) =>
        Context.FillRectangle(Brush, new Rect(x * Sp, Y(TopLine), width * Sp, 4 * Sp));
}
