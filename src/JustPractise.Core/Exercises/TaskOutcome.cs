namespace JustPractise.Core.Exercises;

/// <summary>Wie eine Aufgabe einer Runde ausgegangen ist.</summary>
public enum TaskOutcome
{
    /// <summary>Sie ist noch nicht beantwortet, oder sie kommt erst noch.</summary>
    Open,
    Right,
    Wrong,

    /// <summary>Man ist ohne Antwort weitergegangen; bis zum Ende der Runde lässt sie sich noch beantworten.</summary>
    Skipped,
}
