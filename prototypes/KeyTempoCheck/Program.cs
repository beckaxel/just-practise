// Prüfpunkt 12: Wie oft liegen Tonart und Tempo aus der Aufnahme richtig?
//
//   dotnet run -c Release --project prototypes/KeyTempoCheck -- <Ordner oder Datei> ... [--csv <Datei>] [--all] [--truth <Datei>]
//
// Liest die Angaben aus den Dateinamen („a-Moll“, „C-Dur“, „in G“, „Eb 120 Instr“, „60bpm“) und vergleicht. --all nimmt
// auch Dateien ohne Angabe, --truth nennt Tonarten aus den Noten („Anfang des Dateinamens;Ebm“ je Zeile). Decodiert nur: öffnet kein Audiogerät und spielt nichts.

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using JustPractise.Audio.Engine;
using JustPractise.Audio.Player;
using JustPractise.Prototypes.KeyTempoCheck;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var csv = args.ToList().IndexOf("--csv") is var at and >= 0 ? args[at + 1] : null;
var all = args.Contains("--all");
var truthFile = args.ToList().IndexOf("--truth") is var index and >= 0 ? args[index + 1] : null;
var truth = truthFile is null ? [] : File.ReadAllLines(truthFile).Select(line => line.Split(';')).ToDictionary(parts => parts[0], parts => Names.Key("in " + parts[1]));
string[] extensions = [".mp3", ".wav", ".flac", ".m4a", ".aac", ".ogg"];
var files = args.Where(arg => !arg.StartsWith("--", StringComparison.Ordinal) && arg != csv && arg != truthFile)
    .SelectMany(path => Directory.Exists(path) ? Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories) : [path])
    .Where(file => extensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
    .Order(StringComparer.Ordinal)
    .Select(file => (File: file, Key: truth.FirstOrDefault(entry => Path.GetFileName(file).StartsWith(entry.Key, StringComparison.Ordinal)).Value ?? Names.Key(Path.GetFileNameWithoutExtension(file)), Bpm: Names.Bpm(Path.GetFileNameWithoutExtension(file))))
    .Where(entry => all || entry.Key is not null || entry.Bpm is not null)
    .ToList();

using var output = new SoundFlowOutput(); // nur der Decoder; das Gerät bleibt zu
var decoder = new FormatDecoder(new FileDecoder(output.Engine), new AacDecoder());
using var pool = new BlockPool();
var rows = new List<string> { "file;seconds;key;" + string.Join(';', KeyProfile.All.Select(profile => $"{profile.Name};second;margin")) + ";cents;bpm;found;second;clarity;tones;bass;ending" };
var keyHits = KeyProfile.All.ToDictionary(profile => profile.Name, _ => new Dictionary<string, int>());
var tempoHits = new Dictionary<string, int>();
(double Bass, double End)[] weights = [(0, 0), (0.1, 0), (0.2, 0), (0.3, 0), (0, 0.1), (0, 0.2), (0, 0.3), (0.1, 0.1), (0.2, 0.1), (0.1, 0.2), (0.2, 0.2), (0.3, 0.3)];
var weightHits = weights.ToDictionary(weight => weight, _ => new Dictionary<string, int>());
(double Center, double Width)[] priors = [(80, 0.6), (90, 0.5), (90, 0.7), (100, 0.4), (100, 0.6), (100, 0.9), (110, 0.5), (110, 0.7), (120, 0.6)];
var priorHits = priors.ToDictionary(prior => prior, _ => new Dictionary<string, int>());
var (decoding, keys, tempos, music) = (TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero);
foreach (var (file, key, bpm) in files)
{
    DecodedAudio? audio = null;
    var watch = Stopwatch.StartNew();
    try
    {
        decoder.Decode(file, pool, decoded => audio = decoded, CancellationToken.None);
    }
    catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException or NotSupportedException)
    {
        Console.WriteLine($"! {Path.GetFileName(file)}: {e.Message}");
        continue;
    }

    decoding += watch.Elapsed;
    music += audio!.Duration;
    var (samples, rate) = Mono.Read(audio);
    var seconds = audio.Duration.TotalSeconds;
    audio.Release();

    watch.Restart();
    var chroma = Chroma.Measure(samples, rate);
    keys += watch.Elapsed;
    watch.Restart();
    var tempo = TempoEstimator.Measure(samples, rate);
    tempos += watch.Elapsed;

    var found = KeyProfile.All.Select(profile => chroma.Key(profile)).ToList();
    var verdicts = new List<string>();
    if (key is { } expected)
    {
        for (var i = 0; i < found.Count; i++)
        {
            var verdict = Verdict.Key(expected, found[i].Best);
            Verdict.Count(keyHits[KeyProfile.All[i].Name], verdict);
            verdicts.Add(verdict);
        }
    }

    if (key is { } known)
    {
        foreach (var weight in weights)
        {
            Verdict.Count(weightHits[weight], Verdict.Key(known, chroma.Key(KeyProfile.All[^1], weight.Bass, weight.End).Best));
        }
    }

    if (bpm is { } expectedBpm)
    {
        foreach (var prior in priors)
        {
            Verdict.Count(priorHits[prior], Verdict.Tempo(expectedBpm, tempo.With(prior.Center, prior.Width)));
        }

        var verdict = Verdict.Tempo(expectedBpm, tempo.Bpm);
        Verdict.Count(tempoHits, verdict);
        verdicts.Add(verdict);
    }

    rows.Add($"{Path.GetFileName(file).Replace(';', ',')};{seconds:F0};{key};" + string.Join(';', found.Select(result => $"{result.Best};{result.Second};{result.Margin:F3}"))
        + $";{chroma.Cents:F0};{bpm};{tempo.Bpm:F1};{tempo.Second:F1};{tempo.Clarity:F2};{Join(chroma.Tones)};{Join(chroma.Bass)};{Join(chroma.Ending)}");
    Console.WriteLine($"{Path.GetFileNameWithoutExtension(file)[..Math.Min(44, Path.GetFileNameWithoutExtension(file).Length)],-44} {key?.ToString() ?? "-",-4}-> {string.Join(' ', found.Select(result => $"{result.Best,-4}"))} {chroma.Cents,4:F0} ct   {bpm?.ToString(CultureInfo.InvariantCulture) ?? "-",4} -> {tempo.Bpm,5:F1} ({tempo.Second,5:F1}) {tempo.Clarity:F2}  {string.Join(" | ", verdicts)}");
}

