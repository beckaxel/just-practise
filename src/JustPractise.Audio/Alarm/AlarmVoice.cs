namespace JustPractise.Audio.Alarm;

/// <summary>Spielt den Klang des Übetimers, in alle Kanäle gleich. Was er ablöst oder anhält, blendet kurz aus.</summary>
/// <remarks>Läuft auf dem Audio-Thread: keine Allokation, keine Sperre. Die Samples kommen fertig berechnet herein.</remarks>
public sealed class AlarmVoice(int sampleRate)
{
    private const double ReleaseSeconds = 0.08;

    private readonly float _releaseStep = (float)(1 / (ReleaseSeconds * sampleRate));
    private float[]? _current;
    private int _position;
    private float[]? _leaving;
    private int _leavingPosition;
    private float _leavingGain;
    private float _gain = 1f;
    private float _targetGain = 1f;

    public bool IsPlaying => _current is not null || _leaving is not null;

    /// <summary>Wechselt über einen Block hinweg, damit nichts knackt.</summary>
    public void SetVolume(double volumeDb) => _targetGain = Decibels.ToGain(volumeDb);

    /// <summary>Beginnt den Klang; <c>null</c> hält nur den bisherigen an.</summary>
    public void Play(float[]? samples)
    {
        if (_current is not null)
        {
            (_leaving, _leavingPosition, _leavingGain) = (_current, _position, 1f);
        }

        (_current, _position) = (samples, 0);
    }

    public void Render(Span<float> buffer, int channels)
    {
        var frames = buffer.Length / channels;
        var gain = _gain;
        var gainStep = frames > 0 ? (_targetGain - gain) / frames : 0;
        _gain = _targetGain;
        if (!IsPlaying)
        {
            return;
        }

        for (var frame = 0; frame < frames; frame++)
        {
            var value = 0f;
            if (_current is { } current)
            {
                value += current[_position++];
                if (_position >= current.Length)
                {
                    _current = null;
                }
            }

            if (_leaving is { } leaving)
            {
                value += leaving[_leavingPosition++] * _leavingGain;
                _leavingGain -= _releaseStep;
                if (_leavingPosition >= leaving.Length || _leavingGain <= 0)
                {
                    _leaving = null;
                }
            }

            value *= gain + (frame * gainStep);
            for (var channel = 0; channel < channels; channel++)
            {
                buffer[(frame * channels) + channel] += value;
            }
        }
    }
}
