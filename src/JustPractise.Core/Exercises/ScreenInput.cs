namespace JustPractise.Core.Exercises;

/// <summary>Was unter der Aufgabe zum Antippen steht; Mikrofon und MIDI hören unabhängig davon mit.</summary>
public enum ScreenInput
{
    None,

    /// <summary>Die Klaviertastatur: zählt wie gespielt, nur die Tonhöhe.</summary>
    Keyboard,

    /// <summary>Knöpfe mit Tonnamen: Die Schreibweise zählt.</summary>
    NoteNames,

    /// <summary>Ein leeres Notensystem: Die Schreibweise zählt, die Oktave nicht.</summary>
    Staff,
}
