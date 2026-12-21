using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>Wie eine Note im Notensystem aussieht: in der Farbe der Linien, richtig (grün) oder falsch (bernsteinfarben).</summary>
public enum NoteMark
{
    Plain,
    Correct,
    Wrong,
}

/// <summary>Eine Note im Notensystem; Noten derselben Spalte stehen übereinander wie ein Akkord.</summary>
/// <param name="Column">0 für die gesetzten Noten, 1 für die richtige daneben</param>
public readonly record struct StaffNote(WrittenNote Note, NoteMark Mark, int Column = 0);

/// <summary>
/// Ein leeres Notensystem zum Eintragen: Ein Tipp auf eine Stufe gibt eine Note mit dem gewählten Vorzeichen an die
/// Übung. Was dasteht, bestimmt die Übung (<see cref="Show"/>).
/// </summary>
public sealed partial class StaffPad(Action<WrittenNote> tapped) : ObservableObject
{
    /// <summary>Das Vorzeichen der nächsten Note: −1 = ♭, 0 = ♮, +1 = ♯.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFlat), nameof(IsNatural), nameof(IsSharp))]
    public partial int Accidental { get; set; }

    /// <summary>Die Noten, die dastehen.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<StaffNote> Notes { get; private set; } = [];

    /// <summary>Die Aufgabe nimmt noch Noten an; so lange zeigt die Maus eine blasse Vorschau.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; private set; } = true;

    public bool IsFlat => Accidental < 0;

    public bool IsNatural => Accidental == 0;

    public bool IsSharp => Accidental > 0;

    /// <summary>Wählt das Vorzeichen der nächsten Note.</summary>
    [RelayCommand]
    private void Choose(int accidental) => Accidental = Math.Clamp(accidental, -1, 1);

    /// <summary>Ein Tipp auf eine Stufe (<see cref="WrittenNote.Step"/>).</summary>
    [RelayCommand]
    private void Tap(int step) => tapped(new WrittenNote(step, Accidental));

    /// <summary>Eine neue Aufgabe: leer, und das Vorzeichen wieder ♮.</summary>
    public void Clear()
    {
        Notes = [];
        IsOpen = true;
        Accidental = 0;
    }

    public void Show(IReadOnlyList<StaffNote> notes, bool open)
    {
        Notes = notes;
        IsOpen = open;
    }

    /// <summary>Der Ton auf der Stufe mit seinem Stammton, die <paramref name="step"/> am nächsten liegt.</summary>
    public static WrittenNote Near(int step, SpelledNote note)
    {
        var offset = (((note.Letter - step) % 7) + 7) % 7;
        return new WrittenNote(offset > 3 ? step + offset - 7 : step + offset, note.Alter);
    }
}
