namespace JustPractise.Prototypes.MidiCheck;

/// <summary>
/// Ein Sender ohne Gerät (nur Linux): legt einen ALSA-Client mit lesbarem Port an, wie ihn ein angestecktes Keyboard
/// hat, spielt einen gegriffenen C-Dur-Akkord mit Pedal und ein Arpeggio und verschwindet wieder. So lassen sich
/// Anstecken, Abziehen und der Empfang prüfen, während ein zweiter MidiCheck hört.
/// </summary>
internal static unsafe class VirtualKeyboard
{
    private const byte QueueDirect = 253; // SND_SEQ_QUEUE_DIRECT
    private const byte AddressSubscribers = 254; // SND_SEQ_ADDRESS_SUBSCRIBERS
    private const byte AddressUnknown = 253; // SND_SEQ_ADDRESS_UNKNOWN
    private const byte EventController = 10;

    public static int Run()
    {
        if (Alsa.snd_seq_open(out var seq, "default", 1 /* SND_SEQ_OPEN_OUTPUT */, 0) < 0)
        {
            Console.Error.WriteLine("ALSA-Sequencer lässt sich nicht öffnen.");
            return 1;
        }

        _ = Alsa.snd_seq_set_client_name(seq, "Virtuelles Keyboard");
        var port = Alsa.snd_seq_create_simple_port(
            seq, "Tasten", Alsa.CapRead | Alsa.CapSubsRead, Alsa.TypeMidiGeneric | Alsa.TypeApplication);
        Console.WriteLine($"Virtuelles Keyboard {Alsa.snd_seq_client_id(seq)}:{port} ist da.");
        Thread.Sleep(1500);

        void Send(byte type, byte note, byte velocity)
        {
            var ev = default(Alsa.SeqEvent);
            ev.Type = type;
            var bytes = (byte*)&ev;
            bytes[3] = QueueDirect;
            ev.SourcePort = (byte)port;
            bytes[14] = AddressSubscribers;
            bytes[15] = AddressUnknown;
            ev.Channel = 0;
            if (type == EventController)
            {
                *(uint*)(bytes + 20) = note; // param
                *(int*)(bytes + 24) = velocity; // value
            }
            else
            {
                ev.Note = note;
                ev.Velocity = velocity;
            }

            _ = Alsa.snd_seq_event_output_direct(seq, &ev);
        }

        Send(EventController, 64, 127);
        foreach (var note in new byte[] { 60, 64, 67 })
        {
            Send(Alsa.EventNoteOn, note, 90);
        }

        Thread.Sleep(400);
        foreach (var note in new byte[] { 60, 64, 67 })
        {
            Send(Alsa.EventNoteOn, note, 0); // Stärke 0 = aus, wie viele Keyboards es senden
        }

        Send(EventController, 64, 0);
        foreach (var note in new byte[] { 62, 65, 69, 72 })
        {
            Thread.Sleep(200);
            Send(Alsa.EventNoteOn, note, 100);
            Thread.Sleep(150);
            Send(Alsa.EventNoteOff, note, 64);
        }

        Thread.Sleep(1000);
        _ = Alsa.snd_seq_close(seq);
        Console.WriteLine("Virtuelles Keyboard ist weg.");
        return 0;
    }
}
