namespace JustPractise.Audio.Tones;

/// <summary>
/// Spielt die Töne der Übungen in den Ausgabepuffer, in alle Kanäle gleich. Ein neuer Ton beginnt sofort; die
/// vorigen klingen auf den anderen Stimmen aus, statt hart abzureißen, auch wenn man auf der Klaviertastatur schnell tippt.
/// Auf Wunsch dämpft der neue Ton sie, damit z. B. die Töne einer Tonleiter nicht ineinander klingen.
/// </summary>
/// <remarks>Läuft auf dem Audio-Thread: keine Allokation, keine Sperre. Die Samples kommen fertig berechnet herein.</remarks>
public sealed class ToneVoice
{
    /// <summary>So lange braucht ein gedämpfter Ton, bis er verstummt: kurz, aber ohne Knacken.</summary>
    public static readonly TimeSpan Damping = TimeSpan.FromSeconds(0.06);

    private const int Voices = 6;
    private readonly float[]?[] _playing = new float[]?[Voices];
    private readonly int[] _position = new int[Voices];

    /// <summary>Wie laut jede Stimme noch ist, und um wie viel sie je Frame leiser wird; 0, solange sie nicht gedämpft wird.</summary>
    private readonly float[] _level = new float[Voices];
    private readonly float[] _damping = new float[Voices];
    private int _next;
    private float _gain = 1f;
    private float _targetGain = 1f;

    public bool IsPlaying
    {
        get
        {
            foreach (var samples in _playing)
            {
                if (samples is not null)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Die Lautstärke aller Töne; sie wechselt über einen Block hinweg, damit nichts knackt.</summary>
    public void SetVolume(double volumeDb) => _targetGain = Decibels.ToGain(volumeDb);

    /// <param name="dampingFrames">über so viele Frames verstummen die vorigen Töne; bei 0 klingen sie aus</param>
    public void Play(float[] samples, int dampingFrames = 0)
    {
        if (dampingFrames > 0)
        {
            for (var voice = 0; voice < Voices; voice++)
            {
                // Was schon verstummt, soll nicht langsamer verstummen.
                _damping[voice] = Math.Max(_damping[voice], 1f / dampingFrames);
            }
        }

        _playing[_next] = samples;
        _position[_next] = 0;
        _level[_next] = 1f;
        _damping[_next] = 0f;
        _next = (_next + 1) % Voices;
    }

    public void Render(Span<float> buffer, int channels)
    {
        var blockFrames = buffer.Length / channels;
        var gain = _gain;
        var gainStep = blockFrames > 0 ? (_targetGain - gain) / blockFrames : 0;
        _gain = _targetGain;
        for (var voice = 0; voice < Voices; voice++)
        {
            if (_playing[voice] is not { } samples)
            {
                continue;
            }

            var position = _position[voice];
            var level = _level[voice];
            var damping = _damping[voice];
            var frames = Math.Min(blockFrames, samples.Length - position);
            for (var frame = 0; frame < frames; frame++)
            {
                var value = samples[position + frame] * (gain + (frame * gainStep)) * Math.Max(0f, level - (frame * damping));
                for (var channel = 0; channel < channels; channel++)
                {
                    buffer[(frame * channels) + channel] += value;
                }
            }

            _position[voice] = position + frames;
            _level[voice] = level - (frames * damping);
            if (_position[voice] >= samples.Length || _level[voice] <= 0f)
            {
                _playing[voice] = null;
            }
        }
    }
}
