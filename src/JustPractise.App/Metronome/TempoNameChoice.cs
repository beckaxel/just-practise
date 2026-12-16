namespace JustPractise.App.Metronome;

/// <summary>Eine italienische Tempobezeichnung in der Schnellauswahl mit ihrem mittleren Tempo.</summary>
public sealed record TempoNameChoice(string Name, int Bpm, bool IsSelected);
