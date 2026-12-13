using JustPractise.Core.Exercises;

namespace JustPractise.App.Exercises;

/// <summary>
/// Die gespeicherten Einstellungen einer Übung mit gestellten Aufgaben, so wie <see cref="TaskOptions"/> sie braucht.
/// Jede Änderung sagt, ob sie etwas geändert hat.
/// </summary>
/// <remarks>Nicht generisch, weil Avalonia in <c>x:DataType</c> keine generischen Typen auflöst.</remarks>
public interface ITaskStore
{
    RootSelection Roots { get; }

    /// <summary>Was gefragt wird, z. B. Intervalle.</summary>
    IReadOnlyList<Enum> Kinds { get; }

    int? Level { get; }

    bool ShowsKeyboard { get; }

    bool PlaysRoot { get; }

    bool ChangeRoots(Func<RootSelection, RootSelection> change);

    bool ChangeKinds(IEnumerable<Enum> kinds);

    bool ChangeLevel(int level);

    bool ChangeKeyboard(bool shown);

    bool ChangePlayRoot(bool play);
}
