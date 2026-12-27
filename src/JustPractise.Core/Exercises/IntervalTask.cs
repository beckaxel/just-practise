using System.Text.Json;
using JustPractise.Core.Keys;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Exercises;

/// <summary>Wie ein gespielter Ton zur Aufgabe passt.</summary>
public enum IntervalAnswer
{
    /// <summary>Der Grundton: zählt weder richtig noch falsch, man darf sich damit orientieren.</summary>
    Root,
    Correct,
    Wrong,
}

/// <summary>
/// Eine Aufgabe der Intervallübung: ein Grundton und ein Intervall aufwärts, gesucht ist der Zielton. Alles steht so,
/// wie das Instrument es liest; richtig ist der Zielton in jeder Oktave.
/// </summary>
/// <param name="Root">der Grundton in Tonart-Schreibweise, z. B. E♭</param>
/// <param name="Target">der Zielton, musikalisch richtig geschrieben: ♭7 von C ist B♭, ♯11 von C ist F♯</param>
public sealed record IntervalTask(SpelledNote Root, IntervalKind Interval, SpelledNote Target)
{
    public static IntervalTask Create(int root, IntervalKind interval, bool flatSixth)
    {
        var spelledRoot = SpelledNote.Key(root, flatSixth);
        var (letters, semitones) = Intervals.Step(interval);
        return new IntervalTask(spelledRoot, interval, SpelledNote.On(spelledRoot.Letter + letters, spelledRoot.Pitch + semitones));
    }

    /// <summary>
    /// Der Name des Zieltons; bei zwei oder mehr Vorzeichen steht dabei, welcher Ton das ist, z. B. „B♭♭ (= A)“.
    /// </summary>
    public string TargetName(NoteNaming naming, bool flatSixth) => Math.Abs(Target.Alter) < 2
        ? Target.Name(naming)
        : $"{Target.Name(naming)} (= {KeyName.Display(Target.Pitch, flatSixth, naming)})";

    /// <summary>Jeder gewählte Grundton mit jedem gewählten Intervall, wie sie in einem <see cref="PracticeRun"/> heißen.</summary>
    public static IReadOnlyList<string> All(IReadOnlyList<int> roots, IReadOnlyList<IntervalKind> intervals)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(intervals);
        return [.. roots.SelectMany(root => intervals.Select(interval => Create(root, interval, flatSixth: false).ToFile()))];
    }

    /// <summary>Der Name in <c>settings.json</c>, z. B. <c>Eb flatSeventh</c>; immer gleich, auch wenn F♯ gerade G♭ heißt.</summary>
    public string ToFile() => $"{KeyName.ToFile(Root.Pitch, flatSixth: false)} {JsonNamingPolicy.CamelCase.ConvertName(Interval.ToString())}";

    /// <summary>Liest einen Namen wie <c>Eb flatSeventh</c>; unbekannte ergeben <c>null</c>.</summary>
    public static IntervalTask? FromFile(string? name, bool flatSixth) =>
        name?.Split(' ') is [var root, var interval]
        && KeyName.FromFile(root) is { } key
        && Enum.TryParse<IntervalKind>(interval, ignoreCase: true, out var kind)
        && Enum.IsDefined(kind)
            ? Create(key, kind, flatSixth)
            : null;

    /// <summary>
    /// Zieht Grundton und Intervall; nie genau dieselbe Aufgabe wie vorher, solange es eine andere gibt.
    /// </summary>
    /// <param name="rootGenerator">der Ton der offenen Karte des Grundton-Generators, falls eine offen liegt</param>
    public static IntervalTask Next(
        IntervalExerciseSettings settings,
        int? rootGenerator,
        bool flatSixth,
        IntervalTask? previous,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        var roots = settings.Roots.Candidates(rootGenerator);
        var intervals = settings.EffectiveIntervals;

        var count = roots.Count * intervals.Count;
        var index = random.Next(count);
        if (previous is not null && count > 1
            && roots[index / intervals.Count] == previous.Root.Pitch && intervals[index % intervals.Count] == previous.Interval)
        {
            index = (index + 1 + random.Next(count - 1)) % count;
        }

        return Create(roots[index / intervals.Count], intervals[index % intervals.Count], flatSixth);
    }

    /// <summary>
    /// Prüft einen gespielten Ton als Tonklasse (0 = C), so wie das Instrument ihn liest. Klingt der Zielton wie der
    /// Grundton (1, ♭♭2, ♯7, 8, ♭♭9, ♯14), ist der die richtige Antwort.
    /// </summary>
    public IntervalAnswer Check(int pitch)
    {
        var played = ((pitch % 12) + 12) % 12;
        return played == Target.Pitch ? IntervalAnswer.Correct
            : played == Root.Pitch ? IntervalAnswer.Root
            : IntervalAnswer.Wrong;
    }

    /// <summary>
    /// Prüft einen geschriebenen Ton, z. B. von den Tonnamen oder aus dem Notensystem: Hier zählt die Schreibweise,
    /// G♭ ist als ♯4 von C falsch. Hat der Zielton ein Doppelvorzeichen, zählt jeder Ton, der gleich klingt, denn
    /// dafür gibt es keine Knöpfe. Der Grundton, so geschrieben wie in der Aufgabe, zählt nicht, außer er klingt wie der
    /// Zielton.
    /// </summary>
    public IntervalAnswer Check(SpelledNote written) =>
        written == Target || (Math.Abs(Target.Alter) > 1 && written.Pitch == Target.Pitch) ? IntervalAnswer.Correct
        : written == Root && Root.Pitch != Target.Pitch ? IntervalAnswer.Root
        : IntervalAnswer.Wrong;

    /// <summary>
    /// Wie der Zielton auf Knöpfen ohne Doppelvorzeichen heißt: er selbst oder, bei einem Doppelvorzeichen, so wie ihn
    /// <see cref="TargetName"/> in Klammern nennt.
    /// </summary>
    public SpelledNote SimpleTarget(bool flatSixth) => Math.Abs(Target.Alter) < 2 ? Target : SpelledNote.Key(Target.Pitch, flatSixth);
}
