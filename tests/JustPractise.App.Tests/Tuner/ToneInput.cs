using JustPractise.Audio;
using JustPractise.Audio.Tuner;

namespace JustPractise.App.Tests.Tuner;

/// <summary>Ein Eingabegerät, das beim Öffnen einen Sinus der gewünschten Frequenz liefert.</summary>
internal sealed class ToneInput : IAudioInput
{
    public string? DeviceName => "Microphone";

    private InputRing? _ring;

    public double Frequency { get; set; } = 440;

    public bool Fails { get; set; }

    public bool IsOpen => _ring is not null;

    public string? OpenedDevice { get; private set; }

    public int SampleRate => 48000;

    public IReadOnlyList<string> DeviceNames() => ["Mikrofon", "Interface"];

    public bool Open(string? deviceName, InputRing ring)
    {
        if (Fails)
        {
            return false;
        }

        OpenedDevice = deviceName;
        _ring = ring;
        return true;
    }

    public void Close() => _ring = null;

    /// <summary>Vor jeder Messung: ein frisches Fenster mit dem aktuellen Ton.</summary>
    public void Fill()
    {
        var samples = new float[4096];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = Frequency > 0 ? (float)(0.3 * Math.Sin(2 * Math.PI * Frequency * i / SampleRate)) : 0;
        }

        _ring?.Write(samples, 1);
    }
}

/// <summary>Eine Uhr, die nur auf Anweisung läuft; ihr Takt misst nie von selbst.</summary>
internal sealed class SteppedTime : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => _ticks;

    public void Advance(TimeSpan by) => _ticks += by.Ticks;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) => new NoTimer();

    private sealed class NoTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
