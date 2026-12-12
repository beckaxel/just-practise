namespace JustPractise.Core.Exercises;

/// <summary>
/// Macht aus den Messungen des Mikrofons gespielte Töne: Ein Ton zählt erst, wenn er mehrmals hintereinander derselbe
/// ist, damit Anblasen und Zungenstoß keinen falschen Ton melden. Danach zählt er nicht noch einmal, solange er klingt;
/// erst nach einer Pause oder einem anderen Ton wieder.
/// </summary>
public sealed class StableNote(int required = StableNote.DefaultRequired)
{
    /// <summary>Drei Messungen im 40-ms-Takt des Stimmgeräts: gut 100 ms.</summary>
    public const int DefaultRequired = 3;

    private int? _current;
    private int _count;
    private int? _blocked;

    /// <summary>Eine Messung: der nächstgelegene Halbton oder <c>null</c> ohne Ton. Gibt den Ton zurück, sobald er zählt.</summary>
    public int? Feed(int? midi)
    {
        if (midi != _current)
        {
            _current = midi;
            _count = 0;
            if (midi != _blocked)
            {
                _blocked = null;
            }
        }

        if (midi is not { } note || note == _blocked)
        {
            return null;
        }

        _count++;
        if (_count < required)
        {
            return null;
        }

        _blocked = note;
        return note;
    }

    /// <summary>Für eine neue Aufgabe: Was gerade klingt, zählt erst nach einer Pause oder einem anderen Ton.</summary>
    public void Restart()
    {
        _blocked = _current;
        _count = 0;
    }
}
