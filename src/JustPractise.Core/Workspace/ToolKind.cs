namespace JustPractise.Core.Workspace;

/// <summary>Die Werkzeuge, die als Kachel im Arbeitsbereich stehen können. Jedes gibt es höchstens einmal.</summary>
public enum ToolKind
{
    /// <summary>Der Player für Playalongs; er ist immer an.</summary>
    Player,
    Metronome,
    Tuner,
    Timer,
}
