using System.Collections.Concurrent;
using System.Diagnostics;

namespace JustPractise.Prototypes.MidiCheck;

/// <summary>Ein Tastenanschlag oder das Loslassen; der Zeitstempel kommt von <see cref="Stopwatch"/>, beim Empfang genommen.</summary>
internal readonly record struct NoteEvent(long Received, string Source, byte Channel, byte Note, byte Velocity, bool On);

/// <summary>Was ein Backend über Geräte meldet: angesteckt, abgezogen, geöffnet, Fehler.</summary>
internal readonly record struct DeviceEvent(long Received, string Text);

/// <summary>
/// Der Weg vom Empfangs-Thread zur Oberfläche: ohne Sperren (ConcurrentQueue hängt ohne Lock an) und ohne Speicher je
/// Ton, solange der Abnehmer mitkommt. Zählt, was ignoriert wurde.
/// </summary>
internal sealed class MidiSink
{
    private readonly ConcurrentQueue<NoteEvent> _notes = new();
    private readonly ConcurrentQueue<DeviceEvent> _devices = new();
    private long _ignored;

    public long Ignored => Interlocked.Read(ref _ignored);

    public void Note(in NoteEvent note) => _notes.Enqueue(note);

    public void Device(string text) => _devices.Enqueue(new DeviceEvent(Stopwatch.GetTimestamp(), text));

    public void Ignore() => Interlocked.Increment(ref _ignored);

    public bool TryNote(out NoteEvent note) => _notes.TryDequeue(out note);

    public bool TryDevice(out DeviceEvent device) => _devices.TryDequeue(out device);
}

/// <summary>
/// Liest rohe MIDI-Bytes eines Geräts, mit Running Status: Ein Datenbyte ohne Statusbyte davor gilt für den letzten
/// Kanalstatus. Note-on mit Anschlagstärke 0 ist Note-off. System-Realtime (Clock, Active Sensing) darf mitten in
/// einer Nachricht stehen und ändert den Status nicht; Pedal, Controller und alles andere wird gezählt und ignoriert.
/// Ein Parser gehört zu genau einem Gerät und wird nur von dessen Empfangs-Thread benutzt.
/// </summary>
internal sealed class MidiParser(string source, MidiSink sink)
{
    private byte _status;
    private byte _first;
    private int _have;

    public void Feed(ReadOnlySpan<byte> bytes, long received)
    {
        foreach (var b in bytes)
        {
            Feed(b, received);
        }
    }

    public void Feed(byte b, long received)
    {
        if (b >= 0xF8)
        {
            sink.Ignore(); // System-Realtime: Clock, Start, Active Sensing ...
            return;
        }

        if (b >= 0x80)
        {
            // Statusbyte. System Common (0xF0-0xF7) beendet den Running Status.
            _status = b < 0xF0 ? b : (byte)0;
            _have = 0;
            if (b >= 0xF0)
            {
                sink.Ignore();
            }

            return;
        }

        if (_status == 0)
        {
            return; // Daten von SysEx oder ohne Status
        }

        var length = (_status & 0xF0) is 0xC0 or 0xD0 ? 1 : 2;
        if (_have == 0 && length == 2)
        {
            _first = b;
            _have = 1;
            return;
        }

        _have = 0; // Status bleibt: Running Status
        Message(_status, length == 2 ? _first : b, length == 2 ? b : (byte)0, received);
    }

    /// <summary>Eine vollständige Kanalnachricht, z. B. von WinMM oder ALSA, die schon zerlegt liefern.</summary>
    public void Message(byte status, byte data1, byte data2, long received)
    {
        var channel = (byte)((status & 0x0F) + 1);
        switch (status & 0xF0)
        {
            case 0x90:
                sink.Note(new NoteEvent(received, source, channel, data1, data2, On: data2 > 0));
                break;
            case 0x80:
                sink.Note(new NoteEvent(received, source, channel, data1, data2, On: false));
                break;
            default:
                sink.Ignore(); // Pedal (Controller 64), andere Controller, Pitch Bend, Aftertouch ...
                break;
        }
    }
}

/// <summary>Ein Weg, MIDI zu empfangen. Startet seinen eigenen Empfang und meldet alles über die <see cref="MidiSink"/>.</summary>
internal interface IMidiInput : IDisposable
{
    string Name { get; }

    void Start();
}
