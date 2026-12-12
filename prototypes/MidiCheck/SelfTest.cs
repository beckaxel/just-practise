namespace JustPractise.Prototypes.MidiCheck;

/// <summary>Prüft den Parser mit erzeugten Bytes: Running Status, Anschlagstärke 0, Realtime mitten in einer Nachricht, Pedal.</summary>
internal static class SelfTest
{
    public static int Run()
    {
        var failures = 0;
        Expect("Note-on und Note-off", [0x90, 60, 100, 0x80, 60, 64], "an 60/100, aus 60", ref failures);
        Expect("Running Status", [0x90, 60, 100, 64, 90, 67, 80], "an 60/100, an 64/90, an 67/80", ref failures);
        Expect("Stärke 0 ist aus", [0x90, 60, 100, 60, 0], "an 60/100, aus 60", ref failures);
        Expect("Clock mitten drin", [0x90, 60, 0xF8, 100, 0xFE, 62, 0xF8, 70], "an 60/100, an 62/70", ref failures);
        Expect("Pedal und Programm", [0xB0, 64, 127, 0xC0, 5, 0x91, 48, 30, 0xB0, 64, 0], "an 48/30", ref failures);
        Expect("SysEx dazwischen", [0x90, 60, 100, 0xF0, 1, 2, 3, 0xF7, 62, 70, 0x90, 62, 70], "an 60/100, an 62/70", ref failures);
        Console.WriteLine(failures == 0 ? "Selbsttest bestanden." : $"Selbsttest: {failures} Fehler.");
        return failures == 0 ? 0 : 1;
    }

    private static void Expect(string name, byte[] bytes, string expected, ref int failures)
    {
        var sink = new MidiSink();
        new MidiParser("test", sink).Feed(bytes, 0);
        var parts = new List<string>();
        while (sink.TryNote(out var note))
        {
            parts.Add(note.On ? $"an {note.Note}/{note.Velocity}" : $"aus {note.Note}");
        }

        var actual = string.Join(", ", parts);
        var ok = actual == expected;
        failures += ok ? 0 : 1;
        Console.WriteLine($"  {(ok ? "ok    " : "FEHLER")} {name}: {actual}{(ok ? "" : $" (erwartet: {expected})")}");
    }
}
