using JustPractise.Audio.Player;

namespace JustPractise.Audio.Analysis;

/// <summary>
/// Liest eine decodierte Datei in Mono bei rund 11 kHz; höher braucht es für Tonart und Tempo nicht. Stück für Stück,
/// ohne große Arrays.
/// </summary>
internal sealed class MonoReader
{
    private const int Taps = 63;
    private const int ChunkFrames = 8192;

    private readonly DecodedAudio _audio;
    private readonly int _factor;
    private readonly double[] _filter = new double[Taps];
    private readonly float[] _input;
    private readonly float[] _mono = new float[ChunkFrames + Taps];
    private readonly float[] _output = new float[ChunkFrames];
    private long _frame;
    private int _skip;

    public MonoReader(DecodedAudio audio)
    {
        _audio = audio;
        _factor = Math.Max(1, (int)Math.Round(audio.SampleRate / 11025.0));
        _input = new float[ChunkFrames * audio.Channels];

        // Tiefpass (gefensterter Sinc) gegen Aliasing, etwas unter der halben neuen Rate.
        var cutoff = 0.9 / _factor;
        for (var i = 0; i < Taps; i++)
        {
            var x = i - (Taps / 2);
            var sinc = x == 0 ? cutoff : Math.Sin(Math.PI * cutoff * x) / (Math.PI * x);
            _filter[i] = sinc * (0.54 - (0.46 * Math.Cos(2 * Math.PI * i / (Taps - 1))));
        }
    }

    public int SampleRate => _audio.SampleRate / _factor;

    /// <summary>Die nächsten Samples, leer am Ende. Der Bereich gilt bis zum nächsten Aufruf.</summary>
    public ReadOnlySpan<float> Next()
    {
        while (true)
        {
            var frames = _audio.Read(_frame, _input) / _audio.Channels;
            if (frames == 0)
            {
                return [];
            }

            for (var i = 0; i < frames; i++)
            {
                var sum = 0f;
                for (var channel = 0; channel < _audio.Channels; channel++)
                {
                    sum += _input[(i * _audio.Channels) + channel];
                }

                _mono[Taps + i] = sum / _audio.Channels;
            }

            var written = 0;
            var position = _skip;
            for (; position < frames; position += _factor)
            {
                var value = 0.0;
                for (var i = 0; i < Taps; i++)
                {
                    value += _filter[i] * _mono[position + i + 1];
                }

                _output[written++] = (float)value;
            }

            _skip = position - frames;
            Array.Copy(_mono, frames, _mono, 0, Taps); // Anlauf des Filters für das nächste Stück
            _frame += frames;
            if (written > 0)
            {
                return _output.AsSpan(0, written);
            }
        }
    }
}
