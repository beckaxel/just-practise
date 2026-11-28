namespace JustPractise.Audio.Metronome;

/// <summary>
/// Der Klang eines Klicks, einmal vorab berechnet: ein kurzer, abklingender Sinus.
/// Die Eins ist höher und lauter als die anderen Schläge; die Unterteilung ist noch höher, leiser und kürzer, damit
/// man Schlag und Unterteilung klar auseinanderhält.
/// </summary>
public sealed class ClickSound
{
    private const double Seconds = 0.025;
    private const double Decay = 200;

    private ClickSound(float[] accented, float[] normal, float[] subdivision)
    {
        Accented = accented;
        Normal = normal;
        Subdivision = subdivision;
    }

    public ReadOnlyMemory<float> Accented { get; }

    public ReadOnlyMemory<float> Normal { get; }

    public ReadOnlyMemory<float> Subdivision { get; }

    public static ClickSound Create(int sampleRate) =>
        new(Render(sampleRate, 1600, 0.6), Render(sampleRate, 1000, 0.4), Render(sampleRate, 2400, 0.2, seconds: 0.012, decay: 400));

    private static float[] Render(int sampleRate, double frequency, double amplitude, double seconds = Seconds, double decay = Decay)
    {
        var samples = new float[(int)(seconds * sampleRate)];
        for (var i = 0; i < samples.Length; i++)
        {
            var t = (double)i / sampleRate;
            samples[i] = (float)(Math.Sin(2 * Math.PI * frequency * t) * Math.Exp(-t * decay) * amplitude);
        }

        return samples;
    }
}
