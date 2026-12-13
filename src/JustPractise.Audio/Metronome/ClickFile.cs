using JustPractise.Audio.Engine;
using JustPractise.Audio.Player;

namespace JustPractise.Audio.Metronome;

/// <summary>
/// Lädt eine eigene Audiodatei als Klang des Metronoms: über denselben Decoder wie der Player, also in allen Formaten,
/// die er kann.
/// </summary>
/// <remarks>
/// Der Klang wird zu Mono gemischt, linear auf die Rate des Geräts umgerechnet (für kurze Klicks genau genug) und auf
/// höchstens <see cref="MaxSeconds"/> gekürzt. Ausblenden und die gemeinsame Spitze übernimmt <see cref="ClickSound"/>
/// wie bei den mitgelieferten Klängen. Längere Dateien werden nur so weit decodiert, wie es nötig ist.
/// </remarks>
public static class ClickFile
{
    public const double MaxSeconds = 2;

    /// <summary>Liest die Datei; <c>null</c>, wenn es sie nicht gibt oder sie sich nicht lesen lässt.</summary>
    public static Task<float[]?> LoadAsync(IAudioDecoder decoder, string path, int sampleRate, CancellationToken cancellationToken = default) =>
        LoadAsync(decoder, path, sampleRate, MaxSeconds, cancellationToken);

    /// <summary>Wie oben, gekürzt auf <paramref name="maxSeconds"/>; auch für den Klang des Übetimers.</summary>
    public static async Task<float[]?> LoadAsync(IAudioDecoder decoder, string path, int sampleRate, double maxSeconds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(decoder);
        if (!File.Exists(path))
        {
            return null;
        }

        using var pool = new BlockPool(blockSamples: 1 << 16);
        using var enough = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        DecodedAudio? audio = null;
        try
        {
            await Task.Run(
                () => decoder.Decode(
                    path,
                    pool,
                    decoded =>
                    {
                        audio = decoded;
                        _ = StopWhenLongEnoughAsync(decoded, maxSeconds, enough);
                    },
                    enough.Token),
                CancellationToken.None);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && audio is not null)
        {
            // Genug gelesen.
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or OperationCanceledException)
        {
            return null;
        }

        if (audio is null)
        {
            return null;
        }

        try
        {
            return audio.Frames == 0 ? null : Convert(audio, sampleRate, maxSeconds);
        }
        finally
        {
            audio.Release();
        }
    }

    /// <summary>Bricht das Decodieren ab, sobald <paramref name="maxSeconds"/> da sind.</summary>
    private static async Task StopWhenLongEnoughAsync(DecodedAudio audio, double maxSeconds, CancellationTokenSource enough)
    {
        var frames = (long)(maxSeconds * audio.SampleRate);
        while (!audio.IsComplete && !enough.IsCancellationRequested)
        {
            if (audio.Frames >= frames)
            {
                await enough.CancelAsync();
                return;
            }

            await Task.Delay(5, CancellationToken.None);
        }
    }

    /// <summary>Mischt zu Mono, rechnet auf <paramref name="sampleRate"/> um und kürzt.</summary>
    private static float[] Convert(DecodedAudio audio, int sampleRate, double maxSeconds)
    {
        var frames = (int)Math.Min(audio.Frames, (long)(maxSeconds * audio.SampleRate));
        var interleaved = new float[frames * audio.Channels];
        var read = audio.Read(0, interleaved);
        frames = read / audio.Channels;
        var mono = new float[frames];
        for (var frame = 0; frame < frames; frame++)
        {
            var sum = 0f;
            for (var channel = 0; channel < audio.Channels; channel++)
            {
                sum += interleaved[(frame * audio.Channels) + channel];
            }

            mono[frame] = sum / audio.Channels;
        }

        var ratio = (double)audio.SampleRate / sampleRate;
        var length = Math.Max(1, (int)(frames / ratio));
        var output = new float[length];
        for (var i = 0; i < length; i++)
        {
            var position = i * ratio;
            var index = (int)position;
            var fraction = (float)(position - index);
            var next = Math.Min(index + 1, frames - 1);
            output[i] = (mono[Math.Min(index, frames - 1)] * (1 - fraction)) + (mono[next] * fraction);
        }

        return output;
    }
}
