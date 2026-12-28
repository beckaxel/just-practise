using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using JustPractise.Core.Exercises;
using JustPractise.App.Practice;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Exercises;

/// <summary>
/// Ein leeres Notensystem zum Eintragen, im gewählten Schlüssel (<see cref="Clef"/>), mit Platz für zwei Hilfslinien unten und oben. Ein Tipp
/// schickt die Stufe (<see cref="WrittenNote.Step"/>) an <see cref="Command"/>, einer mit dem Finger an <see cref="TouchCommand"/>; mit der Maus zeigt vorher eine blasse
/// Note mit dem gewählten Vorzeichen, wohin sie kommt, solange die Aufgabe Noten annimmt. Die Noten stehen in Spalten,
/// jede wie ein Akkord: links die gesetzten, rechts daneben, wenn nötig, die richtige.
/// </summary>
public sealed class StaffInput : Control
{
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<StaffInput, ICommand?>(nameof(Command));

    public static readonly StyledProperty<ICommand?> TouchCommandProperty =
        AvaloniaProperty.Register<StaffInput, ICommand?>(nameof(TouchCommand));

    public static readonly StyledProperty<WrittenNote?> DraftProperty =
        AvaloniaProperty.Register<StaffInput, WrittenNote?>(nameof(Draft));

    public static readonly StyledProperty<IBrush?> DraftBrushProperty =
        AvaloniaProperty.Register<StaffInput, IBrush?>(nameof(DraftBrush));

    public static readonly StyledProperty<IReadOnlyList<StaffNote>?> NotesProperty =
        AvaloniaProperty.Register<StaffInput, IReadOnlyList<StaffNote>?>(nameof(Notes));

    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<StaffInput, bool>(nameof(IsOpen), true);

    public static readonly StyledProperty<int> AccidentalProperty =
        AvaloniaProperty.Register<StaffInput, int>(nameof(Accidental));

    public static readonly StyledProperty<Clef> ClefProperty =
        AvaloniaProperty.Register<StaffInput, Clef>(nameof(Clef));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<StaffInput>();

    public static readonly StyledProperty<IBrush?> CorrectBrushProperty =
        AvaloniaProperty.Register<StaffInput, IBrush?>(nameof(CorrectBrush));

    public static readonly StyledProperty<IBrush?> WrongBrushProperty =
        AvaloniaProperty.Register<StaffInput, IBrush?>(nameof(WrongBrush));

    /// <summary>
    /// So viele Stufen geht es von der Mittellinie nach unten und oben: bis unter und über die zweite Hilfslinie, im
    /// Violinschlüssel von G3 bis D6.
    /// </summary>
    public const int Reach = 9;

    /// <summary>So viele Zwischenräume hoch und breit ist das System; die Größe richtet sich nach der Höhe.</summary>
    private const double SpacesHigh = Reach + 2;
    private const double SpacesWide = 22;
    private const double MaxSpace = 18;

    /// <summary>Wo die Spalten stehen, in Zwischenräumen ab dem linken Rand: links Platz für versetzte Vorzeichen.</summary>
    private static readonly double[] ColumnX = [10.5, 15.5];

    /// <summary>So breit ist eine Spalte versetzter Vorzeichen.</summary>
    private const double AccidentalColumn = 1.2;

    private int? _hover;

