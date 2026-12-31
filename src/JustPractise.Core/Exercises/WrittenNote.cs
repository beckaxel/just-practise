using JustPractise.Core.Instruments;

namespace JustPractise.Core.Exercises;

/// <summary>
/// Ein Ton, wie er im Notensystem steht: auf welcher Linie bzw. in welchem Zwischenraum und mit welchem Vorzeichen.
/// </summary>
/// <param name="Step">Stammton über alle Oktaven gezählt: 7 × Oktave + Stammton, C4 (eingestrichenes C) ist 28</param>
/// <param name="Alter">Vorzeichen: +1 = ♯, −1 = ♭, 0 = ohne</param>
public readonly record struct WrittenNote(int Step, int Alter)
{
    /// <summary>Die Tonhöhe der Stammtöne C D E F G A H als Tonklasse.</summary>
    private static readonly int[] NaturalPitch = [0, 2, 4, 5, 7, 9, 11];

    /// <summary>Stammton von 0 = C bis 6 = H.</summary>
    public int Letter => Mod(Step, 7);

    public int Octave => (Step - Letter) / 7;

    /// <summary>Die Tonhöhe als MIDI-Nummer, C4 = 60.</summary>
    public int Midi => (12 * (Octave + 1)) + NaturalPitch[Letter] + Alter;

    public SpelledNote Spelled => new(Letter, Alter);

    /// <summary>Der geschriebene Ton in der Oktave, in der er der MIDI-Nummer <paramref name="midi"/> am nächsten liegt.</summary>
    public static WrittenNote At(int midi, SpelledNote note)
    {
        var lowest = new WrittenNote(note.Letter, note.Alter);
        return lowest with { Step = note.Letter + (7 * (int)Math.Round((midi - lowest.Midi) / 12.0)) };
    }

    /// <summary>Ein Ton ohne Vorzeichen, wenn es geht, sonst mit einem ♯ oder ♭.</summary>
    public static WrittenNote Simple(int midi, bool flat)
    {
        var pitch = Mod(midi, 12);
        var alter = NaturalPitch.Contains(pitch) ? 0 : flat ? -1 : 1;
        var letter = Array.IndexOf(NaturalPitch, pitch - alter);
        return new WrittenNote((7 * ((midi - pitch) / 12 - 1)) + letter, alter);
    }

    private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;
}

/// <summary>Schreibt eine Tonleiter mit ihren Tönen aus, ohne Angabe im Violinschlüssel.</summary>
public static class ScaleNotes
{
    /// <summary>Der Violinschlüssel ohne Hilfslinien: von D4 unter der untersten bis G5 über der obersten Linie.</summary>
    private const int LowestFree = 29;
    private const int HighestFree = 39;

    /// <summary>Das E3 mit drei Hilfslinien; tiefer schreibt man nicht im Violinschlüssel.</summary>
    private const int LowestWritten = 52;

    /// <summary>
    /// Die Töne auf und ab über eine oder zwei Oktaven, vom Grundton bis zum Grundton; der obere Grundton steht zweimal
    /// da, als Ende der ersten und Anfang der zweiten Hälfte. Die Oktave ist so gewählt, dass möglichst wenige
    /// Hilfslinien nötig sind; bei Gleichstand die tiefere.
    /// </summary>
    /// <param name="root">der Grundton, wie er geschrieben wird</param>
    /// <param name="range">der Tonumfang: Passt die Tonleiter hinein, steht sie in einer Lage, die man spielen kann</param>
    /// <param name="motion">in Terzen und Quarten reicht die Tonleiter oben und unten über den Grundton hinaus, mit Akkorden nur oben</param>
    public static IReadOnlyList<WrittenNote> UpAndDown(
        SpelledNote root,
        ScaleKind kind,
        int octaves,
        MelodicMinorDown melodicDown = MelodicMinorDown.Natural,
        ScaleMotion motion = ScaleMotion.Steps,
        NoteRange? range = null,
        Clef clef = Clef.Treble)
    {
        var (shift, above) = Place(clef);
        octaves = Math.Clamp(octaves, 1, 2);
        IReadOnlyList<WrittenNote>? best = null;
        var bestCost = (Outside: true, Lines: int.MaxValue);
        for (var octave = clef == Clef.Treble ? 3 : 2; octave <= 5; octave++)
        {
            var notes = Build(root, kind, octaves, melodicDown, motion, (7 * octave) + root.Letter);
            var (lowest, highest) = Ends(notes);
            var outside = range is { } holds && ((clef == Clef.Treble && lowest < LowestWritten) || !holds.Holds(lowest - above, highest - above));
            var cost = (Outside: outside, Lines: notes.Sum(note => LedgerLines(note.Step + shift)));
            if (best is null || cost.CompareTo(bestCost) < 0)
            {
                best = notes;
                bestCost = cost;
            }
        }

        return best!;
    }

    /// <summary>
    /// Eine Oktave aufwärts vom Grundton bis zum Grundton, in der Lage mit den wenigsten Hilfslinien in diesem Schlüssel;
    /// bei Gleichstand die tiefere. Passt sie so irgendwo in den Tonumfang, steht sie dort.
    /// </summary>
    public static IReadOnlyList<WrittenNote> Up(SpelledNote root, ScaleKind kind, Clef clef, NoteRange? range = null)
    {
        var (shift, above) = Place(clef);
        IReadOnlyList<WrittenNote>? best = null;
        var bestCost = (Outside: true, Lines: int.MaxValue);
        for (var octave = 2; octave <= 5; octave++)
        {
            var notes = Build(root, kind, 1, MelodicMinorDown.Natural, ScaleMotion.Steps, (7 * octave) + root.Letter)
                [..(ScaleKinds.Degrees(kind, descending: false).Count + 1)];
            var (lowest, highest) = Ends(notes);
            var cost = (
                Outside: range is { } holds && !holds.Holds(lowest - above, highest - above),
                Lines: notes.Sum(note => LedgerLines(note.Step + shift)));
            if (best is null || cost.CompareTo(bestCost) < 0)
            {
                best = notes;
                bestCost = cost;
            }
        }

        return best!;
    }

