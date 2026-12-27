using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.Audio.Midi;
using JustPractise.Audio.Tuner;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Core.Tuner;
using JustPractise.Storage;

namespace JustPractise.App.Exercises;

/// <summary>
/// Was man einer Übung vorspielt, gemeinsam für Intervall- und Akkordübung: über das Mikrofon oder ein MIDI-Gerät. Die
/// Klaviertastatur auf dem Bildschirm geht direkt an die Übung.
/// </summary>
/// <remarks>
/// Aufrufe kommen vom UI-Thread. Das Mikrofon teilt sich den <see cref="PitchTracker"/> mit dem Stimmgerät; es ist nur
/// offen, solange es hier eingeschaltet ist, und schließt, wenn man die Übung verlässt (<see cref="StopListening"/>).
/// Solange ein Ton der Übung klingt und kurz danach, wertet es nichts aus, damit die Übung nicht sich selbst hört.
/// MIDI hört auf alle Geräte oder ein gewähltes, solange eine der Übungen zu sehen ist (<see cref="SetShown"/>).
/// </remarks>
public sealed partial class ExerciseInput(
    DataFileKeeper<AppSettings> settings,
    DataFileKeeper<DeviceMemory> memory,
    Translator translator,
    PitchTracker tracker,
    IMidi midi,
    ExerciseSound sound) : ObservableObject, IDisposable
{
    private readonly StableNote _stable = new();
    private readonly SortedSet<int> _held = [];
    private long _lastMeasured = -1;
    private bool _heldLow;

    /// <summary>Das Mikrofon ist offen und hört mit.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHearing))]
    public partial bool IsListening { get; private set; }

    /// <summary>Das Mikrofon ist stummgeschaltet, für alle: Eingeschaltet pausiert es, bis es freigegeben wird.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHearing))]
    public partial bool IsMuted { get; private set; }

    /// <summary>Eingeschaltet und nicht stumm.</summary>
    public bool IsHearing => IsListening && !IsMuted;

    /// <summary>Das Eingabegerät ließ sich nicht öffnen.</summary>
    [ObservableProperty]
    public partial bool IsMicrophoneUnavailable { get; private set; }

    /// <summary>Der Ton, den das Mikrofon gerade hört, so wie das Instrument ihn liest; sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHeard))]
    public partial string HeardText { get; private set; } = "";

    /// <summary>
    /// Die gerade gehaltenen Tasten der MIDI-Geräte, in Halbtönen über dem untersten C der Klaviertastatur; was
    /// außerhalb liegt, ist kleiner als 0 oder größer als sie.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<int> HeldKeys { get; private set; } = [];

    public bool HasHeard => HeardText.Length > 0;

    /// <summary>Wie die Tonnamen der Aufgaben heißen; sie folgen der Sprache.</summary>
    public NoteNaming Naming => translator.NoteNaming;

    /// <summary>Um wie viele Halbtöne das Instrument höher liest, als es klingt, eingestellt am Stimmgerät.</summary>
    public int Transposition => settings.Value.Tuner.EffectiveTransposeSemitones;

    /// <summary>Bei transponierender Stimmung, z. B. „in E♭“: so hört das Mikrofon. Sonst leer.</summary>
    public string TranspositionText => Transposition == 0
        ? ""
        : translator.Format("tuner.inKey", new Dictionary<string, object?> { ["key"] = Core.Instruments.TuningName.Display(Transposition, Naming) });

    /// <summary>Der Name eines gespielten Tons ohne Oktave, mit ♯ oder ♭ wie beim Stimmgerät eingestellt.</summary>
    public string PitchName(int note) => new TunedNote(note, 0).Name(Naming, settings.Value.Language.EffectiveAccidentals);

    /// <summary>
    /// Wie ein gespielter Ton geschrieben wird, mit ♯ oder ♭ wie beim Stimmgerät eingestellt; stehen dort beide Namen,
    /// mit ♯.
    /// </summary>
    public SpelledNote Spell(int note) => WrittenNote.Simple(note, settings.Value.Language.EffectiveAccidentals == Accidentals.Flat).Spelled;

    /// <summary>Schaltet das Mikrofon ein oder aus. Ist es stumm, gibt der Knopf es frei, und es hört weiter oder geht an.</summary>
    [RelayCommand]
    private void ToggleListening()
    {
        if (tracker.IsMuted)
        {
            IsMicrophoneUnavailable = false;
            _ = tracker.SetMuted(false);
            CheckMicrophone();
            if (IsListening || IsMicrophoneUnavailable)
            {
                return;
            }
        }

        if (IsListening)
        {
            StopListening();
            return;
        }

        StartListening();
    }

    /// <summary>Öffnet das Mikrofon, wenn es nicht schon offen ist; ein stummes bleibt stumm.</summary>
    public void StartListening()
    {
        if (IsListening)
        {
            return;
        }

        IsListening = tracker.Start(memory.Value.InputDevice);
        IsMicrophoneUnavailable = !IsListening;
        _lastMeasured = -1;
        _stable.Restart();
    }

    /// <summary>Ob das Mikrofon stumm ist; ging es beim Freigeben oder Wechseln nicht wieder auf, ist es hier aus.</summary>
    private void CheckMicrophone()
    {
        IsMuted = tracker.IsMuted;
        if (IsMuted)
        {
            HeardText = "";
        }
        else if (IsListening && !tracker.IsRunning)
        {
            StopListening();
            IsMicrophoneUnavailable = true;
        }
    }

    /// <summary>Schließt das Mikrofon, z. B. wenn man die Übung verlässt.</summary>
    public void StopListening()
    {
        if (!IsListening)
        {
            return;
        }

        tracker.Stop();
        IsListening = false;
        HeardText = "";
    }

    /// <summary>Ob eine Übung zu sehen ist, die zuhört: Nur dann hört sie auf MIDI-Geräte.</summary>
    public void SetShown(bool shown)
    {
        if (shown && !midi.IsRunning && midi.IsAvailable)
        {
            midi.UseInput(memory.Value.MidiInput);
            _ = midi.StartListening();
        }
        else if (!shown && midi.IsRunning)
        {
            midi.StopListening();
            sound.ReleaseMidiKeys();
            ReleaseHeldKeys();
        }
    }

    /// <summary>Hört nur noch auf dieses MIDI-Gerät; <c>null</c> für alle.</summary>
    public void ChooseMidiInput(string? name)
    {
        memory.Update(memory => memory.MidiInput == name ? memory : memory with { MidiInput = name });
        midi.UseInput(name);
        sound.ReleaseMidiKeys();
        ReleaseHeldKeys();
    }

    /// <summary>Vergisst gehaltene Tasten, deren Loslassen nie ankam.</summary>
    public void ReleaseHeldKeys()
    {
        _held.Clear();
        HeldKeys = [];
    }

    /// <summary>Eine neue Aufgabe: Was das Mikrofon noch von der vorigen hört, zählt nicht.</summary>
    public void Restart() => _stable.Restart();

    /// <summary>
    /// Holt, was seit dem letzten Mal gespielt wurde, und gibt jeden Ton als MIDI-Zahl an <paramref name="played"/>,
    /// so wie das Instrument ihn liest; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.
    /// </summary>
    public void Read(Action<int> played)
    {
        ArgumentNullException.ThrowIfNull(played);

        // MIDI klingend in C, wie die Klaviertastatur; ein Echo der eigenen Töne (MIDI Thru) zählt nicht.
        var changed = false;
        while (midi.TryRead(out var key))
        {
            if (!key.On)
            {
                changed |= _held.Remove(key.Note);
            }
            else if (!sound.IsEcho(key.Note))
            {
                changed |= _held.Add(key.Note);
                played(key.Note);
            }
        }

        if (sound.MidiKeysSound && (changed || _held.Count > 0))
        {
            sound.KeepQuiet();
        }

        if (changed || _heldLow != sound.IsLow)
        {
            _heldLow = sound.IsLow;
            HeldKeys = [.. _held.Select(note => note - sound.LowestKey)];
        }

        CheckMicrophone();
        if (!IsHearing || tracker.Measured == _lastMeasured)
        {
            return;
        }

        _lastMeasured = tracker.Measured;
        if (sound.IsSounding)
        {
            // Ein Ton der Übung klingt: nichts auswerten, und danach zählt erst ein neu angesetzter Ton.
            _stable.Feed(null);
            HeardText = "";
            return;
        }

        var reading = tracker.Latest;
        int? written = reading.HasPitch
            ? TunedNote.FromFrequency(reading.Frequency, settings.Value.Tuner.EffectiveReferenceHz).Midi + Transposition
            : null;
        HeardText = written is { } note ? PitchName(note) : "";
        if (_stable.Feed(written) is { } steady)
        {
            played(steady);
        }
    }

    public void Dispose() => SetShown(false);
}
