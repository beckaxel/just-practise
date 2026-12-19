using JustPractise.Audio.Midi;

namespace JustPractise.Audio.Tests.Midi;

public sealed class MidiTests
{
    private readonly List<MidiNote> _notes = [];

    [Fact]
    public void ReadsNotesWithRunningStatusAndVelocityZeroAsRelease()
    {
        var parser = new MidiParser(_notes.Add);

        // C4 an, E4 an (Running Status), Clock dazwischen, C4 mit Stärke 0 aus, Pedal, G4 aus mit 0x80
        foreach (var value in new byte[] { 0x90, 60, 0xF8, 90, 64, 80, 60, 0, 0xB0, 64, 127, 0x80, 67, 40 })
        {
            parser.Feed(value);
        }

        Assert.Equal(
            [new MidiNote(60, 90, true), new MidiNote(64, 80, true), new MidiNote(60, 0, false), new MidiNote(67, 0, false)],
            _notes);
    }

    [Fact]
    public void IgnoresDataInsideSystemExclusive()
    {
        var parser = new MidiParser(_notes.Add);

        foreach (var value in new byte[] { 0xF0, 0x7E, 60, 90, 0xF7, 0x90, 62, 70 })
        {
            parser.Feed(value);
        }

        Assert.Equal([new MidiNote(62, 70, true)], _notes);
    }

    [Fact]
    public void ReleasesHeldKeysWhenTheDeviceGoes()
    {
        var parser = new MidiParser(_notes.Add);
        parser.Message(0x90, 60, 90);
        parser.Message(0x90, 64, 90);
        parser.Message(0x80, 60, 0);
        _notes.Clear();

        parser.ReleaseAll();
        parser.ReleaseAll();

        Assert.Equal([new MidiNote(64, 0, false)], _notes);
    }

    [Fact]
    public void PlaysATonAndReleasesItAfterItsLength()
    {
        var midi = new FakeMidi();
        var time = new TestTime();
        using var tones = new MidiTones(midi, time, TimeSpan.FromSeconds(1.4));

        Assert.True(tones.Play("E-Piano", 60));
        Assert.Equal(["E-Piano 90 60 80"], midi.Sent);
        Assert.True(tones.IsEcho(60));
        Assert.False(tones.IsEcho(62));
        time.Advance(TimeSpan.FromSeconds(0.4));
        Assert.False(tones.IsEcho(60)); // jetzt hat ihn jemand selbst gespielt

        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(["E-Piano 90 60 80", "E-Piano 80 60 0"], midi.Sent);
    }

    [Fact]
    public void TheVolumeChangesTheVelocity()
    {
        Assert.Equal(MidiTones.Velocity, MidiTones.VelocityFor(0));
        Assert.Equal(113, MidiTones.VelocityFor(6));
        Assert.Equal(14, MidiTones.VelocityFor(-30));
        Assert.Equal(1, MidiTones.VelocityFor(-200));
    }

    [Fact]
    public void ANewToneEndsThePreviousOne()
    {
        var midi = new FakeMidi();
        using var tones = new MidiTones(midi, new TestTime(), TimeSpan.FromSeconds(1.4));

        _ = tones.Play("E-Piano", 60);
        _ = tones.Play("E-Piano", 67);

        Assert.Equal(["E-Piano 90 60 80", "E-Piano 80 60 0", "E-Piano 90 67 80"], midi.Sent);
    }

    [Fact]
    public void PlaysAChordAndReleasesAllItsNotes()
    {
        var midi = new FakeMidi();
        var time = new TestTime();
        using var tones = new MidiTones(midi, time, TimeSpan.FromSeconds(1.4));

        Assert.True(tones.Play("E-Piano", [60, 64]));
        Assert.True(tones.IsEcho(60));
        Assert.True(tones.IsEcho(64));
        time.Advance(TimeSpan.FromSeconds(1.4));

        Assert.Equal(["E-Piano 90 60 80", "E-Piano 90 64 80", "E-Piano 80 60 0", "E-Piano 80 64 0"], midi.Sent);
    }

    [Fact]
    public void ReportsAMissingDevice()
    {
        using var tones = new MidiTones(new FakeMidi(), new TestTime(), TimeSpan.FromSeconds(1));

        Assert.False(tones.Play("weg", 60));
    }

    [Fact]
    public void PanicReleasesEverythingOnEveryChannel()
    {
        var midi = new FakeMidi();
        using var tones = new MidiTones(midi, new TestTime(), TimeSpan.FromSeconds(1));
        _ = tones.Play("E-Piano", 60);
        midi.Sent.Clear();

        tones.Panic();

        Assert.Equal("E-Piano 80 60 0", midi.Sent[0]); // der eigene Ton zuerst
        for (var channel = 0; channel < 16; channel++)
        {
            Assert.Contains($"E-Piano B{channel:X} 64 0", midi.Sent);
            Assert.Contains($"E-Piano B{channel:X} 120 0", midi.Sent);
            Assert.Contains($"E-Piano B{channel:X} 123 0", midi.Sent);
        }

        Assert.Contains("E-Piano 80 0 0", midi.Sent);
        Assert.Contains("E-Piano 80 127 0", midi.Sent);
    }

    [Fact]
    public void ListsDevicesAndKeepsTheListWhileNothingChanges()
    {
        var midi = new FakeMidi();
        using var devices = new MidiDevices(midi, new TestTime());
        devices.Refresh();
        Assert.Empty(devices.Inputs);
        var outputs = devices.Outputs;
        Assert.Equal(["E-Piano"], outputs);

        midi.Keyboards.Add("microKEY");
        devices.Refresh();
        Assert.Equal(["microKEY"], devices.Inputs);
        Assert.Same(outputs, devices.Outputs);
    }

    private sealed class FakeMidi : IMidi
    {
        public event Action<MidiNote>? Received
        {
            add { }
            remove { }
        }

        public List<string> Sent { get; } = [];

        public bool IsAvailable => true;

        public bool IsRunning => false;

        public bool StartListening() => true;

        public void StopListening()
        {
        }

        public void UseInput(string? name)
        {
        }

        public bool TryRead(out MidiNote note)
        {
            note = default;
            return false;
        }

        public List<string> Keyboards { get; } = [];

        public IReadOnlyList<string> Inputs() => [.. Keyboards];

        public IReadOnlyList<string> Outputs() => ["E-Piano"];

        public bool Send(string output, byte status, byte data1, byte data2)
        {
            if (output != "E-Piano")
            {
                return false;
            }

            Sent.Add($"{output} {status:X2} {data1} {data2}");
            return true;
        }

        public void Dispose()
        {
        }
    }

    /// <summary>Eine Uhr mit Timern, die nur weitergeht, wenn der Test es sagt; fällige Timer laufen in <see cref="Advance"/>.</summary>
    private sealed class TestTime : TimeProvider
    {
        private readonly List<TestTimer> _timers = [];
        private long _ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _ticks;

        public void Advance(TimeSpan by)
        {
            _ticks += by.Ticks;
            foreach (var timer in _timers.Where(timer => timer.Due <= _ticks).ToList())
            {
                _ = _timers.Remove(timer);
                timer.Callback(null);
            }
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new TestTimer(callback, _ticks + dueTime.Ticks, _timers);
            _timers.Add(timer);
            return timer;
        }

        private sealed class TestTimer(TimerCallback callback, long due, List<TestTimer> timers) : ITimer
        {
            public TimerCallback Callback { get; } = callback;

            public long Due { get; } = due;

            public bool Change(TimeSpan dueTime, TimeSpan period) => false;

            public void Dispose() => timers.Remove(this);

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
