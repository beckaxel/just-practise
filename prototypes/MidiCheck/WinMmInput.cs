using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace JustPractise.Prototypes.MidiCheck;

/// <summary>
/// MIDI über WinMM (winmm.dll, in jedem Windows), direkt per P/Invoke. Öffnet alle Eingänge mit einer
/// Rückruf-Funktion; die Nachrichten kommen auf einem Thread des Treibers an. WinMM meldet An- und Abstecken nicht,
/// deshalb vergleicht ein eigener Thread jede Sekunde die Liste der Geräte und öffnet bei einer Änderung alles neu
/// (die Nummern der Geräte verschieben sich dabei). Klassische Treiber öffnen ein Gerät exklusiv: Nutzt es schon
/// ein anderes Programm, meldet midiInOpen MMSYSERR_ALLOCATED.
/// </summary>
internal sealed unsafe class WinMmInput(MidiSink sink) : IMidiInput
{
    private const int MaxDevices = 32;

    // Die Rückruf-Funktion ist statisch und findet ihr Gerät über die Nummer im Feld dwInstance.
    private static readonly MidiParser?[] Parsers = new MidiParser?[MaxDevices];
    private static MidiSink? _sink;

    private readonly List<nint> _open = [];
    private List<string> _names = [];
    private Thread? _thread;
    private volatile bool _stop;

    public string Name => "winmm (eigenes P/Invoke auf WinMM)";

    public void Start()
    {
        _sink = sink;
        _names = Names();
        OpenAll(_names);
        _thread = new Thread(Watch) { IsBackground = true, Name = "WinMM watch" };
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

    private static List<string> Names()
    {
        var names = new List<string>();
        var count = Math.Min(WinMm.midiInGetNumDevs(), MaxDevices);
        for (var id = 0u; id < count; id++)
        {
            WinMm.MidiInCaps caps;
            var result = WinMm.midiInGetDevCapsW(id, &caps, (uint)sizeof(WinMm.MidiInCaps));
            names.Add(result == 0 ? new string(caps.Name) : $"Gerät {id} (Fehler {result})");
        }

        return names;
    }

    private void OpenAll(List<string> names)
    {
        for (var id = 0; id < names.Count; id++)
        {
            Parsers[id] = new MidiParser(names[id], sink);
            var result = WinMm.midiInOpen(out var handle, (uint)id, (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint, void>)&Callback, id, WinMm.CallbackFunction);
            if (result != 0)
            {
                sink.Device($"öffnen von {names[id]} fehlgeschlagen: {WinMm.Error(result)}{(result == WinMm.Allocated ? " (ein anderes Programm nutzt es)" : "")}");
                continue;
            }

            result = WinMm.midiInStart(handle);
            if (result != 0)
            {
                sink.Device($"starten von {names[id]} fehlgeschlagen: {WinMm.Error(result)}");
            }

            _open.Add(handle);
            sink.Device($"verbunden: {names[id]}");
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

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void Callback(nint handle, uint message, nint instance, nint param1, nint param2)
    {
        var received = Stopwatch.GetTimestamp();
        switch (message)
        {
            case WinMm.MimData:
                var data = (uint)param1;
                Parsers[instance]?.Message((byte)data, (byte)(data >> 8), (byte)(data >> 16), received);
                break;
            case WinMm.MimClose:
                _sink?.Device($"Treiber hat Gerät {instance} geschlossen");
                break;
            case WinMm.MimError or WinMm.MimLongError:
                _sink?.Device($"ungültige Daten von Gerät {instance}");
                break;
            default:
                break;
        }
    }

    public void Dispose()
    {
        _stop = true;
        _thread?.Join();
        CloseAll();
    }
}

/// <summary>Die Teile von winmm.dll, die der MIDI-Eingang braucht.</summary>
internal static unsafe partial class WinMm
{
    private const string Lib = "winmm.dll";

    public const uint CallbackFunction = 0x00030000;
    public const uint Allocated = 4; // MMSYSERR_ALLOCATED
    public const uint MimOpen = 0x3C1;
    public const uint MimClose = 0x3C2;
    public const uint MimData = 0x3C3;
    public const uint MimError = 0x3C5;
    public const uint MimLongError = 0x3C6;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MidiInCaps
    {
        public ushort Mid;
        public ushort Pid;
        public uint DriverVersion;
        public fixed char Name[32];
        public uint Support;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MidiOutCaps
    {
        public ushort Mid;
        public ushort Pid;
        public uint DriverVersion;
        public fixed char Name[32];
        public ushort Technology; // MOD_MIDIPORT = 1, MOD_SWSYNTH = 7 ...
        public ushort Voices;
        public ushort Notes;
        public ushort ChannelMask;
        public uint Support;
    }

    public static string Error(uint code)
    {
        var buffer = stackalloc char[256];
        return midiInGetErrorTextW(code, buffer, 256) == 0 ? $"{new string(buffer)} ({code})" : $"Fehler {code}";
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

    [LibraryImport(Lib)]
    public static partial uint midiInGetErrorTextW(uint error, char* text, uint size);
}
