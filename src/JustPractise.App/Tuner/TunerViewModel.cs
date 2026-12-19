using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.App.Player;
using JustPractise.Audio.Tuner;
using JustPractise.Core.Settings;
using JustPractise.Core.Tuner;
using JustPractise.Storage;
using JustPractise.App.Shell;
using JustPractise.Core.Tools;

namespace JustPractise.App.Tuner;

/// <summary>Eine Stimmung zur Auswahl: Name (z. B. „Es“) und die Halbtöne, die der notierte Ton über dem klingenden liegt.</summary>
public sealed partial class TranspositionChoice(int semitones) : ObservableObject
{
    public int Semitones { get; } = semitones;

    [ObservableProperty]
    public partial string Label { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

/// <summary>
/// Das Stimmgerät im Werkzeugbereich: chromatisch, zeigt den Ton, wie er in den Noten des Instruments steht, und als
/// Balken die Abweichung nach oben oder unten. Das Mikrofon ist nur offen, solange es an ist; beim Start ist es aus.
/// Aufgeklappt gibt es die Einstellungen: Stimmung, Kammerton, Eingabegerät und Vorzeichen.
/// </summary>
/// <remarks>
/// Aufrufe kommen vom UI-Thread; gemessen wird im <see cref="PitchTracker"/>, <see cref="Tick"/> holt das Ergebnis ab.
/// Die Abweichung wird leicht geglättet, damit die Anzeige ruhig steht; bei einem neuen Ton springt sie sofort.
/// Endet der Ton, bleibt er stehen, bis der nächste erkannt wird oder das Mikrofon ausgeht. Dann endet auch die
/// Aufzeichnung des Verlaufs; sie bleibt zum Anschauen, bis man sie schließt oder eine neue beginnt.
/// </remarks>
public sealed partial class TunerViewModel : ObservableObject, ITool, IDisposable
{
    public const double MinReferenceHz = TunerSettings.MinReferenceHz;
    public const double MaxReferenceHz = TunerSettings.MaxReferenceHz;

    /// <summary>Gängige Stimmungen: C (klingend), B, Es, F, A.</summary>
    private static readonly int[] CommonTranspositions = [0, 2, 9, 7, 3];

    /// <summary>Nach einer Pause dieser Länge gilt der nächste Ton als neu und wird nicht mehr mit dem letzten geglättet.</summary>
    private static readonly TimeSpan NewNoteGap = TimeSpan.FromMilliseconds(400);

    /// <summary>Anteil einer neuen Messung an der angezeigten Abweichung; kleiner ist ruhiger, größer schneller.</summary>
    private const double Smoothing = 0.25;

    /// <summary>
    /// Erst ab dieser Entfernung vom angezeigten Ton (in Cent) wechselt die Anzeige sofort auf den Nachbarton. Liegt
    /// ein Ton genau zwischen zwei Halbtönen, springt sie so nicht hin und her.
    /// </summary>
    private const double SwitchCents = 65;

    /// <summary>Pegel unterhalb dieses Werts (dBFS) zeigt der Pegelbalken leer.</summary>
    private const double LevelFloorDb = -60;

    /// <summary>Wie schnell der Pegelbalken fällt (Anteil pro Messung); steigen tut er sofort.</summary>
    private const double LevelRelease = 0.15;

    /// <summary>Bis zu dieser Abweichung gilt der Ton als sauber.</summary>
    public const double InTuneCents = 5;

    private readonly PitchTracker _tracker;
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator;
    private readonly TimeProvider _time;
    private PitchRecording? _recording;
    private long _lastMeasured = -1;
    private long _lastPitchAt;
    private int _midi;
    private int _pending = int.MinValue;
    private double _cents;
    private bool _startsAnew = true;

    public TunerViewModel(PitchTracker tracker, DataFileKeeper<AppSettings> settings, DataFileKeeper<DeviceMemory> memory, Translator translator, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(translator);
        _tracker = tracker;
        _settings = settings;
        _memory = memory;
        _translator = translator;
        _time = time;
        var saved = settings.Value;
        ReferenceHz = saved.Tuner.EffectiveReferenceHz;
        Accidentals = saved.Language.EffectiveAccidentals;
        ShowsSounding = saved.Tuner.ShowsSounding == true;
        Transpositions = [.. CommonTranspositions.Select(semitones => new TranspositionChoice(semitones))];
        Transposition = saved.Tuner.EffectiveTransposeSemitones;
        Relabel();
        translator.PropertyChanged += OnTranslatorChanged;
    }

    /// <summary>Das Mikrofon ist offen und das Stimmgerät misst.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHearing))]
    public partial bool IsOn { get; private set; }

    /// <summary>Das Eingabegerät ließ sich nicht öffnen (kein Mikrofon oder keine Freigabe).</summary>
    [ObservableProperty]
    public partial bool IsUnavailable { get; private set; }

    /// <summary>Das Mikrofon ist stummgeschaltet, für alle: Ein eingeschaltetes Stimmgerät pausiert, bis es freigegeben wird.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHearing))]
    public partial bool IsMuted { get; private set; }

    /// <summary>Eingeschaltet und nicht stumm.</summary>
    public bool IsHearing => IsOn && !IsMuted;

    /// <summary>Seit dem Einschalten wurde ein Ton erkannt; der letzte bleibt stehen.</summary>
    [ObservableProperty]
    public partial bool HasNote { get; private set; }

    /// <summary>Der Ton, wie er in den Noten steht oder klingt (<see cref="ShowsSounding"/>), z. B. „F♯“; vor dem ersten Ton „–“.</summary>
    [ObservableProperty]
    public partial string NoteName { get; private set; } = "–";

    /// <summary>Die Abweichung von −1 (50 Cent zu tief) bis +1 (50 Cent zu hoch), geglättet.</summary>
    [ObservableProperty]
    public partial double Deviation { get; private set; }

    /// <summary>Die Abweichung als Text, z. B. „+3“.</summary>
    [ObservableProperty]
    public partial string CentsText { get; private set; } = "";

    /// <summary>Die klingende Frequenz passend zur angezeigten Abweichung, z. B. „441,3 Hz“.</summary>
    [ObservableProperty]
    public partial string FrequencyText { get; private set; } = "";

    /// <summary>Der Pegel am Eingang von 0 (still, unter −60 dBFS) bis 1 (voll); steigt sofort und fällt langsam.</summary>
    [ObservableProperty]
    public partial double Level { get; private set; }

    /// <summary>Höchstens 5 Cent daneben.</summary>
    [ObservableProperty]
    public partial bool IsInTune { get; private set; }

    /// <summary>Bei einer transponierenden Stimmung ein Hinweis wie „in E♭“ oder „klingend“, sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHint))]
    public partial string Hint { get; private set; } = "";

    public bool HasHint => Hint.Length > 0;

    public IReadOnlyList<TranspositionChoice> Transpositions { get; }

    /// <summary>Halbtöne zwischen notiertem und klingendem Ton; 0 ist C (klingend).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTransposing))]
    public partial int Transposition { get; set; }

    /// <summary>Notierter und klingender Ton unterscheiden sich; nur dann gibt es zwischen ihnen etwas zu wählen.</summary>
    public bool IsTransposing => Transposition != 0;

    /// <summary>
    /// Angezeigt wird der klingende Ton statt des notierten. Gilt nur für das Stimmgerät; Übungen und Player richten
    /// sich weiter nach <see cref="Transposition"/>.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowsSounding { get; set; }

    /// <summary>Die Stimmung des Instruments, z. B. „in E♭“.</summary>
    [ObservableProperty]
    public partial string TuningText { get; private set; } = "";

    /// <summary>Der Verlauf der Tonhöhe wird gerade aufgezeichnet.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CloseRecordingCommand))]
    public partial bool IsRecording { get; private set; }

    /// <summary>Es gibt eine Aufzeichnung, laufend oder gestoppt; aufgeklappt ist sie neben dem Tachometer zu sehen.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CloseRecordingCommand))]
    public partial bool HasRecording { get; private set; }

    /// <summary>Die Länge der Aufzeichnung, z. B. „1:05“.</summary>
    [ObservableProperty]
    public partial string RecordingTime { get; private set; } = "";

    /// <summary>Was der Verlauf zeigt.</summary>
    [ObservableProperty]
    public partial PitchTrace Trace { get; private set; } = PitchTrace.Empty;

    /// <summary>Kammerton in Hz, 415 bis 466.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReferenceText))]
    public partial double ReferenceHz { get; set; }

    public string ReferenceText => $"{ReferenceHz:0} Hz";


    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsesSharps), nameof(UsesFlats), nameof(UsesBoth))]
    public partial Accidentals Accidentals { get; private set; }

    public bool UsesSharps => Accidentals == Accidentals.Sharp;

    public bool UsesFlats => Accidentals == Accidentals.Flat;

    /// <summary>Halbtöne tragen beide Namen, z. B. „G♯/A♭“.</summary>
    public bool UsesBoth => Accidentals == Accidentals.Both;

    /// <summary>Die Eingabegeräte; der erste Eintrag ist das Standardgerät des Systems.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> InputDevices { get; private set; } = [];

    /// <summary>Das gewählte Eingabegerät; der erste Eintrag (Standard) wird als „kein bestimmtes“ gespeichert.</summary>
    [ObservableProperty]
    public partial string? InputDevice { get; set; }

    /// <summary>Beim Aufklappen: die Geräte neu auflisten, es könnte eines angesteckt worden sein.</summary>
    public void RefreshDevices()
    {
        var standard = _translator.Get("tuner.defaultDevice");
        InputDevices = [standard, .. _tracker.DeviceNames()];
        InputDevice = _memory.Value.InputDevice is { } saved && InputDevices.Contains(saved) ? saved : standard;
    }

    /// <summary>
    /// Schaltet das Stimmgerät ein oder aus (Taste S). Eingeschaltet ist das Mikrofon offen. Ist es stumm, gibt der Knopf es
    /// frei, und das Stimmgerät läuft weiter oder geht an.
    /// </summary>
    [RelayCommand]
    public void Toggle()
    {
        if (_tracker.IsMuted)
        {
            IsUnavailable = false;
            _ = _tracker.SetMuted(false);
            CheckMicrophone();
            if (IsOn || IsUnavailable)
            {
                return;
            }
        }

        if (IsOn)
        {
            TurnOff();
            return;
        }

        IsOn = _tracker.Start(_memory.Value.InputDevice);
        IsUnavailable = !IsOn;
        _lastMeasured = -1;
        _startsAnew = true;
    }

    private void TurnOff()
    {
        _tracker.Stop();
        IsOn = false;
        StopRecording();
        ShowNoNote();
        Level = 0;
    }

    /// <summary>Ob das Mikrofon stumm ist; ging es beim Freigeben oder Wechseln nicht wieder auf, ist das Stimmgerät aus.</summary>
    private void CheckMicrophone()
    {
        IsMuted = _tracker.IsMuted;
        if (IsOn && !IsMuted && !_tracker.IsRunning)
        {
            TurnOff();
            IsUnavailable = true;
        }
    }

    /// <summary>Holt die jüngste Messung; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        CheckMicrophone();
        if (!IsOn)
        {
            return;
        }

        if (IsMuted)
        {
            Level = 0;
            _startsAnew = true;
        }

        var measured = _tracker.Measured;
        if (measured == _lastMeasured)
        {
            return;
        }

        // Die Aufzeichnung zählt Messungen statt der Zeit: Die Abfrage läuft nicht im selben Takt, das würde sie verzerren.
        var recording = IsRecording ? _recording : null;
        recording?.Advance(_lastMeasured < 0 ? PitchTracker.Interval : (measured - _lastMeasured) * PitchTracker.Interval);
        _lastMeasured = measured;
        var reading = _tracker.Latest;
        ShowLevel(reading.LevelDb);
        if (reading.HasPitch)
        {
            Show(TunedNote.ExactMidi(reading.Frequency, ReferenceHz));
            recording?.Add(_midi, _cents);
        }
        else if (_time.GetElapsedTime(_lastPitchAt) > NewNoteGap)
        {
            _startsAnew = true;
        }

        if (recording is not null)
        {
            ShowRecording();
        }
    }

    [RelayCommand]
    private void UseTransposition(TranspositionChoice choice) => Transposition = choice.Semitones;

    [RelayCommand]
    private void UseSharps() => SetAccidentals(Accidentals.Sharp);

    [RelayCommand]
    private void UseFlats() => SetAccidentals(Accidentals.Flat);

    [RelayCommand]
    private void UseBoth() => SetAccidentals(Accidentals.Both);

    [RelayCommand]
    private void ShowWritten() => ShowsSounding = false;

    [RelayCommand]
    private void ShowSounding() => ShowsSounding = true;

    /// <summary>
    /// Beginnt eine neue Aufzeichnung oder stoppt die laufende. Das Mikrofon geht bei Bedarf an; lässt es sich nicht
    /// öffnen, bleibt die alte Aufzeichnung. Nach dem Stopp läuft das Stimmgerät weiter.
    /// </summary>
    [RelayCommand]
    private void ToggleRecording()
    {
        if (IsRecording)
        {
            StopRecording();
            return;
        }

        if (!IsHearing)
        {
            Toggle();
        }

        if (IsOn)
        {
            _recording = new PitchRecording();
            IsRecording = true;
            HasRecording = true;
            ShowRecording();
        }
    }

    /// <summary>Verwirft die gestoppte Aufzeichnung; es bleibt der Tachometer.</summary>
    [RelayCommand(CanExecute = nameof(CanCloseRecording))]
    private void CloseRecording()
    {
        _recording = null;
        HasRecording = false;
        ShowRecording();
    }

    private bool CanCloseRecording() => HasRecording && !IsRecording;

    private void StopRecording()
    {
        if (IsRecording)
        {
            IsRecording = false;
            ShowRecording();
        }
    }

    private void ShowRecording()
    {
        Trace = _recording is { } recording ? new PitchTrace(recording.Points, recording.Duration, IsRecording, NameOf) : PitchTrace.Empty;
        RecordingTime = PlayerViewModel.FormatTime(Trace.Duration);
    }

    [RelayCommand]
    private void LowerReference() => ReferenceHz--;

    [RelayCommand]
    private void RaiseReference() => ReferenceHz++;

    [RelayCommand]
    private void ResetReference() => ReferenceHz = TunerSettings.DefaultReferenceHz;

    public void Dispose()
    {
        _translator.PropertyChanged -= OnTranslatorChanged;
        _tracker.Dispose();
    }

    /// <summary>
    /// Zeigt eine Messung (genaue Tonhöhe als MIDI-Zahl). Der angezeigte Ton bleibt, solange die Messung höchstens
    /// <see cref="SwitchCents"/> davon entfernt ist; ein anderer Ton gilt sofort, wenn er weiter weg ist, sonst erst,
    /// wenn er zweimal hintereinander kommt.
    /// </summary>
    private void Show(double exact)
    {
        _lastPitchAt = _time.GetTimestamp();
        var nearest = (int)Math.Round(exact, MidpointRounding.AwayFromZero);
        var offset = (exact - _midi) * 100;
        if (_startsAnew || Math.Abs(offset) > SwitchCents || (nearest != _midi && nearest == _pending))
        {
            _startsAnew = false;
            _midi = nearest;
            _cents = (exact - nearest) * 100;
            _pending = int.MinValue;
        }
        else
        {
            _pending = nearest != _midi ? nearest : int.MinValue;
            _cents += Smoothing * (offset - _cents);
        }

        HasNote = true;
        NoteName = NameOf(_midi);
        Deviation = Math.Clamp(_cents / 50, -1, 1);
        CentsText = new TunedNote(_midi, _cents).CentsText;
        FrequencyText = $"{ReferenceHz * Math.Pow(2, (_midi - 69 + (_cents / 100)) / 12):0.0} Hz";
        IsInTune = Math.Abs(_cents) <= InTuneCents;
    }

    /// <summary>Der angezeigte Name eines klingenden Halbtons: notiert oder klingend, je nach Einstellung.</summary>
    private string NameOf(int midi) =>
        new TunedNote(midi, 0).Written(ShowsSounding ? 0 : Transposition).Name(Naming, Accidentals);

    private void ShowLevel(double levelDb)
    {
        var level = Math.Clamp((levelDb - LevelFloorDb) / -LevelFloorDb, 0, 1);
        Level = level >= Level ? level : Level + (LevelRelease * (level - Level));
    }

    /// <summary>Zurück in die Neutralstellung.</summary>
    private void ShowNoNote()
    {
        HasNote = false;
        NoteName = "–";
        Deviation = 0;
        CentsText = "";
        FrequencyText = "";
        IsInTune = false;
    }

    private NoteNaming Naming => _translator.NoteNaming;

    private void SetAccidentals(Accidentals accidentals)
    {
        Accidentals = accidentals;
        _settings.Update(value =>
        {
            var language = value.Language.WithAccidentals(accidentals);
            return language == value.Language ? value : value with { Language = language };
        });
        Relabel();
    }

    /// <summary>Namen der Stimmungen und der Hinweis folgen Sprache und Vorzeichen; B und Es schreiben sich mit b.</summary>
    private void Relabel()
    {
        foreach (var choice in Transpositions)
        {
            // Die Stimmung heißt nach dem klingenden Ton, wenn das Instrument ein notiertes C spielt.
            choice.Label = Core.Instruments.TuningName.Display(choice.Semitones, Naming);
            choice.IsSelected = choice.Semitones == Transposition;
        }

        TuningText = _translator.Format("tuner.inKey", new Dictionary<string, object?> { ["key"] = Core.Instruments.TuningName.Display(Transposition, Naming) });
        Hint = !IsTransposing ? "" : ShowsSounding ? _translator.Get("tuner.sounding") : TuningText;
        if (HasNote)
        {
            NoteName = NameOf(_midi);
        }

        ShowRecording();
    }

    partial void OnTranspositionChanged(int value)
    {
        if (Transpositions is null)
        {
            return; // Im Konstruktor, bevor die Auswahl steht.
        }

        _settings.Update(settings =>
        {
            var tuner = settings.Tuner.WithTransposeSemitones(value);
            return tuner == settings.Tuner ? settings : settings with { Tuner = tuner };
        });
        Relabel();
    }

    partial void OnShowsSoundingChanged(bool value)
    {
        if (Transpositions is null)
        {
            return; // Im Konstruktor, bevor die Auswahl steht.
        }

        _settings.Update(settings =>
        {
            var tuner = settings.Tuner.WithShowsSounding(value);
            return tuner == settings.Tuner ? settings : settings with { Tuner = tuner };
        });
        Relabel();
    }

    partial void OnReferenceHzChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), TunerSettings.MinReferenceHz, TunerSettings.MaxReferenceHz);
        if (clamped != value)
        {
            ReferenceHz = clamped;
            return;
        }

        _settings.Update(settings =>
        {
            var tuner = settings.Tuner.WithReferenceHz(value);
            return tuner == settings.Tuner ? settings : settings with { Tuner = tuner };
        });
    }

    partial void OnInputDeviceChanged(string? value)
    {
        if (value is null || InputDevices.Count == 0)
        {
            return;
        }

        var name = value == InputDevices[0] ? null : value;
        if (name == _memory.Value.InputDevice)
        {
            return;
        }

        _memory.Update(memory => memory with { InputDevice = name });
        _ = _tracker.UseDevice(name); // auf dem neuen Gerät weitermessen
        CheckMicrophone();
    }

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            Relabel();
        }
    }

    ToolKind ITool.Kind => ToolKind.Tuner;

    void ITool.Trigger() => Toggle();

    void ITool.SwitchOff()
    {
        if (IsOn)
        {
            TurnOff();
        }
    }

    void ITool.PrepareSettings() => RefreshDevices();
}
