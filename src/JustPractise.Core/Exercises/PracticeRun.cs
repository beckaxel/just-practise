using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Exercises;

/// <summary>
/// Ein Durchlauf einer Übung: alle Aufgaben in gemischter Reihenfolge, jede einmal, und die wievielte gerade dran ist.
/// Er steht in <c>settings.json</c>, damit man einen unterbrochenen später fortsetzen kann. Was der Name einer Aufgabe
/// bedeutet, weiß nur die Übung.
/// </summary>
public sealed record PracticeRun : IDataSection
{
    /// <summary>Kein Durchlauf.</summary>
    public static PracticeRun None { get; } = new();

    public IReadOnlyList<string> Tasks { get; init; } = [];

    /// <summary>Die Aufgabe, die gerade dran ist, ab 0.</summary>
    public int Position { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => Tasks.Count == 0 && Position == 0 && Unknown is not { Count: > 0 };

    /// <summary>Es gibt eine Aufgabe, die dran ist.</summary>
    [JsonIgnore]
    public bool IsOpen => Position >= 0 && Position < Tasks.Count;

    [JsonIgnore]
    public bool IsLast => Position == Tasks.Count - 1;

    [JsonIgnore]
    public string Current => Tasks[Position];

    /// <summary>Ein neuer Durchlauf mit allen Aufgaben in zufälliger Reihenfolge.</summary>
    public static PracticeRun Shuffle(IEnumerable<string> tasks, Random random)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(random);
        var shuffled = tasks.Distinct().ToArray();
        random.Shuffle(shuffled);
        return new PracticeRun { Tasks = shuffled };
    }

    /// <summary>Die nächste Aufgabe; nach der letzten <see cref="None"/>.</summary>
    public PracticeRun Next() => IsLast || !IsOpen ? None : this with { Position = Position + 1 };

    /// <summary>
    /// Lässt er sich mit diesen Aufgaben fortsetzen? Nur, wenn es dieselben sind und schon mindestens eine erledigt ist;
    /// sonst wäre es dasselbe wie neu anzufangen.
    /// </summary>
    public bool CanResume(IReadOnlyCollection<string> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        return IsOpen && Position > 0 && Tasks.Count == tasks.Count && Tasks.ToHashSet().SetEquals(tasks);
    }
}
