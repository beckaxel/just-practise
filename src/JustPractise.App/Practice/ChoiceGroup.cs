using JustPractise.App.Exercises;

namespace JustPractise.App.Practice;

/// <summary>Eine Gruppe zum An- und Abwählen mit Überschrift, z. B. die Kirchentonleitern.</summary>
/// <param name="Name">der Schlüssel der Überschrift</param>
public sealed record ChoiceGroup(string Name, Foldout Header, IReadOnlyList<Choice> Choices)
{
    /// <summary>Schreibt in die Überschrift, was darin gewählt ist.</summary>
    public void ShowSelection() =>
        Header.Selection = string.Join(", ", Choices.Where(choice => choice.IsSelected).Select(choice => choice.Label));
}
