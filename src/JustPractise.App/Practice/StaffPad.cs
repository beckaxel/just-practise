using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Ein leeres Notensystem zum Eintragen: Ein Tipp auf eine Stufe setzt dort eine Note mit dem gewählten Vorzeichen und
/// gibt sie an die Übung. Nach der Antwort steht sie da, bei einer falschen daneben die richtige.
/// </summary>
public sealed partial class StaffPad(Action<WrittenNote> tapped) : ObservableObject
{
    /// <summary>Das Vorzeichen der nächsten Note: −1 = ♭, 0 = ♮, +1 = ♯.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFlat), nameof(IsNatural), nameof(IsSharp))]
    public partial int Accidental { get; set; }

    /// <summary>Die gesetzte Note, solange die Aufgabe läuft; sonst <c>null</c>.</summary>
    [ObservableProperty]
    public partial WrittenNote? Placed { get; private set; }

    /// <summary>Nach einer falschen Antwort die richtige Note neben der gesetzten; sonst <c>null</c>.</summary>
    [ObservableProperty]
    public partial WrittenNote? Solution { get; private set; }

    /// <summary>Die gesetzte Note war richtig.</summary>
    [ObservableProperty]
    public partial bool IsCorrect { get; private set; }

    /// <summary>Die gesetzte Note war falsch.</summary>
    [ObservableProperty]
    public partial bool IsWrong { get; private set; }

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
        Placed = null;
        Solution = null;
        IsCorrect = false;
        IsWrong = false;
        Accidental = 0;
    }

    /// <summary>
    /// Zeigt die gesetzte Note: nach einer Antwort grün oder bernsteinfarben und bei einer falschen daneben den Zielton
    /// in ihrer Nähe, so geschrieben, wie er heißt; ohne Antwort (<paramref name="correct"/> ist <c>null</c>, z. B. beim
    /// Grundton) in der Farbe der Linien.
    /// </summary>
    public void Show(WrittenNote placed, bool? correct, SpelledNote target)
    {
        Placed = placed;
        IsCorrect = correct == true;
        IsWrong = correct == false;
        Solution = IsWrong ? Near(placed.Step, target) : null;
    }

    /// <summary>Der Zielton auf der Stufe mit seinem Stammton, die der gesetzten Note am nächsten liegt.</summary>
    private static WrittenNote Near(int step, SpelledNote target)
    {
        var offset = (((target.Letter - step) % 7) + 7) % 7;
        return new WrittenNote(offset > 3 ? step + offset - 7 : step + offset, target.Alter);
    }
}
