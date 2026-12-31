using JustPractise.App.FileBrowser;
using JustPractise.App.Instruments;
using JustPractise.App.Localization;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Practice;
using JustPractise.App.Shell;
using JustPractise.App.Shell.ScreenSaver;
using JustPractise.App.Keys;
using JustPractise.App.Shortcuts;
using JustPractise.App.Timer;
using JustPractise.App.Exercises;
using JustPractise.App.Tuner;
using JustPractise.Audio.Tuner;
using JustPractise.App.Updates;
using JustPractise.Audio;
using JustPractise.Audio.Alarm;
using JustPractise.Audio.Engine;
using JustPractise.Audio.Metronome;
using JustPractise.Audio.Midi;
using JustPractise.Audio.Player;
using JustPractise.Audio.Tones;
using JustPractise.Core.Settings;
using JustPractise.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace JustPractise.App;

/// <summary>
/// Der einzige Ort, an dem der DI-Container angefasst wird.
/// Hier steht, welche Klasse wofür verwendet wird.
/// </summary>
public static class CompositionRoot
{
    /// <param name="replace">
    /// Ersetzt einzelne Dienste, nachdem alle eingetragen sind; der zuletzt eingetragene gilt. Nur für
    /// <c>tools/guide.cs</c>, das die App ohne Gerät, Mikrofon und Dialoge für die Videos der Anleitung startet.
    /// </param>
    public static ServiceProvider Build(Action<IServiceCollection>? replace = null)
    {
        var services = new ServiceCollection();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(AppDataLocation.System);

        services.AddSingleton(sp => TranslationCatalog.Load(sp.GetRequiredService<AppDataLocation>().TranslationsDirectory));
        services.AddSingleton(sp => new DataFileKeeper<AppSettings>(sp.GetRequiredService<AppDataLocation>().Settings()));
        services.AddSingleton(sp => new Translator(
            sp.GetRequiredService<TranslationCatalog>(),
            sp.GetRequiredService<DataFileKeeper<AppSettings>>().Value.Language.Ui));

        services.AddSingleton(sp => new DataFileKeeper<DeviceMemory>(sp.GetRequiredService<AppDataLocation>().Device()));
        services.AddSingleton<IFolderPicker, StorageFolderPicker>();
        services.AddSingleton<IClickFilePicker, StorageClickFilePicker>();
        services.AddSingleton<IRemoveFolderDialog, RemoveFolderDialog>();
        services.AddSingleton<FileBrowserViewModel>();

        // Ohne Ausgabegerät läuft die App ohne Ton weiter; die Statusleiste sagt es.
        services.AddSingleton<SoundFlowOutput>();
        services.AddSingleton(sp =>
        {
            var device = sp.GetRequiredService<SoundFlowOutput>();
            device.SelectedDevice = sp.GetRequiredService<DataFileKeeper<DeviceMemory>>().Value.OutputDevice;
            var output = new FallbackOutput(device, new SilentOutput());
            var decoder = new FormatDecoder(new FileDecoder(device.Engine), new AacDecoder());
            return new AudioSession(output, decoder, sp.GetRequiredService<TimeProvider>());
        });

        // Das Eingabegerät des Stimmgeräts nutzt dieselbe Engine; offen ist es nur, solange das Stimmgerät an ist.
        services.AddSingleton<IAudioInput>(sp => new SoundFlowInput(sp.GetRequiredService<SoundFlowOutput>().Engine));
        services.AddSingleton<PitchTracker>();
        services.AddSingleton<TunerViewModel>();
        services.AddSingleton<IAudioDevice>(sp => sp.GetRequiredService<AudioSession>());
        services.AddSingleton<IPlayer, AudioPlayer>();
        services.AddSingleton(sp => new AnalysisCache(sp.GetRequiredService<AppDataLocation>().Analysis()));
        services.AddSingleton<KeyTempoViewModel>();
        services.AddSingleton<PlayerViewModel>();
        services.AddSingleton<IMetronome, AudioMetronome>();
        services.AddSingleton<MetronomeViewModel>();
        services.AddSingleton<TimerViewModel>();
        services.AddSingleton<IAlarm>(sp => new AudioAlarm(sp.GetRequiredService<AudioSession>()));
        services.AddSingleton<TimerAlarmViewModel>();
        services.AddSingleton<RootGeneratorViewModel>();
        services.AddSingleton<ScaleExerciseViewModel>();
        services.AddSingleton<ITonePlayer>(sp => new AudioTones(sp.GetRequiredService<AudioSession>()));
        services.AddSingleton(_ => MidiSystem.Create());
        services.AddSingleton<ExerciseStore>();
        services.AddSingleton<ExerciseSound>();
        services.AddSingleton<ExerciseInput>();
        services.AddSingleton<IntervalExerciseViewModel>();
        services.AddSingleton<ChordExerciseViewModel>();
        services.AddSingleton<ExercisesViewModel>();

        services.AddSingleton<IUpdateService, VelopackUpdateService>();
        services.AddSingleton<UpdatesViewModel>();
        services.AddSingleton<DeveloperMode>();
        services.AddSingleton<StatusBarViewModel>();
        services.AddSingleton<AnswerTimeChoice>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<LibraryPane>();
        services.AddSingleton(sp => new ToolArea(
            sp.GetRequiredService<DataFileKeeper<DeviceMemory>>(),
            [
                sp.GetRequiredService<RootGeneratorViewModel>(),
                sp.GetRequiredService<TunerViewModel>(),
                sp.GetRequiredService<MetronomeViewModel>(),
                sp.GetRequiredService<TimerViewModel>(),
            ]));
        services.AddSingleton<ShortcutRunner>();
        services.AddSingleton<HelpLinks>();
        services.AddSingleton<AboutViewModel>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton(sp => new InstrumentScope(sp.GetRequiredService<DataFileKeeper<AppSettings>>().Value.Instruments.Scope));
        services.AddSingleton<InstrumentsViewModel>();
        services.AddSingleton<ThemeChoice>();
        services.AddSingleton<DisplaySize>();
        services.AddSingleton<ScaleTrainer>();
        services.AddSingleton<CircleOfFifthsViewModel>();
        services.AddSingleton<ToolStrips>();
        services.AddSingleton<MidiDevices>();
        services.AddSingleton<ConnectionsViewModel>();
        services.AddSingleton<MasterVolumeViewModel>();
        services.AddSingleton<ScaleSetup>();
        services.AddSingleton<ScalePractice>();
        services.AddSingleton<ClefChoice>();
        services.AddSingleton<IntervalSetup>();
        services.AddSingleton<IntervalPractice>();
        services.AddSingleton<ChordSetup>();
        services.AddSingleton<ChordPractice>();
        // Die Tonleitern (ScalePractice) sind ausgeblendet; sie kommen als Tonleitertrainer in den Quintenzirkel.
        services.AddSingleton(sp => new PracticeViewModel(
            sp.GetRequiredService<Translator>(),
            sp.GetRequiredService<ExerciseStore>(),
            sp.GetRequiredService<DataFileKeeper<DeviceMemory>>(),
            sp.GetRequiredService<ExerciseInput>(),
            [sp.GetRequiredService<IntervalPractice>(), sp.GetRequiredService<ChordPractice>()],
            sp.GetRequiredService<AnswerTimeChoice>(),
            sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton(sp =>
        {
            // Vor allem anderen: Sobald InstrumentsViewModel entsteht, wechselt das Instrument, und die bisherigen
            // Übungen stellen eine neue Aufgabe. Wären sie da noch zu sehen, spielten sie deren Grundton.
            sp.GetRequiredService<MainWindowViewModel>().HidesExercises = true;
            return ActivatorUtilities.CreateInstance<NewMainWindowViewModel>(sp);
        });
        services.AddSingleton<MainWindowPlacement>();
        services.AddSingleton(sp =>
        {
            var window = new MainWindow { DataContext = sp.GetRequiredService<MainWindowViewModel>() };
            sp.GetRequiredService<MainWindowPlacement>().Attach(window);
            return window;
        });
        services.AddSingleton(sp =>
        {
            var window = new NewMainWindow { DataContext = sp.GetRequiredService<NewMainWindowViewModel>() };
            sp.GetRequiredService<MainWindowPlacement>().Attach(window);
            return window;
        });
        services.AddSingleton<IScreenSaverInhibitor>(_ =>
            OperatingSystem.IsWindows() ? new WindowsScreenSaverInhibitor()
            : OperatingSystem.IsLinux() ? new FreedesktopScreenSaverInhibitor()
            : new NoScreenSaverInhibitor());
        services.AddSingleton<KeepScreenAwake>();
        replace?.Invoke(services);

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
