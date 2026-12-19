using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Metronome;

/// <summary>
/// Spielt die Klicks des Metronoms sample-genau in den Ausgabepuffer.
/// </summary>
/// <remarks>
/// Läuft auf dem Audio-Thread: keine Allokation, keine Sperre. Ein neues Klangset kommt fertig berechnet herein
/// (<see cref="SetSound"/>). Steht das Metronom, spielt <see cref="Preview"/> einmal Betonung, Unterteilung und Schlag
/// zum Anhören. Bis zu <see cref="Voices"/> Klicks klingen gleichzeitig, damit lange Klänge wie Cowbell oder Glöckchen
/// ausklingen, statt vom nächsten Klick abgeschnitten zu werden; der älteste macht Platz.
/// </remarks>
public sealed class ClickVoice(BeatClock clock, ClickSound sound)
{
    /// <summary>Der Probeklick: Betonung, eine Achtel später die Unterteilung, dann der Schlag (bei 120 BPM).</summary>
    private static readonly (double Seconds, ClickLevel Level)[] PreviewClicks =
        [(0, ClickLevel.Accent), (0.25, ClickLevel.Subdivision), (0.5, ClickLevel.Beat)];

    private ClickSound _sound = sound;
    private long _previewStart = -1;
    private int _previewNext;
    public const int Voices = 4;

    private readonly ReadOnlyMemory<float>[] _playing = new ReadOnlyMemory<float>[Voices];
    private readonly int[] _playingPosition = new int[Voices];
    private readonly float[] _playingGain = new float[Voices];
    private int _nextVoice;
    private int _fadeLeft = -1;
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

    /// <summary>Hält sofort an: Was gerade klingt, wird in 5 ms ausgeblendet, damit es nicht knackt.</summary>
    public void Stop()
    {
        Clock.Stop();
        _previewStart = -1;
        _fadeLeft = FadeFrames;
    }

    private int FadeFrames => Math.Max(1, Clock.SampleRate / 200);

    /// <summary>
    /// Mischt die Klicks dieses Blocks in <paramref name="buffer"/> (interleaved) und liefert den letzten
    /// Schlag, der in diesem Block begann, auch einen ausgefallenen; Unterteilungen zählen dafür nicht.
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
            if (!beat.Skipped)
            {
                Start(beat.IsSubdivision ? ClickLevel.Subdivision : beat.Accented ? ClickLevel.Accent : ClickLevel.Beat);
            }

            position = offset;
            if (!beat.IsSubdivision)
            {
                lastBeat = beat;
            }
        }

        Mix(buffer, channels, position, frames);
        if (_fadeLeft >= 0)
        {
            _fadeLeft -= frames;
            if (_fadeLeft <= 0)
            {
                Array.Fill(_playing, ReadOnlyMemory<float>.Empty);
                _fadeLeft = -1;
            }
        }

        return lastBeat;
    }

    /// <summary>Beginnt einen Klick im Klang und in der Lautstärke von <paramref name="level"/>.</summary>
    private void Start(ClickLevel level)
    {
        if (_fadeLeft >= 0)
        {
            // Ein neuer Klick während des Ausblendens: Die alten verstummen, der neue klingt voll.
            Array.Fill(_playing, ReadOnlyMemory<float>.Empty);
            _fadeLeft = -1;
        }

        var voice = _nextVoice;
        _nextVoice = (_nextVoice + 1) % Voices;
        (_playing[voice], _playingGain[voice]) = level switch
        {
            ClickLevel.Subdivision => (_sound.Subdivision, _subdivisionGain),
            ClickLevel.Accent => (_sound.Accented, _accentGain),
            _ => (_sound.Normal, _gain),
        };
        _playingPosition[voice] = 0;
    }

    /// <summary>Mischt die klingenden Klicks in die Frames von <paramref name="from"/> bis vor <paramref name="to"/>.</summary>
    private void Mix(Span<float> buffer, int channels, int from, int to)
    {
        for (var voice = 0; voice < Voices; voice++)
        {
            var samples = _playing[voice].Span;
            var position = _playingPosition[voice];
            var gain = _playingGain[voice];
            var count = Math.Min(to - from, samples.Length - position);
            for (var i = 0; i < count; i++)
            {
                // Beim Stopp beginnt das Ausblenden am Anfang des Blocks.
                var fade = _fadeLeft < 0 ? 1f : Math.Max(0, _fadeLeft - (from + i)) / (float)FadeFrames;
                var sample = samples[position + i] * gain * fade;
                var frame = (from + i) * channels;
                for (var c = 0; c < channels; c++)
                {
                    buffer[frame + c] += sample;
                }
            }

            _playingPosition[voice] = position + Math.Max(0, count);
        }
    }
}