    static StaffInput()
    {
        AffectsRender<StaffInput>(
            NotesProperty, DraftProperty, DraftBrushProperty, IsOpenProperty, AccidentalProperty, ClefProperty, ForegroundProperty, CorrectBrushProperty, WrongBrushProperty);
        FocusableProperty.OverrideDefaultValue<StaffInput>(false);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Ein Tipp mit dem Finger; mit ihm trifft man nicht so genau wie mit Maus oder Stift.</summary>
    public ICommand? TouchCommand
    {
        get => GetValue(TouchCommandProperty);
        set => SetValue(TouchCommandProperty, value);
    }

    /// <summary>
    /// Eine gesetzte, noch nicht abgegebene Note. Stehen schon Noten da, steht sie rechts daneben, damit die Knöpfe an ihr
    /// (<see cref="DraftHead"/>) sie nicht verdecken.
    /// </summary>
    public WrittenNote? Draft
    {
        get => GetValue(DraftProperty);
        set => SetValue(DraftProperty, value);
    }

    public IBrush? DraftBrush
    {
        get => GetValue(DraftBrushProperty);
        set => SetValue(DraftBrushProperty, value);
    }

    /// <summary>Die Noten, die dastehen; die einer Spalte übereinander wie ein Akkord.</summary>
    public IReadOnlyList<StaffNote>? Notes
    {
        get => GetValue(NotesProperty);
        set => SetValue(NotesProperty, value);
    }

    /// <summary>Die Aufgabe nimmt noch Noten an: So lange zeigt die Maus, wohin die nächste kommt.</summary>
    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Das Vorzeichen der nächsten Note, für die blasse Vorschau.</summary>
    public int Accidental
    {
        get => GetValue(AccidentalProperty);
        set => SetValue(AccidentalProperty, value);
    }

    /// <summary>Der Schlüssel; er bestimmt, welche Stufe auf der Mittellinie steht (<see cref="Clefs.MiddleStep"/>).</summary>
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

    public IBrush? CorrectBrush
    {
        get => GetValue(CorrectBrushProperty);
        set => SetValue(CorrectBrushProperty, value);
    }

    public IBrush? WrongBrush
    {
        get => GetValue(WrongBrushProperty);
        set => SetValue(WrongBrushProperty, value);
    }

    private double Sp => Bounds.Height / SpacesHigh;

    /// <summary>Die Mittellinie in Pixeln.</summary>
    private double Middle => (1 + (Reach / 2.0)) * Sp;

    /// <summary>Gezeichnet wird wie im Violinschlüssel; um so viele Stufen stehen die Noten dafür höher.</summary>
    private int Shift => MiddleStep - Clefs.MiddleStep(Clef);

    /// <summary>Die Stufe an einer Höhe, auf die nächste Linie oder den nächsten Zwischenraum gerundet.</summary>
    public int StepAt(double y) =>
        Clefs.MiddleStep(Clef) - Math.Clamp((int)Math.Round((y - Middle) / (Sp / 2)), -Reach, Reach);

    /// <summary>Die Höhe einer Stufe in Pixeln.</summary>
    public double YOf(int step) => Middle + (StepOffset(step + Shift) * Sp);

    private int DraftColumn => Notes is { } notes && notes.Any(item => item.Column == 0) ? 1 : 0;

    /// <summary>Wo der Notenkopf des Entwurfs steht, in Pixeln; <c>null</c> ohne Entwurf.</summary>
    public Rect? DraftHead => Draft is { } draft
        ? new Rect(ColumnX[DraftColumn] * Sp, YOf(draft.Step) - (Sp / 2), WholeWidth * Sp, Sp)
        : null;

    protected override Size MeasureOverride(Size availableSize)
    {
        var height = double.IsInfinity(availableSize.Height) ? SpacesHigh * MaxSpace : availableSize.Height;
        var sp = Math.Min(height / SpacesHigh, MaxSpace);
        if (!double.IsInfinity(availableSize.Width))
        {
            sp = Math.Min(sp, availableSize.Width / SpacesWide);
        }

        return new Size(sp * SpacesWide, sp * SpacesHigh);
    }

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        // Durchsichtig, aber da: Sonst kämen Tipps nur auf Linien und Zeichen an.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        var brush = Foreground ?? Brushes.Black;
        var paint = new StaffPainter(context, brush, Sp, Middle);
        for (var i = 0; i < 5; i++)
        {
            var y = paint.Y(BottomLine + (2 * i));
            context.FillRectangle(brush, new Rect(0, y - (LineThickness * Sp / 2), Bounds.Width, LineThickness * Sp));
        }

        // Jeder sitzt auf der Linie seines Tons: G4, F3 oder C4, der Altschlüssel in der Mitte, der Tenorschlüssel eine höher.
        var (clef, line) = Clef switch
        {
            Clef.Bass => (FClef, TopLine - 2),
            Clef.Alto => (CClef, MiddleStep),
            Clef.Tenor => (CClef, TopLine - 2),
            _ => (GClef, BottomLine + 2),
        };
        paint.Glyph(clef, 0.6, line);

        IReadOnlyList<StaffNote> notes = Notes ?? [];
        if (Draft is { } draft)
        {
            notes = [.. notes, new StaffNote(draft, NoteMark.Draft, DraftColumn)];
        }

        // Die Vorschau nur, solange die Aufgabe Noten annimmt, und nicht auf einer Note, die schon dasteht.
        if (_hover is { } hover && IsOpen && !notes.Any(item => item.Column == 0 && item.Note.Step == hover))
        {
            using (context.PushOpacity(0.35))
            {
                DrawChord(context, brush, [new StaffNote(new WrittenNote(hover, Accidental), NoteMark.Plain)], ColumnX[0]);
            }
        }

        foreach (var column in notes.GroupBy(item => item.Column))
        {
            DrawChord(context, brush, [.. column], ColumnX[Math.Clamp(column.Key, 0, ColumnX.Length - 1)]);
        }
    }

