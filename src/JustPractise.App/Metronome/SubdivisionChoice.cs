namespace JustPractise.App.Metronome;

/// <summary>Eine Unterteilung in der Schnellauswahl, z. B. 3 „Triolen“.</summary>
public sealed record SubdivisionChoice(int Value, string Name, bool IsSelected);
