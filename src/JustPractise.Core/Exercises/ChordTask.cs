using JustPractise.Core.Tuner;

namespace JustPractise.Core.Exercises;

/// <summary>Ein gesuchter Akkordton: seine Stufe und der Ton, musikalisch richtig geschrieben.</summary>
public readonly record struct ChordTone(string Degree, SpelledNote Note);

/// <summary>
/// Eine Aufgabe der Akkordübung: ein Grundton und ein Akkord, gesucht sind alle seine Töne, in jeder Oktave und
/// Reihenfolge. Alles steht so, wie das Instrument es liest.
/// </summary>
public sealed record ChordTask(SpelledNote Root, ChordKind Kind, IReadOnlyList<ChordTone> Tones)
{
    public static ChordTask Create(int root, ChordKind kind, bool flatSixth)
    {
        var spelledRoot = SpelledNote.Key(root, flatSixth);
        return new ChordTask(
            spelledRoot,
            kind,
            [.. Chords.Steps(kind).Select(step => new ChordTone(
                step.Degree,
                SpelledNote.On(spelledRoot.Letter + step.Letters, spelledRoot.Pitch + step.Semitones)))]);
    }

    /// <summary>Zieht Grundton und Akkord; nie genau dieselbe Aufgabe wie vorher, solange es eine andere gibt.</summary>
    /// <param name="rootGenerator">der Ton der offenen Karte des Grundton-Generators, falls eine offen liegt</param>
    public static ChordTask Next(ChordExerciseSettings settings, int? rootGenerator, bool flatSixth, ChordTask? previous, Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        var roots = settings.Roots.Candidates(rootGenerator);
        var chords = settings.EffectiveChords;

        var count = roots.Count * chords.Count;
        var index = random.Next(count);
        if (previous is not null && count > 1
            && roots[index / chords.Count] == previous.Root.Pitch && chords[index % chords.Count] == previous.Kind)
        {
            index = (index + 1 + random.Next(count - 1)) % count;
        }

        return Create(roots[index / chords.Count], chords[index % chords.Count], flatSixth);
    }

    /// <summary>Das Akkordsymbol, z. B. „F♯m7♭5“.</summary>
    public string Symbol(NoteNaming naming) => Root.Name(naming) + Chords.Symbol(Kind);

    /// <summary>Welcher Akkordton ein gespielter Ton ist, in jeder Oktave; −1, wenn er nicht zum Akkord gehört.</summary>
    public int IndexOf(int pitch)
    {
        var played = ((pitch % 12) + 12) % 12;
        for (var i = 0; i < Tones.Count; i++)
        {
            if (Tones[i].Note.Pitch == played)
            {
                return i;
            }
        }

        return -1;
    }
}
