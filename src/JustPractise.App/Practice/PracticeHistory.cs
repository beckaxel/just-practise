using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Aufgaben der jetzigen Runde mit ihren Antworten: für jede Übung gleich. Die letzte ist die, die dran ist; zu
/// sehen ist sie oder eine frühere, zu der man zurückgegangen ist.
/// </summary>
/// <typeparam name="T">eine Aufgabe mit ihrer Antwort; was dazugehört, weiß nur die Übung</typeparam>
public sealed class PracticeHistory<T>
    where T : class
{
    private readonly List<T> _entries = [];
    private int _roundStart;

    /// <summary>Was zu sehen ist; <c>null</c> vor der ersten Aufgabe.</summary>
    public T? Shown => _entries.Count > 0 ? _entries[Position] : null;

    /// <summary>Die Aufgabe, die dran ist.</summary>
    public T? Current => _entries.Count > 0 ? _entries[^1] : null;

    /// <summary>Die wievielte der Runde zu sehen ist, ab 0.</summary>
    public int Position { get; private set; }

    public bool IsLookingBack => Position < _entries.Count - 1;

    public void Clear()
    {
        _entries.Clear();
        Position = 0;
    }

    /// <summary>
    /// Zeigt die Aufgabe, die im Durchlauf dran ist. Ging es nur eine weiter, bleiben die früheren, wie sie waren;
    /// sonst (neue Runde, nach einer Unterbrechung) entstehen sie neu aus dem, was der Durchlauf noch weiß.
    /// </summary>
    /// <param name="create">eine Aufgabe nach ihrem Namen, und wie sie ausging; <c>null</c>, wenn es sie nicht gibt</param>
    /// <returns><c>false</c>, wenn es eine Aufgabe nicht gibt; dann ist nichts geändert</returns>
    public bool Follow(PracticeRun run, Func<string, TaskOutcome, T?> create)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(create);
        var goesOn = _entries.Count > 0 && _entries.Count == run.RoundPosition && _roundStart == run.RoundStart;
        var added = new List<T>();
        for (var position = goesOn ? run.RoundPosition : 0; position <= run.RoundPosition; position++)
        {
            if (create(run.TaskAt(position), run.OutcomeAt(position)) is not { } entry)
            {
                return false;
            }

            added.Add(entry);
        }

        if (!goesOn)
        {
            _entries.Clear();
        }

        _entries.AddRange(added);
        _roundStart = run.RoundStart;
        Position = _entries.Count - 1;
        return true;
    }

    /// <summary>Zeigt eine andere Aufgabe; <c>false</c>, wenn es dort keine gibt oder sie schon zu sehen ist.</summary>
    public bool Look(int position)
    {
        if (position < 0 || position >= _entries.Count || position == Position)
        {
            return false;
        }

        Position = position;
        return true;
    }

    /// <summary>Ersetzt die Aufgabe, die zu sehen ist, z. B. durch dieselbe mit Antwort.</summary>
    public void Replace(T entry) => _entries[Position] = entry;

    /// <summary>Ändert alle, z. B. wenn ein Grundton jetzt anders heißt.</summary>
    public void Change(Func<T, T> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        for (var i = 0; i < _entries.Count; i++)
        {
            _entries[i] = change(_entries[i]);
        }
    }
}
