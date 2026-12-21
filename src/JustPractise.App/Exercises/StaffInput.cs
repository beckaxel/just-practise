using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using JustPractise.Core.Exercises;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Exercises;

/// <summary>
/// Ein leeres Notensystem im Violinschlüssel zum Eintragen, mit Platz für zwei Hilfslinien unten und oben. Ein Tipp
/// schickt die Stufe (<see cref="WrittenNote.Step"/>) an <see cref="Command"/>; mit der Maus zeigt vorher eine blasse
/// Note mit dem gewählten Vorzeichen, wohin sie kommt, bis zur Antwort. Die gesetzte Note und die
/// richtige stehen nebeneinander.
/// </summary>
public sealed class StaffInput : Control
{
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<StaffInput, ICommand?>(nameof(Command));

    public static readonly StyledProperty<WrittenNote?> PlacedProperty =
        AvaloniaProperty.Register<StaffInput, WrittenNote?>(nameof(Placed));

    public static readonly StyledProperty<WrittenNote?> SolutionProperty =
        AvaloniaProperty.Register<StaffInput, WrittenNote?>(nameof(Solution));

    public static readonly StyledProperty<bool> IsCorrectProperty =
        AvaloniaProperty.Register<StaffInput, bool>(nameof(IsCorrect));

    public static readonly StyledProperty<bool> IsWrongProperty =
        AvaloniaProperty.Register<StaffInput, bool>(nameof(IsWrong));

    public static readonly StyledProperty<int> AccidentalProperty =
        AvaloniaProperty.Register<StaffInput, int>(nameof(Accidental));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<StaffInput>();

    public static readonly StyledProperty<IBrush?> CorrectBrushProperty =
        AvaloniaProperty.Register<StaffInput, IBrush?>(nameof(CorrectBrush));

    public static readonly StyledProperty<IBrush?> WrongBrushProperty =
        AvaloniaProperty.Register<StaffInput, IBrush?>(nameof(WrongBrush));

    /// <summary>Die tiefste und die höchste Stufe zum Antippen: G3 unter der zweiten Hilfslinie bis D6 über ihr.</summary>
    public const int LowestStep = 25;
    public const int HighestStep = 43;

    /// <summary>So viele Zwischenräume hoch und breit ist das System; die Größe richtet sich nach der Höhe.</summary>
    private const double SpacesHigh = ((HighestStep - LowestStep) / 2.0) + 2;
    private const double SpacesWide = 22;
    private const double MaxSpace = 18;

    /// <summary>Wo die gesetzte Note und die richtige stehen, in Zwischenräumen ab dem linken Rand.</summary>
    private const double PlacedX = 9.5;
    private const double SolutionX = 14.5;

    private int? _hover;

    static StaffInput()
    {
        AffectsRender<StaffInput>(
            PlacedProperty, SolutionProperty, IsCorrectProperty, IsWrongProperty, AccidentalProperty, ForegroundProperty, CorrectBrushProperty, WrongBrushProperty);
        FocusableProperty.OverrideDefaultValue<StaffInput>(false);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public WrittenNote? Placed
    {
        get => GetValue(PlacedProperty);
        set => SetValue(PlacedProperty, value);
    }

    public WrittenNote? Solution
    {
        get => GetValue(SolutionProperty);
        set => SetValue(SolutionProperty, value);
    }

    public bool IsCorrect
    {
        get => GetValue(IsCorrectProperty);
        set => SetValue(IsCorrectProperty, value);
    }

    public bool IsWrong
    {
        get => GetValue(IsWrongProperty);
        set => SetValue(IsWrongProperty, value);
    }

    /// <summary>Das Vorzeichen der nächsten Note, für die blasse Vorschau.</summary>
    public int Accidental
    {
        get => GetValue(AccidentalProperty);
        set => SetValue(AccidentalProperty, value);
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
    private double Middle => (1 + ((HighestStep - MiddleStep) / 2.0)) * Sp;

    /// <summary>Die Stufe an einer Höhe, auf die nächste Linie oder den nächsten Zwischenraum gerundet.</summary>
    public int StepAt(double y) =>
        Math.Clamp(MiddleStep - (int)Math.Round((y - Middle) / (Sp / 2)), LowestStep, HighestStep);

    /// <summary>Die Höhe einer Stufe in Pixeln.</summary>
    public double YOf(int step) => Middle + (StepOffset(step) * Sp);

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

        paint.Glyph(GClef, 0.6, 32);

        // Die Vorschau nur bis zur Antwort; danach spielt ein Tipp nur noch den Ton.
        if (_hover is { } hover && !IsCorrect && !IsWrong && hover != Placed?.Step)
        {
            using (context.PushOpacity(0.35))
            {
                DrawNote(paint, new WrittenNote(hover, Accidental), PlacedX);
            }
        }

        if (Placed is { } note)
        {
            var color = IsCorrect ? CorrectBrush : IsWrong ? WrongBrush : null;
            DrawNote(new StaffPainter(context, color ?? brush, Sp, Middle), note, PlacedX);
        }

        if (Solution is { } solution)
        {
            DrawNote(new StaffPainter(context, CorrectBrush ?? brush, Sp, Middle), solution, SolutionX);
        }
    }

    /// <summary>Eine ganze Note mit Vorzeichen und Hilfslinien; die Linien in der Farbe der Note.</summary>
    private static void DrawNote(StaffPainter paint, WrittenNote note, double x)
    {
        if (note.Alter != 0)
        {
            paint.Glyph(AccidentalGlyph(note.Alter), x - (Math.Abs(note.Alter) > 1 ? 1.65 : 1.0) - 0.35, note.Step);
        }

        paint.Glyph(NoteheadWhole, x, note.Step);
        for (var s = BottomLine - 2; s >= note.Step; s -= 2)
        {
            paint.Ledger(x, WholeWidth, s);
        }

        for (var s = TopLine + 2; s <= note.Step; s += 2)
        {
            paint.Ledger(x, WholeWidth, s);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var step = StepAt(e.GetPosition(this).Y);
        e.Handled = true;
        if (Command is { } command && command.CanExecute(step))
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
