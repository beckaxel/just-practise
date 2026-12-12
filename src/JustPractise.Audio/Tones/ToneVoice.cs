namespace JustPractise.Audio.Tones;

/// <summary>
/// Spielt die Töne der Übungen in den Ausgabepuffer, in alle Kanäle gleich. Ein neuer Ton beginnt sofort; der vorige
/// klingt auf der zweiten Stimme aus, statt hart abzureißen.
/// </summary>
/// <remarks>Läuft auf dem Audio-Thread: keine Allokation, keine Sperre. Die Samples kommen fertig berechnet herein.</remarks>
public sealed class ToneVoice
{
    private const int Voices = 2;
    private readonly float[]?[] _playing = new float[]?[Voices];
    private readonly int[] _position = new int[Voices];
    private int _next;

    public bool IsPlaying => _playing[0] is not null || _playing[1] is not null;

    public void Play(float[] samples)
    {
        _playing[_next] = samples;
        _position[_next] = 0;
        _next = (_next + 1) % Voices;
    }

    public void Render(Span<float> buffer, int channels)
    {
        for (var voice = 0; voice < Voices; voice++)
        {
            if (_playing[voice] is not { } samples)
            {
                continue;
            }

            var position = _position[voice];
            var frames = Math.Min(buffer.Length / channels, samples.Length - position);
            for (var frame = 0; frame < frames; frame++)
            {
                var value = samples[position + frame];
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
