namespace JustPractise.Audio.Analysis;

/// <summary>Zerlegt einen Strom von Samples in überlappende Fenster fester Länge.</summary>
internal sealed class Frames(int size, int hop)
{
    private readonly float[] _buffer = new float[size];
    private int _filled;

    /// <summary>Nimmt Samples auf und ruft <paramref name="frame"/> für jedes volle Fenster auf.</summary>
    public void Append(ReadOnlySpan<float> samples, Action<float[]> frame)
    {
        while (samples.Length > 0)
        {
            var count = Math.Min(samples.Length, size - _filled);
            samples[..count].CopyTo(_buffer.AsSpan(_filled));
            samples = samples[count..];
            _filled += count;
            if (_filled == size)
            {
                frame(_buffer);
                _buffer.AsSpan(hop).CopyTo(_buffer);
                _filled = size - hop;
            }
        }
    }
}
