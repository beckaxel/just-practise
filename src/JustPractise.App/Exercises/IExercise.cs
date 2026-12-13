namespace JustPractise.App.Exercises;

/// <summary>Eine Übung im Übungsbereich. Was eine Übung nicht hat (z. B. Töne zum Anhören), lässt sie weg.</summary>
public interface IExercise
{
    ExerciseKind Kind { get; }

    /// <summary>Die Einstellungen der Übung stehen anstelle der Aufgabe.</summary>
    bool IsSettingsOpen { get; set; }

    /// <summary>Hört die Übung zu, über Mikrofon und MIDI?</summary>
    bool Listens => false;

    /// <summary>Die Übung ist zu sehen; sonst spielt sie nichts von selbst.</summary>
    bool IsShown
    {
        get => false;
        set { }
    }

    /// <summary>Die nächste Aufgabe (Taste N).</summary>
    void StartNext();

    /// <summary>Die Stimmung des Stimmgeräts hat sich geändert: Die Übung schreibt und hört darin.</summary>
    void OnTranspositionChanged();

    /// <summary>Spielt den Grundton der Aufgabe (Taste R).</summary>
    void PlayRoot()
    {
    }

    /// <summary>Spielt, was gesucht ist: den Zielton oder den Akkord (Umschalt+R).</summary>
    void PlayTarget()
    {
    }

    /// <summary>Zeigt die Lösung (Umschalt+N).</summary>
    void ShowSolution()
    {
    }

    /// <summary>Wertet aus, was gespielt wurde, etwa 30-mal pro Sekunde.</summary>
    void Tick()
    {
    }
}
