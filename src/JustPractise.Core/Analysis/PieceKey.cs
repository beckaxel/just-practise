using JustPractise.Core.Keys;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Analysis;

/// <summary>Die Tonart eines Stücks: der Grundton als Tonklasse (0 = C) und Dur oder Moll.</summary>
public readonly record struct PieceKey(int Root, bool IsMinor)
{
    /// <summary>Wie die Tonart in Dateien steht: <c>Eb</c>, <c>F#m</c>.</summary>
    public string ToFile() => KeyName.ToFile(Root, flatSixth: false) + (IsMinor ? "m" : "");

    /// <summary>Liest <c>Eb</c> oder <c>F#m</c>; Unbekanntes ergibt <c>null</c>.</summary>
    public static PieceKey? FromFile(string? text)
    {
        var name = text?.Trim() ?? "";
        var minor = name.EndsWith('m');
        return KeyName.FromFile(minor ? name[..^1] : name) is { } root ? new PieceKey(root, minor) : null;
    }

    /// <summary>
    /// Der Grundton, wie man ihn in dieser Tonart schreibt: C♯-, F♯- und G♯-Moll, sonst mit ♭. Im Deutschen steht er in
    /// Moll klein („e♭“).
    /// </summary>
    public string RootName(NoteNaming naming)
    {
        var accidentals = Root == 6 || (IsMinor && Root is (1 or 8)) ? Accidentals.Sharp : Accidentals.Flat;
        var name = new TunedNote(60 + Root, 0).Name(naming, accidentals);
        return IsMinor && naming == NoteNaming.German ? name.ToLowerInvariant() : name;
    }

    /// <summary>Um Halbtöne verschoben, z. B. so, wie ein transponierendes Instrument das Stück liest.</summary>
    public PieceKey Transposed(int semitones) => this with { Root = (((Root + semitones) % 12) + 12) % 12 };
}
