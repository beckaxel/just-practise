// Prüfpunkt 11: MIDI-Eingang von einem Keyboard oder E-Piano über USB, unter Linux (ALSA, auch unter PipeWire) und Windows.
//
//   dotnet run --project prototypes/MidiCheck -- --selftest            Parser mit erzeugten Bytes prüfen, ohne Gerät
//   dotnet run --project prototypes/MidiCheck                          hören (Linux: alsa, Windows: winmm), Ende mit Enter
//   dotnet run --project prototypes/MidiCheck -- --backend rtmidi      dasselbe über RtMidi (vorher native/ bauen)
//   dotnet run --project prototypes/MidiCheck -- --send                nur Linux: virtuelles Keyboard, das kurz auftaucht,
//                                                                      spielt und wieder verschwindet (für einen zweiten Lauf)
//   dotnet run --project prototypes/MidiCheck -- --out                 MIDI-Ausgänge auflisten
//   dotnet run --project prototypes/MidiCheck -- --out N               Testton (C4, G4, beide) auf Ausgang N: klingt!
//   Optionen: --through (auch Midi Through, z. B. für ein virtuelles Keyboard), --seconds N
//
// Zeigt, welche Geräte verbunden sind, meldet Anstecken und Abziehen während des Laufs und schreibt jeden Tastenanschlag
// mit Tonname, Anschlagstärke, Gerät und Abstand zum vorigen Anschlag (bei einem gegriffenen Akkord wenige ms).
// "Weg" ist die Zeit vom Empfang auf dem MIDI-Thread bis zur Anzeige auf dem Haupt-Thread (der wie die Oberfläche alle
// 10 ms nachsieht). Am Ende folgt eine Auswertung. Beim Hören wird nichts abgespielt und nichts gespeichert.

using System.Diagnostics;
using System.Globalization;
using JustPractise.Prototypes.MidiCheck;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

if (args.Contains("--selftest"))
{
    return SelfTest.Run();
}

if (args.Contains("--out"))
{
    var i = Array.IndexOf(args, "--out");
    return Output.Run(i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal) ? args[i + 1] : null);
}

if (args.Contains("--send"))
{
    return VirtualKeyboard.Run();
}

var backend = Option("--backend") ?? (OperatingSystem.IsWindows() ? "winmm" : "alsa");
var through = args.Contains("--through");
var seconds = int.TryParse(Option("--seconds"), out var s) ? s : 0;
var sink = new MidiSink();
using IMidiInput input = backend switch
{
    "alsa" => new AlsaInput(sink, through),
    "winmm" => new WinMmInput(sink),
    "rtmidi" => new RtMidiInput(sink, through),
    _ => throw new ArgumentException($"Unbekanntes Backend {backend}: alsa, winmm oder rtmidi"),
};

Console.WriteLine($"Backend: {input.Name}");
var startGc = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
var watch = Stopwatch.StartNew();
var start = Stopwatch.GetTimestamp();
input.Start();
Console.WriteLine(seconds > 0 ? $"Hört {seconds} s lang. Enter beendet früher." : "Hört. Enter beendet.");

var on = 0;
var off = 0;
var lastOn = 0L;
var ways = new List<double>();
var done = false;
var reader = new Thread(() =>
{
    // Ohne Terminal (Eingabe umgeleitet) liefert ReadLine sofort null: dann endet der Lauf nur nach --seconds.
    if (Console.ReadLine() is not null)
    {
        done = true;
    }
}) { IsBackground = true };
reader.Start();

while (!done && (seconds == 0 || watch.Elapsed.TotalSeconds < seconds))
{
    Thread.Sleep(10);
    while (sink.TryDevice(out var device))
    {
        Console.WriteLine($"{Time(device.Received)}  Gerät: {device.Text}");
    }

    while (sink.TryNote(out var note))
    {
        var way = Stopwatch.GetElapsedTime(note.Received).TotalMilliseconds;
        ways.Add(way);
        if (note.On)
        {
            on++;
            var gap = lastOn == 0 ? "" : $"  +{Stopwatch.GetElapsedTime(lastOn, note.Received).TotalMilliseconds,7:0.0} ms";
            lastOn = note.Received;
            Console.WriteLine($"{Time(note.Received)}  an   {NoteName(note.Note),-4} ({note.Note,3})  Stärke {note.Velocity,3}  Kanal {note.Channel,2}  {note.Source}{gap}  Weg {way:0.0} ms");
        }
        else
        {
            off++;
            Console.WriteLine($"{Time(note.Received)}  aus  {NoteName(note.Note),-4} ({note.Note,3})  {note.Source}  Weg {way:0.0} ms");
        }
    }
}

Console.WriteLine();
Console.WriteLine($"Auswertung nach {watch.Elapsed.TotalSeconds:0} s ({input.Name}):");
Console.WriteLine($"  Anschläge: {on}, losgelassen: {off}, ignoriert (Pedal, Controller, Clock, Sensing ...): {sink.Ignored}");
if (ways.Count > 0)
{
    ways.Sort();
    Console.WriteLine($"  Weg zur Anzeige: Median {ways[ways.Count / 2]:0.0} ms, Maximum {ways[^1]:0.0} ms (Abnehmer sieht alle 10 ms nach)");
}

Console.WriteLine($"  Speicherbereinigungen: Gen0 {GC.CollectionCount(0) - startGc.Item1}, Gen1 {GC.CollectionCount(1) - startGc.Item2}, Gen2 {GC.CollectionCount(2) - startGc.Item3}");
return 0;

string? Option(string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

string Time(long timestamp) => $"{Stopwatch.GetElapsedTime(start, timestamp).TotalSeconds,8:0.000}";

static string NoteName(byte note)
{
    string[] names = ["C", "C♯", "D", "E♭", "E", "F", "F♯", "G", "A♭", "A", "B♭", "B"];
    return $"{names[note % 12]}{(note / 12) - 1}";
}
