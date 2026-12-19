namespace JustPractise.Core.Instruments;

/// <summary>Der Tonumfang eines Instruments als MIDI-Nummern, wie er in seinen Noten steht.</summary>
public readonly record struct NoteRange(int Lowest, int Highest)
{
    public bool Holds(int lowest, int highest) => lowest >= Lowest && highest <= Highest;

    /// <summary>Passt in irgendeiner Oktavlage hinein.</summary>
    public bool HoldsInAnyOctave(int lowest, int highest)
    {
        var up = (((lowest - Lowest) % 12) + 12) % 12; // so weit über dem tiefsten Ton liegt die tiefste mögliche Lage
        return Lowest + up + (highest - lowest) <= Highest;
    }
}
