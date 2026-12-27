using System.Text.Json;

namespace JustPractise.Core.Exercises;

/// <summary>Was die Intervallübung vorspielt, auf Knopfdruck oder zu Beginn jeder Aufgabe von selbst.</summary>
public enum IntervalSound
{
    Root,

    Target,

    /// <summary>Erst der Grundton, dann der Zielton.</summary>
    InSequence,

    /// <summary>Grundton und Zielton gleichzeitig.</summary>
    Together,
}

/// <summary>Wie die Intervallübung <see cref="IntervalSound"/> speichert.</summary>
public static class IntervalSounds
{
    /// <summary>
    /// Was gilt; ohne Angabe beide Töne nacheinander. Nur wer bisher schon den Grundton von selbst spielen ließ
    /// (<paramref name="playRoot"/>), behält ihn. Ein unbekannter Eintrag (z. B. aus einer neueren Version) zählt wie keiner.
    /// </summary>
    public static IntervalSound Read(string? play, bool? playRoot) =>
        Enum.TryParse<IntervalSound>(play, ignoreCase: true, out var sound) && Enum.IsDefined(sound) ? sound
        : playRoot == true ? IntervalSound.Root
        : IntervalSound.InSequence;

    public static string Write(IntervalSound sound) => JsonNamingPolicy.CamelCase.ConvertName(sound.ToString());
}
