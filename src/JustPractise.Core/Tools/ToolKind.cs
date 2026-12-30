namespace JustPractise.Core.Tools;

/// <summary>Die Werkzeuge im Werkzeugbereich; jedes ist eine Karte über dem Übungsbereich.</summary>
public enum ToolKind
{
    Tuner,
    Metronome,
    Timer,

    /// <summary>Der Grundton-Generator; steht in der Grundanordnung vorn.</summary>
    RootGenerator,

    /// <summary>Der Quintenzirkel; nur in der neuen Oberfläche, deshalb nicht in <see cref="ToolArrangement.DefaultOrder"/>.</summary>
    CircleOfFifths,
}
