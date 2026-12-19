namespace JustPractise.Audio.Midi;

/// <summary>
/// Welche MIDI-Geräte gerade angeschlossen sind, für die Anzeige. Fragt einmal pro Sekunde nach, außerhalb des
/// UI-Threads, denn das System kann sich dafür Zeit lassen.
/// </summary>
public sealed class MidiDevices : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private readonly IMidi _midi;
    private readonly Lock _lock = new();
    private readonly ITimer _timer;
    private IReadOnlyList<string> _inputs = [];
    private IReadOnlyList<string> _outputs = [];
    private bool _disposed;

    public MidiDevices(IMidi midi, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(midi);
        ArgumentNullException.ThrowIfNull(time);
        _midi = midi;
        _timer = time.CreateTimer(_ => Refresh(), null, TimeSpan.Zero, Interval);
    }

    /// <summary>Geräte, die MIDI senden. Bleibt dieselbe Liste, solange sich nichts ändert.</summary>
    public IReadOnlyList<string> Inputs => Volatile.Read(ref _inputs);

    /// <summary>Geräte, die MIDI annehmen. Bleibt dieselbe Liste, solange sich nichts ändert.</summary>
    public IReadOnlyList<string> Outputs => Volatile.Read(ref _outputs);

    public void Refresh()
    {
        // Dauert eine Abfrage länger als der Takt, fällt die nächste aus.
        if (!_lock.TryEnter())
        {
            return;
        }

        try
        {
            if (_disposed || !_midi.IsAvailable)
            {
                return;
            }

            Update(ref _inputs, _midi.Inputs());
            Update(ref _outputs, _midi.Outputs());
        }
        finally
        {
            _lock.Exit();
        }
    }

    private static void Update(ref IReadOnlyList<string> known, IReadOnlyList<string> now)
    {
        if (!known.SequenceEqual(now))
        {
            Volatile.Write(ref known, now);
        }
    }

    public void Dispose()
    {
        _timer.Dispose();
        lock (_lock)
        {
            _disposed = true;
        }
    }
}
