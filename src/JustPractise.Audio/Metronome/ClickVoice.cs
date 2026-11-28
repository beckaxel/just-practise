using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Metronome;

/// <summary>
/// Spielt die Klicks des Metronoms sample-genau in den Ausgabepuffer.
/// </summary>
/// <remarks>Läuft auf dem Audio-Thread: keine Allokation, keine Sperre.</remarks>
public sealed class ClickVoice(BeatClock clock, ClickSound sound)
{
    private ReadOnlyMemory<float> _playing;
    private int _playingPosition;
    private float _playingGain;
    private float _gain = Decibels.ToGain(ClickLevels.DefaultDb(ClickLevel.Beat));
    private float _accentGain = Decibels.ToGain(ClickLevels.DefaultDb(ClickLevel.Accent));
    private float _subdivisionGain = Decibels.ToGain(ClickLevels.DefaultDb(ClickLevel.Subdivision));

    public BeatClock Clock { get; } = clock;

    public bool IsRunning => Clock.IsRunning;

    public void SetVolume(ClickLevel level, double volumeDb)
    {
        var gain = Decibels.ToGain(volumeDb);
        switch (level)
        {
            case ClickLevel.Accent:
                _accentGain = gain;
                break;
            case ClickLevel.Subdivision:
                _subdivisionGain = gain;
                break;
            case ClickLevel.Beat:
            default:
                _gain = gain;
                break;
        }
    }

    public void Stop()
    {
        Clock.Stop();
        _playing = ReadOnlyMemory<float>.Empty;
    }

    /// <summary>
    /// Mischt die Klicks dieses Blocks in <paramref name="buffer"/> (interleaved) und liefert den letzten
    /// Schlag, der in diesem Block begann; Unterteilungen zählen dafür nicht.
    /// </summary>
    public Beat? Render(Span<float> buffer, int channels, long blockStart)
    {
        var frames = buffer.Length / channels;
        var blockEnd = blockStart + frames;
        Beat? lastBeat = null;
        var position = 0;

        while (Clock.TryNextBeat(blockEnd, out var beat))
        {
            var offset = (int)Math.Max(0, beat.Frame - blockStart);
            Mix(buffer, channels, position, offset);
            _playing = beat.IsSubdivision ? sound.Subdivision : beat.Accented ? sound.Accented : sound.Normal;
            _playingPosition = 0;
            _playingGain = beat.IsSubdivision ? _subdivisionGain : beat.Accented ? _accentGain : _gain;
            position = offset;
            if (!beat.IsSubdivision)
            {
                lastBeat = beat;
            }
        }

        Mix(buffer, channels, position, frames);
        return lastBeat;
    }

    /// <summary>Mischt den laufenden Klick in die Frames von <paramref name="from"/> bis vor <paramref name="to"/>.</summary>
    private void Mix(Span<float> buffer, int channels, int from, int to)
    {
        var samples = _playing.Span;
        var count = Math.Min(to - from, samples.Length - _playingPosition);
        for (var i = 0; i < count; i++)
        {
            var sample = samples[_playingPosition + i] * _playingGain;
            var frame = (from + i) * channels;
            for (var c = 0; c < channels; c++)
            {
                buffer[frame + c] += sample;
            }
        }

        _playingPosition += Math.Max(0, count);
    }
}
