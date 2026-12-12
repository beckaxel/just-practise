using System.Diagnostics;
using System.Runtime.InteropServices;

namespace JustPractise.Prototypes.MidiCheck;

/// <summary>
/// MIDI über den ALSA-Sequencer, direkt per P/Invoke auf libasound.so.2 (auf jedem Linux-Desktop da, auch unter
/// PipeWire). Ein eigener Client mit einem Eingangsport hört auf den System-Announce-Port und verbindet sich mit jedem
/// lesbaren Port, auch mit solchen, die später angesteckt werden. Der Empfang läuft auf einem eigenen Thread:
/// poll() mit Timeout, dann alle Ereignisse ohne Blockieren abholen.
/// </summary>
internal sealed unsafe class AlsaInput(MidiSink sink, bool includeThrough) : IMidiInput
{
    private nint _seq;
    private int _client;
    private int _port;
    private Thread? _thread;
    private volatile bool _stop;
    private readonly Dictionary<int, MidiParser> _sources = []; // nur der Empfangs-Thread

    public string Name => "alsa (eigenes P/Invoke auf den ALSA-Sequencer)";

    public void Start()
    {
        Check(Alsa.snd_seq_open(out _seq, "default", Alsa.OpenInput, 0), "snd_seq_open");
        Check(Alsa.snd_seq_set_client_name(_seq, "just practise MidiCheck"), "set_client_name");
        _client = Alsa.snd_seq_client_id(_seq);
        _port = Alsa.snd_seq_create_simple_port(
            _seq, "in", Alsa.CapWrite | Alsa.CapSubsWrite, Alsa.TypeMidiGeneric | Alsa.TypeApplication);
        Check(_port, "create_simple_port");
        Check(Alsa.snd_seq_nonblock(_seq, 1), "nonblock");

        // An- und Abstecken: Der System-Client meldet neue und verschwundene Ports über seinen Announce-Port.
        Check(Alsa.snd_seq_connect_from(_seq, _port, Alsa.ClientSystem, Alsa.PortSystemAnnounce), "connect announce");

        foreach (var (client, port) in Ports())
        {
            Connect(client, port);
        }

        _thread = new Thread(Receive) { IsBackground = true, Name = "ALSA MIDI", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    private void Receive()
    {
        var count = Alsa.snd_seq_poll_descriptors_count(_seq, Alsa.PollIn);
        var fds = stackalloc Alsa.PollFd[count];
        count = Alsa.snd_seq_poll_descriptors(_seq, fds, (uint)count, Alsa.PollIn);
        while (!_stop)
        {
            if (Alsa.poll(fds, (ulong)count, 200) <= 0)
            {
                continue;
            }

            while (true)
            {
                Alsa.SeqEvent* ev;
                var result = Alsa.snd_seq_event_input(_seq, &ev);
                if (result == -Alsa.EAgain)
                {
                    break;
                }

                if (result == -Alsa.ENoSpc)
                {
                    sink.Device("Eingangspuffer übergelaufen, Ereignisse verloren");
                    continue;
                }

                if (result < 0)
                {
                    sink.Device($"snd_seq_event_input: {Alsa.Error(result)}");
                    break;
                }

                Handle(ev, Stopwatch.GetTimestamp());
            }
        }
    }

    private void Handle(Alsa.SeqEvent* ev, long received)
    {
        switch (ev->Type)
        {
            case Alsa.EventNoteOn or Alsa.EventNoteOff:
                // ALSA liefert die Nachricht schon zerlegt; der Parser sorgt für dieselben Regeln wie bei WinMM.
                var status = (byte)((ev->Type == Alsa.EventNoteOn ? 0x90 : 0x80) | ev->Channel);
                Parser(ev->SourceClient, ev->SourcePort).Message(status, ev->Note, ev->Velocity, received);
                break;
            case Alsa.EventPortStart:
                if (IsInput(ev->AddrClient, ev->AddrPort, out var name))
                {
                    sink.Device($"angesteckt: {name} ({ev->AddrClient}:{ev->AddrPort})");
                    Connect(ev->AddrClient, ev->AddrPort);
                }

                break;
            case Alsa.EventPortExit:
                if (_sources.Remove(Key(ev->AddrClient, ev->AddrPort)))
                {
                    sink.Device($"abgezogen: {ev->AddrClient}:{ev->AddrPort}");
                }

                break;
            case Alsa.EventClientStart or Alsa.EventClientExit or Alsa.EventPortChange
                or Alsa.EventPortSubscribed or Alsa.EventPortUnsubscribed or Alsa.EventClientChange:
                break;
            default:
                sink.Ignore(); // Controller (Pedal), Pitch Bend, Clock, Active Sensing ...
                break;
        }
    }

    private MidiParser Parser(int client, int port)
    {
        if (!_sources.TryGetValue(Key(client, port), out var parser))
        {
            parser = new MidiParser($"{client}:{port}", sink);
            _sources[Key(client, port)] = parser;
        }

        return parser;
    }

    private static int Key(int client, int port) => (client << 8) | port;

    private void Connect(int client, int port)
    {
        var result = Alsa.snd_seq_connect_from(_seq, _port, client, port);
        if (result < 0)
        {
            sink.Device($"verbinden mit {client}:{port} fehlgeschlagen: {Alsa.Error(result)}");
            return;
        }

        _ = IsInput(client, port, out var name);
        _sources[Key(client, port)] = new MidiParser(name, sink);
        sink.Device($"verbunden: {name} ({client}:{port})");
    }

    /// <summary>Alle Ports, von denen sich lesen lässt, außer dem System-Client, uns selbst und (wahlweise) Midi Through.</summary>
    private List<(int Client, int Port)> Ports()
    {
        var ports = new List<(int, int)>();
        Check(Alsa.snd_seq_client_info_malloc(out var clientInfo), "client_info_malloc");
        Check(Alsa.snd_seq_port_info_malloc(out var portInfo), "port_info_malloc");
        try
        {
            Alsa.snd_seq_client_info_set_client(clientInfo, -1);
            while (Alsa.snd_seq_query_next_client(_seq, clientInfo) >= 0)
            {
                var client = Alsa.snd_seq_client_info_get_client(clientInfo);
                Alsa.snd_seq_port_info_set_client(portInfo, client);
                Alsa.snd_seq_port_info_set_port(portInfo, -1);
                while (Alsa.snd_seq_query_next_port(_seq, portInfo) >= 0)
                {
                    var port = Alsa.snd_seq_port_info_get_port(portInfo);
                    if (IsInput(client, port, out _))
                    {
                        ports.Add((client, port));
                    }
                }
            }
        }
        finally
        {
            Alsa.snd_seq_port_info_free(portInfo);
            Alsa.snd_seq_client_info_free(clientInfo);
        }

        return ports;
    }

    private bool IsInput(int client, int port, out string name)
    {
        name = $"{client}:{port}";
        if (client == Alsa.ClientSystem || client == _client)
        {
            return false;
        }

        if (Alsa.snd_seq_port_info_malloc(out var info) < 0)
        {
            return false;
        }

        try
        {
            if (Alsa.snd_seq_get_any_port_info(_seq, client, port, info) < 0)
            {
                return false;
            }

            var caps = Alsa.snd_seq_port_info_get_capability(info);
            var type = Alsa.snd_seq_port_info_get_type(info);
            var portName = Marshal.PtrToStringUTF8(Alsa.snd_seq_port_info_get_name(info)) ?? "";
            var hardware = (type & (Alsa.TypeHardware | Alsa.TypePort)) != 0;
            name = $"{ClientName(client)}: {portName.Trim()}{(hardware ? " [Hardware]" : "")}";
            var readable = (caps & (Alsa.CapRead | Alsa.CapSubsRead)) == (Alsa.CapRead | Alsa.CapSubsRead);
            var exported = (caps & Alsa.CapNoExport) == 0;
            var through = portName.StartsWith("Midi Through", StringComparison.Ordinal);
            return readable && exported && (includeThrough || !through);
        }
        finally
        {
            Alsa.snd_seq_port_info_free(info);
        }
    }

    private string ClientName(int client)
    {
        if (Alsa.snd_seq_client_info_malloc(out var info) < 0)
        {
            return "?";
        }

        try
        {
            return Alsa.snd_seq_get_any_client_info(_seq, client, info) < 0
                ? "?"
                : Marshal.PtrToStringUTF8(Alsa.snd_seq_client_info_get_name(info)) ?? "?";
        }
        finally
        {
            Alsa.snd_seq_client_info_free(info);
        }
    }

    private static void Check(int result, string what)
    {
        if (result < 0)
        {
            throw new InvalidOperationException($"{what}: {Alsa.Error(result)}");
        }
    }

    public void Dispose()
    {
        _stop = true;
        _thread?.Join();
        if (_seq != 0)
        {
            _ = Alsa.snd_seq_close(_seq);
            _seq = 0;
        }
    }
}

/// <summary>Die Teile von libasound und libc, die der Sequencer-Eingang braucht.</summary>
internal static unsafe partial class Alsa
{
    private const string Lib = "libasound.so.2";

    public const int OpenInput = 2; // SND_SEQ_OPEN_INPUT
    public const int ClientSystem = 0; // SND_SEQ_CLIENT_SYSTEM
    public const int PortSystemAnnounce = 1; // SND_SEQ_PORT_SYSTEM_ANNOUNCE
    public const uint CapRead = 1 << 0;
    public const uint CapWrite = 1 << 1;
    public const uint CapSubsRead = 1 << 5;
    public const uint CapSubsWrite = 1 << 6;
    public const uint CapNoExport = 1 << 7;
    public const uint TypeMidiGeneric = 1 << 1;
    public const uint TypeHardware = 1 << 16;
    public const uint TypePort = 1 << 19;
    public const uint TypeApplication = 1 << 20;
    public const short PollIn = 1;
    public const int EAgain = 11;
    public const int ENoSpc = 28;

    public const byte EventNoteOn = 6;
    public const byte EventNoteOff = 7;
    public const byte EventClientStart = 60;
    public const byte EventClientExit = 61;
    public const byte EventClientChange = 62;
    public const byte EventPortStart = 63;
    public const byte EventPortExit = 64;
    public const byte EventPortChange = 65;
    public const byte EventPortSubscribed = 66;
    public const byte EventPortUnsubscribed = 67;

    /// <summary>snd_seq_event_t: 28 Bytes; die Daten (Note bzw. Adresse) liegen ab Byte 16.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 28)]
    public struct SeqEvent
    {
        [FieldOffset(0)] public byte Type;
        [FieldOffset(12)] public byte SourceClient;
        [FieldOffset(13)] public byte SourcePort;
        [FieldOffset(16)] public byte Channel;
        [FieldOffset(17)] public byte Note;
        [FieldOffset(18)] public byte Velocity;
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

    public static string Error(int code) => Marshal.PtrToStringUTF8(snd_strerror(code)) ?? code.ToString(System.Globalization.CultureInfo.InvariantCulture);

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
    public static partial int snd_seq_connect_to(nint seq, int myPort, int destClient, int destPort);

    [LibraryImport(Lib)]
    public static partial int snd_seq_connect_from(nint seq, int myPort, int srcClient, int srcPort);

    [LibraryImport(Lib)]
    public static partial int snd_seq_nonblock(nint seq, int nonblock);

    [LibraryImport(Lib)]
    public static partial int snd_seq_event_input(nint seq, SeqEvent** ev);

    [LibraryImport(Lib)]
    public static partial int snd_seq_event_output_direct(nint seq, SeqEvent* ev);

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
    public static partial int snd_seq_get_any_client_info(nint seq, int client, nint info);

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
    public static partial uint snd_seq_port_info_get_type(nint info);

    [LibraryImport(Lib)]
    public static partial nint snd_seq_port_info_get_name(nint info);

    [LibraryImport(Lib)]
    public static partial int snd_seq_query_next_port(nint seq, nint info);

    [LibraryImport(Lib)]
    public static partial int snd_seq_get_any_port_info(nint seq, int client, int port, nint info);

    [LibraryImport(Lib)]
    public static partial nint snd_strerror(int error);

    [LibraryImport("libc", SetLastError = true)]
    public static partial int poll(PollFd* fds, ulong count, int timeout);
}
