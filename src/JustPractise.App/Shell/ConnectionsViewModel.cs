using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Localization;
using JustPractise.App.Tuner;
using JustPractise.Audio;
using JustPractise.Audio.Midi;
using JustPractise.Audio.Tuner;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Womit die App verbunden ist, in der Statusleiste: Ausgabegerät, Mikrofon und MIDI-Geräte, jeweils zum Wechseln, dazu
/// das Mikrofon zum Stummschalten und der Knopf, der hängende Töne beendet. Die Wahl gilt pro Rechner.
/// </summary>
public sealed partial class ConnectionsViewModel : ObservableObject
{
    private readonly IAudioDevice _device;
    private readonly PitchTracker _tracker;
    private readonly TunerViewModel _tuner;
    private readonly MidiDevices _midiDevices;
    private readonly ExerciseSound _sound;
    private readonly ExerciseInput _input;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator;
    private State? _shown;

    public ConnectionsViewModel(
        IAudioDevice device,
        PitchTracker tracker,
        TunerViewModel tuner,
        IMidi midi,
        MidiDevices midiDevices,
        ExerciseSound sound,
        ExerciseInput input,
        DataFileKeeper<DeviceMemory> memory,
        Translator translator)
    {
        ArgumentNullException.ThrowIfNull(midi);
        _device = device;
        _tracker = tracker;
        _tuner = tuner;
        _midiDevices = midiDevices;
        _sound = sound;
        _input = input;
        _memory = memory;
        _translator = translator;
        HasMidi = midi.IsAvailable;
        Output = new DevicePicker(() => Choices("status.defaultName", device.DeviceNames(), memory.Value.OutputDevice), UseOutputAsync);
        Microphone = new DevicePicker(() => Choices("status.defaultName", tracker.DeviceNames(), memory.Value.InputDevice), UseMicrophone);
        MidiInput = new DevicePicker(() => Choices("status.midiInAll", midiDevices.Inputs, memory.Value.MidiInput), UseMidiInput);
        MidiOutput = new DevicePicker(() => Choices("status.midiOutNone", midiDevices.Outputs, memory.Value.ToneOutput), UseMidiOutput);
    }

    public DevicePicker Output { get; }

    public DevicePicker Microphone { get; }

    public DevicePicker MidiInput { get; }

    public DevicePicker MidiOutput { get; }

    /// <summary>Das Mikrofon ist stummgeschaltet: Es bleibt zu, auch wenn Stimmgerät oder Übung zuhören wollen.</summary>
    [ObservableProperty]
    public partial bool IsMicrophoneMuted { get; private set; }

    /// <summary>Es gibt MIDI auf diesem System.</summary>
    public bool HasMidi { get; }

    /// <summary>Holt den Stand; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        if (Output.ChooseCommand.IsRunning)
        {
            return; // zwischen zwei Geräten: sonst blitzt „kein Gerät“ auf
        }

        var memory = _memory.Value;
        var current = new State(
            _device.IsAvailable, _device.Name, _tracker.IsRunning, _tracker.IsMuted, _tracker.IsWanted, _tracker.DeviceName,
            _midiDevices.Inputs, _midiDevices.Outputs, memory.MidiInput, memory.ToneOutput, _translator.Language);
        if (current == _shown)
        {
            return;
        }

        _shown = current;
        ShowOutput(current);
        ShowMicrophone(current);
        ShowMidi(MidiInput, current.Inputs, current.Input, "status.midiInTip", "status.midiInUsed",
            current.Inputs.Count == 0 ? _translator.Get("status.none") : string.Join(", ", current.Inputs));
        ShowMidi(MidiOutput, current.Outputs, current.Tones, "status.midiOutTip", "status.midiOutUsed",
            _translator.Get(current.Outputs.Count == 0 ? "status.none" : "status.off"));
    }

    private void ShowOutput(State state)
    {
        var text = !state.HasOutput ? _translator.Get("status.noOutput") : state.OutputName ?? _translator.Get("status.defaultName");
        Output.Show(text, text, isWarning: !state.HasOutput);
    }

    private void ShowMicrophone(State state)
    {
        IsMicrophoneMuted = state.Muted;
        var text = state.Microphone ? state.MicrophoneName ?? _translator.Get("status.defaultName")
            : _translator.Get(state.Muted ? "status.silent" : state.Wanted ? "status.unavailable" : "status.off");
        Microphone.Show(text, text, isWarning: !state.Microphone && (state.Muted || state.Wanted), isActive: state.Microphone);
    }

    /// <summary>Ein gewähltes Gerät steht mit Namen da oder dass es fehlt; ohne Wahl <paramref name="others"/>.</summary>
    private void ShowMidi(DevicePicker picker, IReadOnlyList<string> names, string? chosen, string tip, string usedTip, string others)
    {
        var missing = chosen is not null && !names.Contains(chosen);
        var use = chosen is null ? _translator.Get(tip) : _translator.Format(usedTip, Named(missing ? Missing(chosen) : chosen));
        picker.Show(missing ? _translator.Get("status.missing") : chosen ?? others, string.Join('\n', [.. names, use]), isWarning: missing);
    }

    private async Task UseOutputAsync(string? name)
    {
        if (await Task.Run(() => _device.UseDevice(name)))
        {
            _memory.Update(memory => memory.OutputDevice == name ? memory : memory with { OutputDevice = name });
        }
    }

    private Task UseMicrophone(string? name)
    {
        _memory.Update(memory => memory.InputDevice == name ? memory : memory with { InputDevice = name });
        _ = _tracker.UseDevice(name);
        _tuner.RefreshDevices(); // dort steht dieselbe Wahl in den Einstellungen
        return Task.CompletedTask;
    }

    private Task UseMidiInput(string? name)
    {
        _input.ChooseMidiInput(name);
        return Task.CompletedTask;
    }

    private Task UseMidiOutput(string? name)
    {
        _sound.ChooseOutput(name);
        return Task.CompletedTask;
    }

    [RelayCommand]
    private void ToggleMicrophoneMute()
    {
        _ = _tracker.SetMuted(!_tracker.IsMuted);
        Tick();
    }

    /// <summary>Beendet jeden hängenden Ton, auch auf den MIDI-Geräten.</summary>
    [RelayCommand]
    private async Task PanicAsync()
    {
        _input.ReleaseHeldKeys();
        await _sound.PanicAsync();
    }

    /// <summary>Zuerst „Standardgerät“, „alle“ oder „keins“, dann die Geräte; ein gewähltes, das fehlt, steht am Ende.</summary>
    private List<DeviceChoice> Choices(string standard, IReadOnlyList<string> names, string? chosen)
    {
        List<DeviceChoice> choices =
        [
            new(null, _translator.Get(standard), chosen is null),
            .. names.Distinct().Select(name => new DeviceChoice(name, name, name == chosen)),
        ];
        if (chosen is not null && !names.Contains(chosen))
        {
            choices.Add(new DeviceChoice(chosen, Missing(chosen), IsSelected: true));
        }

        return choices;
    }

    private string Missing(string name) =>
        _translator.Format("exercises.intervals.outputMissing", new Dictionary<string, object?> { ["device"] = name });

    private static Dictionary<string, object?> Named(string name) => new() { ["name"] = name };

    private sealed record State(
        bool HasOutput,
        string? OutputName,
        bool Microphone,
        bool Muted,
        bool Wanted,
        string? MicrophoneName,
        IReadOnlyList<string> Inputs,
        IReadOnlyList<string> Outputs,
        string? Input,
        string? Tones,
        string Language);
}
