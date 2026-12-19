using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace JustPractise.Audio.Midi;

/// <summary>
/// MIDI unter Windows über WinMM (<c>winmm.dll</c>), direkt per P/Invoke (Prüfpunkt 11). WinMM meldet An- und
/// Abstecken nicht: Ein eigener Thread vergleicht jede Sekunde die Namen der Eingänge und öffnet bei einer Änderung
/// alle neu, denn die Nummern verschieben sich dabei. Ein Gerät, das verschwindet, gibt seine gehaltenen Tasten frei.
/// Einträge, deren Angaben WinMM nicht liefert (nach dem Abziehen bleibt einer ohne Treiber stehen), zählen nicht.
/// </summary>
internal sealed unsafe class WinMmMidi : IMidi
{
    private const int MaxDevices = 32;
    private static readonly TimeSpan WatchInterval = TimeSpan.FromSeconds(1);

    // Die Rückruf-Funktion ist statisch und findet ihren Parser über die Nummer im Feld dwInstance; es gibt nur einen
    // Eingang in der App. Das Feld wird nur getauscht, während kein Gerät offen ist.
    private static MidiParser?[] s_parsers = new MidiParser?[MaxDevices];

    private readonly ConcurrentQueue<MidiNote> _notes = new();
    private readonly Action<MidiNote> _enqueue;
    private readonly Dictionary<string, MidiParser> _parsers = []; // nur der Beobachter-Thread
    private readonly List<nint> _open = [];
    private string[] _names = [];
    private string? _input;
    private Thread? _thread;
    private readonly ManualResetEventSlim _stop = new();

    private nint _out;
    private string? _outName;

    public WinMmMidi() => _enqueue = note =>
    {
        Received?.Invoke(note);
        _notes.Enqueue(note);
    };

    public event Action<MidiNote>? Received;

    public bool IsAvailable { get; private set; } = true;

    public bool IsRunning => _thread is not null;

    public bool StartListening()
    {
        if (_thread is not null)
        {
            return true;
        }

        try
        {
            _names = InputNames();
        }
        catch (DllNotFoundException)
        {
            IsAvailable = false;
            return false;
        }

        OpenAll();
        _stop.Reset();
        _thread = new Thread(Watch) { IsBackground = true, Name = "MIDI in (WinMM)" };
        _thread.Start();
        return true;
    }

    public void StopListening()
    {
        if (_thread is null)
        {
            return;
        }

        _stop.Set();
        _thread.Join();
        _thread = null;
        CloseAll();
        _parsers.Clear();
        _notes.Clear();
    }

    public void UseInput(string? name)
    {
        if (name == _input)
        {
            return;
        }

        var running = IsRunning;
        StopListening();
        _input = name; // nur, während kein Empfangs-Thread läuft
        if (running)
        {
            _ = StartListening();
        }
    }

    public bool TryRead(out MidiNote note) => _notes.TryDequeue(out note);

    public IReadOnlyList<string> Inputs()
    {
        try
        {
            return InputNames();
        }
        catch (DllNotFoundException)
        {
            IsAvailable = false;
            return [];
        }
    }

    public IReadOnlyList<string> Outputs()
    {
        try
        {
            var names = new List<string>();
            var count = WinMm.midiOutGetNumDevs();
            for (var id = 0u; id < count; id++)
            {
                WinMm.MidiOutCaps caps;
                if (WinMm.midiOutGetDevCapsW(id, &caps, (uint)sizeof(WinMm.MidiOutCaps)) == 0)
                {
                    names.Add(new string(caps.Name).Trim());
                }
            }

            return names;
        }
        catch (DllNotFoundException)
        {
            IsAvailable = false;
            return [];
        }
    }

    public bool Send(string output, byte status, byte data1, byte data2)
    {
        var message = status | ((uint)data1 << 8) | ((uint)data2 << 16);
        if (_out != 0 && _outName == output && WinMm.midiOutShortMsg(_out, message) == 0)
        {
            return true;
        }

        // Anderes Gerät oder das alte ist weg (die Nummern verschieben sich): neu öffnen.
        CloseOutput();
        var id = Outputs().ToList().IndexOf(output);
        if (id < 0 || WinMm.midiOutOpen(out _out, (uint)id, 0, 0, 0) != 0)
        {
            _out = 0;
            return false;
        }

        _outName = output;
        return WinMm.midiOutShortMsg(_out, message) == 0;
    }

    private void Watch()
    {
        while (!_stop.Wait(WatchInterval))
        {
            if (Same(_names))
            {
                continue;
            }

            var names = InputNames();
            CloseAll();
            foreach (var gone in _names.Except(names))
            {
                if (_parsers.Remove(gone, out var parser))
                {
                    parser.ReleaseAll();
                }
            }

            _names = names;
            OpenAll();
        }
    }

    /// <summary>Vergleicht die Eingänge mit den bekannten Namen, ohne Speicher anzulegen.</summary>
    private static bool Same(string[] names)
    {
        var count = Math.Min(WinMm.midiInGetNumDevs(), MaxDevices);
        var index = 0;
        for (var id = 0u; id < count; id++)
        {
            WinMm.MidiInCaps caps;
            if (WinMm.midiInGetDevCapsW(id, &caps, (uint)sizeof(WinMm.MidiInCaps)) != 0)
            {
                continue;
            }

            var name = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(caps.Name).Trim();
            if (index >= names.Length || !name.SequenceEqual(names[index]))
            {
                return false;
            }

            index++;
        }

        return index == names.Length;
    }

