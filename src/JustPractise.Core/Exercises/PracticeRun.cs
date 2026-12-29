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

    /// <summary>Was von <see cref="Missed"/> ohne Antwort übersprungen wurde; das übrige war falsch.</summary>
    public IReadOnlyList<string> SkippedTasks { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => Tasks.Count == 0 && Position == 0 && RoundStart == 0 && Missed.Count == 0 && SkippedTasks.Count == 0 && Unknown is not { Count: > 0 };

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
            var skipped = Math.Min(SkippedTasks.Count, Missed.Count);
            return new PracticeTally(Math.Max(0, RoundPosition - Missed.Count), Missed.Count - skipped, skipped);
        }
    }

    [JsonIgnore]
    public string Current => Tasks[Position];

    /// <summary>Eine Aufgabe der jetzigen Runde.</summary>
    /// <param name="position">die wievielte, ab 0</param>
    public string TaskAt(int position) => Tasks[RoundStart + position];

    /// <summary>Wie eine Aufgabe der jetzigen Runde ausgegangen ist; ab der, die dran ist, offen.</summary>
    /// <param name="position">die wievielte, ab 0</param>
    public TaskOutcome OutcomeAt(int position)
    {
        if (position >= RoundPosition)
        {
            return TaskOutcome.Open;
        }

        var task = TaskAt(position);
        return SkippedTasks.Contains(task) ? TaskOutcome.Skipped
            : Missed.Contains(task) ? TaskOutcome.Wrong
            : TaskOutcome.Right;
    }

    /// <summary>
    /// Eine übersprungene Aufgabe dieser Runde ist nachträglich beantwortet. Gelöst kommt sie nicht noch einmal dran.
    /// Bei allen anderen ändert sich nichts.
    /// </summary>
    /// <param name="position">die wievielte, ab 0</param>
    public PracticeRun AnswerSkipped(int position, bool solved)
    {
        if (OutcomeAt(position) != TaskOutcome.Skipped)
        {
            return this;
        }

        var task = TaskAt(position);
        return this with
        {
            SkippedTasks = [.. SkippedTasks.Where(other => other != task)],
            Missed = solved ? [.. Missed.Where(other => other != task)] : Missed,
        };
    }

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
            return IsLast ? None : this with { Position = Position + 1, Missed = missed, SkippedTasks = skipped && !solved ? [.. SkippedTasks, Current] : SkippedTasks };
        }

        var again = missed.ToArray();
        random.Shuffle(again);
        if (again.Length > 1 && again[0] == Current)
        {
            (again[0], again[^1]) = (again[^1], again[0]); // nicht dieselbe gleich noch einmal
        }

        return this with { Tasks = [.. Tasks, .. again], Position = Tasks.Count, RoundStart = Tasks.Count, Missed = [], SkippedTasks = [] };
    }

    /// <summary>
    /// Er lässt sich fortsetzen: Mindestens eine Aufgabe ist schon erledigt, sonst wäre es dasselbe wie neu anzufangen.
    /// </summary>
    [JsonIgnore]
    public bool CanResume => IsOpen && Position > 0;

    /// <summary>Er fragt genau diese Aufgaben, egal in welcher Reihenfolge.</summary>
    public bool HasTasks(IReadOnlyCollection<string> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        return Tasks.ToHashSet().SetEquals(tasks);
    }
}
