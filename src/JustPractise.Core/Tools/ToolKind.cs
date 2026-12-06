namespace JustPractise.Core.Tools;

/// <summary>Die Werkzeuge im Werkzeugbereich; jedes ist eine Karte über dem Übungsbereich.</summary>
public enum ToolKind
{
    Tuner,
    Metronome,
    Timer,

    /// <summary>Die Tonart der Woche; steht in der Grundanordnung vorn.</summary>
    KeyOfTheWeek,
}
