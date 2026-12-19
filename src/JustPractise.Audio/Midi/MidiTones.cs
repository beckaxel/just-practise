namespace JustPractise.Audio.Midi;

/// <summary>
/// Spielt einzelne Töne oder Akkorde auf einem MIDI-Gerät, z. B. den Grundton der Intervallübung auf einem E-Piano: Note-on und nach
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

    /// <summary>Haltepedal, „All Sound Off“ und „All Notes Off“, jeweils mit dem Wert 0.</summary>
    private static readonly byte[] SilencingControllers = [64, 120, 123];

    private readonly Lock _lock = new();
    private ITimer? _timer;
    private string? _output;
    private IReadOnlyList<int> _notes = [];
    private IReadOnlyList<int> _lastNotes = [];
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

    /// <summary>Spielt einen Ton auf <paramref name="output"/>. Gibt zurück, ob es das Gerät gab.</summary>
    public bool Play(string output, int note, double volumeDb = 0) => Play(output, [note], volumeDb);

    /// <summary>Spielt Töne zugleich auf <paramref name="output"/>. Gibt zurück, ob es das Gerät gab.</summary>
    public bool Play(string output, IReadOnlyList<int> notes, double volumeDb = 0)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(notes);
        lock (_lock)
        {
            ReleaseLocked();
            if (!midi.IsAvailable)
            {
                return false;
            }

            var sent = new List<int>(notes.Count);
            foreach (var note in notes.Select(note => Math.Clamp(note, 0, 127)))
            {
                if (midi.Send(output, 0x90, (byte)note, VelocityFor(volumeDb)))
                {
                    sent.Add(note);
                }
            }

            if (sent.Count == 0)
            {
                return false;
            }

            _output = output;
            _notes = sent;
            _lastNotes = sent;
            _echoUntil = time.GetTimestamp() + (long)(EchoWindow.TotalSeconds * time.TimestampFrequency);
            _timer = time.CreateTimer(_ => Release(), null, length, Timeout.InfiniteTimeSpan);
            return true;
        }
    }

    /// <summary>
    /// Beendet alles, was auf irgendeinem Gerät noch klingt, falls ein Note-off verloren ging: auf allen Kanälen Pedal
    /// los, „All Sound Off“ und „All Notes Off“. Manche Geräte kennen diese Nachrichten nicht; deshalb kommt auf dem Kanal
    /// der App zusätzlich für jede Taste ein Note-off. Das dauert etwas, also nicht auf dem UI-Thread aufrufen.
    /// </summary>
    public void Panic()
    {
        lock (_lock)
        {
            ReleaseLocked();
            if (!midi.IsAvailable)
            {
                return;
            }

            foreach (var output in midi.Outputs())
            {
                for (var channel = 0; channel < 16; channel++)
                {
                    foreach (var controller in SilencingControllers)
                    {
                        _ = midi.Send(output, (byte)(0xB0 | channel), controller, 0);
                    }
                }

                for (var note = 0; note < 128; note++)
                {
                    _ = midi.Send(output, 0x80, (byte)note, 0);
                }
            }
        }
    }

    /// <summary>Ob eine empfangene Note das Echo eines eben gespielten Tons sein kann.</summary>
    public bool IsEcho(int note)
    {
        lock (_lock)
        {
            return _lastNotes.Contains(note) && time.GetTimestamp() < _echoUntil;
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
        if (_output is { } output)
        {
            foreach (var note in _notes)
            {
                _ = midi.Send(output, 0x80, (byte)note, 0);
            }
        }

        _output = null;
        _notes = [];
    }

    public void Dispose() => Release();
}
