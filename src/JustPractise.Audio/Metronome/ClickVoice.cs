using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Metronome;

/// <summary>
/// Spielt die Klicks des Metronoms sample-genau in den Ausgabepuffer.
/// </summary>
/// <remarks>
/// Läuft auf dem Audio-Thread: keine Allokation, keine Sperre. Ein neues Klangset kommt fertig berechnet herein
/// (<see cref="SetSound"/>). Steht das Metronom, spielt <see cref="Preview"/> einmal Betonung, Unterteilung und Schlag
/// zum Anhören.
/// </remarks>
public sealed class ClickVoice(BeatClock clock, ClickSound sound)
{
    /// <summary>Der Probeklick: Betonung, eine Achtel später die Unterteilung, dann der Schlag (bei 120 BPM).</summary>
    private static readonly (double Seconds, ClickLevel Level)[] PreviewClicks =
        [(0, ClickLevel.Accent), (0.25, ClickLevel.Subdivision), (0.5, ClickLevel.Beat)];

    private ClickSound _sound = sound;
    private long _previewStart = -1;
    private int _previewNext;
    private ReadOnlyMemory<float> _playing;
    private int _playingPosition;
    private float _playingGain;
    private float _gain = Decibels.ToGain(ClickLevels.DefaultDb(ClickLevel.Beat));
    private float _accentGain = Decibels.ToGain(ClickLevels.DefaultDb(ClickLevel.Accent));
    private float _subdivisionGain = Decibels.ToGain(ClickLevels.DefaultDb(ClickLevel.Subdivision));

    public BeatClock Clock { get; } = clock;

    public bool IsRunning => Clock.IsRunning;

    public ClickSound Sound => _sound;

    /// <summary>Wechselt das Klangset; der laufende Klick klingt im alten Klang zu Ende.</summary>
    public void SetSound(ClickSound sound) => _sound = sound;

    /// <summary>Spielt den Probeklick ab <paramref name="frame"/>, wenn das Metronom steht.</summary>
    public void Preview(long frame)
    {
        if (!Clock.IsRunning)
        {
            _previewStart = frame;
            _previewNext = 0;
        }
    }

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

        if (Clock.IsRunning)
        {
            _previewStart = -1;
        }

        while (_previewStart >= 0 && _previewNext < PreviewClicks.Length)
        {
            var (seconds, level) = PreviewClicks[_previewNext];
            var frame = _previewStart + (long)(seconds * Clock.SampleRate);
            if (frame >= blockEnd)
            {
                break;
            }

            var offset = (int)Math.Max(0, frame - blockStart);
            Mix(buffer, channels, position, offset);
            Start(level);
            position = offset;
            _previewNext++;
        }

        while (Clock.TryNextBeat(blockEnd, out var beat))
        {
            var offset = (int)Math.Max(0, beat.Frame - blockStart);
            Mix(buffer, channels, position, offset);
            Start(beat.IsSubdivision ? ClickLevel.Subdivision : beat.Accented ? ClickLevel.Accent : ClickLevel.Beat);
            position = offset;
            if (!beat.IsSubdivision)
            {
                lastBeat = beat;
            }
        }

        Mix(buffer, channels, position, frames);
        return lastBeat;
    }

    /// <summary>Beginnt einen Klick im Klang und in der Lautstärke von <paramref name="level"/>.</summary>
    private void Start(ClickLevel level)
    {
        (_playing, _playingGain) = level switch
        {
            ClickLevel.Subdivision => (_sound.Subdivision, _subdivisionGain),
            ClickLevel.Accent => (_sound.Accented, _accentGain),
            _ => (_sound.Normal, _gain),
        };
        _playingPosition = 0;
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
