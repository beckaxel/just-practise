using JustPractise.Core.Keys;

namespace JustPractise.Core.Exercises;

/// <summary>Woher der Grundton einer Aufgabe kommt: fest, zufällig aus einer Auswahl oder von der Tonart der Woche.</summary>
/// <param name="Root">ein fester Grundton wie <c>Eb</c>, <c>week</c> für die Tonart der Woche oder <c>null</c> für zufällig</param>
/// <param name="Keys">die Grundtöne zur Auswahl wie <c>Eb</c>; leer heißt alle zwölf</param>
public sealed record RootSelection(string? Root, IReadOnlyList<string> Keys)
{
    public bool UsesKeyOfTheWeek => Root == ScaleExerciseSettings.KeyOfTheWeekRoot;

    public int? FixedRoot => UsesKeyOfTheWeek ? null : KeyName.FromFile(Root);

    public IReadOnlyList<int> EffectiveKeys => RootKeys.Effective(Keys);

    /// <summary>Die Grundtöne, aus denen die nächste Aufgabe gezogen wird; ohne offene Karte der Woche alle gewählten.</summary>
    /// <param name="keyOfTheWeek">der Ton der offenen Karte, falls eine offen liegt</param>
    public IReadOnlyList<int> Candidates(int? keyOfTheWeek) =>
        FixedRoot is { } fixedRoot ? [fixedRoot]
        : UsesKeyOfTheWeek && keyOfTheWeek is { } week ? [((week % 12) + 12) % 12]
        : EffectiveKeys;

    public RootSelection WithRandomRoot() => this with { Root = null };

    public RootSelection WithKeyOfTheWeekRoot() => this with { Root = ScaleExerciseSettings.KeyOfTheWeekRoot };

    public RootSelection WithFixedRoot(int root, bool flatSixth) => this with { Root = KeyName.ToFile(root, flatSixth) };

    public RootSelection WithKeys(IEnumerable<int> keys) => this with { Keys = RootKeys.Store(keys) };
}
