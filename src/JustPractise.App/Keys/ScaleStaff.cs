using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using JustPractise.App.Exercises;
using JustPractise.Core.Exercises;
using JustPractise.Core.Tuner;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Keys;

/// <summary>Eine Note der Tonleiter.</summary>
/// <param name="Accidental">das Vorzeichen vor der Note (0 = Auflösungszeichen); <c>null</c>, wenn die Vorzeichnung es schon sagt</param>
public sealed record StaffScaleNote(WrittenNote Note, int? Accidental, string Name);

/// <summary>Was <see cref="ScaleStaff"/> zeigt.</summary>
/// <param name="Fifths">die Vorzeichnung: positiv Kreuze, negativ Be</param>
public sealed record StaffScale(Clef Clef, int Fifths, IReadOnlyList<StaffScaleNote> Notes)
{
    /// <summary>Ein Vorzeichen gilt weiter für dieselbe Linie bzw. denselben Zwischenraum, wie in einem Takt.</summary>
    public static StaffScale Create(IReadOnlyList<WrittenNote> notes, Clef clef, int fifths, NoteNaming naming)
    {
        ArgumentNullException.ThrowIfNull(notes);
        var signature = ScaleScore.SignatureLetters(fifths);
        var current = new Dictionary<int, int>();
        var result = new List<StaffScaleNote>();
        foreach (var note in notes)
        {
            var alter = current.TryGetValue(note.Step, out var before) ? before : signature.Contains(note.Letter) ? Math.Sign(fifths) : 0;
            current[note.Step] = note.Alter;
            result.Add(new StaffScaleNote(note, alter == note.Alter ? null : note.Alter, note.Spelled.Name(naming)));
        }

        return new StaffScale(clef, fifths, result);
    }
}

/// <summary>Eine Tonleiter als ganze Noten in einem Notensystem, unter jeder Note ihr Name.</summary>
public sealed class ScaleStaff : Control
{
    public static readonly StyledProperty<StaffScale?> ScaleProperty = AvaloniaProperty.Register<ScaleStaff, StaffScale?>(nameof(Scale));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<ScaleStaff>();

    public static readonly StyledProperty<FontFamily> FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner<ScaleStaff>();

    private const double MinSpace = 6;
    private const double MaxSpace = 10;

    /// <summary>Platz über und unter der Mittellinie in Zwischenräumen; mehr nur, wenn eine Note es braucht.</summary>
    private const double Reach = 4;

    /// <summary>Platz für den Schlüssel, zwischen Vorzeichnung und erster Note und für eine Note samt Vorzeichen.</summary>
    private const double ClefWidth = 3.8;
    private const double HeaderGap = 1;
    private const double EndGap = 1;
    private const double NarrowestNote = 3.7;

    private const double NameSize = 16;
    private const double NameHeight = 22;

    static ScaleStaff()
    {
        AffectsRender<ScaleStaff>(ScaleProperty, ForegroundProperty, FontFamilyProperty);
        AffectsMeasure<ScaleStaff>(ScaleProperty);
    }

    public StaffScale? Scale
    {
        get => GetValue(ScaleProperty);
        set => SetValue(ScaleProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public FontFamily FontFamily
    {
        get => GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Scale is not { Notes.Count: > 0 } scale)
        {
            return default;
        }

        var width = double.IsInfinity(availableSize.Width) ? 600 : availableSize.Width;
        var (above, below) = Extent(scale);
        return new Size(width, ((above + below) * Space(scale, width)) + NameHeight);
    }

    public override void Render(DrawingContext context)
    {
        if (Scale is not { Notes.Count: > 0 } scale || Bounds.Width <= 0)
        {
            return;
        }

        var brush = Foreground ?? Brushes.Black;
        var sp = Space(scale, Bounds.Width);
        var (above, below) = Extent(scale);
        var paint = new StaffPainter(context, brush, sp, above * sp);
        paint.Lines(Bounds.Width);
        var (clef, line) = ClefGlyph(scale.Clef);
        paint.Glyph(clef, 0.6, line);
        paint.Signature(scale.Clef, scale.Fifths, ClefWidth);

        var left = Header(scale);
        var slot = ((Bounds.Width / sp) - left - EndGap) / scale.Notes.Count;
        var face = new Typeface(FontFamily, FontStyle.Normal, FontWeight.SemiBold);
        for (var i = 0; i < scale.Notes.Count; i++)
        {
            var (note, accidental, name) = scale.Notes[i];
            var step = note.Step + Shift(scale.Clef);

            // Der Kopf steht so, dass links auch ein Doppel-Be Platz hat.
            var x = left + ((slot - NarrowestNote) / 2) + NarrowestNote - WholeWidth;
            left += slot;
            if (accidental is { } alter)
            {
                paint.Glyph(AccidentalGlyph(alter), x - 0.25 - AccidentalWidth(alter), step);
            }

            paint.Glyph(NoteheadWhole, x, step);
            for (var ledger = BottomLine - 2; ledger >= step; ledger -= 2)
            {
                paint.Ledger(x, WholeWidth, ledger);
            }

            for (var ledger = TopLine + 2; ledger <= step; ledger += 2)
            {
                paint.Ledger(x, WholeWidth, ledger);
            }

            var text = new FormattedText(name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, face, NameSize, brush);
            context.DrawText(text, new Point(((x + (WholeWidth / 2)) * sp) - (text.Width / 2), ((above + below) * sp) + ((NameHeight - text.Height) / 2)));
        }
    }

    private static double Header(StaffScale scale) => Header(Math.Abs(scale.Fifths));

    private static double Header(int accidentals) => ClefWidth + (accidentals * SignatureAdvance) + HeaderGap;

    /// <summary>In jeder Tonart gleich groß, damit beim Wechseln nichts springt; nur mehr als acht Töne können enger stehen.</summary>
    private static double Space(StaffScale scale, double width)
    {
        var usual = Header(6) + (8 * NarrowestNote);
        return Math.Clamp(width / (Math.Max(usual, Header(scale) + (scale.Notes.Count * NarrowestNote)) + EndGap), MinSpace, MaxSpace);
    }

    private static (double Above, double Below) Extent(StaffScale scale)
    {
        var shift = Shift(scale.Clef);
        return (
            Math.Max(Reach, 0.8 - StepOffset(scale.Notes.Max(item => item.Note.Step) + shift)),
            Math.Max(Reach, 0.8 + StepOffset(scale.Notes.Min(item => item.Note.Step) + shift)));
    }

    private static double AccidentalWidth(int alter) => alter == -2 ? 1.65 : alter == 0 ? 0.68 : 1.0;
}
