using System.Runtime.InteropServices;

namespace JustPractise.Prototypes.MidiCheck;

/// <summary>
/// MIDI-Ausgang (<c>--out</c>): listet die Geräte, die MIDI annehmen, und spielt auf Wunsch einen Testton auf einem davon
/// (<c>--out N</c>). Ob ein Gerät klingt, verrät MIDI nicht: Auch ein Controller ohne Klangerzeugung hat oft einen
/// Eingang (für seinen Editor, LEDs oder Firmware). Unter Windows nennt WinMM wenigstens die Art (Hardware-Port,
/// Software-Synthesizer); unter Linux zeigt ALSA nur, ob der Port beschreibbar ist.
/// </summary>
internal static unsafe class Output
{
    /// <summary>Die Töne des Tests: C4, dann G4, dann beide zusammen; je gut eine Sekunde wie der Grundton der Übung.</summary>
    private static readonly byte[][] Steps = [[60], [67], [60, 67]];
    private const byte Velocity = 80;

    public static int Run(string? choice)
    {
        var alsa = !OperatingSystem.IsWindows();
        var devices = alsa ? AlsaOutputs() : WinMmOutputs();
        Console.WriteLine(alsa ? "MIDI-Ausgänge (ALSA-Sequencer):" : "MIDI-Ausgänge (WinMM):");
        for (var i = 0; i < devices.Count; i++)
        {
            Console.WriteLine($"  {i + 1}  {devices[i].Name}");
        }

        if (devices.Count == 0)
        {
            Console.WriteLine("  keine");
        }

        if (choice is null)
        {
            Console.WriteLine();
            Console.WriteLine("Testton: --out N spielt C4, G4 und beide zusammen auf Gerät N.");
            return 0;
        }

        if (!int.TryParse(choice, out var number) || number < 1 || number > devices.Count)
        {
            Console.Error.WriteLine($"Kein Gerät {choice}.");
            return 1;
        }

        var device = devices[number - 1];
        Console.WriteLine();
        Console.WriteLine($"Spielt auf {device.Name}: C4, G4, C4+G4 (Kanal 1, Stärke {Velocity}).");
        return alsa ? PlayAlsa(device) : PlayWinMm(device);
    }

    private sealed record Device(string Name, int Client, int Port, uint Id);

    private static void Play(Action<byte, byte> send)
    {
        // Note-off auch dann, wenn etwas schiefgeht: Sonst klingt der Ton am Gerät weiter.
        var sounding = new List<byte>();
        try
        {
            foreach (var step in Steps)
            {
                foreach (var note in step)
                {
                    send(0x90, note);
                    sounding.Add(note);
                }

                Console.WriteLine($"  an: {string.Join(" ", step.Select(n => n == 60 ? "C4" : "G4"))}");
                Thread.Sleep(1400);
                foreach (var note in step)
                {
                    send(0x80, note);
                    _ = sounding.Remove(note);
                }

                Thread.Sleep(300);
            }
        }
        finally
        {
            foreach (var note in sounding)
            {
                send(0x80, note);
            }
        }

        Console.WriteLine("Fertig. Hat das Gerät geklungen?");
    }

    // ---------- ALSA ----------

    private const byte QueueDirect = 253; // SND_SEQ_QUEUE_DIRECT
    private const byte AddressSubscribers = 254; // SND_SEQ_ADDRESS_SUBSCRIBERS
    private const byte AddressUnknown = 253; // SND_SEQ_ADDRESS_UNKNOWN

