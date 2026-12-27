namespace JustPractise.App.Practice;

/// <summary>
/// Die Aufgaben eines Durchlaufs mit ihren Antworten, zum Nachsehen: für jede Übung gleich. Die letzte ist die, die dran
/// ist; zu sehen ist sie oder beim Nachsehen eine frühere.
/// </summary>
/// <typeparam name="T">eine Aufgabe mit ihrer Antwort; was dazugehört, weiß nur die Übung</typeparam>
public sealed class PracticeHistory<T>
    where T : class
{
    private readonly List<T> _entries = [];
    private int _shown;

    /// <summary>Was zu sehen ist; <c>null</c> vor der ersten Aufgabe.</summary>
    public T? Shown => _entries.Count > 0 ? _entries[_shown] : null;

    /// <summary>Die Aufgabe, die dran ist.</summary>
    public T? Current => _entries.Count > 0 ? _entries[^1] : null;

    public bool CanLookBack => _shown > 0;

    public bool IsLookingBack => _shown < _entries.Count - 1;

    public void Clear()
    {
        _entries.Clear();
        _shown = 0;
    }

    /// <summary>Die nächste Aufgabe ist dran und zu sehen.</summary>
    /// <param name="keepsLast">Die bisherige ist beantwortet; sonst gibt es bei ihr nichts nachzusehen.</param>
    public void Add(T entry, bool keepsLast)
    {
        if (!keepsLast && _entries.Count > 0)
        {
            _entries.RemoveAt(_entries.Count - 1);
        }

        _entries.Add(entry);
        _shown = _entries.Count - 1;
    }

    /// <summary>Eine Aufgabe zurück (−1) oder vor (+1); <c>false</c>, wenn es dort keine gibt.</summary>
    public bool Look(int direction)
    {
        var index = _shown + direction;
        if (index < 0 || index >= _entries.Count)
        {
            return false;
        }

        _shown = index;
        return true;
    }

    /// <summary>Ersetzt die Aufgabe, die dran ist, z. B. durch dieselbe mit Antwort.</summary>
    public void Replace(T entry) => _entries[^1] = entry;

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
