using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace JustPractise.Audio.Midi;

/// <summary>
/// MIDI unter Linux über den ALSA-Sequencer (<c>libasound.so.2</c>, auf jedem Desktop da, auch unter PipeWire), direkt
/// per P/Invoke (Prüfpunkt 11). Der Eingang ist ein eigener Client: Er verbindet sich mit jedem lesbaren Port und hört
/// auf den Announce-Port des Systems, so kommen angesteckte Geräte sofort dazu. Der Ausgang ist ein zweiter Client,
/// der Ereignisse direkt an den gewählten Port schickt, ohne Verbindung.
/// </summary>
internal sealed unsafe class AlsaMidi : IMidi
{
    private const string ClientName = "just practise";
    private const int PollTimeoutMs = 200;

    private readonly ConcurrentQueue<MidiNote> _notes = new();
    private readonly Action<MidiNote> _enqueue;
    private readonly Dictionary<int, MidiParser> _sources = []; // nur der Empfangs-Thread
    private nint _in;
    private int _inClient = -1;
    private int _inPort;
    private Thread? _thread;
    private volatile bool _stop;
    private string? _input;

    private readonly Lock _outLock = new(); // die Statusleiste fragt nach Geräten, während Töne gesendet werden
    private nint _out;
    private int _outClient = -1;
    private int _outPort;

