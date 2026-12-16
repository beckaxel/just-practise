using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.Core.Analysis;
using JustPractise.Core.Keys;
using JustPractise.Core.Metronome;
using JustPractise.Core.Pieces;
using JustPractise.Core.Settings;
using JustPractise.Core.Tuner;
using JustPractise.Storage;

namespace JustPractise.App.Player;

/// <summary>
/// Tonart und Tempo des Stücks im Player. Von Hand gesetzt gilt vor dem Dateinamen, der vor der Erkennung. Ein Tipp
/// öffnet die Auswahl zum Korrigieren; nur eine Korrektur landet in der Sidecar-Datei.
/// </summary>
public sealed partial class KeyTempoViewModel : ObservableObject
{
    /// <summary>Hier beginnen − und +, wenn es noch kein Tempo gibt.</summary>
    private const int StartBpm = 100;

    private readonly Translator _translator;
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly TimeProvider _time;
    private TapTempo _tapTempo = new();
    private NameHints _hints = new(null, null);
    private PieceAnalysis? _detected;
    private PieceKey? _keyByHand;
    private int? _bpmByHand;
    private Action<Func<FileSettings, FileSettings>>? _save;

    public KeyTempoViewModel(Translator translator, DataFileKeeper<AppSettings> settings, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(translator);
        _translator = translator;
        _settings = settings;
        _time = time;
        Circle =
        [
            .. KeyDeck.Circle.Select(root => new CircleKey(new PieceKey(root, false))),
            .. KeyDeck.Circle.Select(root => new CircleKey(new PieceKey((root + 9) % 12, true))),
        ];
        translator.PropertyChanged += OnTranslatorChanged;
        Transpose.PropertyChanged += OnTransposeChanged;
        Update();
    }

    /// <summary>Transponieren und Feinstimmung.</summary>
    public TransposeViewModel Transpose { get; } = new();

    /// <summary>Die Auswahl korrigiert die Tonart des Stücks; sonst wählt sie, worin es klingen soll.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChoosingTarget))]
    public partial bool IsCorrectingKey { get; private set; }

    public bool IsChoosingTarget => !IsCorrectingKey;

    public bool HasKey => Key is not null;

    /// <summary>
    /// Alle 24 Tonarten für den Quintenzirkel, erst Dur, dann Moll. Beim Transponieren sind es die, die man liest; beim
    /// Korrigieren die der Aufnahme, also die klingenden.
    /// </summary>
    public IReadOnlyList<CircleKey> Circle { get; }

    /// <summary>In der Mitte des Quintenzirkels groß: die gewählte Tonart, „–“ ohne.</summary>
    [ObservableProperty]
    public partial string CenterText { get; private set; } = "";

    /// <summary>Darunter klein, nur bei einem transponierenden Instrument: wie es klingt, oder dass die klingende gemeint ist.</summary>
    [ObservableProperty]
    public partial string CenterHint { get; private set; } = "";

    /// <summary>Was nach der angezeigten Tonart am ehesten stimmt; steht in der Auswahl ganz oben.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSuggestions))]
    public partial IReadOnlyList<PieceKeyChoice> Suggestions { get; private set; } = [];

    public bool HasSuggestions => Suggestions.Count > 0;

    /// <summary>
    /// Die Tonart, in der das Stück gerade spielt, z. B. „G-Dur“; für ein transponierendes Instrument zuerst die, die es
    /// liest: „A-Dur · klingend C-Dur“.
    /// </summary>
    [ObservableProperty]
    public partial string KeyText { get; private set; } = "";

    /// <summary>Das Tempo, z. B. „132 BPM“.</summary>
    [ObservableProperty]
    public partial string BpmText { get; private set; } = "";

    /// <summary>Die Tonart ist nur erkannt (oder fehlt) und deshalb blasser.</summary>
    [ObservableProperty]
    public partial bool IsKeyPale { get; private set; }

    [ObservableProperty]
    public partial bool IsBpmPale { get; private set; }

    /// <summary>Die Stimmung der Aufnahme, z. B. „+20 Cent“; leer, wenn sie zum Kammerton passt.</summary>
    [ObservableProperty]
    public partial string CentsText { get; private set; } = "";

    [ObservableProperty]
    public partial bool IsKeyByHand { get; private set; }

    [ObservableProperty]
    public partial bool IsBpmByHand { get; private set; }