    /// <summary>Die Namen der Eingänge in der Reihenfolge ihrer Nummern; ohne Angaben ist ein Eintrag leer.</summary>
    private static string[] InputNames()
    {
        var count = Math.Min(WinMm.midiInGetNumDevs(), MaxDevices);
        var names = new List<string>();
        for (var id = 0u; id < count; id++)
        {
            WinMm.MidiInCaps caps;
            if (WinMm.midiInGetDevCapsW(id, &caps, (uint)sizeof(WinMm.MidiInCaps)) == 0)
            {
                names.Add(new string(caps.Name).Trim());
            }
        }

        return [.. names];
    }

    private void OpenAll()
    {
        var parsers = new MidiParser?[MaxDevices];
        var count = Math.Min(WinMm.midiInGetNumDevs(), MaxDevices);
        for (var id = 0u; id < count; id++)
        {
            WinMm.MidiInCaps caps;
            if (WinMm.midiInGetDevCapsW(id, &caps, (uint)sizeof(WinMm.MidiInCaps)) != 0)
            {
                continue;
            }

            var name = new string(caps.Name).Trim();
            if (_input is not null && name != _input)
            {
                continue;
            }

            if (!_parsers.TryGetValue(name, out var parser))
            {
                parser = new MidiParser(_enqueue);
                _parsers[name] = parser;
            }

            parsers[id] = parser;
        }

        s_parsers = parsers;
        for (var id = 0u; id < count; id++)
        {
            if (parsers[id] is null)
            {
                continue;
            }

            // Ein Gerät, das ein anderes Programm exklusiv hält, bleibt einfach zu.
            if (WinMm.midiInOpen(out var handle, id, (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint, void>)&Callback, (nint)id, WinMm.CallbackFunction) != 0)
            {
                continue;
            }

            _ = WinMm.midiInStart(handle);
            _open.Add(handle);
        }
    }

    private void CloseAll()
    {
        foreach (var handle in _open)
        {
            _ = WinMm.midiInStop(handle);
            _ = WinMm.midiInReset(handle);
            _ = WinMm.midiInClose(handle);
        }

        _open.Clear();
    }

    private void CloseOutput()
    {
        if (_out != 0)
        {
            _ = WinMm.midiOutReset(_out);
            _ = WinMm.midiOutClose(_out);
            _out = 0;
        }

        _outName = null;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void Callback(nint handle, uint message, nint instance, nint param1, nint param2)
    {
        if (message == WinMm.MimData && (uint)instance < MaxDevices)
        {
            var data = (uint)param1;
            s_parsers[instance]?.Message((byte)data, (byte)(data >> 8), (byte)(data >> 16));
        }
    }

    public void Dispose()
    {
        StopListening();
        CloseOutput();
        _stop.Dispose();
    }
}

/// <summary>Die Teile von winmm.dll, die MIDI braucht.</summary>
internal static unsafe partial class WinMm
{
    private const string Lib = "winmm.dll";

    public const uint CallbackFunction = 0x00030000;
    public const uint MimData = 0x3C3;

    [StructLayout(LayoutKind.Sequential)]
    public struct MidiInCaps
    {
        public ushort Mid;
        public ushort Pid;
        public uint DriverVersion;
        public fixed char Name[32];
        public uint Support;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MidiOutCaps
    {
        public ushort Mid;
        public ushort Pid;
        public uint DriverVersion;
        public fixed char Name[32];
        public ushort Technology;
        public ushort Voices;
        public ushort Notes;
        public ushort ChannelMask;
        public uint Support;
    }

    [LibraryImport(Lib)]
    public static partial uint midiInGetNumDevs();

    [LibraryImport(Lib)]
    public static partial uint midiInGetDevCapsW(nuint id, MidiInCaps* caps, uint size);

    [LibraryImport(Lib)]
    public static partial uint midiInOpen(out nint handle, uint id, nint callback, nint instance, uint flags);

    [LibraryImport(Lib)]
    public static partial uint midiInStart(nint handle);

    [LibraryImport(Lib)]
    public static partial uint midiInStop(nint handle);

    [LibraryImport(Lib)]
    public static partial uint midiInReset(nint handle);

    [LibraryImport(Lib)]
    public static partial uint midiInClose(nint handle);

    [LibraryImport(Lib)]
    public static partial uint midiOutGetNumDevs();

    [LibraryImport(Lib)]
    public static partial uint midiOutGetDevCapsW(nuint id, MidiOutCaps* caps, uint size);

    [LibraryImport(Lib)]
    public static partial uint midiOutOpen(out nint handle, uint id, nint callback, nint instance, uint flags);

    [LibraryImport(Lib)]
    public static partial uint midiOutShortMsg(nint handle, uint message);

    [LibraryImport(Lib)]
    public static partial uint midiOutReset(nint handle);

    [LibraryImport(Lib)]
    public static partial uint midiOutClose(nint handle);
}
