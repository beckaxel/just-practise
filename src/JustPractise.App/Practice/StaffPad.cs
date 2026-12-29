using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>Wie eine Note im Notensystem aussieht: in der Farbe der Linien, richtig (grün) oder falsch (bernsteinfarben).</summary>
public enum NoteMark
{
    Plain,
    Correct,
    Wrong,

    /// <summary>Mit dem Finger gesetzt und noch nicht abgegeben.</summary>
    Draft,
}

/// <summary>Eine Note im Notensystem; Noten derselben Spalte stehen übereinander wie ein Akkord.</summary>
/// <param name="Column">0 für die gesetzten Noten, 1 für die richtige daneben</param>
public readonly record struct StaffNote(WrittenNote Note, NoteMark Mark, int Column = 0);

/// <summary>
/// Ein leeres Notensystem zum Eintragen: Ein Tipp auf eine Stufe gibt eine Note mit dem gewählten Vorzeichen an die
/// Übung. Mit dem Finger trifft man eine Stufe nicht genau: Dann steht die Note erst als Entwurf da
/// (<see cref="Draft"/>), lässt sich verschieben und geht erst mit dem Haken an die Übung. Was sonst dasteht, bestimmt die Übung
/// (<see cref="Show"/>).
/// </summary>
public sealed partial class StaffPad(Action<WrittenNote> tapped) : ObservableObject
{
    /// <summary>Das Vorzeichen nur der nächsten Note oder des Entwurfs: −1 = ♭, 0 = keines, +1 = ♯.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFlat), nameof(IsSharp))]
    public partial int Accidental { get; set; }

    /// <summary>Der Schlüssel; ein Entwurf bleibt beim Wechsel derselbe Ton, wenn nötig in einer anderen Oktave.</summary>
    [ObservableProperty]
    public partial Clef Clef { get; set; }

    /// <summary>Die mittlere Linie; Noten ohne eigene Oktave stehen um sie herum.</summary>
    public int MiddleStep => Clefs.MiddleStep(Clef);

    public int LowestStep => MiddleStep - StaffInput.Reach;

    public int HighestStep => MiddleStep + StaffInput.Reach;

    /// <summary>Die Note, die mit dem Finger gesetzt, aber noch nicht abgegeben ist.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDraft))]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand), nameof(MoveDownCommand), nameof(ConfirmCommand))]
    public partial WrittenNote? Draft { get; private set; }

    public bool HasDraft => Draft is not null;

    /// <summary>Die Noten, die dastehen.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<StaffNote> Notes { get; private set; } = [];

    /// <summary>Die Aufgabe nimmt noch Noten an; so lange zeigt die Maus eine blasse Vorschau.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; private set; } = true;

    public bool IsFlat => Accidental < 0;

    public bool IsSharp => Accidental > 0;

    /// <summary>Setzt das Vorzeichen vor die nächste Note; noch einmal gewählt, nimmt es wieder weg.</summary>
    [RelayCommand]
    private void Choose(int accidental) => Accidental = accidental == Accidental ? 0 : Math.Clamp(accidental, -1, 1);

    /// <summary>Ein Tipp auf eine Stufe (<see cref="WrittenNote.Step"/>).</summary>
    [RelayCommand]
    private void Tap(int step)
    {
        HandOver(new WrittenNote(step, Accidental));
    }

    /// <summary>Ein Tipp mit dem Finger: Nimmt die Aufgabe noch Noten an, ist es erst ein Entwurf, der noch nicht klingt.</summary>
    [RelayCommand]
    private void Touch(int step)
    {
        if (IsOpen)
        {
            Draft = new WrittenNote(step, Accidental);
        }
        else
        {
            Tap(step);
        }
    }

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => Move(1);

    private bool CanMoveUp() => Draft is { } draft && draft.Step < HighestStep;

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => Move(-1);

    private bool CanMoveDown() => Draft is { } draft && draft.Step > LowestStep;

    private void Move(int steps)
    {
        if (Draft is { } draft)
        {
            Draft = draft with { Step = draft.Step + steps };
        }
    }

    /// <summary>Der Haken: Der Entwurf ist fertig und geht an die Übung.</summary>
    [RelayCommand(CanExecute = nameof(HasDraft))]
    private void Confirm()
    {
        if (Draft is { } draft)
        {
            HandOver(draft);
        }
    }

    /// <summary>Die Note geht an die Übung; die nächste beginnt wieder ohne Vorzeichen.</summary>
    private void HandOver(WrittenNote note)
    {
        Draft = null;
        Accidental = 0;
        tapped(note);
    }

    partial void OnClefChanged(Clef value)
    {
        if (Draft is { } draft)
        {
            Draft = Fit(draft);
        }

        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }

    partial void OnAccidentalChanged(int value)
    {
        if (Draft is { } draft)
        {
            Draft = draft with { Alter = value };
        }
    }

    /// <summary>Eine neue Aufgabe: leer und ohne Vorzeichen.</summary>
    public void Clear()
    {
        Draft = null;
        Notes = [];
        IsOpen = true;
        Accidental = 0;
    }

    public void Show(IReadOnlyList<StaffNote> notes, bool open)
    {
        Notes = notes;
        IsOpen = open;
        if (!open)
        {
            Draft = null; // inzwischen anders beantwortet, z. B. über MIDI
        }
    }

    /// <summary>Dieselbe Note, wenn nötig um Oktaven versetzt, damit sie ins Notensystem passt.</summary>
    public WrittenNote Fit(WrittenNote note)
    {
        var step = note.Step;
        while (step < LowestStep)
        {
            step += 7;
        }

        while (step > HighestStep)
        {
            step -= 7;
        }

        return note with { Step = step };
    }

    /// <summary>Der Ton auf der Stufe mit seinem Stammton, die <paramref name="step"/> am nächsten liegt.</summary>
    public static WrittenNote Near(int step, SpelledNote note)
    {
        var offset = (((note.Letter - step) % 7) + 7) % 7;
        return new WrittenNote(offset > 3 ? step + offset - 7 : step + offset, note.Alter);
    }
}
