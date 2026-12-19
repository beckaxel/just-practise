using JustPractise.Audio.Midi;

namespace JustPractise.App.Tests.Exercises;

/// <summary>MIDI ohne Gerät: Der Test legt Noten in den Eingang und liest, was gesendet wurde.</summary>
internal sealed class FakeMidi : IMidi
{
    private readonly Queue<MidiNote> _incoming = new();

    public event Action<MidiNote>? Received;

    public List<string> Devices { get; } = [];

    public List<string> Sent { get; } = [];

    public bool IsAvailable { get; init; } = true;

    public bool IsRunning { get; private set; }

    public bool StartListening() => IsRunning = true;

    public void StopListening() => IsRunning = false;

    /// <summary>Eine Taste wird angeschlagen (und gleich wieder losgelassen).</summary>
    public void Press(int note)
    {
        Down(note);
        Up(note);
    }

    public void Down(int note) => Receive(new MidiNote(note, 90, On: true));

    public void Up(int note) => Receive(new MidiNote(note, 0, On: false));

    private void Receive(MidiNote note)
    {
        Received?.Invoke(note);
        _incoming.Enqueue(note);
    }

    public string? Input { get; private set; }

    public void UseInput(string? name) => Input = name;

    public bool TryRead(out MidiNote note) => _incoming.TryDequeue(out note);

    public List<string> Keyboards { get; } = [];

    public IReadOnlyList<string> Inputs() => [.. Keyboards];

    public IReadOnlyList<string> Outputs() => [.. Devices];

    public bool Send(string output, byte status, byte data1, byte data2)
    {
        if (!Devices.Contains(output))
        {
            return false;
        }

        Sent.Add($"{output} {status:X2} {data1}");
        return true;
    }

    public void Dispose()
    {
    }
}