    public AlsaMidi() => _enqueue = note =>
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
            if (AlsaSeq.snd_seq_open(out _in, "default", AlsaSeq.OpenInput, AlsaSeq.NonBlock) < 0)
            {
                _in = 0;
                return false;
            }
        }
        catch (DllNotFoundException)
        {
            IsAvailable = false;
            return false;
        }

        _ = AlsaSeq.snd_seq_set_client_name(_in, ClientName);
        _inClient = AlsaSeq.snd_seq_client_id(_in);
        _inPort = AlsaSeq.snd_seq_create_simple_port(
            _in, "in", AlsaSeq.CapWrite | AlsaSeq.CapSubsWrite, AlsaSeq.TypeMidiGeneric | AlsaSeq.TypeApplication);
        if (_inPort < 0 || AlsaSeq.snd_seq_connect_from(_in, _inPort, AlsaSeq.ClientSystem, AlsaSeq.PortSystemAnnounce) < 0)
        {
            Close(ref _in);
            return false;
        }

        foreach (var port in Sources())
        {
            Connect(port.Client, port.Port);
        }

        _stop = false;
        _thread = new Thread(Receive) { IsBackground = true, Name = "MIDI in (ALSA)", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
        return true;
    }

    public void StopListening()
    {
        if (_thread is null)
        {
            return;
        }

        _stop = true;
        _thread.Join();
        _thread = null;
        Close(ref _in);
        _inClient = -1; // die Nummer kann danach ein anderes Programm bekommen
        _sources.Clear();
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

    public IReadOnlyList<string> Inputs() => Names(AlsaSeq.CapRead | AlsaSeq.CapSubsRead);

    public IReadOnlyList<string> Outputs() => Names(AlsaSeq.CapWrite | AlsaSeq.CapSubsWrite);

    private List<string> Names(uint caps)
    {
        lock (_outLock)
        {
            return OpenOutput() ? [.. Ports(_out, caps).Select(port => port.Name)] : [];
        }
    }

    public bool Send(string output, byte status, byte data1, byte data2)
    {
        lock (_outLock)
        {
            return SendLocked(output, status, data1, data2);
        }
    }

    private bool SendLocked(string output, byte status, byte data1, byte data2)
    {
        if (!OpenOutput())
        {
            return false;
        }

        var target = Ports(_out, AlsaSeq.CapWrite | AlsaSeq.CapSubsWrite).FirstOrDefault(port => port.Name == output);
        if (target.Name is null)
        {
            return false;
        }

        var ev = default(AlsaSeq.Event);
        ev.Type = (status & 0xF0) switch
        {
            0x90 => AlsaSeq.EventNoteOn,
            0xB0 => AlsaSeq.EventController,
            _ => AlsaSeq.EventNoteOff,
        };
        ev.Queue = AlsaSeq.QueueDirect;
        ev.SourcePort = (byte)_outPort;
        ev.DestClient = (byte)target.Client;
        ev.DestPort = (byte)target.Port;
        ev.Channel = (byte)(status & 0x0F);
        if (ev.Type == AlsaSeq.EventController)
        {
            ev.Param = data1;
            ev.Value = data2;
        }
        else
        {
            ev.Note = data1;
            ev.Velocity = data2;
        }

        return AlsaSeq.snd_seq_event_output_direct(_out, &ev) >= 0;
    }

    private bool OpenOutput()
    {
        if (_out != 0)
        {
            return true;
        }

        // Ohne Sequencer im Kernel gar nicht erst versuchen: libasound schreibt sonst bei jeder Abfrage eine Fehlermeldung.
        if (!IsAvailable || !File.Exists("/dev/snd/seq"))
        {
            return false;
        }

        try
        {
            if (AlsaSeq.snd_seq_open(out _out, "default", AlsaSeq.OpenOutput, 0) < 0)
            {
                _out = 0;
                return false;
            }
        }
        catch (DllNotFoundException)
        {
            IsAvailable = false;
            return false;
        }

        _ = AlsaSeq.snd_seq_set_client_name(_out, ClientName);
        _outClient = AlsaSeq.snd_seq_client_id(_out);
        _outPort = AlsaSeq.snd_seq_create_simple_port(
            _out, "out", AlsaSeq.CapRead | AlsaSeq.CapSubsRead, AlsaSeq.TypeMidiGeneric | AlsaSeq.TypeApplication);
        return true;
    }

    private void Receive()
    {
        var count = AlsaSeq.snd_seq_poll_descriptors_count(_in, AlsaSeq.PollIn);
        var fds = stackalloc AlsaSeq.PollFd[Math.Max(count, 1)];
        count = AlsaSeq.snd_seq_poll_descriptors(_in, fds, (uint)count, AlsaSeq.PollIn);
        while (!_stop)
        {
            if (AlsaSeq.poll(fds, (ulong)count, PollTimeoutMs) <= 0)
            {
                continue;
            }

            while (true)
            {
                AlsaSeq.Event* ev;
                var result = AlsaSeq.snd_seq_event_input(_in, &ev);
                if (result == -AlsaSeq.EAgain || (result < 0 && result != -AlsaSeq.ENoSpc))
                {
                    break; // nichts mehr da; ein übergelaufener Puffer (ENOSPC) verliert nur Ereignisse
                }

                if (result >= 0)
                {
                    Handle(ev);
                }
            }
        }
    }

    private void Handle(AlsaSeq.Event* ev)
    {
        switch (ev->Type)
        {
            case AlsaSeq.EventNoteOn or AlsaSeq.EventNoteOff:
                var status = (byte)((ev->Type == AlsaSeq.EventNoteOn ? 0x90 : 0x80) | ev->Channel);
                Parser(ev->SourceClient, ev->SourcePort).Message(status, ev->Note, ev->Velocity);
                break;
            case AlsaSeq.EventPortStart:
                if (IsReadable(ev->AddrClient, ev->AddrPort))
                {
                    Connect(ev->AddrClient, ev->AddrPort);
                }

                break;
            case AlsaSeq.EventPortExit:
                if (_sources.Remove(Key(ev->AddrClient, ev->AddrPort), out var gone))
                {
                    gone.ReleaseAll();
                }

                break;
            default:
                break;
        }
    }

    private MidiParser Parser(int client, int port)
    {
        if (!_sources.TryGetValue(Key(client, port), out var parser))
        {
            parser = new MidiParser(_enqueue);
            _sources[Key(client, port)] = parser;
        }

        return parser;
    }

    private static int Key(int client, int port) => (client << 8) | port;

    private void Connect(int client, int port)
    {
        if (AlsaSeq.snd_seq_connect_from(_in, _inPort, client, port) >= 0)
        {
            _ = Parser(client, port);
        }
    }

    private bool IsReadable(int client, int port) => Sources().Any(p => p.Client == client && p.Port == port);

    /// <summary>Die lesbaren Ports, auf die gehört wird: alle oder nur die des gewählten Geräts.</summary>
    private IEnumerable<(string Name, int Client, int Port)> Sources() =>
        Ports(_in, AlsaSeq.CapRead | AlsaSeq.CapSubsRead).Where(port => _input is null || port.Name == _input);

    /// <summary>Alle Ports mit diesen Fähigkeiten, außer dem System, Midi Through und der App selbst.</summary>
    private List<(string Name, int Client, int Port)> Ports(nint seq, uint caps)
    {
        var ports = new List<(string, int, int)>();
        if (AlsaSeq.snd_seq_client_info_malloc(out var clientInfo) < 0)
        {
            return ports;
        }

        if (AlsaSeq.snd_seq_port_info_malloc(out var portInfo) < 0)
        {
            AlsaSeq.snd_seq_client_info_free(clientInfo);
            return ports;
        }

        try
        {
            AlsaSeq.snd_seq_client_info_set_client(clientInfo, -1);
            while (AlsaSeq.snd_seq_query_next_client(seq, clientInfo) >= 0)
            {
                var client = AlsaSeq.snd_seq_client_info_get_client(clientInfo);
                if (client == AlsaSeq.ClientSystem || client == _inClient || client == _outClient)
                {
                    continue;
                }

                var clientName = (Marshal.PtrToStringUTF8(AlsaSeq.snd_seq_client_info_get_name(clientInfo)) ?? "").Trim();
                AlsaSeq.snd_seq_port_info_set_client(portInfo, client);
                AlsaSeq.snd_seq_port_info_set_port(portInfo, -1);
                while (AlsaSeq.snd_seq_query_next_port(seq, portInfo) >= 0)
                {
                    var portCaps = AlsaSeq.snd_seq_port_info_get_capability(portInfo);
                    var portName = (Marshal.PtrToStringUTF8(AlsaSeq.snd_seq_port_info_get_name(portInfo)) ?? "").Trim();
                    if ((portCaps & caps) != caps || (portCaps & AlsaSeq.CapNoExport) != 0
                        || portName.StartsWith("Midi Through", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var name = portName.StartsWith(clientName, StringComparison.Ordinal) ? portName : $"{clientName}: {portName}";
                    ports.Add((name, client, AlsaSeq.snd_seq_port_info_get_port(portInfo)));
                }
            }
        }
        finally
        {
            AlsaSeq.snd_seq_port_info_free(portInfo);
            AlsaSeq.snd_seq_client_info_free(clientInfo);
        }

        return ports;
    }

    private static void Close(ref nint seq)
    {
        if (seq != 0)
        {
            _ = AlsaSeq.snd_seq_close(seq);
            seq = 0;
        }
    }

    public void Dispose()
    {
        StopListening();
        lock (_outLock)
        {
            Close(ref _out);
            _outClient = -1;
        }
    }
}

/// <summary>Die Teile von libasound und libc, die der Sequencer braucht.</summary>
internal static unsafe partial class AlsaSeq
{
    private const string Lib = "libasound.so.2";

    public const int OpenOutput = 1; // SND_SEQ_OPEN_OUTPUT
    public const int OpenInput = 2; // SND_SEQ_OPEN_INPUT
    public const int NonBlock = 1; // SND_SEQ_NONBLOCK
    public const int ClientSystem = 0; // SND_SEQ_CLIENT_SYSTEM
    public const int PortSystemAnnounce = 1; // SND_SEQ_PORT_SYSTEM_ANNOUNCE
    public const byte QueueDirect = 253; // SND_SEQ_QUEUE_DIRECT
    public const uint CapRead = 1 << 0;
    public const uint CapWrite = 1 << 1;
    public const uint CapSubsRead = 1 << 5;
    public const uint CapSubsWrite = 1 << 6;
    public const uint CapNoExport = 1 << 7;
    public const uint TypeMidiGeneric = 1 << 1;
    public const uint TypeApplication = 1 << 20;
    public const short PollIn = 1;
    public const int EAgain = 11;
    public const int ENoSpc = 28;

    public const byte EventNoteOn = 6;
    public const byte EventNoteOff = 7;
    public const byte EventController = 10;
    public const byte EventPortStart = 63;
    public const byte EventPortExit = 64;

    /// <summary>snd_seq_event_t: 28 Bytes; die Daten (Note bzw. Adresse) liegen ab Byte 16.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 28)]
    public struct Event
    {
        [FieldOffset(0)] public byte Type;
        [FieldOffset(1)] public byte Flags;
        [FieldOffset(3)] public byte Queue;
        [FieldOffset(12)] public byte SourceClient;
        [FieldOffset(13)] public byte SourcePort;
        [FieldOffset(14)] public byte DestClient;
        [FieldOffset(15)] public byte DestPort;
        [FieldOffset(16)] public byte Channel;
        [FieldOffset(17)] public byte Note;
        [FieldOffset(18)] public byte Velocity;
        [FieldOffset(20)] public uint Param; // Controller: Nummer und Wert
        [FieldOffset(24)] public int Value;
        [FieldOffset(16)] public byte AddrClient;
        [FieldOffset(17)] public byte AddrPort;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PollFd
    {
        public int Fd;
        public short Events;
        public short Revents;
    }

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int snd_seq_open(out nint handle, string name, int streams, int mode);

    [LibraryImport(Lib)]
    public static partial int snd_seq_close(nint seq);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int snd_seq_set_client_name(nint seq, string name);

    [LibraryImport(Lib)]
    public static partial int snd_seq_client_id(nint seq);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int snd_seq_create_simple_port(nint seq, string name, uint caps, uint type);

    [LibraryImport(Lib)]
    public static partial int snd_seq_connect_from(nint seq, int myPort, int srcClient, int srcPort);

    [LibraryImport(Lib)]
    public static partial int snd_seq_event_input(nint seq, Event** ev);

    [LibraryImport(Lib)]
    public static partial int snd_seq_event_output_direct(nint seq, Event* ev);

    [LibraryImport(Lib)]
    public static partial int snd_seq_poll_descriptors_count(nint seq, short events);

    [LibraryImport(Lib)]
    public static partial int snd_seq_poll_descriptors(nint seq, PollFd* fds, uint space, short events);

    [LibraryImport(Lib)]
    public static partial int snd_seq_client_info_malloc(out nint info);

    [LibraryImport(Lib)]
    public static partial void snd_seq_client_info_free(nint info);

    [LibraryImport(Lib)]
    public static partial void snd_seq_client_info_set_client(nint info, int client);

    [LibraryImport(Lib)]
    public static partial int snd_seq_client_info_get_client(nint info);

    [LibraryImport(Lib)]
    public static partial nint snd_seq_client_info_get_name(nint info);

    [LibraryImport(Lib)]
    public static partial int snd_seq_query_next_client(nint seq, nint info);

    [LibraryImport(Lib)]
    public static partial int snd_seq_port_info_malloc(out nint info);

    [LibraryImport(Lib)]
    public static partial void snd_seq_port_info_free(nint info);

    [LibraryImport(Lib)]
    public static partial void snd_seq_port_info_set_client(nint info, int client);

    [LibraryImport(Lib)]
    public static partial void snd_seq_port_info_set_port(nint info, int port);

    [LibraryImport(Lib)]
    public static partial int snd_seq_port_info_get_port(nint info);

    [LibraryImport(Lib)]
    public static partial uint snd_seq_port_info_get_capability(nint info);

    [LibraryImport(Lib)]
    public static partial nint snd_seq_port_info_get_name(nint info);

    [LibraryImport(Lib)]
    public static partial int snd_seq_query_next_port(nint seq, nint info);

    [LibraryImport("libc", SetLastError = true)]
    public static partial int poll(PollFd* fds, ulong count, int timeout);
}
