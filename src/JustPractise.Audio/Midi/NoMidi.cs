namespace JustPractise.Audio.Midi;

/// <summary>Kein MIDI, z. B. unter macOS, solange es dort keinen Weg gibt (CoreMIDI bleibt der Community überlassen).</summary>
internal sealed class NoMidi : IMidi
{
    public event Action<MidiNote>? Received
    {
        add { }
        remove { }
    }

    public bool IsAvailable => false;

    public bool IsRunning => false;

    public bool StartListening() => false;

    public void StopListening()
    {
    }

    public bool TryRead(out MidiNote note)
    {
        note = default;
        return false;
    }

    public void UseInput(string? name)
    {
    }

    public IReadOnlyList<string> Inputs() => [];

    public IReadOnlyList<string> Outputs() => [];

    public bool Send(string output, byte status, byte data1, byte data2) => false;

    public void Dispose()
    {
    }
}
