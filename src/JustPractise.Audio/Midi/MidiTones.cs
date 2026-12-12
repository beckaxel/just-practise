namespace JustPractise.Audio.Midi;

/// <summary>
/// Spielt einzelne Töne auf einem MIDI-Gerät, z. B. den Grundton der Intervallübung auf einem E-Piano: Note-on und nach
/// <paramref name="length"/> das Note-off. Ein neuer Ton beendet den vorigen. Merkt sich, was es gespielt hat, damit
/// ein Gerät mit MIDI Thru die Übung nicht mit ihren eigenen Tönen antworten lässt (<see cref="IsEcho"/>).
/// </summary>
/// <remarks>Aufrufe vom UI-Thread; das Note-off kommt von einem Timer. Eine Sperre hält beide auseinander.</remarks>
public sealed class MidiTones(IMidi midi, TimeProvider time, TimeSpan length) : IDisposable
{
    /// <summary>Die Anschlagstärke der Töne: deutlich, aber nicht laut.</summary>
    public const byte Velocity = 80;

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

    /// <summary>Spielt <paramref name="note"/> auf <paramref name="output"/>. Gibt zurück, ob es das Gerät gab.</summary>
    public bool Play(string output, int note)
    {
        ArgumentNullException.ThrowIfNull(output);
        lock (_lock)
        {
            ReleaseLocked();
            if (!midi.IsAvailable || !midi.Send(output, 0x90, (byte)Math.Clamp(note, 0, 127), Velocity))
            {
                return false;
            }

            _output = output;
            _note = Math.Clamp(note, 0, 127);
            _lastNote = _note;
            _echoUntil = time.GetTimestamp() + (long)((length.TotalSeconds + 0.5) * time.TimestampFrequency);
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
