using System.Text.Json;

namespace JustPractise.Core.Exercises;

/// <summary>Was eine Übung vorspielt, auf Knopfdruck oder zu Beginn jeder Aufgabe von selbst.</summary>
public enum TaskSound
{
    Root,

    /// <summary>Nur der gesuchte Ton; das gibt es nur bei den Intervallen.</summary>
    Target,

    /// <summary>Erst der Grundton, dann der Zielton oder die übrigen Akkordtöne.</summary>
    InSequence,

    /// <summary>Alle Töne gleichzeitig.</summary>
    Together,
}

/// <summary>Wie die Übungen <see cref="TaskSound"/> speichern.</summary>
public static class TaskSounds
{
    /// <summary>
    /// Was gilt; ohne Angabe die Töne nacheinander. Nur wer bisher schon den Grundton von selbst spielen ließ
    /// (<paramref name="playRoot"/>), behält ihn. Ein unbekannter Eintrag (z. B. aus einer neueren Version) zählt wie keiner.
    /// </summary>
    public static TaskSound Read(string? play, bool? playRoot) =>
        Enum.TryParse<TaskSound>(play, ignoreCase: true, out var sound) && Enum.IsDefined(sound) ? sound
        : playRoot == true ? TaskSound.Root
        : TaskSound.InSequence;

    public static string Write(TaskSound sound) => JsonNamingPolicy.CamelCase.ConvertName(sound.ToString());
}
