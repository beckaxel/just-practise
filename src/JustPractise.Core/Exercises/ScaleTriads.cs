namespace JustPractise.Core.Exercises;

/// <summary>Ein Dreiklang auf einer Stufe der Tonleiter.</summary>
/// <param name="Degree">die Stufe als römische Zahl: groß bei Dur, klein bei Moll, mit ° vermindert, mit + übermäßig</param>
public sealed record ScaleTriad(string Degree, ChordKind Kind, IReadOnlyList<WrittenNote> Notes);

/// <summary>Die leitereigenen Dreiklänge: auf jeder Stufe einer aus den Tönen der Tonleiter, in Terzen geschichtet.</summary>
public static class ScaleTriads
{
    private static readonly string[] Numerals = ["I", "II", "III", "IV", "V", "VI", "VII"];

    /// <summary>
    /// Die Tonleiter, aus der die Dreiklänge kommen: sie selbst, wenn sie auf jedem Stammton genau einen Ton hat. Sonst
    /// die, zu der sie gehört, z. B. Moll (natürlich) bei Blues und Mixolydisch bei Bebop.
    /// </summary>
    public static ScaleKind Source(ScaleKind kind)
    {
        var degrees = ScaleKinds.Degrees(kind, descending: false);
        return degrees.Count == 7 && degrees.Select((degree, index) => degree.Letters == index).All(fits => fits) ? kind
            : kind == ScaleKind.BebopDominant ? ScaleKind.Mixolydian
            : ScaleKinds.IsMinor(kind) ? ScaleKind.NaturalMinor
            : ScaleKind.Major;
    }

    /// <summary>Die sieben Dreiklänge von <see cref="Source"/> ab diesem Grundton, jeder höher als der vorige.</summary>
    public static IReadOnlyList<ScaleTriad> Create(WrittenNote root, ScaleKind kind)
    {
        var degrees = ScaleKinds.Degrees(Source(kind), descending: false);
        return [.. Enumerable.Range(0, 7).Select(Triad)];

        ScaleTriad Triad(int index)
        {
            WrittenNote[] notes = [At(index), At(index + 2), At(index + 4)];
            var chord = (notes[1].Midi - notes[0].Midi, notes[2].Midi - notes[0].Midi) switch
            {
                (4, 7) => ChordKind.Major,
                (3, 7) => ChordKind.Minor,
                (3, 6) => ChordKind.Diminished,
                (4, 8) => ChordKind.Augmented,
                var other => throw new InvalidOperationException($"{kind} has no triad on degree {index + 1}: {other}"),
            };
            var numeral = chord is ChordKind.Minor or ChordKind.Diminished ? Numerals[index].ToLowerInvariant() : Numerals[index];
            return new ScaleTriad(numeral + (chord == ChordKind.Diminished ? "°" : chord == ChordKind.Augmented ? "+" : ""), chord, notes);
        }

        WrittenNote At(int index)
        {
            var natural = new WrittenNote(root.Step + index, 0);
            return natural with { Alter = root.Midi + degrees[index % 7].Semitones + (12 * (index / 7)) - natural.Midi };
        }
    }
}