    /// <summary>
    /// Noten übereinander wie ein Akkord: Bei einer Sekunde steht die obere Note rechts neben der unteren, die
    /// Vorzeichen stehen von oben nach unten versetzt, wo sie sich sonst berührten.
    /// </summary>
    private void DrawChord(DrawingContext context, IBrush lines, IReadOnlyList<StaffNote> chord, double x)
    {
        var sorted = chord
            .Select(item => item with { Note = item.Note with { Step = item.Note.Step + Shift } })
            .OrderBy(item => item.Note.Step)
            .ToList();
        var shifted = new bool[sorted.Count];
        for (var i = 1; i < sorted.Count; i++)
        {
            shifted[i] = sorted[i].Note.Step - sorted[i - 1].Note.Step <= 1 && !shifted[i - 1];
        }

        // Vorzeichen von oben nach unten in die erste Spalte, in der keines näher als sechs Stufen steht.
        var columns = new List<List<int>>();
        var accidentalX = new double[sorted.Count];
        for (var i = sorted.Count - 1; i >= 0; i--)
        {
            if (sorted[i].Note.Alter == 0)
            {
                continue;
            }

            var step = sorted[i].Note.Step;
            var index = columns.FindIndex(steps => steps.TrueForAll(other => Math.Abs(other - step) >= 6));
            if (index < 0)
            {
                columns.Add([]);
                index = columns.Count - 1;
            }

            columns[index].Add(step);
            accidentalX[i] = x - 0.35 - AccidentalWidth(sorted[i].Note.Alter) - (index * AccidentalColumn);
        }

        for (var i = 0; i < sorted.Count; i++)
        {
            var (note, mark, _) = sorted[i];
            var paint = new StaffPainter(context, Brush(mark) ?? lines, Sp, Middle);
            if (note.Alter != 0)
            {
                paint.Glyph(AccidentalGlyph(note.Alter), accidentalX[i], note.Step);
            }

            var head = shifted[i] ? x + WholeWidth - 0.1 : x;
            paint.Glyph(NoteheadWhole, head, note.Step);
            for (var s = BottomLine - 2; s >= note.Step; s -= 2)
            {
                paint.Ledger(head, WholeWidth, s);
            }

            for (var s = TopLine + 2; s <= note.Step; s += 2)
            {
                paint.Ledger(head, WholeWidth, s);
            }
        }
    }

    private IBrush? Brush(NoteMark mark) => mark switch
    {
        NoteMark.Correct => CorrectBrush,
        NoteMark.Wrong => WrongBrush,
        NoteMark.Draft => DraftBrush,
        _ => null,
    };

    private static double AccidentalWidth(int alter) => Math.Abs(alter) > 1 ? 1.65 : alter == 0 ? 0.68 : 1.0;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var step = StepAt(e.GetPosition(this).Y);
        e.Handled = true;
        if ((e.Pointer.Type == PointerType.Touch ? TouchCommand : Command) is { } command && command.CanExecute(step))
        {
            command.Execute(step);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        int? hover = e.Pointer.Type == PointerType.Mouse ? StepAt(e.GetPosition(this).Y) : null;
        if (hover != _hover)
        {
            _hover = hover;
            InvalidateVisual();
        }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_hover is not null)
        {
            _hover = null;
            InvalidateVisual();
        }
    }
}
