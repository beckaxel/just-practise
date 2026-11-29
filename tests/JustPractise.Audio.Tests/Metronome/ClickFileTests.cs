using JustPractise.Audio.Engine;
using JustPractise.Audio.Metronome;
using JustPractise.Audio.Player;
using JustPractise.Core.Metronome;
using SoundFlow.Backends.MiniAudio;

namespace JustPractise.Audio.Tests.Metronome;

// MiniAudioEngine öffnet hier kein Gerät, es wird nur zum Decodieren gebraucht.
public sealed class ClickFileTests : IDisposable
{
    private readonly MiniAudioEngine _engine = new();
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "jp-tests-" + Guid.NewGuid().ToString("N"));
    private readonly IAudioDecoder _decoder;

    public ClickFileTests()
    {
        Directory.CreateDirectory(_directory);
        _decoder = new FileDecoder(_engine);
    }

    public void Dispose()
    {
        _engine.Dispose();
        Directory.Delete(_directory, recursive: true);
    }

    private string Wav(string name, int channels, int sampleRate, int frames) =>
        TestWav.Write(Path.Combine(_directory, name), channels, sampleRate, frames);

    [Fact]
    public async Task MixesToMonoAndConvertsToTheDeviceRate()
    {
        var path = Wav("click.wav", channels: 2, sampleRate: 24000, frames: 2400); // 0,1 s

        var samples = await ClickFile.LoadAsync(_decoder, path, 48000, TestContext.Current.CancellationToken);

        Assert.NotNull(samples);
        Assert.Equal(4800, samples.Length); // doppelte Rate
        Assert.Equal((TestWav.Expected(10, 0) + TestWav.Expected(10, 1)) / 2, samples[20], 4); // Mittel beider Kanäle
        Assert.Equal((samples[20] + samples[22]) / 2, samples[21], 4); // dazwischen linear
    }

    [Fact]
    public async Task KeepsAtMostTwoSeconds()
    {
        var path = Wav("long.wav", channels: 1, sampleRate: 48000, frames: 48000 * 6);

        var samples = await ClickFile.LoadAsync(_decoder, path, 48000, TestContext.Current.CancellationToken);

        Assert.Equal(96000, samples?.Length);
    }

    [Fact]
    public async Task ReturnsNothingForMissingOrUnreadableFiles()
    {
        var noise = Path.Combine(_directory, "not-audio.wav");
        await File.WriteAllTextAsync(noise, "kein Audio", TestContext.Current.CancellationToken);

        Assert.Null(await ClickFile.LoadAsync(_decoder, Path.Combine(_directory, "missing.wav"), 48000, TestContext.Current.CancellationToken));
        Assert.Null(await ClickFile.LoadAsync(_decoder, noise, 48000, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task BuildsCustomSoundsWithTheClickWhereAFileIsMissing()
    {
        var beat = await ClickFile.LoadAsync(_decoder, Wav("beat.wav", 1, 48000, 4800), 48000, TestContext.Current.CancellationToken);

        var sound = ClickSound.Custom(48000, accented: null, beat, subdivision: null);

        Assert.Equal(ClickSet.Custom, sound.Set);
        Assert.Equal([false, true, true], sound.Missing);
        Assert.Equal(4800, sound.Normal.Length);
        Assert.Equal(ClickSound.Amplitude, sound.Normal.ToArray().Max(Math.Abs), 3);
        Assert.Equal(ClickSound.Create(48000).Accented.ToArray(), sound.Accented.ToArray());
    }
}
