using JustPractise.Audio.Player;
using JustPractise.Core.Analysis;

namespace JustPractise.Audio.Analysis;

/// <summary>Erkennt Tonart, Tempo und Stimmung einer fertig decodierten Datei.</summary>
/// <remarks>
/// Blockiert, rund eine halbe Sekunde für ein kurzes Stück, und gehört auf einen Hintergrund-Thread. Die Blöcke der
/// Datei dürfen währenddessen nicht freigegeben werden (siehe <see cref="AudioPlayer"/>).
/// </remarks>
public static class PieceAnalyzer
{
    public static PieceAnalysis Analyze(DecodedAudio audio, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(audio);
        var reader = new MonoReader(audio);
        var key = new KeyDetector(reader.SampleRate);
        var tempo = new TempoDetector(reader.SampleRate);
        while (reader.Next() is { IsEmpty: false } samples)
        {
            cancellationToken.ThrowIfCancellationRequested();
            key.Append(samples);
            tempo.Append(samples);
        }

        var found = key.Result();
        return new PieceAnalysis(
            found?.Best,
            found?.Second,
            found is not null && tempo.Result(cancellationToken) is { } bpm ? (int)Math.Round(bpm) : null,
            found is { } result ? (int)Math.Round(result.Cents) : 0);
    }
}
