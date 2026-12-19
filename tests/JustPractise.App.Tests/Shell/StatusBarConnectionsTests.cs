using System.Globalization;
using JustPractise.App.Exercises;
using JustPractise.App.Instruments;
using JustPractise.App.Localization;
using JustPractise.App.Shell;
using JustPractise.App.Tests.Exercises;
using JustPractise.App.Tests.Tuner;
using JustPractise.App.Tuner;
using JustPractise.Audio;
using JustPractise.Audio.Midi;
using JustPractise.Audio.Tuner;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Shell;

public sealed class StatusBarConnectionsTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator = new(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("de-DE"));
    private readonly FakeMidi _midi = new();
    private readonly FakeTones _tones = new();
    private readonly FakeDevice _device = new();

    public StatusBarConnectionsTests()
    {
        _settings = new(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));
        _memory = Memory();
    }

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    private DataFileKeeper<DeviceMemory> Memory() => new(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));

    [Fact]
    public void ShowsWhetherTheMicrophoneIsOpen()
    {
        using var tracker = new PitchTracker(new ToneInput(), TimeProvider.System);
        using var devices = new MidiDevices(_midi, TimeProvider.System);
        var connections = Create(tracker, devices, out _);

        connections.Tick();
        Assert.Equal((false, "aus"), (connections.Microphone.IsActive, connections.Microphone.Text));

        Assert.True(tracker.Start(null));
        connections.Tick();
        Assert.Equal((true, "Microphone"), (connections.Microphone.IsActive, connections.Microphone.Text));

        tracker.Stop();
        connections.Tick();
        Assert.False(connections.Microphone.IsActive);
    }

    [Fact]
    public async Task ListsMidiDevicesAndStopsStuckNotes()
    {
        _midi.Keyboards.AddRange(["microKEY", "E-Piano"]);
        _midi.Devices.Add("E-Piano");
        using var tracker = new PitchTracker(new ToneInput(), TimeProvider.System);
        using var devices = new MidiDevices(_midi, TimeProvider.System);
        Assert.True(SpinWait.SpinUntil(() => devices.Inputs.Count == 2 && devices.Outputs.Count == 1, TimeSpan.FromSeconds(10)));
        var connections = Create(tracker, devices, out var input);

        connections.Tick();
        Assert.Equal("microKEY, E-Piano", connections.MidiInput.Text);
        Assert.Equal("aus", connections.MidiOutput.Text);
        Assert.StartsWith("microKEY\nE-Piano\n", connections.MidiInput.Tip, StringComparison.Ordinal);

        input.SetShown(true);
        _midi.Down(60);
        input.Read(_ => { });
        Assert.Single(input.HeldKeys);

        await connections.PanicCommand.ExecuteAsync(null);
        Assert.Empty(input.HeldKeys);
        Assert.Contains("-", _tones.Keys);
        Assert.Contains("E-Piano BF 123", _midi.Sent);
    }

    [Fact]
    public async Task TheMasterVolumeIsRememberedForThisComputer()
    {
        var master = new MasterVolumeViewModel(_device, _memory, _translator);
        Assert.Equal((0, "0 dB"), (master.VolumeDb, master.Text));

        master.VolumeDb = -12;
        Assert.Equal((-12, "−12 dB"), (_device.VolumeDb, master.Text));
        await _memory.FlushAsync();
        _ = new MasterVolumeViewModel(_device, Memory(), _translator);
        Assert.Equal(-12, _device.VolumeDb);

        master.VolumeDb = MasterVolumeViewModel.MinDb;
        Assert.Equal((double.NegativeInfinity, "stumm"), (_device.VolumeDb, master.Text));

        master.ResetCommand.Execute(null);
        Assert.Equal(0, _device.VolumeDb);
        Assert.Null(_memory.Value.MasterVolumeDb);
    }

    [Fact]
    public void MutingKeepsTheSliderAndMovingItUnmutes()
    {
        var master = new MasterVolumeViewModel(_device, _memory, _translator) { VolumeDb = -12 };

        master.ToggleMuteCommand.Execute(null);
        Assert.Equal((double.NegativeInfinity, -12, "stumm"), (_device.VolumeDb, master.VolumeDb, master.Text));
        Assert.Equal(-12, _memory.Value.MasterVolumeDb); // stumm gilt nur bis zum Beenden

        master.ToggleMuteCommand.Execute(null);
        Assert.Equal((-12, false), (_device.VolumeDb, master.IsSilent));

        master.ToggleMuteCommand.Execute(null);
        master.VolumeDb = -20;
        Assert.Equal((-20, false), (_device.VolumeDb, master.IsMuted));

        // Ganz links ist auch stumm; das Symbol führt zurück zur letzten hörbaren Stelle.
        master.VolumeDb = MasterVolumeViewModel.MinDb;
        master.ToggleMuteCommand.Execute(null);
        Assert.Equal(-20, _device.VolumeDb);

        master.ResetCommand.Execute(null);
        master.ToggleMuteCommand.Execute(null);
        master.ResetCommand.Execute(null);
        Assert.Equal((0, false), (_device.VolumeDb, master.IsSilent));
    }

    [Fact]
    public void AMutedMicrophoneIsClosedUntilUnmuted()
    {
        var microphone = new ToneInput();
        using var tracker = new PitchTracker(microphone, new SteppedTime());
        using var devices = new MidiDevices(_midi, new SteppedTime());
        var connections = Create(tracker, devices, out _);

        Assert.True(tracker.Start(null));
        connections.ToggleMicrophoneMuteCommand.Execute(null);
        Assert.False(microphone.IsOpen);
        Assert.Equal((true, "stumm"), (connections.IsMicrophoneMuted, connections.Microphone.Text));

        Assert.True(tracker.Start(null)); // ein zweiter Nutzer öffnet es nicht
        Assert.False(microphone.IsOpen);

        connections.ToggleMicrophoneMuteCommand.Execute(null);
        Assert.True(microphone.IsOpen);

        tracker.Stop();
        Assert.True(microphone.IsOpen);
        tracker.Stop();
        Assert.False(microphone.IsOpen);

        // Ohne Nutzer öffnet auch das Freigeben nichts.
        connections.ToggleMicrophoneMuteCommand.Execute(null);
        connections.ToggleMicrophoneMuteCommand.Execute(null);
        Assert.False(microphone.IsOpen);
        Assert.Equal("aus", connections.Microphone.Text);
    }

    [Fact]
    public async Task ChoosesOtherDevicesAndRemembersThem()
    {
        _midi.Keyboards.AddRange(["microKEY", "E-Piano"]);
        _midi.Devices.Add("E-Piano");
        var microphone = new ToneInput();
        using var tracker = new PitchTracker(microphone, new SteppedTime());
        using var devices = new MidiDevices(_midi, new SteppedTime());
        devices.Refresh();
        var connections = Create(tracker, devices, out _);

        connections.Output.Refresh();
        Assert.Equal([(null, true), ("Speakers", false), ("Headphones", false)], connections.Output.Choices.Select(c => (c.Name, c.IsSelected)));
        await Choose(connections.Output, "Headphones");
        Assert.Equal("Headphones", _memory.Value.OutputDevice);
        await connections.Output.ChooseCommand.ExecuteAsync(new DeviceChoice("Broken", "Broken", false));
        Assert.Equal("Headphones", _memory.Value.OutputDevice); // ließ sich nicht öffnen

        Assert.True(tracker.Start(null));
        await Choose(connections.Microphone, "Interface");
        Assert.Equal(("Interface", "Interface"), (microphone.OpenedDevice, _memory.Value.InputDevice));
        Assert.True(microphone.IsOpen);

        await Choose(connections.MidiInput, "microKEY");
        await Choose(connections.MidiOutput, "E-Piano");
        connections.Tick();
        Assert.Equal(("microKEY", "microKEY", "E-Piano"), (_midi.Input, connections.MidiInput.Text, connections.MidiOutput.Text));

        // Abgezogen: rot, und in der Liste bleibt es stehen.
        _ = _midi.Keyboards.Remove("microKEY");
        devices.Refresh();
        connections.Tick();
        Assert.Equal(("nicht angeschlossen", true), (connections.MidiInput.Text, connections.MidiInput.IsWarning));
        connections.MidiInput.Refresh();
        Assert.Equal("microKEY (nicht angeschlossen)", connections.MidiInput.Choices[^1].Label);

        await connections.MidiInput.ChooseCommand.ExecuteAsync(connections.MidiInput.Choices[0]);
        Assert.Null(_midi.Input);
        Assert.Null(_memory.Value.MidiInput);
    }

    private static Task Choose(DevicePicker picker, string name)
    {
        picker.Refresh();
        return picker.ChooseCommand.ExecuteAsync(picker.Choices.Single(choice => choice.Name == name));
    }

    private ConnectionsViewModel Create(PitchTracker tracker, MidiDevices devices, out ExerciseInput input)
    {
        var store = new ExerciseStore(_settings, new InstrumentScope());
        var sound = new ExerciseSound(_settings, store, _memory, _translator, _tones, _midi, TimeProvider.System);
        input = new ExerciseInput(_settings, store, _memory, _translator, tracker, _midi, sound);
        var tuner = new TunerViewModel(tracker, _settings, _memory, _translator, TimeProvider.System);
        return new ConnectionsViewModel(_device, tracker, tuner, _midi, devices, sound, input, _memory, _translator);
    }

    private sealed class FakeDevice : IAudioDevice
    {
        public List<string?> Used { get; } = [];

        public IReadOnlyList<string> DeviceNames() => ["Speakers", "Headphones"];

        public bool UseDevice(string? name)
        {
            Used.Add(name);
            return name != "Broken";
        }

        public bool IsAvailable => true;

        public string? Name => "Speakers";

        public long LateCallbacks => 0;

        public double VolumeDb { get; private set; }

        public void SetMasterVolume(double volumeDb) => VolumeDb = volumeDb;
    }
}
