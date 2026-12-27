namespace JustPractise.Core.Exercises;

/// <summary>Wie die Aufgaben einer Runde ausgegangen sind.</summary>
public readonly record struct PracticeTally(int Right, int Wrong, int Skipped)
{
    /// <summary>So viele kommen in der nächsten Runde noch einmal dran.</summary>
    public int Again => Wrong + Skipped;
}