Console.WriteLine();
foreach (var (profile, hits) in keyHits)
{
    Console.WriteLine($"Tonart, {profile,-10} {Verdict.Summary(hits)}");
}

foreach (var (weight, hits) in weightHits)
{
    Console.WriteLine($"Tonart, Bass {weight.Bass} Schluss {weight.End}: {Verdict.Summary(hits)}");
}

foreach (var (prior, hits) in priorHits)
{
    Console.WriteLine($"Tempo, Mitte {prior.Center} Breite {prior.Width}: {Verdict.Summary(hits)}");
}

Console.WriteLine($"Tempo              {Verdict.Summary(tempoHits)}");
Console.WriteLine($"{files.Count} Dateien, {music.TotalMinutes:F0} min Musik: decodieren {decoding.TotalSeconds:F1} s, Tonart {keys.TotalSeconds:F1} s, Tempo {tempos.TotalSeconds:F1} s");
if (csv is not null)
{
    File.WriteAllLines(csv, rows);
}

static string Join(double[] tones) => string.Join(' ', tones.Select(tone => tone.ToString("F3", CultureInfo.InvariantCulture)));

/// <summary>Die Aufnahme in Mono bei rund 11 kHz: Höher braucht es für Tonart und Tempo nicht.</summary>
internal static class Mono
{
    private const int Taps = 63;

