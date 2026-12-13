using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.FileBrowser;
using JustPractise.App.Instruments;
using JustPractise.Audio;
using JustPractise.Core.Pieces;
using JustPractise.Core.Waveform;
using JustPractise.Storage;

namespace JustPractise.App.Player;

/// <summary>
/// Der Player: lädt die im Browser gewählte Datei, spielt sie ab und merkt sich Tempo und Lautstärke pro Datei in der
/// Sidecar-Datei des Stücks. Dazu die Wellenform des ganzen Stücks und die Übeabschnitte: Übemarker teilen das Stück,
/// ein gewählter Abschnitt begrenzt Abspielen, Springen und „Zum Anfang“.
/// </summary>
/// <remarks>
/// Aufrufe kommen vom UI-Thread. Den Stand des Audio-Threads holt <see cref="Tick"/>, das die Oberfläche regelmäßig
/// aufruft. Wählt man schneller neue Dateien, als sie laden, zählt nur die zuletzt gewählte.
/// </remarks>
public sealed partial class PlayerViewModel : ObservableObject
{
    public const double MinTempoPercent = FileSettings.MinTempo * 100;
    public const double MaxTempoPercent = FileSettings.MaxTempo * 100;
    public const double MinVolumeDb = -20;
    public const double MaxVolumeDb = 10;

    /// <summary>Sprung der Pfeiltasten.</summary>
    public const double SeekSeconds = 5;

    private readonly IPlayer _player;
    private readonly AnalysisCache _cache;
    private readonly InstrumentScope _scope;
    private int _version;
    private double _positionSeconds;
    private DataFileKeeper<SidecarFile>? _sidecar;

    /// <summary>Das Instrument, für das die Datei geöffnet wurde; unter ihm stehen ihre Einstellungen.</summary>
    private string? _instrument;
    private bool _analyzing;
    private Task _caching = Task.CompletedTask;
    private Task _saving = Task.CompletedTask;

    public PlayerViewModel(IPlayer player, KeyTempoViewModel keyTempo, AnalysisCache cache, InstrumentScope scope)
    {
        ArgumentNullException.ThrowIfNull(keyTempo);
        _player = player;
        _cache = cache;
        _scope = scope;
        KeyTempo = keyTempo;
        Transpose.PropertyChanged += OnTransposeChanged;
    }

    /// <summary>Tonart und Tempo des Stücks mit ihrer Auswahl.</summary>
    public KeyTempoViewModel KeyTempo { get; }

    /// <summary>Transponieren und Feinstimmung des Stücks.</summary>
    public TransposeViewModel Transpose => KeyTempo.Transpose;

    /// <summary>Die gewählte Datei, auch während sie lädt oder wenn sie sich nicht öffnen ließ.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFile))]
    public partial PieceFile? File { get; private set; }

