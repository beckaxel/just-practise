using System.ComponentModel;
using JustPractise.App.Exercises;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>Die Seite vor einer Übung: womit sie arbeiten soll. Jede Änderung ist gleich gespeichert.</summary>
public interface IPracticeSetup : INotifyPropertyChanged
{
    /// <summary>Alles Nötige ist gewählt; erst dann geht es los.</summary>
    bool IsComplete { get; }

    /// <summary>Was noch fehlt, in einem Satz; leer, wenn nichts fehlt.</summary>
    string MissingText { get; }

    /// <summary>Was eingestellt ist, kurz, z. B. „D · Dorisch · in Terzen“.</summary>
    string Summary { get; }

    /// <summary>Wie viele Aufgaben ein Durchlauf mit dieser Wahl hat.</summary>
    int TaskCount { get; }

    /// <summary>Ein kurzes Notenbeispiel zu dieser Wahl; es steht neben „Los“. <c>null</c>, wenn die Übung keines hat.</summary>
    ScaleScore? Example { get; }

    /// <summary>Statt Noten eine Beispielaufgabe mit ihrer Lösung, z. B. „♭7 von C ist B“; sonst leer.</summary>
    string ExampleText { get; }

    /// <summary>Auf wie viele Schritte sich die Einstellungen verteilen; „Los“ steht erst beim letzten.</summary>
    int StepCount => 1;

    /// <summary>Der Schritt, der zu sehen ist, ab 0.</summary>
    int StepIndex
    {
        get => 0;
        set { }
    }

    /// <summary>Was der jetzige Schritt braucht, ist gewählt; erst dann geht es zum nächsten.</summary>
    bool IsStepComplete => IsComplete;

    /// <summary>Etwas an den Einstellungen ist anders; alles oben ist schon aktuell.</summary>
    event EventHandler? Changed;

    /// <summary>Liest die gespeicherten Einstellungen neu, z. B. nach einem Wechsel des Instruments.</summary>
    void Load();
}

/// <summary>
/// Eine Übung im Modus „Üben“. Den Rahmen (Einstellungen, „Los“, „weiter“) stellt <see cref="PracticeViewModel"/>; die
/// Übung bringt nur ihre Einstellungen und ihren Inhalt mit. Weiter, zurück, überspringen und Wiedervorlage gehen so bei
/// allen gleich, die prüfen; die Antworten zum Nachsehen merkt sich <see cref="PracticeHistory{T}"/>.
/// </summary>
public interface IPracticeExercise
{
    ExerciseKind Kind { get; }

    IPracticeSetup Setup { get; }

    /// <summary>Der Durchlauf, der läuft oder unterbrochen ist; gemerkt, auch übers Schließen der App.</summary>
    PracticeRun Run { get; }

    /// <summary>Der unterbrochene Durchlauf passt noch zu dem, was eingestellt ist.</summary>
    bool CanResume { get; }

    /// <summary>Mischt die Aufgaben neu und zeigt die erste.</summary>
    void Begin();

    /// <summary>Zeigt die Aufgabe, bei der der Durchlauf unterbrochen wurde.</summary>
    void GoOn();

    /// <summary>
    /// Die Übung hört zu und prüft, was man spielt. Was nicht gelöst ist, kommt dann wie bei Karteikarten so lange
    /// wieder, bis alles gelöst ist.
    /// </summary>
    bool IsChecked => false;

    /// <summary>Als Eingabe ist das Mikrofon gewählt: Es ist offen, solange die Übung läuft.</summary>
    bool UsesMicrophone => false;

    /// <summary>Die jetzige Aufgabe ist erledigt; ohne Kontrolle immer.</summary>
    bool IsSolved => true;

    /// <summary>Die Antwort steht fest; nach kurzer Zeit geht es von selbst weiter.</summary>
    bool IsAnswered => false;

    /// <summary>Auf die jetzige Aufgabe gab es noch gar keine Antwort; Weitergehen überspringt sie.</summary>
    bool IsSkipped => false;

    /// <summary>Gerade klingt noch etwas; so lange geht es nicht von selbst weiter.</summary>
    bool IsSounding => false;

    /// <summary>Vor der gezeigten Aufgabe gibt es eine beantwortete zum Nachsehen.</summary>
    bool CanLookBack => false;

    /// <summary>Zu sehen ist eine frühere Aufgabe mit ihrer Antwort, nicht die, die dran ist.</summary>
    bool IsLookingBack => false;

    /// <summary>Zeigt die vorige beantwortete Aufgabe.</summary>
    void LookBack()
    {
    }

    /// <summary>Beim Nachsehen eine Aufgabe vor, zuletzt wieder zu der, die dran ist.</summary>
    void LookForward()
    {
    }

    /// <summary>Der Übende hat geantwortet, richtig oder falsch.</summary>
    event EventHandler? Answered
    {
        add { }
        remove { }
    }

    /// <summary>Wertet aus, was gespielt wurde, etwa 30-mal pro Sekunde.</summary>
    void Tick()
    {
    }

    /// <summary>Die Übung ist nicht mehr zu sehen oder unterbrochen: Es soll nichts mehr von selbst klingen.</summary>
    void Pause()
    {
    }

    /// <summary>Spielt den Grundton der Aufgabe (Taste R).</summary>
    void PlayRoot()
    {
    }

    /// <summary>Spielt, was gesucht ist (Umschalt+R).</summary>
    void PlayTarget()
    {
    }

    /// <summary>Die nächste Aufgabe; <c>false</c> nach der letzten, dann ist der Durchlauf zu Ende.</summary>
    bool MoveNext();

    /// <summary>Die Stimmung hat sich geändert.</summary>
    void OnTranspositionChanged();
}