    public static (float[] Samples, int Rate) Read(DecodedAudio audio)
    {
        var factor = Math.Max(1, (int)Math.Round(audio.SampleRate / 11025.0));
        var filter = new double[Taps];
        for (var i = 0; i < Taps; i++)
        {
            var x = i - (Taps / 2);
            var cutoff = 0.9 / factor;
            var sinc = x == 0 ? cutoff : Math.Sin(Math.PI * cutoff * x) / (Math.PI * x);
            filter[i] = sinc * (0.54 - (0.46 * Math.Cos(2 * Math.PI * i / (Taps - 1))));
        }

        // Block für Block, mit dem Ende des vorigen als Anlauf des Filters.
        const int Chunk = 1 << 16;
        var input = new float[Chunk * audio.Channels];
        var mono = new float[Chunk + Taps];
        var result = new float[(audio.Frames / factor) + 1];
        var written = 0;
        var skip = 0;
        for (long frame = 0; frame < audio.Frames;)
        {
            var frames = audio.Read(frame, input) / audio.Channels;
            for (var i = 0; i < frames; i++)
            {
                var sum = 0f;
                for (var channel = 0; channel < audio.Channels; channel++)
                {
                    sum += input[(i * audio.Channels) + channel];
                }

                mono[Taps + i] = sum / audio.Channels;
            }

            var position = skip;
            for (; position < frames; position += factor)
            {
                var value = 0.0;
                for (var i = 0; i < Taps; i++)
                {
                    value += filter[i] * mono[position + i + 1];
                }

                if (written < result.Length)
                {
                    result[written++] = (float)value;
                }
            }

            skip = position - frames;
            Array.Copy(mono, frames, mono, 0, Taps);
            frame += frames;
        }

        return (result[..written], audio.SampleRate / factor);
    }
}

/// <summary>Tonart und Tempo, so wie sie in Dateinamen stehen.</summary>
internal static partial class Names
{
    public static Key? Key(string name)
    {
        if (DurMoll().Match(name) is { Success: true } german)
        {
            return new Key(Pitch(german.Groups[1].Value, german: true), german.Groups[2].Value.Equals("moll", StringComparison.OrdinalIgnoreCase));
        }

        return InKey().Match(name) is { Success: true } english
            ? new Key(Pitch(english.Groups[1].Value, german: false), english.Groups[2].Value == "m")
            : null;
    }

    public static int? Bpm(string name) =>
        TempoName().Match(name) is { Success: true } match
            ? int.Parse(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value, CultureInfo.InvariantCulture)
            : null;

    private static int Pitch(string name, bool german)
    {
        var letter = char.ToUpperInvariant(name[0]) switch { 'C' => 0, 'D' => 2, 'E' => 4, 'F' => 5, 'G' => 7, 'A' => 9, 'H' => 11, _ => german ? 10 : 11 };
        var accidental = name[1..] switch { "#" or "is" => 1, "b" or "es" or "s" => -1, _ => 0 };
        return (letter + accidental + 12) % 12;
    }

    [GeneratedRegex(@"\b([A-Ha-h](?:is|es|s|b|#)?)-(Dur|Moll)\b", RegexOptions.IgnoreCase)]
    private static partial Regex DurMoll();

    [GeneratedRegex(@"\bin ([A-G](?:b|#)?)(m)?(?![\w#])")]
    private static partial Regex InKey();

    [GeneratedRegex(@"(\d{2,3})\s*bpm|\b(?:Bb|Eb) (\d{2,3})\b", RegexOptions.IgnoreCase)]
    private static partial Regex TempoName();
}

internal static class Verdict
{
    public static string Key(Key expected, Key found)
    {
        var up = (found.Root - expected.Root + 12) % 12;
        return found == expected ? "genau"
            : found.Minor != expected.Minor && up == (expected.Minor ? 3 : 9) ? "parallel"
            : found.Root == expected.Root ? "Dur/Moll"
            : found.Minor == expected.Minor && up is 5 or 7 ? "Quinte"
            : "falsch";
    }

    public static string Tempo(double expected, double found)
    {
        var ratio = found / expected;
        bool Near(double target) => Math.Abs((ratio / target) - 1) < 0.03;
        return Near(1) ? "genau" : Near(0.5) ? "halb" : Near(2) ? "doppelt" : Near(3) || Near(1.5) || Near(1 / 1.5) || Near(1 / 3.0) || Near(4 / 3.0) || Near(0.75) ? "Triole" : "falsch";
    }

    public static void Count(Dictionary<string, int> hits, string verdict) => hits[verdict] = hits.GetValueOrDefault(verdict) + 1;

    public static string Summary(Dictionary<string, int> hits)
    {
        var total = hits.Values.Sum();
        return string.Join(", ", hits.OrderByDescending(hit => hit.Value).Select(hit => $"{hit.Key} {hit.Value} ({100.0 * hit.Value / total:F0} %)"));
    }
}
