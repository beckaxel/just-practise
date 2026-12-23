using System.Text.Json;
using JustPractise.Core.Keys;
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

    /// <summary>Jeder gewählte Grundton mit jedem gewählten Akkord, wie sie in einem <see cref="PracticeRun"/> heißen.</summary>
    public static IReadOnlyList<string> All(IReadOnlyList<int> roots, IReadOnlyList<ChordKind> chords)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(chords);
        return [.. roots.SelectMany(root => chords.Select(kind => Create(root, kind, flatSixth: false).ToFile()))];
    }

    /// <summary>Der Name in <c>settings.json</c>, z. B. <c>Eb minorSeventh</c>; immer gleich, auch wenn F♯ gerade G♭ heißt.</summary>
    public string ToFile() => $"{KeyName.ToFile(Root.Pitch, flatSixth: false)} {JsonNamingPolicy.CamelCase.ConvertName(Kind.ToString())}";

    /// <summary>Liest einen Namen wie <c>Eb minorSeventh</c>; unbekannte ergeben <c>null</c>.</summary>
    public static ChordTask? FromFile(string? name, bool flatSixth) =>
        name?.Split(' ') is [var root, var kind]
        && KeyName.FromFile(root) is { } key
        && Enum.TryParse<ChordKind>(kind, ignoreCase: true, out var chord)
        && Enum.IsDefined(chord)
            ? Create(key, chord, flatSixth)
            : null;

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

    /// <summary>
    /// Welcher Akkordton ein geschriebener Ton ist, z. B. von den Tonnamen oder aus dem Notensystem: Hier zählt die
    /// Schreibweise, D♯ gehört nicht zu Cm. Ein Ton mit Doppelvorzeichen ist jeder, der gleich klingt, denn dafür gibt
    /// es keine Knöpfe. −1, wenn er nicht dazugehört.
    /// </summary>
    public int IndexOf(SpelledNote written)
    {
        for (var i = 0; i < Tones.Count; i++)
        {
            var note = Tones[i].Note;
            if (note == written || (Math.Abs(note.Alter) > 1 && note.Pitch == written.Pitch))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Der Name eines Akkordtons; bei zwei Vorzeichen steht dabei, welcher Ton das ist, z. B. „H♭♭ (= A)“.</summary>
    public string ToneName(int index, NoteNaming naming, bool flatSixth)
    {
        var note = Tones[index].Note;
        return Math.Abs(note.Alter) < 2 ? note.Name(naming) : $"{note.Name(naming)} (= {KeyName.Display(note.Pitch, flatSixth, naming)})";
    }

    /// <summary>Wie ein Akkordton auf Knöpfen ohne Doppelvorzeichen heißt.</summary>
    public SpelledNote SimpleTone(int index, bool flatSixth)
    {
        var note = Tones[index].Note;
        return Math.Abs(note.Alter) < 2 ? note : SpelledNote.Key(note.Pitch, flatSixth);
    }
}