    public bool HasFile => File is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReady))]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReady))]
    public partial bool HasError { get; private set; }

    /// <summary>Die Datei ist geladen und lässt sich bedienen.</summary>
    public bool IsReady => File is not null && !IsLoading && !HasError;

    [ObservableProperty]
    public partial bool IsPlaying { get; private set; }

    [ObservableProperty]
    public partial double DurationSeconds { get; private set; }

    [ObservableProperty]
    public partial string PositionText { get; private set; } = FormatTime(TimeSpan.Zero);

    [ObservableProperty]
    public partial string DurationText { get; private set; } = FormatTime(TimeSpan.Zero);

    /// <summary>Die Stelle in Sekunden. Setzt die Oberfläche sie (Klick oder Ziehen im Fortschrittsbalken), springt der Player.</summary>
    public double PositionSeconds
    {
        get => _positionSeconds;
        set
        {
            if (IsReady && SetProperty(ref _positionSeconds, value))
            {
                _player.Seek(TimeSpan.FromSeconds(value));
                PositionText = FormatTime(TimeSpan.FromSeconds(value));
            }
        }
    }

    /// <summary>Die Spitzen der Wellenform, <c>null</c>, solange sie noch berechnet werden.</summary>
    [ObservableProperty]
    public partial WaveformPeaks? Waveform { get; private set; }

    /// <summary>Übemarker und gewählter Abschnitt der Datei.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWholePieceSelected))]
    public partial PracticeSections Sections { get; private set; } = PracticeSections.None;

    public bool IsWholePieceSelected => Sections.Selected is null;

    /// <summary>Der zuletzt angetippte Übemarker, den „Marker löschen“ löscht; −1 ohne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedMarker))]
    public partial int SelectedMarker { get; private set; } = -1;

    public bool HasSelectedMarker => SelectedMarker >= 0;

    /// <summary>
    /// Solange ein Übemarker gezogen wird, der Anfang des Ausschnitts in Sekunden, den die Wellenform als Lupe zeigt;
    /// sonst <see cref="double.NaN"/>. Der Ausschnitt bleibt beim Ziehen fest.
    /// </summary>
    [ObservableProperty]
    public partial double MagnifierStart { get; private set; } = double.NaN;

    /// <summary>Die Auswahl (Übeabschnitt oder ganzes Stück) wird nahtlos wiederholt.</summary>
    [ObservableProperty]
    public partial bool IsLooping { get; set; }

    /// <summary>Tempo in Prozent, 50 bis 150.</summary>
    [ObservableProperty]
    public partial double TempoPercent { get; set; } = 100;

    /// <summary>Lautstärke der Datei in dB, 0 heißt unverändert.</summary>
    [ObservableProperty]
    public partial double VolumeDb { get; set; }

    /// <summary>Lädt eine Datei, angehalten am Anfang, mit Tempo und Lautstärke aus der Sidecar-Datei.</summary>
    public async Task OpenAsync(PieceFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var version = ++_version;
        _saving = SaveAsync(_saving, _sidecar);
        _sidecar = null; // Änderungen während des Ladens gehören zu keiner Datei.
        _instrument = _scope.Instrument;
        File = file;
        IsLoading = true;
        HasError = false;
        IsPlaying = false;
        ShowPosition(TimeSpan.Zero, TimeSpan.Zero);
        Waveform = null;
        ResetSections();
        ResetAnalysis();

        try
        {
            // Beide Dateien können zum selben Stück gehören: Erst muss die letzte Änderung in der Sidecar-Datei stehen.
            await _saving;
            var (sidecar, analysis) = await Task.Run(() => (
                new DataFileKeeper<SidecarFile>(AppDataLocation.Sidecar(file.Folder, file.PieceTitle)),
                _cache.Find(file.Path)));
            if (version != _version)
            {
                return;
            }

            await _player.LoadAsync(file.Path, analyze: analysis is null);
            if (version != _version)
            {
                return;
            }

            // Erst die Werte setzen (das stellt den Player ein), dann die Sidecar-Datei anhängen, damit Laden nicht schreibt.
            var settings = sidecar.Value.SettingsFor(file.FileName).For(_instrument);
            TempoPercent = Math.Round(settings.EffectiveTempo * 100);
            VolumeDb = Math.Clamp(settings.EffectiveVolumeDb, MinVolumeDb, MaxVolumeDb);
            _player.SetTempo(TempoPercent / 100);
            _player.SetVolume(VolumeDb);
            Sections = PracticeSections.From(settings);
            ApplyRange();
            IsLooping = settings.Loop == true;
            _player.SetLoop(IsLooping);
            KeyTempo.Show(NameHints.Read(file.FileName), settings, analysis, SaveSettings);
            _player.SetPitch(Transpose.Pitch);
            _analyzing = analysis is null;
            _sidecar = sidecar;
            IsLoading = false;
            Tick();
            if (Sections.Selected is not null)
            {
                ToStart(); // wie beim letzten Mal: am Anfang des gewählten Abschnitts
            }
        }
        catch (OperationCanceledException)
        {
            // Eine andere Datei wurde gewählt.
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (version == _version)
            {
                IsLoading = false;
                HasError = true;
            }
        }
    }

    /// <summary>
    /// Schließt die Datei, z. B. wenn ihr Musikordner entfernt wird: hält an, entlädt sie und wartet, bis ausstehende
    /// Änderungen an der Sidecar-Datei geschrieben sind. Danach schreibt der Player nichts mehr dorthin.
    /// </summary>
    public async Task CloseAsync()
    {
        ++_version;
        var sidecar = _sidecar;
        _sidecar = null;
        _player.Unload();
        File = null;
        IsLoading = false;
        HasError = false;
        IsPlaying = false;
        ShowPosition(TimeSpan.Zero, TimeSpan.Zero);
        Waveform = null;
        ResetSections();
        ResetAnalysis();
        _saving = SaveAsync(_saving, sidecar);
        await _saving;
    }

    /// <summary>Wartet, bis Änderungen an der Sidecar-Datei und im Cache geschrieben sind, z. B. beim Beenden.</summary>
    public async Task FlushAsync()
    {
        // Ohne den UI-Thread: Beim Beenden wartet er hier.
        await _saving.ConfigureAwait(false);
        await (_sidecar?.FlushAsync() ?? Task.CompletedTask).ConfigureAwait(false);
        await _caching.ConfigureAwait(false);
        await _cache.FlushAsync().ConfigureAwait(false);
    }

    /// <summary>Holt den Stand vom Audio-Thread; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        if (!IsReady)
        {
            return;
        }

        var state = _player.State;
        IsPlaying = state.IsPlaying;
        ShowPosition(state.Position, state.Duration);
        Waveform = state.Waveform;
        if (_analyzing && state.Analysis is { } analysis && File is { } file)
        {
            _analyzing = false;
            KeyTempo.ShowDetected(analysis);
            _caching = _caching.ContinueWith(
                _ => _cache.Store(file.Path, analysis), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }
    }

    [RelayCommand]
    public void PlayPause()
    {
        if (!IsReady)
        {
            return;
        }

        if (IsPlaying)
        {
            _player.Pause();
            IsPlaying = false;
            return;
        }

        if (_player.State.IsAtEnd)
        {
            ToStart(); // Am Ende angekommen: Abspielen fängt von vorn an. Außerhalb des Abschnitts tut das der Player selbst.
        }

        _player.Play();
        IsPlaying = true;
    }

    /// <summary>Springt an den Anfang der Auswahl: des gewählten Abschnitts oder des ganzen Stücks.</summary>
    [RelayCommand]
    public void ToStart()
    {
        if (IsReady)
        {
            var (start, _) = SelectionSeconds();
            _player.Seek(TimeSpan.FromSeconds(start));
            ShowPosition(TimeSpan.FromSeconds(start), TimeSpan.FromSeconds(DurationSeconds));
        }
    }

    /// <summary>Springt um <paramref name="seconds"/> vor oder zurück, höchstens bis an Anfang oder Ende der Auswahl.</summary>
    public void SeekBy(double seconds)
    {
        if (IsReady)
        {
            var (start, end) = SelectionSeconds();
            PositionSeconds = Math.Clamp(PositionSeconds + seconds, start, Math.Max(start, end));
        }
    }

    /// <summary>Setzt einen Übemarker an der Stelle, die gerade zu hören ist.</summary>
    [RelayCommand]
    public void AddMarker()
    {
        if (IsReady)
        {
            AddMarkerAt(_player.State.Position.TotalSeconds);
        }
    }

    /// <summary>Setzt einen Übemarker an einer Stelle des Stücks, z. B. per Doppeltipp in die Wellenform.</summary>
    public void AddMarkerAt(double seconds)
    {
        if (IsReady)
        {
            ChangeSections(Sections.AddMarker((int)Math.Round(seconds * 1000), DurationMs));
        }
    }

    /// <summary>Löscht den angetippten Übemarker; die beiden Abschnitte daneben werden zu einem.</summary>
    [RelayCommand]
    public void DeleteMarker()
    {
        if (IsReady && SelectedMarker >= 0 && SelectedMarker < Sections.Markers.Count)
        {
            ChangeSections(Sections.RemoveMarker(SelectedMarker));
        }
    }

    /// <summary>Ein Tipp auf einen Abschnitt wählt ihn, ein zweiter wieder das ganze Stück.</summary>
    public void TapSection(int section)
    {
        if (IsReady)
        {
            SelectedMarker = -1;
            Select(Sections.Selected == section ? null : section);
        }
    }

    [RelayCommand]
    public void SelectWholePiece()
    {
        if (IsReady)
        {
            SelectedMarker = -1;
            Select(null);
        }
    }

    /// <summary>
    /// Ein Tipp auf den Griff eines Übemarkers wählt ihn zum Löschen und dazu den Abschnitt, der an ihm beginnt; ein
    /// zweiter Tipp hebt die Wahl des Markers auf, der Abschnitt bleibt gewählt.
    /// </summary>
    public void TapMarker(int marker)
    {
        if (IsReady && marker >= 0 && marker < Sections.Markers.Count)
        {
            if (SelectedMarker == marker)
            {
                SelectedMarker = -1;
                return;
            }

            SelectedMarker = marker;
            Select(marker + 1);
        }
    }

    /// <summary>Wählt den vorherigen Abschnitt; vor dem ersten steht das ganze Stück.</summary>
    public void PreviousSection()
    {
        if (IsReady && Sections.Selected is { } selected)
        {
            Select(selected == 0 ? null : selected - 1);
        }
    }

    /// <summary>Wählt den nächsten Abschnitt; nach dem ganzen Stück kommt der erste.</summary>
    public void NextSection()
    {
        if (IsReady && Sections.Markers.Count > 0 && (Sections.Selected ?? -1) + 1 < Sections.Count)
        {
            Select((Sections.Selected ?? -1) + 1);
        }
    }

    /// <summary>
    /// Beginnt das Ziehen eines Übemarkers: Er und der Abschnitt, der an ihm beginnt, sind gewählt, die Wellenform zeigt
    /// die Lupe um ihn. Der Marker steht in
    /// der Lupe an derselben Stelle wie im ganzen Stück, also unter Maus oder Finger; so bleibt der Ausschnitt auch
    /// am Anfang und Ende im Stück.
    /// </summary>
    public void BeginMoveMarker(int marker)
    {
        if (IsReady && marker >= 0 && marker < Sections.Markers.Count)
        {
            SelectedMarker = marker;
            Select(marker + 1);
            var seconds = Sections.Markers[marker] / 1000.0;
            var fraction = DurationSeconds > 0 ? Math.Clamp(seconds / DurationSeconds, 0, 1) : 0.5;
            MagnifierStart = seconds - (fraction * WaveformControl.MagnifierSeconds);
        }
    }

    /// <summary>
    /// Schiebt den gezogenen Übemarker; gespeichert wird erst beim Loslassen. Verlässt er den Ausschnitt der Lupe,
    /// scrollt sie mit, sodass er am Rand sichtbar bleibt.
    /// </summary>
    public void MoveMarker(double seconds)
    {
        if (IsReady && double.IsFinite(MagnifierStart) && SelectedMarker >= 0)
        {
            Sections = Sections.MoveMarker(SelectedMarker, (int)Math.Round(seconds * 1000), DurationMs);
            ApplyRange();
            var marker = Sections.Markers[SelectedMarker] / 1000.0;
            if (marker < MagnifierStart)
            {
                MagnifierStart = marker;
            }
            else if (marker > MagnifierStart + WaveformControl.MagnifierSeconds)
            {
                MagnifierStart = marker - WaveformControl.MagnifierSeconds;
            }
        }
    }

    public void EndMoveMarker()
    {
        if (double.IsFinite(MagnifierStart))
        {
            MagnifierStart = double.NaN;
            SaveSettings(settings => settings.WithSections(Sections));
        }
    }

    /// <summary>Ändert das Tempo um <paramref name="percent"/> Prozentpunkte, innerhalb von 50 bis 150 %.</summary>
    public void ChangeTempo(double percent)
    {
        if (IsReady)
        {
            TempoPercent = Math.Clamp(TempoPercent + percent, MinTempoPercent, MaxTempoPercent);
        }
    }

    /// <summary>Ändert die Lautstärke um <paramref name="decibels"/>, innerhalb von −20 bis +10 dB.</summary>
    public void ChangeVolume(double decibels)
    {
        if (IsReady)
        {
            VolumeDb = Math.Clamp(VolumeDb + decibels, MinVolumeDb, MaxVolumeDb);
        }
    }

    /// <summary>Schaltet den Loop für die Auswahl an oder aus.</summary>
    [RelayCommand]
    public void ToggleLoop()
    {
        if (IsReady)
        {
            IsLooping = !IsLooping;
        }
    }

    [RelayCommand]
    private void ResetTempo() => TempoPercent = 100;

    [RelayCommand]
    private void ResetVolume() => VolumeDb = 0;

    partial void OnTempoPercentChanged(double value)
    {
        if (_sidecar is not null)
        {
            _player.SetTempo(value / 100);
            SaveSettings(settings => settings.WithTempo(value / 100));
        }
    }

    partial void OnIsLoopingChanged(bool value)
    {
        if (_sidecar is not null)
        {
            _player.SetLoop(value);
            SaveSettings(settings => settings.WithLoop(value));
        }
    }

    partial void OnVolumeDbChanged(double value)
    {
        if (_sidecar is not null)
        {
            _player.SetVolume(value);
            SaveSettings(settings => settings.WithVolumeDb(value));
        }
    }

    private void OnTransposeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_sidecar is not null && e.PropertyName == nameof(TransposeViewModel.Pitch))
        {
            _player.SetPitch(Transpose.Pitch);
        }
    }

    private int? DurationMs => DurationSeconds > 0 ? (int)(DurationSeconds * 1000) : null;

    /// <summary>Anfang und Ende der Auswahl in Sekunden.</summary>
    private (double Start, double End) SelectionSeconds()
    {
        if (Sections.Selected is not { } section)
        {
            return (0, DurationSeconds);
        }

        var end = Sections.EndMs(section) is { } endMs ? endMs / 1000.0 : DurationSeconds;
        return (Sections.StartMs(section) / 1000.0, end);
    }

    /// <summary>Wählt einen Abschnitt oder das ganze Stück. Liegt die Stelle außerhalb, geht es an seinen Anfang.</summary>
    private void Select(int? section)
    {
        ChangeSections(Sections.Select(section), keepMarker: true);
        var (start, end) = SelectionSeconds();
        if (PositionSeconds < start || PositionSeconds >= end)
        {
            ToStart();
        }
    }

    private void ChangeSections(PracticeSections sections, bool keepMarker = false)
    {
        if (!keepMarker)
        {
            SelectedMarker = -1;
        }

        if (ReferenceEquals(sections, Sections))
        {
            return;
        }

        Sections = sections;
        ApplyRange();
        SaveSettings(settings => settings.WithSections(sections));
    }

    /// <summary>Schickt die Grenzen der Auswahl an den Player.</summary>
    private void ApplyRange()
    {
        if (Sections.Selected is { } section)
        {
            _player.SetRange(
                TimeSpan.FromMilliseconds(Sections.StartMs(section)),
                Sections.EndMs(section) is { } end ? TimeSpan.FromMilliseconds(end) : null);
        }
        else
        {
            _player.SetRange(TimeSpan.Zero, null);
        }
    }

    private void ResetSections()
    {
        Sections = PracticeSections.None;
        IsLooping = false;
        SelectedMarker = -1;
        MagnifierStart = double.NaN;
    }

    private void ResetAnalysis()
    {
        _analyzing = false;
        KeyTempo.Reset();
    }

    /// <summary>Schreibt ausstehende Änderungen der bisherigen Datei, nach denen der Datei davor.</summary>
    private static async Task SaveAsync(Task before, DataFileKeeper<SidecarFile>? sidecar)
    {
        await before.ConfigureAwait(false);
        if (sidecar is not null)
        {
            await sidecar.FlushAsync().ConfigureAwait(false);
        }
    }

    private void SaveSettings(Func<FileSettings, FileSettings> change)
    {
        if (_sidecar is { } sidecar && File is { } file)
        {
            var instrument = _instrument;
            sidecar.Update(value =>
            {
                var settings = value.SettingsFor(file.FileName);
                return value.WithSettings(file.FileName, settings.With(instrument, change(settings.For(instrument))));
            });
        }
    }

    private void ShowPosition(TimeSpan position, TimeSpan duration)
    {
        DurationSeconds = duration.TotalSeconds;
        DurationText = FormatTime(duration);
        PositionText = FormatTime(position);
        _ = SetProperty(ref _positionSeconds, position.TotalSeconds, nameof(PositionSeconds)); // am Setter vorbei: nur anzeigen, nicht springen
    }

    /// <summary><c>m:ss</c>, ab einer Stunde <c>h:mm:ss</c>.</summary>
    public static string FormatTime(TimeSpan time) =>
        time.TotalHours >= 1
            ? time.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
            : time.ToString(@"m\:ss", CultureInfo.InvariantCulture);
}