    /// <summary>Das halbe Tempo zum Antippen, <c>null</c>, wenn es keins gibt.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HalfText), nameof(HasHalf))]
    public partial int? HalfBpm { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DoubleText), nameof(HasDouble))]
    public partial int? DoubleBpm { get; private set; }

    public bool HasHalf => HalfBpm is not null;

    public bool HasDouble => DoubleBpm is not null;

    public string HalfText => HalfBpm is { } bpm ? $"½ · {bpm}" : "½";

    public string DoubleText => DoubleBpm is { } bpm ? $"2× · {bpm}" : "2×";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    public partial bool IsKeyOpen { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    public partial bool IsBpmOpen { get; private set; }

    public bool IsOpen => IsKeyOpen || IsBpmOpen;

    public PieceKey? Key => _keyByHand ?? _hints.Key ?? _detected?.Key;

    public int? Bpm => _bpmByHand ?? _hints.Bpm ?? _detected?.Bpm;

    /// <summary>Das Eingabefeld. Ein leeres Feld ändert nichts.</summary>
    public decimal? BpmInput
    {
        get => Bpm;
        set
        {
            if (value is { } bpm && (int)Math.Round(bpm) != Bpm)
            {
                SetBpm((int)Math.Round(bpm));
            }
        }
    }

    /// <summary>Zeigt ein geladenes Stück.</summary>
    /// <param name="detected">was schon im Cache steht; sonst kommt es später über <see cref="ShowDetected"/></param>
    /// <param name="save">schreibt eine Korrektur in die Sidecar-Datei</param>
    public void Show(NameHints hints, FileSettings settings, PieceAnalysis? detected, Action<Func<FileSettings, FileSettings>> save)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _hints = hints;
        _detected = detected;
        _keyByHand = PieceKey.FromFile(settings.Key);
        _bpmByHand = settings.Bpm is { } bpm ? Math.Clamp(bpm, FileSettings.MinBpm, FileSettings.MaxBpm) : null;
        _save = save;
        _tapTempo = new TapTempo();
        Transpose.Show(settings, save);
        Update();
    }

    /// <summary>Die Erkennung im Hintergrund ist fertig.</summary>
    public void ShowDetected(PieceAnalysis detected)
    {
        _detected = detected;
        Update();
    }

    /// <summary>Kein Stück, oder es lädt noch.</summary>
    public void Reset()
    {
        Close();
        _save = null;
        _hints = new NameHints(null, null);
        _detected = null;
        _keyByHand = null;
        _bpmByHand = null;
        Transpose.Reset();
        Update();
    }

    /// <summary>Am Stimmgerät ist eine andere Stimmung oder ein anderer Kammerton gewählt.</summary>
    public void OnTunerChanged() => Update();

    /// <summary>Schließt die Auswahl; <c>false</c>, wenn keine offen war.</summary>
    public bool Close()
    {
        var wasOpen = IsOpen;
        IsKeyOpen = false;
        IsBpmOpen = false;
        return wasOpen;
    }

    [RelayCommand]
    private void ToggleKey()
    {
        var open = !IsKeyOpen && _save is not null;
        Close();
        IsCorrectingKey = !HasKey;
        IsKeyOpen = open;
    }

    /// <summary>Wechselt in der Auswahl zum Korrigieren der Tonart.</summary>
    [RelayCommand]
    private void CorrectKey() => IsCorrectingKey = true;

    /// <summary>Wechselt in der Auswahl zu den Tonarten, in denen das Stück klingen kann.</summary>
    [RelayCommand]
    private void ChooseTarget() => IsCorrectingKey = !HasKey;

    /// <summary>Ein Feld im Quintenzirkel: korrigiert die Tonart oder transponiert das Stück dorthin. Schließt die Auswahl.</summary>
    [RelayCommand]
    private void ChooseKey(CircleKey choice)
    {
        if (IsCorrectingKey)
        {
            CorrectTo(choice.Key);
        }
        else if (Key is { } key)
        {
            Transpose.TransposeTo(key.Root, choice.Key.Transposed(-Transposition).Root);
            Close();
        }
    }

    /// <summary>Nimmt das Transponieren zurück und schließt die Auswahl.</summary>
    [RelayCommand]
    private void UseOriginal()
    {
        Transpose.ToOriginal();
        Close();
    }

    [RelayCommand]
    private void ToggleBpm()
    {
        var open = !IsBpmOpen && _save is not null;
        Close();
        IsBpmOpen = open;
    }

    [RelayCommand]
    private void CloseChoice() => Close();

    /// <summary>Setzt die Tonart von Hand und schließt die Auswahl.</summary>
    [RelayCommand]
    private void UseKey(PieceKeyChoice choice) => CorrectTo(choice.Key);

    private void CorrectTo(PieceKey key)
    {
        _keyByHand = key;
        _save?.Invoke(settings => settings.WithKey(key));
        Close();
        Update();
    }

    /// <summary>Nimmt wieder die Tonart aus dem Namen oder der Erkennung.</summary>
    [RelayCommand]
    private void ResetKey()
    {
        _keyByHand = null;
        _save?.Invoke(settings => settings.WithKey(null));
        Close();
        Update();
    }

    [RelayCommand]
    private void ResetBpm()
    {
        _bpmByHand = null;
        _save?.Invoke(settings => settings.WithBpm(null));
        Update();
    }

    [RelayCommand]
    private void Halve() => SetBpm(HalfBpm);

    [RelayCommand]
    private void Double() => SetBpm(DoubleBpm);

    [RelayCommand]
    private void Slower() => SetBpm((Bpm ?? StartBpm) - 1);

    [RelayCommand]
    private void Faster() => SetBpm((Bpm ?? StartBpm) + 1);

    /// <summary>Im Takt der Aufnahme tippen; ab dem zweiten Tipp gilt das Tempo.</summary>
    [RelayCommand]
    private void Tap()
    {
        var now = TimeSpan.FromSeconds((double)_time.GetTimestamp() / _time.TimestampFrequency);
        SetBpm(_tapTempo.Tap(now));
    }

    private void SetBpm(int? value)
    {
        if (value is not { } bpm)
        {
            return;
        }

        var clamped = Math.Clamp(bpm, FileSettings.MinBpm, FileSettings.MaxBpm);
        _bpmByHand = clamped;
        _save?.Invoke(settings => settings.WithBpm(clamped));
        Update();
    }

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            Update();
        }
    }

    private void OnTransposeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TransposeViewModel.Semitones))
        {
            Update();
        }
    }

    private void Update()
    {
        Transpose.ShowTuning(_detected?.Cents, _settings.Value.Tuner.EffectiveReferenceHz);
        KeyText = Key switch
        {
            null => _translator.Get("player.noKey"),
            { } key when Transposition % 12 == 0 => Name(key.Transposed(Transpose.Semitones)),
            { } key => $"{Name(key.Transposed(Transpose.Semitones + Transposition))} · {Sounding(key.Transposed(Transpose.Semitones))}",
        };
        BpmText = Bpm is { } bpm ? bpm.ToString(CultureInfo.InvariantCulture) + " BPM" : _translator.Get("player.noBpm");
        IsKeyPale = _keyByHand is null && _hints.Key is null;
        IsBpmPale = _bpmByHand is null && _hints.Bpm is null;
        IsKeyByHand = _keyByHand is not null;
        IsBpmByHand = _bpmByHand is not null;
        CentsText = Transpose.HasDeviation
            ? _translator.Format(
                "player.cents",
                new Dictionary<string, object?> { ["cents"] = new TunedNote(0, Transpose.DeviationCents).CentsText })
            : "";
        HalfBpm = Bpm / 2 is { } half and >= FileSettings.MinBpm ? half : null;
        DoubleBpm = Bpm * 2 is { } twice and <= FileSettings.MaxBpm ? twice : null;
        OnPropertyChanged(nameof(BpmInput));

        OnPropertyChanged(nameof(HasKey));
        UpdateCircle();

        Suggestions =
        [
            .. new[] { _hints.Key, _detected?.Key, _detected?.SecondKey }
                .OfType<PieceKey>()
                .Distinct()
                .Where(key => key != Key)
                .Select(key => new PieceKeyChoice(key, Name(key))),
        ];
    }

    /// <summary>Um so viele Halbtöne höher als klingend liest das Instrument.</summary>
    private int Transposition => _settings.Value.Tuner.EffectiveTransposeSemitones;

    partial void OnIsCorrectingKeyChanged(bool value) => UpdateCircle();

    private void UpdateCircle()
    {
        var isTransposing = Transposition % 12 != 0;
        var playing = Key?.Transposed(Transpose.Semitones);
        var selected = IsCorrectingKey ? Key : playing?.Transposed(Transposition);
        foreach (var field in Circle)
        {
            field.Name = Name(field.Key);
            field.Label = field.Key.RootName(_translator.NoteNaming) + (field.IsMinor && _translator.NoteNaming != NoteNaming.German ? "m" : "");
            field.IsSelected = field.Key == selected;
            field.IsOriginal = !IsCorrectingKey && Transpose.IsTransposed && field.Key == Key?.Transposed(Transposition);
            field.IsAvailable = IsCorrectingKey || field.IsMinor == Key?.IsMinor;
        }

        CenterText = selected is { } shown ? Name(shown) : "–";
        CenterHint = !isTransposing ? ""
            : IsCorrectingKey ? _translator.Get("player.soundingHint")
            : playing is { } key ? Sounding(key) : "";
    }

    /// <summary>„klingend C-Dur“.</summary>
    private string Sounding(PieceKey key) =>
        _translator.Format("player.soundingKey", new Dictionary<string, object?> { ["key"] = Name(key) });

    private string Name(PieceKey key) => _translator.Format(
        key.IsMinor ? "player.minorKey" : "player.majorKey",
        new Dictionary<string, object?> { ["root"] = key.RootName(_translator.NoteNaming) });
}
