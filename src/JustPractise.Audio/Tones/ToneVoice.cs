namespace JustPractise.Audio.Tones;

/// <summary>
/// Spielt die Töne der Übungen in den Ausgabepuffer, in alle Kanäle gleich. Ein neuer Ton beginnt sofort; die
/// vorigen klingen auf den anderen Stimmen aus, statt hart abzureißen, auch wenn man auf der Klaviertastatur schnell tippt.
/// </summary>
/// <remarks>Läuft auf dem Audio-Thread: keine Allokation, keine Sperre. Die Samples kommen fertig berechnet herein.</remarks>
public sealed class ToneVoice
{
    private const int Voices = 6;
    private readonly float[]?[] _playing = new float[]?[Voices];
    private readonly int[] _position = new int[Voices];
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

    public void Play(float[] samples)
    {
        _playing[_next] = samples;
        _position[_next] = 0;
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
            var frames = Math.Min(blockFrames, samples.Length - position);
            for (var frame = 0; frame < frames; frame++)
            {
                var value = samples[position + frame] * (gain + (frame * gainStep));
                for (var channel = 0; channel < channels; channel++)
                {
                    buffer[(frame * channels) + channel] += value;
                }
            }

            _position[voice] = position + frames;
            if (_position[voice] >= samples.Length)
            {
                _playing[voice] = null;
            }
        }
    }
}
