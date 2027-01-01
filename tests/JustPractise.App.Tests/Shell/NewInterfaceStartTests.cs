using JustPractise.App.Exercises;
using JustPractise.App.Shell;
using JustPractise.App.Shortcuts;
using JustPractise.App.Tests.Exercises;
using JustPractise.App.Tests.Tuner;
using JustPractise.App.Tests.Updates;
using JustPractise.App.Updates;
using JustPractise.Audio;
using JustPractise.Audio.Engine;
using JustPractise.Audio.Midi;
using JustPractise.Audio.Player;
using JustPractise.Audio.Tuner;
using JustPractise.Core.Exercises;
using JustPractise.Core.Instruments;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace JustPractise.App.Tests.Shell;

public sealed class NewInterfaceStartTests
{
    /// <summary>
    /// Beim Start setzt die neue Oberfläche das Instrument. Die bisherige Intervallübung stellt dann eine neue Aufgabe und
    /// darf deren Grundton nicht spielen, obwohl zuletzt die Übungen zu sehen waren.
    /// </summary>
    [Fact]
    public async Task StartsSilentlyOnTheSetupPageOfAnExercise()
    {
        using var directory = new TemporaryDirectory();
        var location = new AppDataLocation(directory.Path);
        var instrument = Instrument.Create("flute", InstrumentTemplate.All[0]);
        var settings = location.Settings();
        settings.Load();
        settings.TrySave(new AppSettings
        {
            Instruments = new() { Own = [instrument], Selected = instrument.Id, Main = instrument.Id },
            Exercises = new() { Intervals = IntervalExerciseSettings.Default.WithPlayRoot(true) },
        });
        var device = location.Device();
        device.Load();
        device.TrySave(new DeviceMemory { Layout = new() { Sidebar = "exercises", Exercise = "intervals" } });
        var tones = new FakeTones();
        var midi = new FakeMidi();
        await using var services = CompositionRoot.Build(services =>
        {
            services.AddSingleton(location);
            services.AddSingleton<IUpdateService, FakeUpdateService>();
            services.AddSingleton<IAudioInput, ToneInput>();
            services.AddSingleton<IMidi>(midi);
            services.AddSingleton<ITonePlayer>(tones);
            services.AddSingleton(new AudioSession(new SilentOutput(), new AacDecoder(), TimeProvider.System));
        });

        var model = services.GetRequiredService<NewMainWindowViewModel>();
        model.Shell.Tick();

        Assert.True(model.Shell.LibraryPane.IsExercises);
        Assert.Equal([ExerciseKind.Intervals, ExerciseKind.Chords], model.Practice.Items.Select(item => item.Kind)); // Tonleitern vorerst nicht
        Assert.False(model.Strips.IsShown(ToolKind.RootGenerator));
        ToolKind[] kinds = [ToolKind.Tuner, ToolKind.Metronome, ToolKind.Timer];
        Assert.Equal([ToolKind.Timer], kinds.Where(model.Strips.IsShown)); // in „Theorie“ gibt es ab Werk nur den Übetimer
        model.Shell.LibraryPane.ShowLibrary();
        Assert.Equal(kinds, kinds.Where(model.Strips.IsShown));
        model.Shell.LibraryPane.ShowTechnique();
        Assert.Equal(kinds, kinds.Where(model.Strips.IsShown));
        model.Execute(ShortcutAction.RootGeneratorDraw); // die Taste K nimmt eine zufällige Tonart im Quintenzirkel
        Assert.NotEqual(0, model.Circle.Scale.Root);
        model.Circle.PlayScaleUpCommand.Execute(null);
        Assert.True(model.Circle.IsScalePlaying);
        model.Shell.LibraryPane.ShowExercises();
        Assert.False(model.Circle.IsScalePlaying); // was nicht mehr zu sehen ist, klingt nicht weiter
        tones.Played.Clear();
        Assert.Equal(ExerciseKind.Intervals, model.Practice.Current.Kind);
        Assert.False(model.Practice.IsRunning);
        Assert.Empty(tones.Played);
        Assert.False(midi.IsRunning);

        // Erst fertig schreiben, sonst ist der Ordner beim Löschen noch in Gebrauch.
        await services.GetRequiredService<DataFileKeeper<DeviceMemory>>().FlushAsync();
        await services.GetRequiredService<DataFileKeeper<AppSettings>>().FlushAsync();
    }
}
