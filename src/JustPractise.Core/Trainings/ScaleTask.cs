namespace JustPractise.Core.Trainings;

/// <summary>Eine Aufgabe des Tonleiter-Trainings: welche Tonleiter, in welchem Rhythmus, wie phrasiert, in welcher Folge.</summary>
/// <param name="Root">der Grundton als Tonklasse, 0 = C</param>
public sealed record ScaleTask(int Root, ScaleKind Scale, Rhythm Rhythm, Phrasing Phrasing, ScalePattern Pattern)
{
    /// <summary>Der Takt in Notenschrift für Rhythmus und Phrasierung.</summary>
    public RhythmLine Line => RhythmLine.For(Rhythm, Phrasing);
}

/// <summary>
/// Stellt die nächste Aufgabe zufällig aus dem, was gewählt ist. Rhythmus und Phrasierung kombiniert sie nur, wenn
/// sie zusammenpassen, und eine neue Aufgabe ist nie genau dieselbe wie die vorige.
/// </summary>
public static class ScaleTaskPicker
{
    /// <param name="roots">die möglichen Grundtöne (Tonklassen); einer, wenn die Tonart der Woche gilt</param>
    public static ScaleTask Next(
        IReadOnlyList<int> roots,
        IReadOnlyList<ScaleKind> scales,
        IReadOnlyList<Rhythm> rhythms,
        IReadOnlyList<Phrasing> phrasings,
        IReadOnlyList<ScalePattern> patterns,
        ScaleTask? previous,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(scales);
        ArgumentNullException.ThrowIfNull(rhythms);
        ArgumentNullException.ThrowIfNull(phrasings);
        ArgumentNullException.ThrowIfNull(patterns);
        ArgumentNullException.ThrowIfNull(random);

        IReadOnlyList<int> rootChoice = roots.Count > 0 ? roots : [0];
        IReadOnlyList<ScaleKind> scaleChoice = scales.Count > 0 ? scales : ScaleKinds.Default;
        IReadOnlyList<ScalePattern> patternChoice = patterns.Count > 0 ? patterns : Rhythms.DefaultPatterns;
        var pairs = Pairs(rhythms, phrasings);

        var count = rootChoice.Count * scaleChoice.Count * pairs.Count * patternChoice.Count;
        var skip = previous is null ? -1 : IndexOf(previous, rootChoice, scaleChoice, pairs, patternChoice);
        var index = skip < 0 || count == 1 ? random.Next(count) : (skip + 1 + random.Next(count - 1)) % count;

        var pattern = patternChoice[index % patternChoice.Count];
        index /= patternChoice.Count;
        var (rhythm, phrasing) = pairs[index % pairs.Count];
        index /= pairs.Count;
        var scale = scaleChoice[index % scaleChoice.Count];
        index /= scaleChoice.Count;
        var root = rootChoice[index];
        return new ScaleTask(((root % 12) + 12) % 12, scale, rhythm, phrasing, pattern);
    }

    /// <summary>
    /// Die passenden Paare aus Rhythmus und Phrasierung. Passt keines (z. B. nur Triolen und „2 gebunden + 2 gestoßen“),
    /// gelten alle Phrasierungen, die zu den gewählten Rhythmen passen; ohne gewählte Rhythmen alle Rhythmen.
    /// </summary>
    public static IReadOnlyList<(Rhythm Rhythm, Phrasing Phrasing)> Pairs(IReadOnlyList<Rhythm> rhythms, IReadOnlyList<Phrasing> phrasings)
    {
        ArgumentNullException.ThrowIfNull(rhythms);
        ArgumentNullException.ThrowIfNull(phrasings);
        var rhythmChoice = rhythms.Count > 0 ? rhythms : Rhythms.All;
        var phrasingChoice = phrasings.Count > 0 ? phrasings : Rhythms.AllPhrasings;
        var pairs = Combine(rhythmChoice, phrasingChoice);
        return pairs.Count > 0 ? pairs : Combine(rhythmChoice, Rhythms.AllPhrasings);
    }

    private static List<(Rhythm, Phrasing)> Combine(IEnumerable<Rhythm> rhythms, IReadOnlyList<Phrasing> phrasings) =>
        [.. rhythms.SelectMany(rhythm => phrasings.Where(phrasing => Rhythms.Fit(rhythm, phrasing)).Select(phrasing => (rhythm, phrasing)))];

    private static int IndexOf(
        ScaleTask task,
        IReadOnlyList<int> roots,
        IReadOnlyList<ScaleKind> scales,
        IReadOnlyList<(Rhythm, Phrasing)> pairs,
        IReadOnlyList<ScalePattern> patterns)
    {
        var root = Find(roots, task.Root);
        var scale = Find(scales, task.Scale);
        var pair = Find(pairs, (task.Rhythm, task.Phrasing));
        var pattern = Find(patterns, task.Pattern);
        if (root < 0 || scale < 0 || pair < 0 || pattern < 0)
        {
            return -1;
        }

        return (((((root * scales.Count) + scale) * pairs.Count) + pair) * patterns.Count) + pattern;
    }

    private static int Find<T>(IReadOnlyList<T> list, T item)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(list[i], item))
            {
                return i;
            }
        }

        return -1;
    }
}
