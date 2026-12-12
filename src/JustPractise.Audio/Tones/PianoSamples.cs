namespace JustPractise.Audio.Tones;

/// <summary>
/// Die Klaviertöne aus dem Salamander Grand Piano von Alexander Holm (CC BY 3.0): je ein Ton im Abstand einer kleinen
/// Terz von C3 bis A6, mono, 44,1 kHz, gleichstufig auf A = 440 Hz gestimmt (vorbereitet mit tools/piano.cs).
/// </summary>
internal static class PianoSamples
{
    public const int SampleRate = 44100;
    public const int Lowest = 48;
    public const int Highest = 93;
    private const int Step = 3;

    private static readonly Lazy<float[][]> s_samples = new(Load);

    /// <summary>Der Ton, der <paramref name="midi"/> am nächsten liegt, mit seiner MIDI-Zahl.</summary>
    public static (int Midi, float[] Samples) Nearest(double midi)
    {
        var index = (int)Math.Round((Math.Clamp(midi, Lowest, Highest) - Lowest) / Step);
        return (Lowest + (index * Step), s_samples.Value[index]);
    }

    private static float[][] Load()
    {
        var assembly = typeof(PianoSamples).Assembly;
        var samples = new float[((Highest - Lowest) / Step) + 1][];
        for (var i = 0; i < samples.Length; i++)
        {
            var name = $"Piano.{Lowest + (i * Step)}.wav";
            using var stream = assembly.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException($"Klavierton {name} fehlt.");
            samples[i] = Read(stream);
        }

        return samples;
    }

    /// <summary>Liest eine WAV-Datei mit 16 Bit mono, so wie tools/piano.cs sie schreibt.</summary>
    private static float[] Read(Stream stream)
    {
        using var reader = new BinaryReader(stream);
        reader.ReadBytes(12);
        while (true)
        {
            var id = new string(reader.ReadChars(4));
            var size = reader.ReadInt32();
            if (id != "data")
            {
                reader.ReadBytes(size + (size & 1));
                continue;
            }

            var bytes = reader.ReadBytes(size);
            var samples = new float[bytes.Length / 2];
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = BitConverter.ToInt16(bytes, i * 2) / 32768f;
            }

            return samples;
        }
    }
}
