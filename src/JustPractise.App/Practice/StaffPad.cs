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

    /// <summary>Noch nicht gesetzt: wohin die Note käme.</summary>
    Preview,
}

/// <summary>Eine Note im Notensystem; Noten derselben Spalte stehen übereinander wie ein Akkord.</summary>
/// <param name="Column">0 für die gesetzten Noten, 1 für die richtige daneben</param>
public readonly record struct StaffNote(WrittenNote Note, NoteMark Mark, int Column = 0);

/// <summary>
/// Ein leeres Notensystem zum Eintragen, darunter eine Note mit ♭, eine ohne Vorzeichen und eine mit ♯. Mit Maus oder
/// Stift wählt man eine davon und klickt auf die Stufe, mit dem Finger zieht man sie dorthin
/// (<see cref="DropCommand"/>). Beides gibt die Note an die Übung. Was dasteht, bestimmt die Übung (<see cref="Show"/>).
/// </summary>
public sealed partial class StaffPad(Action<WrittenNote> tapped) : ObservableObject
{
    /// <summary>Das Vorzeichen nur der nächsten Note: −1 = ♭, 0 = keines, +1 = ♯.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFlat), nameof(IsNatural), nameof(IsSharp))]
    public partial int Accidental { get; set; }

    [ObservableProperty]
    public partial Clef Clef { get; set; }

    /// <summary>Die mittlere Linie; Noten ohne eigene Oktave stehen um sie herum.</summary>
    public int MiddleStep => Clefs.MiddleStep(Clef);

    public int LowestStep => MiddleStep - StaffInput.Reach;

    public int HighestStep => MiddleStep + StaffInput.Reach;

    /// <summary>Die Noten, die dastehen.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<StaffNote> Notes { get; private set; } = [];

    /// <summary>Die Aufgabe nimmt noch Noten an; so lange zeigt eine Vorschau, wohin die nächste kommt.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; private set; } = true;

    public bool IsFlat => Accidental < 0;

    public bool IsNatural => Accidental == 0;

    public bool IsSharp => Accidental > 0;

    /// <summary>Wählt, mit welchem Vorzeichen die nächste Note gesetzt wird.</summary>
    [RelayCommand]
    private void Choose(int accidental) => Accidental = Math.Clamp(accidental, -1, 1);

    /// <summary>Ein Tipp auf eine Stufe (<see cref="WrittenNote.Step"/>).</summary>
    [RelayCommand]
    private void Tap(int step) => Drop(new WrittenNote(step, Accidental));

    /// <summary>Eine ins Notensystem gezogene Note geht an die Übung; die nächste beginnt wieder ohne Vorzeichen.</summary>
    [RelayCommand]
    private void Drop(WrittenNote note)
    {
        Accidental = 0;
        tapped(note);
    }

    /// <summary>Eine neue Aufgabe: leer und ohne Vorzeichen.</summary>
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
