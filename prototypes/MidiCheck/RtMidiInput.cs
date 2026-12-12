using System.Diagnostics;
using System.Runtime.InteropServices;

namespace JustPractise.Prototypes.MidiCheck;

/// <summary>
/// MIDI über RtMidi (C++, ALSA/WinMM/CoreMIDI) und seine C-Schnittstelle. Ein RtMidiIn öffnet genau einen Port,
/// also gibt es eine Instanz je Gerät, jede mit eigenem Empfangs-Thread. RtMidi meldet An- und Abstecken nicht:
/// Wie bei WinMM vergleicht ein Thread jede Sekunde die Liste und öffnet bei einer Änderung alles neu.
/// </summary>
internal sealed unsafe class RtMidiInput(MidiSink sink, bool includeThrough) : IMidiInput
{
    private const int MaxDevices = 32;
    private static readonly MidiParser?[] Parsers = new MidiParser?[MaxDevices];

    private readonly List<nint> _open = [];
    private nint _probe;
    private List<string> _names = [];
    private Thread? _thread;
    private volatile bool _stop;

    public string Name => "rtmidi (RtMidi über seine C-Schnittstelle)";

    public void Start()
    {
        _probe = RtMidi.rtmidi_in_create(0, "just practise MidiCheck (Liste)", 100);
        RtMidi.Check(_probe, "rtmidi_in_create");
        sink.Device($"RtMidi {Marshal.PtrToStringUTF8(RtMidi.rtmidi_get_version())}");
        _names = Names();
        OpenAll(_names);
        _thread = new Thread(Watch) { IsBackground = true, Name = "RtMidi watch" };
        _thread.Start();
    }

    private void Watch()
    {
        while (!_stop)
        {
            Thread.Sleep(1000);
            var names = Names();
            if (names.SequenceEqual(_names))
            {
                continue;
            }

            foreach (var name in names.Except(_names))
            {
                sink.Device($"angesteckt: {name}");
            }

            foreach (var name in _names.Except(names))
            {
                sink.Device($"abgezogen: {name}");
            }

            CloseAll();
            _names = names;
            OpenAll(names);
        }
    }

    /// <summary>Die Namen aller Eingänge in RtMidis Reihenfolge; ausgelassene stehen als null da, damit die Nummern stimmen.</summary>
    private List<string> Names()
    {
        var names = new List<string>();
        var count = RtMidi.rtmidi_get_port_count(_probe);
        var buffer = stackalloc byte[256];
        for (var port = 0u; port < count; port++)
        {
            var length = 256;
            _ = RtMidi.rtmidi_get_port_name(_probe, port, buffer, &length);
            names.Add(Marshal.PtrToStringUTF8((nint)buffer) ?? $"Port {port}");
        }

        return names;
    }

    private bool Wanted(string name) =>
        (includeThrough || !name.StartsWith("Midi Through", StringComparison.Ordinal))
        && !name.StartsWith("just practise MidiCheck", StringComparison.Ordinal);

    private void OpenAll(List<string> names)
    {
        for (var port = 0; port < Math.Min(names.Count, MaxDevices); port++)
        {
            if (!Wanted(names[port]))
            {
                continue;
            }

            var input = RtMidi.rtmidi_in_create(0, "just practise MidiCheck", 100);
            if (!RtMidi.Ok(input, out var error))
            {
                sink.Device($"rtmidi_in_create: {error}");
                continue;
            }

            Parsers[port] = new MidiParser(names[port], sink);
            RtMidi.rtmidi_in_ignore_types(input, midiSysex: 1, midiTime: 1, midiSense: 1);
            RtMidi.rtmidi_in_set_callback(input, &Callback, port);
            RtMidi.rtmidi_open_port(input, (uint)port, "in");
            if (!RtMidi.Ok(input, out error))
            {
                sink.Device($"öffnen von {names[port]} fehlgeschlagen: {error}");
                RtMidi.rtmidi_in_free(input);
                continue;
            }

            _open.Add(input);
            sink.Device($"verbunden: {names[port]}");
        }
    }

    private void CloseAll()
    {
        foreach (var input in _open)
        {
            RtMidi.rtmidi_in_cancel_callback(input);
            RtMidi.rtmidi_close_port(input);
            RtMidi.rtmidi_in_free(input);
        }

        _open.Clear();
    }

    [UnmanagedCallersOnly]
    private static void Callback(double timeStamp, byte* message, nuint size, nint userData) =>
        Parsers[userData]?.Feed(new ReadOnlySpan<byte>(message, (int)size), Stopwatch.GetTimestamp());

    public void Dispose()
    {
        _stop = true;
        _thread?.Join();
        CloseAll();
        if (_probe != 0)
        {
            RtMidi.rtmidi_in_free(_probe);
            _probe = 0;
        }
    }
}

/// <summary>Die C-Schnittstelle von RtMidi 6 (rtmidi_c.h).</summary>
internal static unsafe partial class RtMidi
{
    private const string Lib = "rtmidi";

    /// <summary>struct RtMidiWrapper { void* ptr; void* data; bool ok; const char* msg; }</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Wrapper
    {
        public nint Ptr;
        public nint Data;
        public byte Ok;
        public nint Message;
    }

    public static bool Ok(nint device, out string error)
    {
        var wrapper = (Wrapper*)device;
        error = wrapper->Ok != 0 ? "" : Marshal.PtrToStringUTF8(wrapper->Message) ?? "unbekannter Fehler";
        return wrapper->Ok != 0;
    }

    public static void Check(nint device, string what)
    {
        if (device == 0)
        {
            throw new InvalidOperationException($"{what}: null");
        }

        if (!Ok(device, out var error))
        {
            throw new InvalidOperationException($"{what}: {error}");
        }
    }

    [LibraryImport(Lib)]
    public static partial nint rtmidi_get_version();

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint rtmidi_in_create(int api, string clientName, uint queueSizeLimit);

    [LibraryImport(Lib)]
    public static partial void rtmidi_in_free(nint device);

    [LibraryImport(Lib)]
    public static partial uint rtmidi_get_port_count(nint device);

    [LibraryImport(Lib)]
    public static partial int rtmidi_get_port_name(nint device, uint port, byte* buffer, int* length);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial void rtmidi_open_port(nint device, uint port, string name);

    [LibraryImport(Lib)]
    public static partial void rtmidi_close_port(nint device);

    [LibraryImport(Lib)]
    public static partial void rtmidi_in_set_callback(
        nint device, delegate* unmanaged<double, byte*, nuint, nint, void> callback, nint userData);

    [LibraryImport(Lib)]
    public static partial void rtmidi_in_cancel_callback(nint device);

    [LibraryImport(Lib)]
    public static partial void rtmidi_in_ignore_types(nint device, byte midiSysex, byte midiTime, byte midiSense);
}
