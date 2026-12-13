namespace JustPractise.Audio.Tones;

/// <summary>
/// Spielt Klaviertöne, die so lange klingen, wie ihre Taste gehalten wird, z. B. für ein MIDI-Keyboard ohne eigenen
/// Klang: mit Anschlagstärke, und beim Loslassen klingt der Ton kurz aus. Sind alle Stimmen belegt, weicht die älteste.
/// </summary>
/// <remarks>
/// Läuft auf dem Audio-Thread: keine Allokation, keine Sperre. Anders als <see cref="ToneVoice"/> verschiebt es die
/// Aufnahme erst beim Spielen auf ihre Tonhöhe; so klingt jede Taste sofort, ohne dass etwas vorberechnet wird.
/// </remarks>
public sealed class KeyVoice(int sampleRate)
{
    /// <summary>So lange klingt ein Ton nach dem Loslassen noch aus.</summary>
    public static readonly TimeSpan Release = TimeSpan.FromSeconds(0.2);

    private const int Voices = 16;
    private const double AttackSeconds = 0.002;

    private readonly Voice[] _voices = new Voice[Voices];
    private readonly float _attackStep = (float)(1 / (AttackSeconds * sampleRate));
    private readonly float _releaseStep = (float)(1 / (Release.TotalSeconds * sampleRate));
    private long _count;
    private float _gain = 1f;
    private float _targetGain = 1f;

    /// <summary>Die Verstärkung für eine Anschlagstärke von 1 bis 127; der stärkste Anschlag hat volle Lautstärke.</summary>
    public static float VelocityGain(int velocity) => MathF.Pow(Math.Clamp(velocity, 0, 127) / 127f, 1.5f);

    /// <summary>Die Lautstärke aller Töne; sie wechselt über einen Block hinweg, damit nichts knackt.</summary>
    public void SetVolume(double volumeDb) => _targetGain = Decibels.ToGain(volumeDb);

    /// <summary>Schlägt die Taste an; <paramref name="step"/> ist der Vorschub in der Aufnahme je Frame.</summary>
    public void Press(int key, int velocity, float[] samples, double step)
    {
        ReleaseKey(key);
        var chosen = 0;
        for (var i = 0; i < Voices; i++)
        {
            if (_voices[i].Samples is null)
            {
                chosen = i;
                break;
            }

            if (_voices[i].Started < _voices[chosen].Started)
            {
                chosen = i;
            }
        }

        _voices[chosen] = new Voice
        {
            Samples = samples,
            Step = step,
            Key = key,
            Gain = VelocityGain(velocity) * ToneSound.Amplitude,
            IsHeld = true,
            Started = ++_count,
        };
    }

    public void ReleaseKey(int key)
    {
        for (var i = 0; i < Voices; i++)
        {
            if (_voices[i].Key == key)
            {
                _voices[i].IsHeld = false;
            }
        }
    }

    public void ReleaseAll()
    {
        for (var i = 0; i < Voices; i++)
        {
            _voices[i].IsHeld = false;
        }
    }

    public void Render(Span<float> buffer, int channels)
    {
        var frames = buffer.Length / channels;
        var gainStep = frames > 0 ? (_targetGain - _gain) / frames : 0;
        for (var i = 0; i < Voices; i++)
        {
            ref var voice = ref _voices[i];
            if (voice.Samples is not { } samples)
            {
                continue;
            }

            // Die Aufnahme ist endlich: Wer länger hält, hört sie am Ende ausklingen.
            var fadeFrom = samples.Length - (voice.Step / _releaseStep);
            for (var frame = 0; frame < frames; frame++)
            {
                var falling = !voice.IsHeld || voice.Position >= fadeFrom;
                voice.Envelope = falling ? voice.Envelope - _releaseStep : Math.Min(1, voice.Envelope + _attackStep);
                if (voice.Envelope <= 0 || voice.Position >= samples.Length)
                {
                    voice.Samples = null;
                    break;
                }

                var value = ToneSound.Interpolate(samples, voice.Position) * voice.Envelope * voice.Gain * (_gain + (frame * gainStep));
                voice.Position += voice.Step;
                for (var channel = 0; channel < channels; channel++)
                {
                    buffer[(frame * channels) + channel] += (float)value;
                }
            }
        }

        _gain = _targetGain;
    }

    private struct Voice
    {
        public float[]? Samples;
        public double Position;
        public double Step;
        public int Key;
        public float Gain;
        public float Envelope;
        public bool IsHeld;
        public long Started;
    }
}
