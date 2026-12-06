using JustPractise.Core.Tuner;

namespace JustPractise.Core.Keys;

/// <summary>
/// Die Namen der Grundtöne in Tonart-Schreibweise: Kreuz-Tonarten mit ♯, B-Tonarten mit ♭, die Sechs wahlweise F♯
/// oder G♭. In der Datei stehen sie englisch mit <c>#</c> und <c>b</c>, unabhängig von der Tonbezeichnung.
/// </summary>
public static class KeyName
{
    private static readonly string[] FileNames = ["C", "Db", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];

    /// <summary>Der Name in der Oberfläche, z. B. „E♭“, „H“ oder im Englischen „B♭“.</summary>
    public static string Display(int key, bool flatSixth, NoteNaming naming)
    {
        var pitch = ((key % 12) + 12) % 12;
        var accidentals = pitch is 1 or 3 or 8 or 10 || (pitch == 6 && flatSixth) ? Accidentals.Flat : Accidentals.Sharp;
        return new TunedNote(60 + pitch, 0).Name(naming, accidentals);
    }

    /// <summary>Der Name in <c>settings.json</c>, z. B. <c>Eb</c>; die Sechs als <c>Gb</c>, wenn G♭ gewählt ist.</summary>
    public static string ToFile(int key, bool flatSixth)
    {
        var pitch = ((key % 12) + 12) % 12;
        return pitch == 6 && flatSixth ? "Gb" : FileNames[pitch];
    }

    /// <summary>Liest einen Namen wie <c>F#</c>, <c>Gb</c> oder <c>bb</c>; unbekannte ergeben <c>null</c>.</summary>
    public static int? FromFile(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var text = name.Trim();
        int? step = char.ToUpperInvariant(text[0]) switch
        {
            'C' => 0,
            'D' => 2,
            'E' => 4,
            'F' => 5,
            'G' => 7,
            'A' => 9,
            'B' => 11,
            _ => null,
        };
        if (step is not { } pitch)
        {
            return null;
        }

        foreach (var sign in text[1..])
        {
            pitch += sign switch
            {
                '#' or '♯' => 1,
                'b' or '♭' => -1,
                _ => 99,
            };
        }

        return pitch is >= -2 and <= 13 ? (pitch + 12) % 12 : null;
    }
}