    private static List<Device> AlsaOutputs()
    {
        var devices = new List<Device>();
        if (Alsa.snd_seq_open(out var seq, "default", 1 /* SND_SEQ_OPEN_OUTPUT */, 0) < 0)
        {
            Console.Error.WriteLine("ALSA-Sequencer lässt sich nicht öffnen.");
            return devices;
        }

        _ = Alsa.snd_seq_client_info_malloc(out var clientInfo);
        _ = Alsa.snd_seq_port_info_malloc(out var portInfo);
        try
        {
            Alsa.snd_seq_client_info_set_client(clientInfo, -1);
            while (Alsa.snd_seq_query_next_client(seq, clientInfo) >= 0)
            {
                var client = Alsa.snd_seq_client_info_get_client(clientInfo);
                if (client == Alsa.ClientSystem)
                {
                    continue;
                }

                var clientName = Marshal.PtrToStringUTF8(Alsa.snd_seq_client_info_get_name(clientInfo)) ?? "?";
                Alsa.snd_seq_port_info_set_client(portInfo, client);
                Alsa.snd_seq_port_info_set_port(portInfo, -1);
                while (Alsa.snd_seq_query_next_port(seq, portInfo) >= 0)
                {
                    var port = Alsa.snd_seq_port_info_get_port(portInfo);
                    var caps = Alsa.snd_seq_port_info_get_capability(portInfo);
                    var type = Alsa.snd_seq_port_info_get_type(portInfo);
                    var name = (Marshal.PtrToStringUTF8(Alsa.snd_seq_port_info_get_name(portInfo)) ?? "").Trim();
                    var writable = (caps & (Alsa.CapWrite | Alsa.CapSubsWrite)) == (Alsa.CapWrite | Alsa.CapSubsWrite);
                    if (!writable || (caps & Alsa.CapNoExport) != 0 || name.StartsWith("Midi Through", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var kind = new List<string>();
                    if ((type & (Alsa.TypeHardware | Alsa.TypePort)) != 0)
                    {
                        kind.Add("Hardware");
                    }

                    if ((type & (TypeSynth | TypeDirectSample | TypeSample)) != 0)
                    {
                        kind.Add("Klangerzeuger");
                    }

                    if ((type & Alsa.TypeApplication) != 0)
                    {
                        kind.Add("Programm");
                    }

                    if ((caps & (Alsa.CapRead | Alsa.CapSubsRead)) != 0)
                    {
                        kind.Add("auch Eingang");
                    }

                    devices.Add(new Device($"{clientName}: {name} ({client}:{port}) [{string.Join(", ", kind)}]", client, port, 0));
                }
            }
        }
        finally
        {
            Alsa.snd_seq_port_info_free(portInfo);
            Alsa.snd_seq_client_info_free(clientInfo);
            _ = Alsa.snd_seq_close(seq);
        }

        return devices;
    }

    private const uint TypeSynth = 1 << 10; // SND_SEQ_PORT_TYPE_SYNTH
    private const uint TypeDirectSample = 1 << 11; // SND_SEQ_PORT_TYPE_DIRECT_SAMPLE
    private const uint TypeSample = 1 << 12; // SND_SEQ_PORT_TYPE_SAMPLE

    private static int PlayAlsa(Device device)
    {
        if (Alsa.snd_seq_open(out var seq, "default", 1 /* SND_SEQ_OPEN_OUTPUT */, 0) < 0)
        {
            Console.Error.WriteLine("ALSA-Sequencer lässt sich nicht öffnen.");
            return 1;
        }

        try
        {
            _ = Alsa.snd_seq_set_client_name(seq, "just practise MidiCheck");
            var port = Alsa.snd_seq_create_simple_port(
                seq, "out", Alsa.CapRead | Alsa.CapSubsRead, Alsa.TypeMidiGeneric | Alsa.TypeApplication);
            var result = Alsa.snd_seq_connect_to(seq, port, device.Client, device.Port);
            if (result < 0)
            {
                Console.Error.WriteLine($"Verbinden fehlgeschlagen: {Alsa.Error(result)}");
                return 1;
            }

            Play((status, note) =>
            {
                var ev = default(Alsa.SeqEvent);
                ev.Type = status == 0x90 ? Alsa.EventNoteOn : Alsa.EventNoteOff;
                var bytes = (byte*)&ev;
                bytes[3] = QueueDirect;
                ev.SourcePort = (byte)port;
                bytes[14] = AddressSubscribers;
                bytes[15] = AddressUnknown;
                ev.Channel = 0;
                ev.Note = note;
                ev.Velocity = status == 0x90 ? Velocity : (byte)0;
                var sent = Alsa.snd_seq_event_output_direct(seq, &ev);
                if (sent < 0)
                {
                    Console.Error.WriteLine($"  senden fehlgeschlagen: {Alsa.Error(sent)}");
                }
            });
            return 0;
        }
        finally
        {
            _ = Alsa.snd_seq_close(seq);
        }
    }

    // ---------- WinMM ----------

    private static List<Device> WinMmOutputs()
    {
        var devices = new List<Device>();
        var count = WinMm.midiOutGetNumDevs();
        for (var id = 0u; id < count; id++)
        {
            WinMm.MidiOutCaps caps;
            var result = WinMm.midiOutGetDevCapsW(id, &caps, (uint)sizeof(WinMm.MidiOutCaps));
            var name = result == 0 ? new string(caps.Name) : $"Gerät {id} (Fehler {result})";
            var kind = caps.Technology switch
            {
                1 => "Hardware-Port",
                2 => "Synthesizer",
                3 => "Rechteck-Synthesizer",
                4 => "FM-Synthesizer",
                5 => "MIDI-Mapper",
                6 => "Wavetable-Synthesizer",
                7 => "Software-Synthesizer",
                _ => $"Art {caps.Technology}",
            };
            devices.Add(new Device($"{name} [{kind}]", 0, 0, id));
        }

        return devices;
    }

    private static int PlayWinMm(Device device)
    {
        var result = WinMm.midiOutOpen(out var handle, device.Id, 0, 0, 0 /* CALLBACK_NULL */);
        if (result != 0)
        {
            Console.Error.WriteLine($"Öffnen fehlgeschlagen: {WinMm.Error(result)}{(result == WinMm.Allocated ? " (ein anderes Programm nutzt es)" : "")}");
            return 1;
        }

        try
        {
            Play((status, note) =>
            {
                var message = status | ((uint)note << 8) | ((uint)(status == 0x90 ? Velocity : 0) << 16);
                var sent = WinMm.midiOutShortMsg(handle, message);
                if (sent != 0)
                {
                    Console.Error.WriteLine($"  senden fehlgeschlagen: {WinMm.Error(sent)}");
                }
            });
            return 0;
        }
        finally
        {
            _ = WinMm.midiOutReset(handle);
            _ = WinMm.midiOutClose(handle);
        }
    }
}
