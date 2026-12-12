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
    /// Zieht Grundton und Intervall; nie genau dieselbe Aufgabe wie vorher, solange es eine andere gibt.
    /// </summary>
    /// <param name="keyOfTheWeek">der Ton der offenen Karte der Tonart der Woche, falls eine offen liegt</param>
    public static IntervalTask Next(
        IntervalExerciseSettings settings,
        int? keyOfTheWeek,
        bool flatSixth,
        IntervalTask? previous,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        IReadOnlyList<int> roots = settings.FixedRoot is { } fixedRoot ? [fixedRoot]
            : settings.UsesKeyOfTheWeek && keyOfTheWeek is { } week ? [((week % 12) + 12) % 12]
            : settings.EffectiveKeys;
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

    /// <summary>Prüft einen gespielten Ton als Tonklasse (0 = C), so wie das Instrument ihn liest.</summary>
    public IntervalAnswer Check(int pitch)
    {
        var played = ((pitch % 12) + 12) % 12;
        return played == Target.Pitch ? IntervalAnswer.Correct
            : played == Root.Pitch ? IntervalAnswer.Root
            : IntervalAnswer.Wrong;
    }
}
