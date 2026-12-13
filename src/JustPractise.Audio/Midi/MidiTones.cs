namespace JustPractise.Audio.Midi;

/// <summary>
/// Spielt einzelne Töne auf einem MIDI-Gerät, z. B. den Grundton der Intervallübung auf einem E-Piano: Note-on und nach
/// <paramref name="length"/> das Note-off. Ein neuer Ton beendet den vorigen. Merkt sich, was es gespielt hat, damit
/// ein Gerät mit MIDI Thru die Übung nicht mit ihren eigenen Tönen antworten lässt (<see cref="IsEcho"/>).
/// </summary>
/// <remarks>Aufrufe vom UI-Thread; das Note-off kommt von einem Timer. Eine Sperre hält beide auseinander.</remarks>
public sealed class MidiTones(IMidi midi, TimeProvider time, TimeSpan length) : IDisposable
{
    /// <summary>Die Anschlagstärke der Töne bei 0 dB: deutlich, aber nicht laut.</summary>
    public const byte Velocity = 80;

    /// <summary>So lange nach dem Anschlag kann ein Echo kommen; danach hat jemand den Ton selbst gespielt.</summary>
    private static readonly TimeSpan EchoWindow = TimeSpan.FromMilliseconds(300);

    private readonly Lock _lock = new();
    private ITimer? _timer;
    private string? _output;
    private int _note = -1;
    private int _lastNote = -1;
    private long _echoUntil = long.MinValue;

    /// <summary>Die Geräte, die MIDI annehmen.</summary>
    public IReadOnlyList<string> Outputs()
    {
        lock (_lock)
        {
            return midi.IsAvailable ? midi.Outputs() : [];
        }
    }

    /// <summary>
    /// Die Anschlagstärke für eine Lautstärke in dB. Die Lautstärke eines Klangerzeugers wächst etwa mit dem Quadrat
    /// der Anschlagstärke; die des Geräts selbst bleibt, wie sie dort eingestellt ist.
    /// </summary>
    public static byte VelocityFor(double volumeDb) => (byte)Math.Clamp(Math.Round(Velocity * Math.Pow(10, volumeDb / 40)), 1, 127);

    /// <summary>Spielt <paramref name="note"/> auf <paramref name="output"/>. Gibt zurück, ob es das Gerät gab.</summary>
    public bool Play(string output, int note, double volumeDb = 0)
    {
        ArgumentNullException.ThrowIfNull(output);
        lock (_lock)
        {
            ReleaseLocked();
            if (!midi.IsAvailable || !midi.Send(output, 0x90, (byte)Math.Clamp(note, 0, 127), VelocityFor(volumeDb)))
            {
                return false;
            }

            _output = output;
            _note = Math.Clamp(note, 0, 127);
            _lastNote = _note;
            _echoUntil = time.GetTimestamp() + (long)(EchoWindow.TotalSeconds * time.TimestampFrequency);
            _timer = time.CreateTimer(_ => Release(), null, length, Timeout.InfiniteTimeSpan);
            return true;
        }
    }

    /// <summary>Ob eine empfangene Note das Echo eines eben gespielten Tons sein kann.</summary>
    public bool IsEcho(int note)
    {
        lock (_lock)
        {
            return note == _lastNote && time.GetTimestamp() < _echoUntil;
        }
    }

    private void Release()
    {
        lock (_lock)
        {
            ReleaseLocked();
        }
    }

    private void ReleaseLocked()
    {
        _timer?.Dispose();
        _timer = null;
        if (_output is { } output && _note >= 0)
        {
            _ = midi.Send(output, 0x80, (byte)_note, 0);
        }

        _output = null;
        _note = -1;
    }

    public void Dispose() => Release();
}
