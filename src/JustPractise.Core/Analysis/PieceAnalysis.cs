namespace JustPractise.Core.Analysis;

/// <summary>Was die App aus einer Aufnahme erkannt hat.</summary>
/// <param name="Key">die wahrscheinlichste Tonart; <c>null</c>, wenn nichts zu hören ist</param>
/// <param name="SecondKey">die zweite Möglichkeit; in gut neun von zehn Stücken ist eine der beiden richtig</param>
/// <param name="Bpm">das Tempo; <c>null</c> ohne deutlichen Puls</param>
/// <param name="Cents">wie weit die Aufnahme neben A = 440 Hz liegt, −50 bis +50</param>
public sealed record PieceAnalysis(PieceKey? Key, PieceKey? SecondKey, int? Bpm, int Cents);
