using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Exercises;

/// <summary>
/// Ein Durchlauf einer Übung: alle Aufgaben in gemischter Reihenfolge, jede einmal, und die wievielte gerade dran ist.
/// Prüft die Übung, was man spielt, kommt wie bei Karteikarten in weiteren Runden dran, was noch nicht gelöst ist.
/// Er steht in <c>settings.json</c>, damit man einen unterbrochenen später fortsetzen kann. Was der Name einer Aufgabe
/// bedeutet, weiß nur die Übung.
/// </summary>
public sealed record PracticeRun : IDataSection
{
    /// <summary>Kein Durchlauf.</summary>
    public static PracticeRun None { get; } = new();

    /// <summary>Die Aufgaben der Reihe nach; jede weitere Runde hängt an, was sie noch einmal fragt.</summary>
    public IReadOnlyList<string> Tasks { get; init; } = [];

    /// <summary>Die Aufgabe, die gerade dran ist, ab 0.</summary>
    public int Position { get; init; }

    /// <summary>Wo in <see cref="Tasks"/> die jetzige Runde beginnt; 0 in der ersten.</summary>
    public int RoundStart { get; init; }

    /// <summary>Was in dieser Runde nicht gelöst wurde und in der nächsten wieder drankommt.</summary>
    public IReadOnlyList<string> Missed { get; init; } = [];

    /// <summary>Wie viele von <see cref="Missed"/> ohne Antwort übersprungen wurden; die übrigen waren falsch.</summary>
    public int Skipped { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => Tasks.Count == 0 && Position == 0 && RoundStart == 0 && Missed.Count == 0 && Skipped == 0 && Unknown is not { Count: > 0 };

    /// <summary>Es gibt eine Aufgabe, die dran ist.</summary>
    [JsonIgnore]
    public bool IsOpen => Position >= 0 && Position < Tasks.Count && RoundStart >= 0 && RoundStart <= Position;

    [JsonIgnore]
    public bool IsLast => Position == Tasks.Count - 1;

    /// <summary>Die Runde wiederholt, was vorher nicht gelöst wurde.</summary>
    [JsonIgnore]
    public bool IsRepeat => RoundStart > 0;

    [JsonIgnore]
    public int RoundPosition => Position - RoundStart;

    [JsonIgnore]
    public int RoundCount => Tasks.Count - RoundStart;

    /// <summary>Wie viele verschiedene Aufgaben es sind.</summary>
    [JsonIgnore]
    public int TaskCount => Tasks.Distinct().Count();

    /// <summary>Wie viele davon nur einmal drankamen, am Ende also gleich beim ersten Mal gelöst waren.</summary>
    [JsonIgnore]
    public int OnceCount => Tasks.GroupBy(task => task).Count(task => task.Count() == 1);

    /// <summary>Wie die Aufgaben dieser Runde ausgegangen sind, bis vor die, die gerade dran ist.</summary>
    [JsonIgnore]
    public PracticeTally Tally
    {
        get
        {
            var skipped = Math.Clamp(Skipped, 0, Missed.Count);
            return new PracticeTally(Math.Max(0, RoundPosition - Missed.Count), Missed.Count - skipped, skipped);
        }
    }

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
    /// Die nächste Aufgabe einer Übung, die prüft. Nach der letzten der Runde kommt neu gemischt wieder, was nicht
    /// gelöst ist; ist alles gelöst, <see cref="None"/>.
    /// </summary>
    /// <param name="skipped">nicht gelöst, weil es keine Antwort gab</param>
    public PracticeRun Next(bool solved, Random random, bool skipped = false)
    {
        ArgumentNullException.ThrowIfNull(random);
        if (!IsOpen)
        {
            return None;
        }

        IReadOnlyList<string> missed = solved ? Missed : [.. Missed, Current];
        if (!IsLast || missed.Count == 0)
        {
            return IsLast ? None : this with { Position = Position + 1, Missed = missed, Skipped = Skipped + (skipped && !solved ? 1 : 0) };
        }

        var again = missed.ToArray();
        random.Shuffle(again);
        if (again.Length > 1 && again[0] == Current)
        {
            (again[0], again[^1]) = (again[^1], again[0]); // nicht dieselbe gleich noch einmal
        }

        return this with { Tasks = [.. Tasks, .. again], Position = Tasks.Count, RoundStart = Tasks.Count, Missed = [], Skipped = 0 };
    }

    /// <summary>
    /// Lässt er sich mit diesen Aufgaben fortsetzen? Nur, wenn es dieselben sind und schon mindestens eine erledigt ist;
    /// sonst wäre es dasselbe wie neu anzufangen.
    /// </summary>
    public bool CanResume(IReadOnlyCollection<string> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        return IsOpen && Position > 0 && Tasks.ToHashSet().SetEquals(tasks);
    }
}
