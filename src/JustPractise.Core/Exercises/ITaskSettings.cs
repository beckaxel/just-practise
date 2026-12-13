namespace JustPractise.Core.Exercises;

/// <summary>
/// Was die Einstellungen der Übungen mit gestellten Aufgaben (Intervalle, Akkorde) gemeinsam haben: woher der Grundton
/// kommt, was gefragt wird, Stufe, Klaviertastatur und ob der Grundton von selbst klingt.
/// </summary>
/// <typeparam name="TSelf">die Einstellungen selbst</typeparam>
/// <typeparam name="TKind">was gefragt wird, z. B. <see cref="IntervalKind"/></typeparam>
public interface ITaskSettings<TSelf, TKind>
    where TSelf : ITaskSettings<TSelf, TKind>
    where TKind : struct, Enum
{
    RootSelection Roots { get; }

    /// <summary>Was gefragt wird, mindestens eines.</summary>
    IReadOnlyList<TKind> Kinds { get; }

    /// <summary>Die Stufe, zu der die Auswahl gehört; <c>null</c> bei einer eigenen Auswahl.</summary>
    int? Level { get; }

    bool ShowsKeyboard { get; }

    bool PlaysRoot { get; }

    TSelf WithRoots(Func<RootSelection, RootSelection> change);

    TSelf WithKinds(IEnumerable<TKind> kinds);

    TSelf WithLevel(int level);

    TSelf WithKeyboard(bool shown);

    TSelf WithPlayRoot(bool play);
}
