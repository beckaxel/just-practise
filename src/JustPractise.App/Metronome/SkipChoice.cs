namespace JustPractise.App.Metronome;

/// <summary>Wie viele Schläge ausfallen, in der Schnellauswahl, z. B. 20 %.</summary>
public sealed record SkipChoice(int Percent, string Label, bool IsSelected);
