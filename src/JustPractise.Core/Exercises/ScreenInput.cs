using System.Text.Json;

namespace JustPractise.Core.Exercises;

/// <summary>Womit man in der neuen Oberfläche antwortet; MIDI hört unabhängig davon mit.</summary>
public enum ScreenInput
{
    /// <summary>Noch nichts gewählt.</summary>
    None,

    /// <summary>Die Klaviertastatur: zählt wie gespielt, nur die Tonhöhe.</summary>
    Keyboard,

    /// <summary>Knöpfe mit Tonnamen: Die Schreibweise zählt.</summary>
    NoteNames,

    /// <summary>Ein leeres Notensystem: Die Schreibweise zählt, die Oktave nicht.</summary>
    Staff,

    /// <summary>Das Mikrofon: zählt die Tonhöhe; auf dem Bildschirm steht nichts zum Antippen.</summary>
    Microphone,
}

/// <summary>
/// Wie die Übungen <see cref="ScreenInput"/> speichern: die Klaviertastatur wie bisher als <c>keyboard: true</c>, Tonnamen,
/// Notensystem und Mikrofon als <c>entry</c>.
/// </summary>
public static class ScreenInputs
{
    /// <summary>Was gilt; ein unbekannter Eintrag (z. B. aus einer neueren Version) zählt als nichts.</summary>
    public static ScreenInput Read(string? entry, bool? keyboard) =>
        entry is null ? (keyboard ?? false ? ScreenInput.Keyboard : ScreenInput.None)
        : Enum.TryParse<ScreenInput>(entry, ignoreCase: true, out var input) && input is ScreenInput.NoteNames or ScreenInput.Staff or ScreenInput.Microphone ? input
        : ScreenInput.None;

    /// <summary>So steht <paramref name="input"/> in der Datei; nichts davon heißt: nichts.</summary>
    public static (bool? Keyboard, string? Entry) Write(ScreenInput input) => (
        input == ScreenInput.Keyboard ? true : null,
        input is ScreenInput.NoteNames or ScreenInput.Staff or ScreenInput.Microphone ? JsonNamingPolicy.CamelCase.ConvertName(input.ToString()) : null);
}
