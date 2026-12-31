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

    /// <summary>Platz über und unter der Mittellinie in Zwischenräumen; mehr nur, wenn eine Note es braucht.</summary>
    private const double Reach = 3.7;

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
        return new Size(width, ((above + below) * Columns(scale, width).Space) + NameHeight);
    }

    public override void Render(DrawingContext context)
    {
        if (Scale is not { Notes.Count: > 0 } scale || Bounds.Width <= 0)
        {
            return;
        }

        var brush = Foreground ?? Brushes.Black;
        var columns = Columns(scale, Bounds.Width);
        var sp = columns.Space;
        var (above, below) = Extent(scale);
        var paint = new StaffPainter(context, brush, sp, above * sp);
        paint.Header(scale.Clef, scale.Fifths, Bounds.Width);

        var face = new Typeface(FontFamily, FontStyle.Normal, FontWeight.SemiBold);
        for (var i = 0; i < scale.Notes.Count; i++)
        {
            var (note, accidental, name) = scale.Notes[i];
            var step = note.Step + Shift(scale.Clef);
            var x = columns.HeadX(i);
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

    private static StaffColumns Columns(StaffScale scale, double width) => StaffColumns.Create(scale.Fifths, scale.Notes.Count, width);

    private static (double Above, double Below) Extent(StaffScale scale)
    {
        var shift = Shift(scale.Clef);
        return (
            Math.Max(Reach, 0.8 - StepOffset(scale.Notes.Max(item => item.Note.Step) + shift)),
            Math.Max(Reach, 0.8 + StepOffset(scale.Notes.Min(item => item.Note.Step) + shift)));
    }
}