    /// <summary>
    /// Um wie viele Stufen die Noten eines Schlüssels höher stehen als im Violinschlüssel, und um wie viele Halbtöne sie
    /// höher zählen, als sie im Tonumfang stehen: im Bass- und im Tenorschlüssel eine Oktave.
    /// </summary>
    private static (int Shift, int Above) Place(Clef clef) =>
        (Clefs.MiddleStep(Clef.Treble) - Clefs.MiddleStep(clef), clef is Clef.Bass or Clef.Tenor ? 12 : 0);

    /// <summary>
    /// Ob die Tonleiter mit allen Tönen der Bewegung in den Tonumfang passt. Die Oktavlage zählt nicht, denn Noten für
    /// tiefe Instrumente stehen im Violinschlüssel höher, als sie klingen.
    /// </summary>
    public static bool Fits(SpelledNote root, ScaleKind kind, int octaves, MelodicMinorDown melodicDown, ScaleMotion motion, NoteRange range)
    {
        var (lowest, highest) = Ends(Build(root, kind, octaves, melodicDown, motion, (7 * 4) + root.Letter));
        return range.HoldsInAnyOctave(lowest, highest);
    }

    private static (int Lowest, int Highest) Ends(List<WrittenNote> notes) => (notes.Min(note => note.Midi), notes.Max(note => note.Midi));

    /// <summary>Wie viele Hilfslinien ein Ton im Violinschlüssel braucht.</summary>
    public static int LedgerLines(int step) =>
        step < LowestFree ? (LowestFree + 1 - step) / 2 : step > HighestFree ? (step - HighestFree + 1) / 2 : 0;

    private static List<WrittenNote> Build(SpelledNote root, ScaleKind kind, int octaves, MelodicMinorDown melodicDown, ScaleMotion motion, int rootStep)
    {
        var up = ScaleKinds.Degrees(kind, descending: false);
        var down = ScaleKinds.Degrees(kind, descending: true, melodicDown);
        var count = octaves * up.Count;
        var rootMidi = new WrittenNote(rootStep, root.Alter).Midi;

        // Der obere Grundton schließt die Phrase aufwärts und beginnt die abwärts: Er steht zweimal da.
        return
        [
            .. Phrase(index => At(up, index), count, motion),

            // Akkorde kommen abwärts in umgekehrter Reihenfolge, gespiegelt reichten sie weit unter den Grundton.
            .. motion is ScaleMotion.Triads or ScaleMotion.SeventhChords
                ? Phrase(index => At(down, index), count, motion).Reverse()
                : Phrase(index => At(down, count - index), count, motion),
        ];

        // Der wievielte Ton der Tonleiter ab dem unteren Grundton, auch darunter und über dem oberen.
        WrittenNote At(IReadOnlyList<(int Letters, int Semitones)> degrees, int index)
        {
            var octave = (int)Math.Floor((double)index / degrees.Count);
            var note = Note(rootStep, rootMidi, degrees[index - (octave * degrees.Count)], octave);
            return index % degrees.Count == 0 ? note
                : kind == ScaleKind.Chromatic ? WrittenNote.Simple(note.Midi, flat: degrees == down)
                : Math.Abs(note.Alter) > 1 && ScaleKinds.AvoidsDoubleAccidentals(kind) ? WrittenNote.Simple(note.Midi, flat: note.Alter < 0)
                : note;
        }
    }

    /// <summary>Eine Richtung vom Grundton (0) bis zum nächsten (<paramref name="count"/>), der immer zuletzt kommt.</summary>
    private static IEnumerable<WrittenNote> Phrase(Func<int, WrittenNote> at, int count, ScaleMotion motion) => motion switch
    {
        ScaleMotion.Repeated => Enumerable.Range(0, count + 1).SelectMany(index => Enumerable.Repeat(at(index), 2)),
        ScaleMotion.RepeatedFour => Enumerable.Range(0, count + 1).SelectMany(index => Enumerable.Repeat(at(index), 4)),
        ScaleMotion.Thirds => Groups(at, count, [0, 2]).Append(at(count)),
        ScaleMotion.Fourths => Groups(at, count, [0, 3]).Append(at(count)),
        ScaleMotion.Triads => Groups(at, count, [0, 2, 4]).Append(at(count)),
        ScaleMotion.SeventhChords => Groups(at, count, [0, 2, 4, 6]).Append(at(count)),

        // Die letzte Gruppe endet von selbst auf dem Grundton.
        ScaleMotion.GroupsOfFour => Groups(at, count - 2, [0, 1, 2, 3]),
        _ => Enumerable.Range(0, count + 1).Select(at),
    };

    /// <summary>Auf jedem der ersten <paramref name="starts"/> Töne dieselbe Figur.</summary>
    private static IEnumerable<WrittenNote> Groups(Func<int, WrittenNote> at, int starts, int[] figure) =>
        Enumerable.Range(0, starts).SelectMany(index => figure.Select(offset => at(index + offset)));

    private static WrittenNote Note(int rootStep, int rootMidi, (int Letters, int Semitones) degree, int octave)
    {
        var step = rootStep + degree.Letters + (7 * octave);
        var natural = new WrittenNote(step, 0).Midi;
        return new WrittenNote(step, rootMidi + degree.Semitones + (12 * octave) - natural);
    }
}
