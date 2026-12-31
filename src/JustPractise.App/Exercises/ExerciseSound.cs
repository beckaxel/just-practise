using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.Audio;
using JustPractise.Audio.Midi;
using JustPractise.Audio.Tones;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Exercises;

/// <summary>Ein MIDI-Gerät in der Wahl „Töne über“.</summary>
public sealed record OutputChoice(string Name, string Label, bool IsSelected);

/// <summary>
/// Die Töne zum Anhören, gemeinsam für Intervall- und Akkordübung: Lautstärke, Lage, der Ton der Klaviertastatur und wo
/// sie klingen, über den Lautsprecher oder ein MIDI-Gerät (<see cref="DeviceMemory.ToneOutput"/>).
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class ExerciseSound : ObservableObject, IDisposable
{
    /// <summary>So lange nach dem Ende eines Tons hört das Mikrofon noch weg: Nachhall im Raum und im Lautsprecher.</summary>
    private static readonly TimeSpan Echo = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// So lange nach dem ersten Ton kommt beim Nacheinander der zweite: wenn der erste ausklingt, damit man zwei Töne
    /// hört und keinen Zweiklang. Kürzer als ein Ton, damit das Mikrofon dazwischen nicht zuhört.
    /// </summary>
    private static readonly TimeSpan Gap = TimeSpan.FromSeconds(1.15);

    /// <summary>So schnell folgen die Töne eines Akkords aufeinander; bei drei oder vier dauerte es sonst zu lange.</summary>
    private static readonly TimeSpan ChordGap = TimeSpan.FromSeconds(0.6);

    /// <summary>So schnell folgen die Töne einer Tonleiter aufeinander.</summary>
    private static readonly TimeSpan ScaleGap = TimeSpan.FromSeconds(0.4);

    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly ExerciseStore _store;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator;
    private readonly ITonePlayer _tones;
    private readonly MidiTones _midiTones;
    private readonly TimeProvider _time;
    private bool _ready;
    private readonly IMidi _midi;
    private long _quietUntil = long.MinValue;
    private readonly Queue<int> _following = [];
    private TimeSpan _gap;
    private bool _followsAlone;
    private long _followsAt;

    public ExerciseSound(
        DataFileKeeper<AppSettings> settings,
        ExerciseStore store,
        DataFileKeeper<DeviceMemory> memory,
        Translator translator,
        ITonePlayer tones,
        IMidi midi,
        TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(tones);
        ArgumentNullException.ThrowIfNull(midi);
        ArgumentNullException.ThrowIfNull(time);
        _settings = settings;
        _store = store;
        _memory = memory;
        _translator = translator;
        _tones = tones;
        _midiTones = new MidiTones(midi, time, ToneSound.Length);
        _time = time;
        _midi = midi;
        HasMidi = midi.IsAvailable;
        MidiKeysSound = memory.Value.MidiKeysSound ?? false;
        IsSpeakerOutput = memory.Value.ToneOutput is null;
        Load();
        store.Switched += (_, _) => Load();
        midi.Received += OnMidiReceived;
    }

    /// <summary>Stellt ein, was für das gewählte Instrument gespeichert ist, ohne es wieder zu schreiben.</summary>
    private void Load()
    {
        _ready = false;
        VolumeDb = Saved.EffectiveVolumeDb;
        IsLow = Saved.IsLow;
        KeyboardSounds = Saved.KeyboardSounds;
        _ready = true;
    }

    /// <summary>Die Lautstärke aller Töne in dB.</summary>
    [ObservableProperty]
    public partial double VolumeDb { get; set; }

    /// <summary>Die Klaviertastatur klingt beim Antippen; sonst ist sie stumm.</summary>
    [ObservableProperty]
    public partial bool KeyboardSounds { get; private set; }

    /// <summary>Die Töne klingen tief (Grundton C3 bis H3) statt hoch (C4 bis H4).</summary>
    [ObservableProperty]
    public partial bool IsLow { get; private set; }

    /// <summary>Wo die Töne klingen können: die MIDI-Geräte, die MIDI annehmen; der Lautsprecher steht davor.</summary>
    public ObservableCollection<OutputChoice> Outputs { get; } = [];

    /// <summary>Die Töne klingen über den Lautsprecher.</summary>
    [ObservableProperty]
    public partial bool IsSpeakerOutput { get; private set; }

    /// <summary>Was man auf einem MIDI-Keyboard spielt, klingt über den Lautsprecher, solange man die Taste hält.</summary>
    [ObservableProperty]
    public partial bool MidiKeysSound { get; private set; }

    /// <summary>Es gibt MIDI auf diesem System; sonst fehlt die Wahl „Töne über“.</summary>
    public bool HasMidi { get; }

    /// <summary>Ein Ton klingt oder hallt noch nach: Das Mikrofon würde ihn hören.</summary>
    public bool IsSounding => _time.GetTimestamp() < _quietUntil;

    /// <summary>Welche Note eines MIDI-Keyboards dem untersten C der Klaviertastatur entspricht.</summary>
    public int LowestKey => Saved.SoundingKey(0, 0);

    private ToneSettings Saved => _store.Value.EffectiveTones;

    private int Transposition => _settings.Value.Tuner.EffectiveTransposeSemitones;

    /// <summary>Ob eine empfangene MIDI-Note das Echo eines eben gespielten Tons sein kann (MIDI Thru).</summary>
    public bool IsEcho(int note) => _midiTones.IsEcho(note);

    /// <summary>Tasten eines MIDI-Keyboards klingen gerade: Das Mikrofon hört so lange weg und bis sie verklungen sind.</summary>
    public void KeepQuiet() =>
        _quietUntil = Math.Max(_quietUntil, _time.GetTimestamp() + (long)((KeyVoice.Release + Echo).TotalSeconds * _time.TimestampFrequency));

    /// <summary>Etwas anderes klingt so lange, z. B. der Übetimer: Das Mikrofon hört weg, bis es verklungen ist.</summary>
    public void KeepQuiet(TimeSpan length) =>
        _quietUntil = Math.Max(_quietUntil, _time.GetTimestamp() + (long)((length + Echo).TotalSeconds * _time.TimestampFrequency));

    /// <summary>Lässt alle Tasten los, z. B. wenn man die Übung mit gehaltener Taste verlässt: Ihr Loslassen kommt nicht mehr an.</summary>
    public void ReleaseMidiKeys() => _tones.ReleaseKeys();

    /// <summary>Beendet jeden hängenden Ton, auf allen MIDI-Geräten (im Hintergrund) und in der App.</summary>
    public Task PanicAsync()
    {
        _tones.ReleaseKeys();
        return Task.Run(_midiTones.Panic);
    }

    /// <summary>
    /// Spielt die Tasten eines MIDI-Keyboards sofort, auf dem MIDI-Thread; der Takt der Oberfläche wäre beim Spielen zu
    /// hören. Sie klingen wie die Klaviertastatur, bei transponierenden Instrumenten also wie das Instrument.
    /// </summary>
    private void OnMidiReceived(MidiNote key)
    {
        if (!key.On)
        {
            _tones.ReleaseKey(key.Note);
        }
        else if (_memory.Value.MidiKeysSound == true && !_midiTones.IsEcho(key.Note))
        {
            var sounding = key.Note - (((Transposition % 12) + 12) % 12);
            _tones.PressKey(key.Note, ToneSound.Frequency(sounding, _settings.Value.Tuner.EffectiveReferenceHz), key.Velocity);
        }
    }

    /// <summary>Spielt Töne zugleich, als Halbtöne über dem Grundton <paramref name="writtenRoot"/>, klingend in der gewählten Lage.</summary>
    public void Play(int writtenRoot, params IEnumerable<int> semitones)
    {
        var root = Saved.SoundingRoot(writtenRoot, Transposition);
        PlayMidi([.. semitones.Select(step => root + step)]);
    }

    /// <summary>
    /// Spielt Töne nacheinander, als Halbtöne über dem Grundton. Den ersten sofort, die übrigen bringt
    /// <see cref="Tick"/>; jeder andere Ton und <see cref="CancelFollowing"/> kommen ihnen zuvor.
    /// </summary>
    public void PlayInSequence(int writtenRoot, params IReadOnlyList<int> semitones) =>
        PlayInSequence(writtenRoot, semitones, semitones.Count > 2 ? ChordGap : Gap, alone: false);

    /// <summary>Wie <see cref="PlayInSequence(int, IReadOnlyList{int})"/>, aber im Tempo einer Tonleiter, und jeder Ton beendet den vorigen: Ineinander klängen sie verwaschen.</summary>
    public void PlayScale(int writtenRoot, IReadOnlyList<int> semitones) => PlayInSequence(writtenRoot, semitones, ScaleGap, alone: true);

    /// <summary>Es kommen noch Töne nach.</summary>
    public bool HasFollowing => _following.Count > 0;

    private void PlayInSequence(int writtenRoot, IReadOnlyList<int> semitones, TimeSpan gap, bool alone)
    {
        var root = Saved.SoundingRoot(writtenRoot, Transposition);
        CancelFollowing();
        foreach (var step in semitones)
        {
            _following.Enqueue(root + step);
        }

        _gap = gap;
        _followsAlone = alone;
        PlayFollowing();
    }

    private void PlayFollowing()
    {
        Sound([_following.Dequeue()], _followsAlone);
        _followsAt = _time.GetTimestamp() + (long)(_gap.TotalSeconds * _time.TimestampFrequency);
    }

    /// <summary>Was von <see cref="PlayInSequence"/> noch fehlt, kommt nicht mehr, z. B. weil die nächste Aufgabe dran ist.</summary>
    public void CancelFollowing() => _following.Clear();

    /// <summary>Spielt den nächsten Ton, wenn es so weit ist; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        if (_following.Count > 0 && _time.GetTimestamp() >= _followsAt)
        {
            PlayFollowing();
        }
    }

    /// <summary>Spielt eine Taste der Klaviertastatur, wenn sie nicht stumm ist.</summary>
    public void PlayKey(int key)
    {
        if (KeyboardSounds)
        {
            PlayMidi([Saved.SoundingKey(key, Transposition)]);
        }
    }

    private void PlayMidi(IReadOnlyList<int> notes)
    {
        CancelFollowing();
        Sound(notes);
    }

    /// <param name="alone">ein einzelner Ton, der dämpft, was noch klingt; auf einem MIDI-Gerät ist das immer so</param>
    private void Sound(IReadOnlyList<int> notes, bool alone = false)
    {
        // Über das gewählte MIDI-Gerät, sonst (auch wenn es fehlt) über den Lautsprecher.
        if (_memory.Value.ToneOutput is not { } output || !_midiTones.Play(output, notes, VolumeDb))
        {
            var reference = _settings.Value.Tuner.EffectiveReferenceHz;
            if (alone)
            {
                _tones.PlayAlone(ToneSound.Frequency(notes[0], reference));
            }
            else
            {
                _tones.Play([.. notes.Select(note => ToneSound.Frequency(note, reference))]);
            }
        }

        _quietUntil = _time.GetTimestamp() + (long)((ToneSound.Length + Echo).TotalSeconds * _time.TimestampFrequency);
    }

    [RelayCommand]
    private void ResetVolume() => VolumeDb = 0;

    /// <summary>Schaltet nur die Klaviertastatur stumm oder wieder an; die Töne der Aufgabe klingen weiter.</summary>
    [RelayCommand]
    private void ToggleKeyboardSound() => Change(tones => tones.WithKeyboardSound(!tones.KeyboardSounds));

    [RelayCommand]
    private void UseHigh() => Change(tones => tones.WithLow(false));

    [RelayCommand]
    private void UseLow() => Change(tones => tones.WithLow(true));

    /// <summary>Lässt die Töne über den Lautsprecher klingen.</summary>
    [RelayCommand]
    private void UseSpeaker() => ChooseOutput(null);

    /// <summary>Lässt die Töne über dieses MIDI-Gerät klingen.</summary>
    [RelayCommand]
    private void UseOutput(OutputChoice? choice)
    {
        if (choice is not null)
        {
            ChooseOutput(choice.Name);
        }
    }

    [RelayCommand]
    private void UseMidiKeysSound() => ChangeMidiKeysSound(true);

    [RelayCommand]
    private void UseNoMidiKeysSound() => ChangeMidiKeysSound(false);

    private void ChangeMidiKeysSound(bool sounds)
    {
        _memory.Update(memory => (memory.MidiKeysSound ?? false) == sounds ? memory : memory with { MidiKeysSound = sounds ? true : null });
        MidiKeysSound = sounds;
        if (!sounds)
        {
            _tones.ReleaseKeys();
        }
    }

    /// <summary>Liest die MIDI-Geräte neu ein; ein gewähltes, das gerade fehlt, steht als „nicht angeschlossen“ dabei.</summary>
    public void ShowOutputs()
    {
        var chosen = _memory.Value.ToneOutput;
        var names = _midiTones.Outputs().ToList();
        Outputs.Clear();
        foreach (var name in names)
        {
            Outputs.Add(new OutputChoice(name, name, name == chosen));
        }

        if (chosen is not null && !names.Contains(chosen))
        {
            Outputs.Add(new OutputChoice(chosen, _translator.Format("exercises.intervals.outputMissing", new Dictionary<string, object?> { ["device"] = chosen }), IsSelected: true));
        }

        IsSpeakerOutput = chosen is null;
    }

    /// <summary>Beim Beenden: Ein Ton auf dem MIDI-Gerät hört auf.</summary>
    public void Dispose()
    {
        _midi.Received -= OnMidiReceived;
        _midiTones.Dispose();
    }

    /// <summary>Lässt die Töne über dieses MIDI-Gerät klingen; <c>null</c> für den Lautsprecher.</summary>
    public void ChooseOutput(string? name)
    {
        _memory.Update(memory => memory.ToneOutput == name ? memory : memory with { ToneOutput = name });
        ShowOutputs();
    }

    partial void OnVolumeDbChanged(double value)
    {
        _tones.SetVolume(value);
        if (_ready)
        {
            Change(tones => tones.WithVolumeDb(value));
        }
    }

    private void Change(Func<ToneSettings, ToneSettings> change)
    {
        _store.Update(all =>
        {
            var before = all.EffectiveTones;
            var tones = change(before);
            return tones == before ? all : all.WithTones(tones);
        });
        IsLow = Saved.IsLow;
        KeyboardSounds = Saved.KeyboardSounds;
    }
}
