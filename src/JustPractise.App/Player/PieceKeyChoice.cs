using JustPractise.Core.Analysis;

namespace JustPractise.App.Player;

/// <summary>Eine Tonart, die auch stimmen könnte, als Vorschlag beim Korrigieren.</summary>
public sealed record PieceKeyChoice(PieceKey Key, string Label);
