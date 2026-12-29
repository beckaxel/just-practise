using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>Wo man in einer Runde steht, für <see cref="PracticeProgressBar"/>.</summary>
/// <param name="Outcomes">wie jede Aufgabe der Runde ausgegangen ist</param>
/// <param name="Shown">die Aufgabe, die zu sehen ist, ab 0</param>
/// <param name="Active">die Aufgabe, die dran ist; die danach kommen erst noch</param>
public sealed record PracticeProgress(IReadOnlyList<TaskOutcome> Outcomes, int Shown, int Active);
