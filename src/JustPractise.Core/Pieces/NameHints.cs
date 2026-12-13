using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using JustPractise.Core.Analysis;

namespace JustPractise.Core.Pieces;

/// <summary>
/// Tonart und Tempo, wenn sie im Dateinamen stehen: „a-Moll“, „E♭ major“, „Blues in G“, „60bpm“ oder eine Tempozahl
/// hinter dem Titel („Playalong 120“). Kürzel für die Stimmung („Bb“, „Eb“ am Ende) sind keine Tonart.
/// </summary>
public sealed partial record NameHints(PieceKey? Key, int? Bpm)
{
    public static NameHints Read(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        var name = Path.GetFileNameWithoutExtension(fileName).Normalize(NormalizationForm.FormC);
        var parsed = ParsedName.Parse(fileName);
        return new NameHints(Sounding(ReadKey(name), parsed.Transposition), parsed.Tempo);
    }

    /// <summary>
    /// „C Dur 100 Eb“ ist die Fassung für Instrumente in Es: Geschrieben ist C-Dur, zu hören Es-Dur. Bei „Alto“ oder
    /// „Tenor“ ist offen, welche der beiden gemeint ist; dann gilt lieber die Erkennung.
    /// </summary>
    private static PieceKey? Sounding(PieceKey? key, string? transposition) => transposition switch
    {
        null or "c" => key,
        "eb" or "es" => key?.Transposed(-9),
        "bb" => key?.Transposed(-2),
        _ => null,
    };

    private static PieceKey? ReadKey(string name)
    {
        if (German().Match(name) is { Success: true } german)
        {
            return KeyOf(german.Groups[1].Value, german: true, german.Groups[2].Value.Equals("moll", StringComparison.OrdinalIgnoreCase));
        }

        if (English().Match(name) is { Success: true } english)
        {
            return KeyOf(english.Groups[1].Value, german: false, english.Groups[2].Value.Equals("minor", StringComparison.OrdinalIgnoreCase));
        }

        // „in B“ ist deutsch B♭ und englisch H: lieber erkennen als raten. „in A“ ist mitten im Titel meist der Artikel.
        return InKey().Match(name) is { Success: true } match && match.Groups[1].Value != "B"
            ? KeyOf(match.Groups[1].Value, german: false, match.Groups[2].Success)
            : null;
    }

    private static PieceKey KeyOf(string note, bool german, bool minor)
    {
        var letter = char.ToUpperInvariant(note[0]);
        var root = letter switch { 'C' => 0, 'D' => 2, 'E' => 4, 'F' => 5, 'G' => 7, 'A' => 9, 'H' => 11, _ => german ? 10 : 11 };
        root += note[1..].ToLowerInvariant() switch
        {
            "is" or "#" or "♯" => 1,
            "b" or "♭" when german && letter == 'B' => 0,
            "es" or "s" or "b" or "♭" => -1,
            _ => 0,
        };
        return new PieceKey((root + 12) % 12, minor);
    }

    [GeneratedRegex(@"(?<![\p{L}\d])([A-H](?:is|es|s|b|#|♯|♭)?)[- ]?(Dur|Moll)(?!\p{L})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex German();

    [GeneratedRegex(@"(?<![\p{L}\d]|[A-G][b#♯♭]?-)([A-G](?:b|#|♯|♭)?)[- ]([Mm]ajor|[Mm]inor)(?!\p{L})", RegexOptions.CultureInvariant)]
    private static partial Regex English();

    [GeneratedRegex(@"(?<!\p{L})[Ii]n (A(?!\s+\p{L})|[A-H](?:b|#|♯|♭|is|s|es)|[B-H])(m)?(?![\p{L}\d#♯♭]|-[A-H][b#♯♭]?(?!\p{L}))", RegexOptions.CultureInvariant)]
    private static partial Regex InKey();
}
