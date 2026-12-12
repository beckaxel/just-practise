// Prepares the piano tones of the exercises from the Salamander Grand Piano (Alexander Holm, CC BY 3.0) into
// src/JustPractise.Audio/Tones/Piano/. Takes one velocity layer of the notes sampled in minor thirds from C3 to A6,
// mixes it to mono, cuts it to the attack and the first seconds, tunes each note to equal temperament at A = 440 Hz
// as the tuner of the app hears it (the piano is stretch-tuned, and its overtones lie a little sharp) and writes
// 16-bit WAV files.
// Download "SFZ WAV, 44.1kHz 16bit" from https://freepats.zenvoid.org/Piano/acoustic-grand-piano.html and unpack it.
//
//   dotnet run tools/piano.cs -- <folder with C4v8.wav ...>             write the tones
//   dotnet run tools/piano.cs -- <folder> --layer 10                    another velocity layer (1-16, default 8)
//
// Plays nothing.

#:project ../src/JustPractise.Audio/JustPractise.Audio.csproj

using System.Globalization;
using JustPractise.Audio.Tuner;

var arguments = args.ToList();
if (arguments.Count == 0 || arguments[0].StartsWith('-'))
{
    Console.Error.WriteLine("usage: dotnet run tools/piano.cs -- <folder with the Salamander WAV files> [--layer 8]");
    return 1;
}

var source = arguments[0];
var layer = arguments.IndexOf("--layer") is var index and >= 0 ? int.Parse(arguments[index + 1], CultureInfo.InvariantCulture) : 8;
var target = Path.Combine(FindRoot(), "src", "JustPractise.Audio", "Tones", "Piano");
Directory.CreateDirectory(target);

const int Rate = 44100;
const double Seconds = 1.6;
const double FadeSeconds = 0.1;
string[] names = ["C", "D#", "F#", "A"];

var tones = new List<(int Midi, float[] Samples)>();
for (var midi = 48; midi <= 93; midi += 3)
{
    var name = $"{names[(midi % 12) / 3]}{(midi / 12) - 1}v{layer}.wav";
    var samples = Mono(Path.Combine(source, name));
    var start = Onset(samples);
    var cents = Cents(samples, start, Frequency(midi));
    var tuned = Resample(samples, start, Math.Pow(2, -cents / 1200), (int)(Seconds * Rate));
    tones.Add((midi, tuned));
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name,-10} MIDI {midi}  {cents,6:+0.0;-0.0} cent"));
}

// One gain for all notes keeps the dynamics of the piano: the loudest peak becomes full scale.
var peak = tones.Max(tone => tone.Samples.Max(Math.Abs));
foreach (var (midi, samples) in tones)
{
    Write(Path.Combine(target, $"{midi}.wav"), samples, 0.99f / peak);
}

Console.WriteLine($"{tones.Count} tones in {Path.GetRelativePath(Environment.CurrentDirectory, target)}");
return 0;

static double Frequency(int midi) => 440 * Math.Pow(2, (midi - 69) / 12.0);

// The first sample above -40 dB of the peak, a millisecond early, so the attack stays whole.
static int Onset(float[] samples)
{
    var threshold = samples.Max(Math.Abs) * 0.01f;
    var first = Array.FindIndex(samples, sample => Math.Abs(sample) > threshold);
    return Math.Max(0, first - (Rate / 1000));
}

// How far the note lies from the expected pitch as the tuner of the app hears it: the median of its readings every
// 50 ms from the end of the attack to 1.2 seconds, about the part of the tone the exercises play.
static double Cents(float[] samples, int start, double expected)
{
    const int Window = 4096;
    var detector = new PitchDetector(Rate, Window);
    var readings = new List<double>();
    for (var from = start + (Rate / 10); from + Window <= start + (Rate * 6 / 5); from += Rate / 20)
    {
        var reading = detector.Detect(samples.AsSpan(from, Window));
        if (reading.HasPitch)
        {
            readings.Add(1200 * Math.Log2(reading.Frequency / expected));
        }
    }

    readings.Sort();
    return Math.Round(readings[readings.Count / 2], 1);
}

// Plays the samples faster by ratio (cubic Hermite interpolation) and fades out the last tenth of a second.
static float[] Resample(float[] samples, int start, double ratio, int length)
{
    var result = new float[length];
    var fade = (int)(FadeSeconds * Rate);
    for (var i = 0; i < length; i++)
    {
        var position = start + (i * ratio);
        var j = (int)position;
        var t = (float)(position - j);
        float At(int k) => k >= 0 && k < samples.Length ? samples[k] : 0;
        var (a, b, c, d) = (At(j - 1), At(j), At(j + 1), At(j + 2));
        var value = b + (0.5f * t * (c - a + (t * ((2 * a) - (5 * b) + (4 * c) - d + (t * ((3 * (b - c)) + d - a))))));
        result[i] = value * Math.Min(1f, (float)(length - i) / fade);
    }

    return result;
}

static float[] Mono(string path)
{
    using var reader = new BinaryReader(File.OpenRead(path));
    var (channels, bits, data) = Chunks(reader);
    if (bits != 16)
    {
        throw new InvalidDataException($"{path}: {bits} bit, expected 16");
    }

    var frames = data.Length / 2 / channels;
    var samples = new float[frames];
    for (var frame = 0; frame < frames; frame++)
    {
        var sum = 0f;
        for (var channel = 0; channel < channels; channel++)
        {
            sum += BitConverter.ToInt16(data, ((frame * channels) + channel) * 2) / 32768f;
        }

        samples[frame] = sum / channels;
    }

    return samples;
}

static (int Channels, int Bits, byte[] Data) Chunks(BinaryReader reader)
{
    reader.ReadBytes(12);
    int channels = 0, bits = 0;
    while (reader.BaseStream.Position < reader.BaseStream.Length)
    {
        var id = new string(reader.ReadChars(4));
        var size = reader.ReadInt32();
        if (id == "fmt ")
        {
            var format = reader.ReadBytes(size);
            channels = BitConverter.ToInt16(format, 2);
            var rate = BitConverter.ToInt32(format, 4);
            bits = BitConverter.ToInt16(format, 14);
            if (rate != Rate)
            {
                throw new InvalidDataException($"{rate} Hz, expected {Rate}");
            }
        }
        else if (id == "data")
        {
            return (channels, bits, reader.ReadBytes(size));
        }
        else
        {
            reader.ReadBytes(size + (size & 1));
        }
    }

    throw new InvalidDataException("no data chunk");
}

static void Write(string path, float[] samples, float gain)
{
    using var writer = new BinaryWriter(File.Create(path));
    writer.Write("RIFF"u8);
    writer.Write(36 + (samples.Length * 2));
    writer.Write("WAVEfmt "u8);
    writer.Write(16);
    writer.Write((short)1);
    writer.Write((short)1);
    writer.Write(Rate);
    writer.Write(Rate * 2);
    writer.Write((short)2);
    writer.Write((short)16);
    writer.Write("data"u8);
    writer.Write(samples.Length * 2);
    foreach (var sample in samples)
    {
        writer.Write((short)Math.Round(Math.Clamp(sample * gain, -1f, 1f) * 32767));
    }
}

static string FindRoot()
{
    for (var directory = new DirectoryInfo(Environment.CurrentDirectory); directory is not null; directory = directory.Parent)
    {
        if (File.Exists(Path.Combine(directory.FullName, "JustPractise.slnx")))
        {
            return directory.FullName;
        }
    }

    throw new DirectoryNotFoundException("JustPractise.slnx not found");
}
