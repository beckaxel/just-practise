using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using JustPractise.App.Exercises;
using JustPractise.Core.Exercises;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Keys;

/// <summary>Ein Akkord in Noten auf einem kurzen Notensystem, mit Schlüssel und den Vorzeichen vor den Noten.</summary>
public sealed class ChordStaff : Control
{
    public static readonly StyledProperty<IReadOnlyList<WrittenNote>?> NotesProperty =
        AvaloniaProperty.Register<ChordStaff, IReadOnlyList<WrittenNote>?>(nameof(Notes));

    /// <summary>Alle Noten der Akkorde daneben: Für die höchste ist überall Platz, damit die Notensysteme auf einer Höhe stehen.</summary>
    public static readonly StyledProperty<IReadOnlyList<WrittenNote>?> RowProperty =
        AvaloniaProperty.Register<ChordStaff, IReadOnlyList<WrittenNote>?>(nameof(Row));

    public static readonly StyledProperty<Clef> ClefProperty = AvaloniaProperty.Register<ChordStaff, Clef>(nameof(Clef));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<ChordStaff>();

    /// <summary>Alle Maße in Zwischenräumen; vor den Noten ist Platz für vier Spalten Vorzeichen.</summary>
    private const double SpacesWide = 12.6;
    private const double NoteX = 9.6;

    /// <summary>So weit rücken die Noten nach links, wenn bei einer Sekunde ein Kopf rechts daneben steht.</summary>
    private const double SecondRoom = 0.8;
    private const double MinSpace = 6.5;
    private const double MaxSpace = 8;

    /// <summary>Platz über und unter der Mittellinie; darüber mehr, wenn eine hohe Note ihn braucht.</summary>
    private const double Reach = 4;

    static ChordStaff()
    {
        AffectsRender<ChordStaff>(NotesProperty, RowProperty, ClefProperty, ForegroundProperty);
        AffectsMeasure<ChordStaff>(NotesProperty, RowProperty, ClefProperty);
    }

    public IReadOnlyList<WrittenNote>? Notes
    {
        get => GetValue(NotesProperty);
        set => SetValue(NotesProperty, value);
    }

    public IReadOnlyList<WrittenNote>? Row
    {
        get => GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }

    public Clef Clef
    {
        get => GetValue(ClefProperty);
        set => SetValue(ClefProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>Ein ♭ ragt weiter über seine Note hinaus als der Kopf.</summary>
    private double Above => (Row ?? Notes ?? [])
        .Select(note => (note.Alter == 0 ? 0.6 : 1.8) - StepOffset(note.Step + Shift(Clef)))
        .Append(Reach)
        .Max();

    /// <summary>So groß, wie die Breite es hergibt.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var space = Math.Clamp(availableSize.Width / SpacesWide, MinSpace, MaxSpace);
        return new Size(SpacesWide * space, (Above + Reach) * space);
    }

    public override void Render(DrawingContext context)
    {
        var brush = Foreground ?? Brushes.Black;
        var above = Above;
        var space = Bounds.Height / (above + Reach);
        var paint = new StaffPainter(context, brush, space, above * space);
        paint.Lines(Bounds.Width);
        var (clef, line) = ClefGlyph(Clef);
        paint.Glyph(clef, 0.4, line);
        var steps = (Notes ?? []).Select(note => note.Step).Order().ToList();
        var hasSecond = steps.Zip(steps.Skip(1)).Any(pair => pair.Second - pair.First <= 1);
        paint.Chord([.. (Notes ?? []).Select(note => (note.Step + Shift(Clef), note.Alter == 0 ? (int?)null : note.Alter, brush))], hasSecond ? NoteX - SecondRoom : NoteX);
    }
}
