namespace JustPractise.Core.Metronome;

/// <summary>Welche Schläge des Takts betont sind, ein Bit pro Schlag. Ein Struct, damit der Audio-Thread keinen Speicher anlegt.</summary>
public readonly record struct BeatAccents(uint Mask)
{
    /// <summary>So viele Schläge kann ein Takt höchstens haben.</summary>
    private const int MaxBeats = 32;

    /// <summary>Nur die Eins, die Grundeinstellung.</summary>
    public static BeatAccents First { get; } = new(1);

    /// <summary>Ist der Schlag betont? 0 ist die Eins.</summary>
    public bool Contains(int index) => index is >= 0 and < MaxBeats && (Mask & (1u << index)) != 0;

    public BeatAccents With(int index, bool accented)
    {
        if (index is < 0 or >= MaxBeats)
        {
            return this;
        }

        var bit = 1u << index;
        return new(accented ? Mask | bit : Mask & ~bit);
    }

    /// <summary>In einem Takt mit so vielen Schlägen ist mindestens einer betont.</summary>
    public bool AnyWithin(int beats) => Enumerable.Range(0, beats).Any(Contains);
}
