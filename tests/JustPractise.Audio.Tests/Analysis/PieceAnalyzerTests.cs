using JustPractise.Audio.Analysis;
using JustPractise.Audio.Player;
using JustPractise.Core.Analysis;

namespace JustPractise.Audio.Tests.Analysis;

public sealed class PieceAnalyzerTests
{
    private const int Rate = 44100;

    /// <summary>I–IV–V–I mit einem Anschlag pro Schlag, verschoben um <paramref name="semitones"/> (auch Bruchteile).</summary>
    private static float[] Cadence(double semitones, double bpm, int seconds = 24, bool minor = false)
    {
        int[][] chords = minor
            ? [[57, 60, 64], [62, 65, 69], [64, 68, 71], [57, 60, 64]]
            : [[60, 64, 67], [65, 69, 72], [67, 71, 74], [60, 64, 67]];
        var samples = new float[seconds * Rate];
        var beat = 60 / bpm;
        for (var i = 0; i < samples.Length; i++)
        {
            var time = (double)i / Rate;
            var count = (int)(time / beat);
            var since = time - (count * beat);
            var envelope = Math.Min(1, since / 0.005) * Math.Exp(-5 * since);
            foreach (var note in chords[count / 4 % 4])
            {
                var frequency = 440 * Math.Pow(2, (note + semitones - 69) / 12);
                samples[i] += (float)(0.1 * envelope * (Math.Sin(2 * Math.PI * frequency * time) + (0.3 * Math.Sin(4 * Math.PI * frequency * time))));
            }
        }

        return samples;
    }

    private static DecodedAudio Audio(float[] mono, int channels = 2)
    {
        var audio = new DecodedAudio(new BlockPool(), channels, Rate);
        var frame = 0;
        while (frame < mono.Length)
        {
            var space = audio.WritableTail(Math.Min(8192, mono.Length - frame) * channels);
            var frames = space.Length / channels;
            for (var i = 0; i < frames * channels; i++)
            {
                space[i] = mono[frame + (i / channels)];
            }

            audio.Commit(frames * channels);
            frame += frames;
        }

        audio.Complete();
        return audio;
    }

    private static PieceAnalysis Analyze(float[] mono, int channels = 2) =>
        PieceAnalyzer.Analyze(Audio(mono, channels), TestContext.Current.CancellationToken);

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(-5)]
    public void FindsAMajorKeyAndTheTempo(int semitones)
    {
        var analysis = Analyze(Cadence(semitones, 104));

        Assert.Equal(new PieceKey((semitones + 12) % 12, false), analysis.Key);
        Assert.NotNull(analysis.SecondKey);
        Assert.NotEqual(analysis.Key, analysis.SecondKey);
        Assert.InRange(analysis.Bpm ?? 0, 103, 105);
        Assert.InRange(analysis.Cents, -3, 3);
    }

    [Fact]
    public void FindsAMinorKeyInAMonoFile() =>
        Assert.Equal(new PieceKey(9, true), Analyze(Cadence(0, 90, minor: true), channels: 1).Key);

    [Fact]
    public void FindsTheTuningOfTheRecording()
    {
        var analysis = Analyze(Cadence(0.2, 104));

        Assert.Equal(new PieceKey(0, false), analysis.Key);
        Assert.InRange(analysis.Cents, 17, 23);
    }

    [Fact]
    public void SaysNothingAboutSilenceOrAnEmptyFile()
    {
        Assert.Equal(new PieceAnalysis(null, null, null, 0), Analyze(new float[10 * Rate]));
        Assert.Equal(new PieceAnalysis(null, null, null, 0), Analyze([]));
    }

    [Fact]
    public void GivesNoTempoWithoutAPulse()
    {
        var samples = new float[20 * Rate];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = (float)(0.2 * Math.Sin(2 * Math.PI * 440 * i / Rate));
        }

        Assert.Null(Analyze(samples).Bpm);
    }

    [Fact]
    public void StopsWhenCancelled() =>
        Assert.ThrowsAny<OperationCanceledException>(() => PieceAnalyzer.Analyze(Audio(Cadence(0, 104)), new CancellationToken(canceled: true)));
}
