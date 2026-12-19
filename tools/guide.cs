// Records the micro-videos of the user guide (site/guide.html) from the real app, without a window and without sound.
// The app runs headless (Avalonia.Headless with Skia), with a silent output that only advances when a frame is drawn,
// a synthesized tone instead of the microphone and a synthesized demo piece in a temporary music folder. Each scene
// is a short script of taps, drags and keys; a dot shows where a finger touches, a key cap shows the keys pressed.
// The frames go to ffmpeg, which must be on the PATH, and become short silent MP4 files that loop on the website.
//
//   dotnet run tools/guide.cs                        all scenes in English and German into site/videos/<lang>/
//   dotnet run tools/guide.cs -- --only set-sections one scene
//   dotnet run tools/guide.cs -- --lang de           one language
//   dotnet run tools/guide.cs -- --frames <dir>      PNG frames instead of videos, without ffmpeg (for checking)
//   dotnet run tools/guide.cs -- --list              list the scenes
//
// Opens no audio device and no microphone; plays nothing.

#:project ../src/JustPractise.App/JustPractise.App.csproj
#:package Avalonia.Headless
#:property PublishAot=false

using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using JustPractise.App;
using JustPractise.App.FileBrowser;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Shell;
using JustPractise.App.Shell.ScreenSaver;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.App.Updates;
using JustPractise.App.Controls;
using JustPractise.App.Exercises;
using JustPractise.Audio;
using JustPractise.Audio.Engine;
using JustPractise.Audio.Player;
using JustPractise.Audio.Tuner;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;
using Microsoft.Extensions.DependencyInjection;
using SoundFlow.Backends.MiniAudio;
using Path = System.IO.Path;

var options = GuideOptions.Parse(args);
if (options is null)
{
    Console.Error.WriteLine("Usage: dotnet run tools/guide.cs -- [--only <scene>] [--lang de|en] [--out <dir>] [--frames <dir>] [--list]");
    return 2;
}

if (options.List)
{
    foreach (var scene in Scenes.All)
    {
        Console.WriteLine($"{scene.Id,-16} {scene.Title}");
    }

    return 0;
}

var scenes = Scenes.All.Where(scene => options.Only is null || scene.Id == options.Only).ToList();
if (scenes.Count == 0)
{
    Console.Error.WriteLine($"No scene '{options.Only}'. --list shows them.");
    return 2;
}

if (options.FramesDirectory is null && !Encoder.IsAvailable())
{
    Console.Error.WriteLine("ffmpeg was not found on the PATH. Install it (Debian/Ubuntu: sudo apt install ffmpeg) or use --frames <dir>.");
    return 1;
}

AppBuilder.Configure<App>()
    .UseSkia()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .WithInterFont()
    .SetupWithoutStarting();

var work = Directory.CreateTempSubdirectory("jp-guide-");
try
{
    var music = DemoMusic.Write(Path.Combine(work.FullName, "music-source"));
    foreach (var language in options.Languages)
    {
        foreach (var scene in scenes)
        {
            var watch = Stopwatch.StartNew();
            var target = options.FramesDirectory is { } frames
                ? Path.Combine(frames, language, scene.Id)
                : Path.Combine(options.OutputDirectory, language, scene.Id + ".mp4");
            using (var session = new GuideSession(Path.Combine(work.FullName, $"{language}-{scene.Id}"), music, language, scene.Fresh))
            {
                session.Prepare(scene);
                session.Record(scene, target, options.FramesDirectory is not null);
            }

            Console.WriteLine($"{language}/{scene.Id}: {target} ({watch.Elapsed.TotalSeconds:0.0} s)");
        }
    }
}
finally
{
    work.Delete(recursive: true);
}

return 0;

/// <summary>The command line.</summary>
internal sealed record GuideOptions(
    IReadOnlyList<string> Languages, string? Only, string OutputDirectory, string? FramesDirectory, bool List)
{
    public static GuideOptions? Parse(string[] args)
    {
        var options = new GuideOptions(["en", "de"], null, Path.Combine("site", "videos"), null, false);
        for (var i = 0; i < args.Length; i++)
        {
            var value = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--only" when value is not null:
                    options = options with { Only = value };
                    i++;
                    break;
                case "--lang" when value is "de" or "en":
                    options = options with { Languages = [value] };
                    i++;
                    break;
                case "--out" when value is not null:
                    options = options with { OutputDirectory = value };
                    i++;
                    break;
                case "--frames" when value is not null:
                    options = options with { FramesDirectory = value };
                    i++;
                    break;
                case "--list":
                    options = options with { List = true };
                    break;
                default:
                    return null;
            }
        }

        return options;
    }
}

/// <summary>One micro-video: what the app shows before it starts, and the script while it records.</summary>
/// <param name="Region">the part of the window that is filmed, found once the app is ready</param>
/// <param name="Setup">runs before the region is measured, e.g. to open a panel that the video shows later</param>
/// <param name="Ready">runs after the region is measured, right before the recording starts</param>
/// <param name="Fresh">starts like the very first time, without music folders</param>
/// <param name="KeysBelow">shows the key cap at the bottom right instead of the top right, where the tools have their buttons</param>
internal sealed record Scene(
    string Id,
    string Title,
    Func<GuideSession, Rect> Region,
    Action<GuideSession> Script,
    Action<GuideSession>? Setup = null,
    Action<GuideSession>? Ready = null,
    bool Fresh = false,
    bool KeysBelow = false);

/// <summary>The scenes of the user guide, one for each how-to on the website.</summary>
internal static class Scenes
{
    public static IReadOnlyList<Scene> All { get; } =
    [
        new("quick-start", "Quick start",
            session => new Rect(session.Window.ClientSize),
            session =>
            {
                session.Wait(0.8);
                session.Tap(session.Center(session.ByKey("browser.chooseFolder")));
                session.Wait(0.8);
                session.Tap(session.Center(session.ByText(DemoMusic.Piece)));
                session.Wait(0.6);
                session.Tap(session.Center(session.ByText(DemoMusic.SelectedFile)));
                session.WaitUntilReady();
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.Wait(1.5);
                var tempo = session.SliderThumb(session.Visible<PlayerView>(), 80);
                session.Drag(tempo.Thumb, tempo.For, 0.8);
                session.Wait(2);
                session.Tap(session.Center(session.ByTip("metronome.startStop")));
                session.Wait(2.5);
                session.Tap(session.Center(session.ByTip("metronome.startStop")));
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.Wait(0.8);
            },
            Fresh: true),

        new("set-sections", "Set practice sections",
            session => session.Bounds<PlayerView>(),
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.WaitUntilPosition(DemoMusic.Bar(4) - 0.15); // the end of the intro
                session.Tap(session.Center(session.ByTip("player.addMarker")));
                session.WaitUntilPosition(DemoMusic.Bar(6) - 0.1); // a phrase into the verse
                session.Key(Key.Insert, "Insert", "Einfg");
                session.Wait(0.8);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.DoubleTap(session.At(session.Waveform, DemoMusic.Bar(12) / DemoMusic.Length, 0.5));
                session.Wait(1.5);
            },
            session => session.Shell.Player.PositionSeconds = DemoMusic.Bar(4) - 2.5),

        new("choose-section", "Choose a section or the whole piece",
            session => session.Bounds<PlayerView>(),
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.InBar(DemoMusic.Bar(8), handle: false));
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.Wait(2.5);
                session.Key(Key.PageDown, "Page Down", "Bild↓");
                session.Wait(2);
                session.Tap(session.Center(session.ByTip("player.wholePieceTip")));
                session.Wait(1.5);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.Wait(0.8);
            },
            DemoMusic.Markers(4, 12, 20)),

        new("move-markers", "Move and delete markers",
            session => session.Bounds<PlayerView>(),
            session =>
            {
                session.Wait(0.6);
                // The first marker sits a little late; in the magnifier the whole width is 3 s.
                var from = session.InBar(DemoMusic.Bar(4) + 0.6, handle: true);
                var width = session.Bounds(session.Bar).Width;
                session.Drag(from, from - new Point(width * 0.6 / WaveformControl.MagnifierSeconds, 0), 1.5);
                session.Wait(1);
                session.Tap(session.InBar(DemoMusic.Bar(20), handle: true));
                session.Wait(1);
                session.Tap(session.Center(session.ByTip("player.deleteMarker")));
                session.Wait(1.5);
            },
            session =>
            {
                DemoMusic.Markers(12, 20)(session);
                session.Shell.Player.AddMarkerAt(DemoMusic.Bar(4) + 0.6);
            }),

        new("loop", "Practise a section in a loop",
            session => session.Bounds<PlayerView>(),
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.InBar(DemoMusic.Bar(13), handle: false));
                session.Wait(0.4);
                session.Tap(session.Center(session.ByTip("player.loop")));
                session.Wait(0.4);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.Wait(7.5);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.Wait(0.8);
            },
            DemoMusic.Markers(4, 12, 14, 20)),

        new("tempo", "Change tempo and volume",
            session => session.Bounds<PlayerView>(),
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.Wait(1);
                var tempo = session.SliderThumb(session.Visible<PlayerView>(), 75);
                session.Drag(tempo.Thumb, tempo.For, 0.8);
                session.Wait(1);
                session.Tap(session.Center(session.ByTip("player.faster")));
                session.Tap(session.Center(session.ByTip("player.faster")));
                session.Wait(0.6);
                session.Key(Key.Oem6, "]", "AltGr + 9", "]");
                session.Wait(1);
                session.Tap(session.Center(session.ByTip("player.resetTempo")));
                session.Wait(1);
                session.Tap(session.Center(session.ByTip("player.quieter")));
                session.Tap(session.Center(session.ByTip("player.quieter")));
                session.Key(Key.Down, "↓", "↓");
                session.Wait(1);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.Wait(0.8);
            },
            session => session.Shell.Player.PositionSeconds = DemoMusic.Bar(12)),

        new("key-tempo", "Key and tempo of a piece",
            session => session.Bounds<PlayerView>(),
            session =>
            {
                session.Wait(1);
                session.Tap(session.Center(session.ByTip("player.keyTip")));
                session.Wait(0.8);
                session.Tap(session.Center(session.ByText(session.Text("player.correctKey"), session.Visible<KeyTempoChoiceView>())));
                session.Wait(1.2);
                session.Tap(session.Center(session.ByText(session.Shell.Player.KeyTempo.Suggestions[0].Label, session.Visible<KeyTempoChoiceView>())));
                session.Wait(1.2);
                session.Tap(session.Center(session.ByTip("player.keyTip")));
                session.Wait(0.8);
                session.Tap(session.Center(session.ByText(session.Text("player.correctKey"), session.Visible<KeyTempoChoiceView>())));
                session.Wait(0.8);
                session.Tap(session.Center(session.ByText(session.Text("player.useDetected"), session.Visible<KeyTempoChoiceView>())));
                session.Wait(1);
                session.Tap(session.Center(session.ByTip("player.bpmTip")));
                session.Wait(1);
                session.Tap(session.Center(session.ByTip("player.halve")));
                session.Wait(1);
                var tap = session.Center(session.ByTip("player.tapBpmTip"));
                foreach (var interval in new[] { 0.567, 0.6, 0.567, 0.567, 0.567 }) // along with the piece at 104 BPM
                {
                    session.Tap(tap, seconds: interval);
                }

                session.Wait(0.6);
                session.Key(Key.Escape, "Esc", "Esc");
                session.Wait(1.2);
            }),

        new("metronome", "Metronome: tempo, tap, subdivision and volumes",
            Metronome,
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("metronome.open")));
                session.Wait(0.8);
                session.Tap(session.Center(session.ByText("100", session.Panel("MetronomePanel"))));
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("metronome.faster", session.Panel("MetronomePanel"))));
                session.Wait(0.6);
                var tap = session.Center(session.ByTip("metronome.tapTip", session.Panel("MetronomePanel")));
                foreach (var interval in new[] { 0.70, 0.66, 0.69, 0.67, 0.68 }) // a person never taps quite evenly
                {
                    session.Tap(tap, seconds: interval);
                }

                session.Wait(0.8);
                session.Tap(session.Center(session.ByTip("metronome.moreSubdivisions", session.Panel("MetronomePanel"))));
                session.Tap(session.Center(session.ByTip("metronome.moreSubdivisions", session.Panel("MetronomePanel"))));
                session.Wait(0.6);
                session.Key(Key.Escape, "Esc", "Esc");
                session.Tap(session.Center(session.ByTip("metronome.startStop")));
                session.Wait(2.5);
                session.Tap(session.Center(session.ByTip("metronome.startStop")));
                session.Wait(0.8);
            },
            Ready: CloseTools,
            KeysBelow: true),

        new("swing-trainer", "Swing and tempo trainer",
            Metronome,
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("metronome.open")));
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("metronome.moreSubdivisions", session.Panel("MetronomePanel"))));
                session.Wait(0.4);
                session.Tap(session.Center(session.ByKey("metronome.advanced", session.Panel("MetronomePanel"))));
                session.Wait(0.6);
                session.Tap(session.Center(session.ByKey("metronome.swing", session.Panel("MetronomePanel"))));
                session.Wait(0.6);
                session.Tap(session.Center(session.ByKey("metronome.trainer", session.Panel("MetronomePanel"))));
                session.Wait(0.4);
                for (var i = 0; i < 3; i++)
                {
                    session.Tap(session.Center(session.ByTip("metronome.fewerTrainerBars", session.Panel("MetronomePanel"))), seconds: 0.25);
                }

                session.Wait(0.6);
                session.Key(Key.Escape, "Esc", "Esc");
                session.Tap(session.Center(session.ByTip("metronome.startStop")));
                session.Wait(6.5);
                session.Tap(session.Center(session.ByTip("metronome.startStop")));
                session.Wait(0.8);
            },
            Ready: CloseTools,
            KeysBelow: true),

        new("own-sounds", "Your own sounds for the metronome",
            Metronome,
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("metronome.open")));
                session.Wait(0.6);
                session.Tap(session.Center(session.ByKey("metronome.advanced", session.Panel("MetronomePanel"))));
                session.Wait(0.6);
                for (var i = 0; i < 7; i++)
                {
                    session.Tap(session.Center(session.ByTip("metronome.nextSound", session.Panel("MetronomePanel"))), seconds: 0.5);
                }

                session.Wait(0.6);
                session.Tap(session.Center(session.ByKey("metronome.chooseSoundFile", session.Panel("MetronomePanel"))));
                session.Wait(1.5);
            },
            Ready: CloseTools,
            KeysBelow: true),

        new("timer", "Practice timer",
            session => GuideSession.Union(session.Bounds(session.ByName<ToolCard>("TimerCard")), session.Bounds(session.Panel("TimerPanel"))),
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("timer.open")));
                session.Wait(0.6);
                // One minute, so the bar visibly shrinks within the video.
                session.Tap(session.Center(session.ByText("5", session.Panel("TimerPanel"))));
                for (var i = 0; i < 4; i++)
                {
                    session.Tap(session.Center(session.ByTip("timer.shorter", session.Panel("TimerPanel"))), seconds: 0.3);
                }

                session.Wait(0.6);
                session.Key(Key.Escape, "Esc", "Esc");
                session.Tap(session.Center(GuideSession.Buttons(session.ByName<TimerToolView>("TimerTool"))[^1]));
                session.Wait(8);
                session.Key(Key.Up, "↑", "↑", shift: true);
                session.Wait(3);
                session.Tap(session.Center(GuideSession.Buttons(session.ByName<TimerToolView>("TimerTool"))[^1]));
                session.Wait(1);
            },
            session => session.Shell.Tools.Timer.Open(),
            CloseTools,
            KeysBelow: true),

        new("tuner", "Tuner",
            session => GuideSession.Union(session.Bounds(session.ByName<ToolCard>("TunerCard")), session.Bounds(session.Panel("TunerPanel"))),
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.Center(GuideSession.Buttons(session.ByName<TunerToolView>("TunerTool"))[^1]));
                session.Wait(2.5);
                session.Tap(session.Center(session.ByTip("tuner.open")));
                session.Wait(0.6);
                session.Tap(session.Center(session.ByText("E♭", session.Panel("TunerPanel"))));
                session.Wait(1);
                session.Key(Key.Escape, "Esc", "Esc");
                session.Wait(2);
                session.Tap(session.Center(GuideSession.Buttons(session.ByName<TunerToolView>("TunerTool"))[^1]));
                session.Wait(0.8);
            },
            session => session.Shell.Tools.Tuner.Open(),
            CloseTools,
            KeysBelow: true),

        new("key-of-the-week", "Root note generator",
            session => GuideSession.Union(
                session.Bounds(session.ByName<ToolCard>("RootGeneratorCard")), session.Bounds(session.Panel("RootGeneratorPanel"))),
            session =>
            {
                var tool = session.ByName<RootGeneratorToolView>("RootGeneratorTool");
                session.Wait(0.8);
                session.Tap(session.Center(GuideSession.Buttons(tool)[0]));
                session.Wait(1.5);
                session.Tap(session.Center(GuideSession.Buttons(tool)[^1]));
                session.Wait(1.2);
                session.Key(Key.K, "K", "K");
                session.Wait(1.2);
                session.Tap(session.Center(session.ByTip("rootGenerator.open")));
                session.Wait(0.8);
                session.Tap(session.Center(session.ByKey("rootGenerator.upToThree", session.Panel("RootGeneratorPanel"))));
                session.Wait(1);
                session.Tap(session.Center(session.ByText("G♭", session.Panel("RootGeneratorPanel"))));
                session.Wait(1);
                session.Key(Key.Escape, "Esc", "Esc");
                session.Wait(0.6);
                session.Tap(session.Center(GuideSession.Buttons(tool)[0]));
                session.Wait(1.5);
            },
            session => session.Shell.Tools.RootGenerator.Open(),
            CloseTools,
            KeysBelow: true),

        new("tools", "Switch tools on and off",
            session =>
            {
                var cards = session.Bounds(session.ByName<ToolCardPanel>("Cards"));
                var size = session.Window.ClientSize;
                return new Rect(cards.X, cards.Y, size.Width - cards.X, size.Height - cards.Y);
            },
            session =>
            {
                session.Wait(0.8);
                session.Tap(session.Center(session.ByTip("tools.tip")));
                session.Wait(0.8);
                var menu = TopLevel.GetTopLevel(session.Window)!.GetVisualDescendants().OfType<ToolsMenu>().First();
                IReadOnlyList<Grid> Rows() => [.. menu.GetVisualDescendants().OfType<Grid>().Where(row => row.Classes.Contains("tool")).OrderBy(row => row.Bounds.Y)];
                Point Handle(Grid row) => session.Center(row.GetVisualDescendants().OfType<Border>().First(border => border.Classes.Contains("handle")));
                Point Switch(Grid row) => session.Center(row.GetVisualDescendants().OfType<ToggleSwitch>().First());
                session.Tap(Switch(Rows()[3]));
                session.Wait(1.5);
                session.Tap(Switch(Rows()[3]));
                session.Wait(1.2);
                session.Drag(Handle(Rows()[3]), Handle(Rows()[0]), 1.2);
                session.Wait(1.5);
            },
            KeysBelow: true),

        new("scales", "Practise scales",
            session => new Rect(session.Window.ClientSize),
            session =>
            {
                session.Wait(0.8);
                session.Tap(session.Center(session.ByKey("exercises.title")));
                session.Wait(2);
                session.Key(Key.N, "N", "N");
                session.Wait(2);
                session.Tap(session.Center(session.ByTip("exercises.settings")));
                session.Wait(1);
                var exercise = session.Visible<ScaleExerciseView>();
                Control[] Fixed() => [.. exercise.GetVisualDescendants().OfType<Button>()
                    .Where(button => button.IsEffectivelyVisible && button.Content as string == session.Text("exercises.fixed"))
                    .OrderBy(button => session.Bounds(button).Y)];
                session.Tap(session.Center(Fixed()[0])); // the root
                session.Wait(0.6);
                session.Tap(session.Center(session.ByText("G", exercise)));
                session.Wait(0.8);
                session.Tap(session.Center(Fixed()[1])); // the scale
                session.Wait(0.6);
                session.Tap(session.Center(session.ByKey("exercises.scale.dorian", exercise)));
                session.Wait(1);
                session.Key(Key.Escape, "Esc", "Esc");
                session.Wait(2);
                session.Key(Key.N, "N", "N");
                session.Wait(2);
                session.Tap(session.Center(session.ByKey("browser.title")));
                session.Wait(1);
            },
            Ready: session => session.Shell.LibraryPane.ShowLibrary()),

        new("intervals", "Practise intervals",
            session => new Rect(session.Window.ClientSize),
            session =>
            {
                var exercise = session.Shell.Exercises.Intervals;
                Point KeyAt(int pitch)
                {
                    var keyboard = (PianoKeyboard)session.Visible<PianoKeyboard>();
                    var bounds = session.Bounds(keyboard);
                    var key = keyboard.KeyRect(pitch);
                    return new Point(bounds.X + key.Center.X, bounds.Y + (key.Height * 0.85));
                }

                session.Wait(0.8);
                session.Tap(session.Center(session.ByKey("exercises.title")));
                session.Wait(1);
                session.Tap(session.Center(session.ByKey("exercises.intervals.title")));
                session.Wait(1.5);
                session.Tap(session.Center(session.ByKey("exercises.intervals.playRoot")));
                session.Wait(1.5);
                session.Tap(KeyAt((exercise.Task.Target.Pitch + 1) % 12 == exercise.Task.Root.Pitch ? (exercise.Task.Target.Pitch + 2) % 12 : (exercise.Task.Target.Pitch + 1) % 12));
                session.Wait(2.5);
                session.Key(Avalonia.Input.Key.N, "N", "N");
                session.Wait(1.5);
                session.Tap(KeyAt(exercise.Task.Target.Pitch));
                session.Wait(2.5);
            },
            Setup: session =>
            {
                session.Shell.LibraryPane.ShowLibrary();
                session.Shell.Exercises.Intervals.Options.ShowKeyboardCommand.Execute(null);
            }),

        new("chords", "Practise chords",
            session => new Rect(session.Window.ClientSize),
            session =>
            {
                var exercise = session.Shell.Exercises.Chords;
                void Tap(int pitch)
                {
                    var keyboard = (PianoKeyboard)session.Visible<PianoKeyboard>();
                    var bounds = session.Bounds(keyboard);
                    var key = keyboard.KeyRect(pitch);
                    session.Tap(new Point(bounds.X + key.Center.X, bounds.Y + (key.Height * 0.85)));
                    session.Wait(0.5);
                }

                session.Wait(0.8);
                session.Tap(session.Center(session.ByKey("exercises.title")));
                session.Wait(1);
                session.Tap(session.Center(session.ByKey("exercises.chords.title")));
                session.Wait(1.5);
                var tones = exercise.Task.Tones.Select(tone => tone.Note.Pitch).ToList();
                Tap(tones[0]);
                Tap(tones[1]);
                Tap(Enumerable.Range(0, 12).First(pitch => exercise.Task.IndexOf(pitch) < 0)); // a wrong note fades again
                session.Wait(2);
                foreach (var tone in tones.Skip(2))
                {
                    Tap(tone);
                }

                session.Wait(1.5);
                session.Key(Key.N, "N", "N");
                session.Wait(1.5);
                session.Tap(session.Center(session.ByKey("exercises.chords.showSolution")));
                session.Wait(2.5);
            },
            Setup: session =>
            {
                session.Shell.LibraryPane.ShowLibrary();
                session.Shell.Exercises.Chords.Options.ShowKeyboardCommand.Execute(null);
            }),
    ];

    /// <summary>
    /// The metronome card and its settings below it, measured at their tallest: with the advanced part open and
    /// eighths, so that swing shows its slider.
    /// </summary>
    private static Rect Metronome(GuideSession session)
    {
        // Wide enough for all tool cards in one row, so the settings open right below the metronome card.
        session.Window.Width = 1720;
        session.Wait(0.3);
        session.Shell.Tools.Metronome.Open();
        if (!session.Shell.Metronome.ShowAdvanced)
        {
            session.Shell.Metronome.ToggleAdvancedCommand.Execute(null);
        }

        var subdivisions = session.Shell.Metronome.SubdivisionValue;
        session.Shell.Metronome.SubdivisionValue = 2;
        session.Wait(0.3);
        var region = GuideSession.Union(
            session.Bounds(session.ByName<ToolCard>("MetronomeCard")), session.Bounds(session.Panel("MetronomePanel")));
        session.Shell.Metronome.SubdivisionValue = subdivisions;
        return region;
    }

    private static void CloseTools(GuideSession session)
    {
        session.Shell.CloseTools();
        if (session.Shell.Metronome.ShowAdvanced)
        {
            session.Shell.Metronome.ToggleAdvancedCommand.Execute(null);
        }
    }
}

/// <summary>
/// The app with everything that would reach outside replaced: no audio device, no microphone, no dialogs, its own
/// settings folder and a copy of the demo music. Lives for one scene in one language.
/// </summary>
internal sealed class GuideSession : IDisposable
{
    public const int FramesPerSecond = 30;
    private static readonly TimeSpan FrameTime = TimeSpan.FromSeconds(1.0 / FramesPerSecond);

    private readonly ServiceProvider _services;
    private readonly GuideTime _time = new();
    private readonly SteppedOutput _output = new();
    private readonly ToneInput _input = new();
    private readonly MiniAudioEngine _engine = new();
    private readonly MainWindowViewModel _shell;
    private readonly Translator _translator;
    private readonly Overlay _overlay = new();
    private readonly string _language;
    private Action<WriteableBitmap>? _sink;
    private IHeadlessTouchPointer? _finger;
    private Rect _region;

    public GuideSession(string directory, string sourceMusic, string language, bool fresh)
    {
        _language = language;
        var config = Directory.CreateDirectory(Path.Combine(directory, "config")).FullName;
        var music = Path.Combine(directory, "Music");
        CopyDirectory(sourceMusic, music);
        File.Copy(Path.Combine(sourceMusic, "..", DemoMusic.ClickFile), Path.Combine(directory, DemoMusic.ClickFile));
        var location = new AppDataLocation(config);
        var settings = location.Settings();
        settings.Load();
        settings.TrySave(new AppSettings { Language = new LanguageSettings { Ui = language } });
        var device = location.Device();
        device.Load();
        device.TrySave(fresh ? new DeviceMemory() : new DeviceMemory
        {
            MusicFolders = [music],
            Library = new LibraryState
            {
                ExpandedFolders = [music],
                ExpandedPieces = [Path.Combine(music, DemoMusic.Piece)],
                SelectedFile = Path.Combine(music, DemoMusic.SelectedFile),
            },
        });

        _services = CompositionRoot.Build(services =>
        {
            services.AddSingleton<TimeProvider>(_time);
            services.AddSingleton(location);
            services.AddSingleton(_ => new AudioSession(
                _output, new FormatDecoder(new FileDecoder(_engine), new AacDecoder()), _time));
            services.AddSingleton<IAudioInput>(_input);
            services.AddSingleton<IFolderPicker>(new FixedPicker(music));
            services.AddSingleton<IClickFilePicker>(new FixedPicker(Path.Combine(directory, DemoMusic.ClickFile)));
            services.AddSingleton<IScreenSaverInhibitor, NoScreenSaverInhibitor>();
            services.AddSingleton<IUpdateService, NoUpdates>();
            services.AddSingleton(new Random(7)); // the root note generator shuffles the same way in every recording
        });

        _translator = _services.GetRequiredService<Translator>();
        CultureInfo.CurrentCulture = _translator.Culture;
        CultureInfo.CurrentUICulture = _translator.Culture;
        TrExtension.Current = _translator;
        _shell = _services.GetRequiredService<MainWindowViewModel>();
        Window = _services.GetRequiredService<MainWindow>();
        Window.Width = 1280;
        Window.Height = 1000; // the metronome settings with the advanced part are this tall
        Window.Show();
        _overlay.Attach(Window);
        _ = _services.GetRequiredService<FileBrowserViewModel>().StartAsync();
    }

    public MainWindow Window { get; }

    /// <summary>Waits until the demo piece is loaded, runs the scene's setup and finds the filmed region.</summary>
    public void Prepare(Scene scene)
    {
        if (!scene.Fresh)
        {
            Until(() => _shell.Player.IsReady && _shell.Player.Waveform is not null && _shell.Player.KeyTempo.Key is not null, TimeSpan.FromSeconds(20), "the demo piece to load");
        }

        Wait(0.3);
        scene.Setup?.Invoke(this);
        Wait(0.3);
        _region = Snap(scene.Region(this).Inflate(12).Intersect(new Rect(Window.ClientSize)));
        _overlay.Place(_region, scene.KeysBelow);
        scene.Ready?.Invoke(this);
        Wait(0.3);
    }

    public void Record(Scene scene, string target, bool frames)
    {
        try
        {
            RecordScript(scene, target, frames);
        }
        catch
        {
            var shot = Path.Combine(Path.GetTempPath(), "jp-guide-error.png");
            Window.CaptureRenderedFrame()?.Save(shot, new PngBitmapEncoderOptions());
            Console.Error.WriteLine($"The window at the error: {shot}");
            throw;
        }
    }

    private void RecordScript(Scene scene, string target, bool frames)
    {
        if (frames)
        {
            Directory.CreateDirectory(target);
            var index = 0;
            _sink = frame => frame.Save(Path.Combine(target, $"{index++:0000}.png"), new PngBitmapEncoderOptions());
            scene.Script(this);
        }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(target))!);
            using var encoder = new Encoder(target, (int)_region.Width, (int)_region.Height, FramesPerSecond);
            _sink = encoder.Write;
            scene.Script(this);
        }

        _sink = null;
    }

    // ---- finding things on screen -------------------------------------------------------------------------------

    public T ByName<T>(string name) where T : Control =>
        Window.GetVisualDescendants().OfType<T>().FirstOrDefault(control => control.Name == name && control.IsEffectivelyVisible)
        ?? throw new InvalidOperationException($"No visible {typeof(T).Name} named {name}.");

    public Control Visible<T>() where T : Control =>
        Window.GetVisualDescendants().OfType<T>().FirstOrDefault(control => control.IsEffectivelyVisible)
        ?? throw new InvalidOperationException($"No visible {typeof(T).Name}.");

    /// <summary>The visible control whose tooltip is the text of this translation key, in the current language.</summary>
    public Control ByTip(string key, Control? within = null)
    {
        var text = _translator.Get(key);
        return (within ?? Window).GetVisualDescendants().OfType<Control>()
            .FirstOrDefault(control => control.IsEffectivelyVisible && ToolTip.GetTip(control) as string == text)
            ?? throw new InvalidOperationException($"No visible control with the tooltip {key} (\"{text}\").");
    }

    public Rect Bounds(Control control) =>
        control.TransformToVisual(Window) is { } transform ? new Rect(control.Bounds.Size).TransformToAABB(transform) : default;

    public Rect Bounds<T>() where T : Control => Bounds(Visible<T>());

    public static Rect Union(params Rect[] rects) => rects.Aggregate((a, b) => a.Union(b));

    /// <summary>The visible control showing this text: a text block, or a button or check box with it as content.</summary>
    public Control ByText(string text, Control? within = null) =>
        (within ?? Window).GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.IsEffectivelyVisible && control switch
        {
            TextBlock block => block.Text == text,
            ContentControl content => content.Content as string == text,
            _ => false,
        }) ?? throw new InvalidOperationException($"No visible control shows \"{text}\".");

    /// <summary>The text of a translation key in the current language.</summary>
    public string Text(string key) => _translator.Get(key);

    /// <summary><see cref="ByText"/> with the text of a translation key in the current language.</summary>
    public Control ByKey(string key, Control? within = null) => ByText(_translator.Get(key), within);

    /// <summary>The settings of a tool below the toolbar: MetronomePanel, TimerPanel or TunerPanel.</summary>
    public Control Panel(string name) => ByName<ToolPanel>(name);

    /// <summary>The visible buttons inside a control, in the order they are laid out.</summary>
    public static IReadOnlyList<Button> Buttons(Control within) =>
        [.. within.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible)];

    public SectionBar Bar => ByName<SectionBar>("Bar");

    public WaveformControl Waveform => ByName<WaveformControl>("Waveform");

    /// <summary>The point in the section bar at this time of the demo piece: upper half selects, lower half holds the handles.</summary>
    public Point InBar(double seconds, bool handle) =>
        At(Bar, seconds / _shell.Player.DurationSeconds, handle ? 0.8 : 0.25);

    /// <summary>The thumb of the first visible slider inside a control and where it would sit for a value.</summary>
    public (Point Thumb, Point For) SliderThumb(Control within, double value)
    {
        var slider = within.GetVisualDescendants().OfType<Slider>().First(candidate => candidate.IsEffectivelyVisible);
        var thumb = slider.GetVisualDescendants().OfType<Thumb>().First();
        var track = Bounds(slider.GetVisualDescendants().OfType<Track>().First());
        var size = Bounds(thumb).Width;
        var fraction = (value - slider.Minimum) / (slider.Maximum - slider.Minimum);
        var center = Center(thumb);
        return (center, new Point(track.X + size / 2 + (track.Width - size) * fraction, center.Y));
    }

    /// <summary>The middle of a control; for a text block the middle of its text, which may be narrower than the block.</summary>
    public Point Center(Control control)
    {
        var bounds = Bounds(control);
        return control is TextBlock block && block.DesiredSize.Width < bounds.Width
            ? new Point(bounds.X + block.DesiredSize.Width / 2, bounds.Center.Y)
            : bounds.Center;
    }

    /// <summary>A point inside a control, as a fraction of its width and height.</summary>
    public Point At(Control control, double x, double y)
    {
        var bounds = Bounds(control);
        return new Point(bounds.X + bounds.Width * x, bounds.Y + bounds.Height * y);
    }

    public MainWindowViewModel Shell => _shell;

    // ---- the script ---------------------------------------------------------------------------------------------

    /// <summary>Lets the piece play on until it reaches this point, in seconds.</summary>
    public void WaitUntilPosition(double seconds) =>
        Until(() => _shell.Player.PositionSeconds >= seconds, TimeSpan.FromSeconds(60), $"the player to reach {seconds:0.0} s");

    public void Wait(double seconds)
    {
        for (var i = 0; i < Math.Round(seconds * FramesPerSecond); i++)
        {
            Frame();
        }
    }

    /// <summary>A finger moves to a point, taps it and lifts again; the whole tap takes about this long.</summary>
    public void Tap(Point point, double seconds = 0.4)
    {
        Approach(point);
        Press(point);
        Wait(0.1);
        Release(point);
        Wait(Math.Max(0, seconds - 0.17));
    }

    public void WaitUntilReady() =>
        Until(() => _shell.Player.IsReady && _shell.Player.Waveform is not null && _shell.Player.KeyTempo.Key is not null, TimeSpan.FromSeconds(20), "the piece to load");

    /// <summary>
    /// Two quick taps. Sent as a double click: each simulated touch is a new device in the headless platform, so it
    /// never counts two touches as a double tap; the app handles both the same way.
    /// </summary>
    public void DoubleTap(Point point)
    {
        Approach(point);
        for (var i = 0; i < 2; i++)
        {
            Window.MouseMove(point, RawInputModifiers.None);
            Window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            _overlay.ShowFinger(point, pressed: true);
            Wait(0.07);
            Window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            _overlay.ShowFinger(point, pressed: false);
            Wait(0.1);
        }

        Wait(0.2);
    }

    public void Drag(Point from, Point to, double seconds)
    {
        Approach(from);
        Press(from);
        Wait(0.2);
        var steps = Math.Max(1, (int)Math.Round(seconds * FramesPerSecond));
        for (var i = 1; i <= steps; i++)
        {
            var t = Ease((double)i / steps);
            var point = from + (to - from) * t;
            Window.TouchMove(_finger!, point, RawInputModifiers.None);
            _overlay.ShowFinger(point, pressed: true);
            Frame();
        }

        Wait(0.2);
        Release(to);
        Wait(0.25);
    }

    /// <summary>Presses a key; the key cap shows its name in the language of the scene.</summary>
    public void Key(Key key, string english, string german, string? symbol = null, bool shift = false)
    {
        var modifiers = shift ? RawInputModifiers.Shift : RawInputModifiers.None;
        var name = _language == "de" ? german : english;
        _overlay.HideFinger();
        _overlay.ShowKey(shift ? (_language == "de" ? "Umschalt + " : "Shift + ") + name : name);
        Window.KeyPress(key, modifiers, PhysicalKey.None, symbol);
        Wait(0.15);
        Window.KeyRelease(key, modifiers, PhysicalKey.None, symbol);
        Wait(0.9);
        _overlay.HideKey();
    }

    private Point? _fingerAt;

    private void Approach(Point point)
    {
        _overlay.HideKey();
        if (_fingerAt is { } from && from != point)
        {
            for (var i = 1; i <= 10; i++)
            {
                var at = from + (point - from) * Ease(i / 10.0);
                _overlay.ShowFinger(at, pressed: false);
                Frame();
            }
        }
        else if (_fingerAt is null)
        {
            _overlay.ShowFinger(point, pressed: false);
            Wait(0.3);
        }

        _fingerAt = point;
    }

    private void Press(Point point)
    {
        _finger = Window.TouchBegin(point, RawInputModifiers.None);
        _overlay.ShowFinger(point, pressed: true);
        Frame();
    }

    private void Release(Point point)
    {
        Window.TouchEnd(_finger!, point, RawInputModifiers.None);
        _finger = null;
        _overlay.ShowFinger(point, pressed: false);
        Frame();
    }

    private static double Ease(double t) => t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;

    /// <summary>
    /// One video frame: the clock and the audio advance by exactly one frame, the app updates its displays, and the
    /// window is drawn. Paced to real time so that the app's own timers (double tap, scrolling at the edge) agree.
    /// </summary>
    private readonly Stopwatch _pace = Stopwatch.StartNew();

    private void Frame()
    {
        _time.Advance(FrameTime);
        _output.Advance(FrameTime);
        _input.Advance(FrameTime);
        _shell.Tick();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        if (_sink is { } sink)
        {
            using var frame = Window.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame was rendered.");
            using var cropped = Crop(frame, _region);
            sink(cropped);
        }

        var wait = FrameTime - _pace.Elapsed;
        if (wait > TimeSpan.Zero)
        {
            Thread.Sleep(wait);
        }

        _pace.Restart();
    }

    private void Until(Func<bool> condition, TimeSpan timeout, string what)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed > timeout)
            {
                Window.CaptureRenderedFrame()?.Save(Path.Combine(Path.GetTempPath(), "jp-guide-timeout.png"), new PngBitmapEncoderOptions());
                throw new TimeoutException($"Waited {timeout.TotalSeconds:0} s for {what} (window in jp-guide-timeout.png, player: file {_shell.Player.File is not null}, loading {_shell.Player.IsLoading}, error {_shell.Player.HasError}).");
            }

            Frame();
        }
    }

    private static WriteableBitmap Crop(WriteableBitmap frame, Rect region)
    {
        var x = (int)region.X;
        var y = (int)region.Y;
        var width = (int)region.Width;
        var height = (int)region.Height;
        var result = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormats.Bgra8888, AlphaFormat.Premul);
        using var source = frame.Lock();
        using var target = result.Lock();
        if (source.Format != PixelFormats.Bgra8888 && source.Format != PixelFormats.Rgba8888)
        {
            throw new NotSupportedException($"Frame format {source.Format} is not supported.");
        }

        var swap = source.Format == PixelFormats.Rgba8888;
        var row = new byte[width * 4];
        for (var line = 0; line < height; line++)
        {
            System.Runtime.InteropServices.Marshal.Copy(source.Address + (y + line) * source.RowBytes + x * 4, row, 0, row.Length);
            if (swap)
            {
                for (var i = 0; i < row.Length; i += 4)
                {
                    (row[i], row[i + 2]) = (row[i + 2], row[i]);
                }
            }

            System.Runtime.InteropServices.Marshal.Copy(row, 0, target.Address + line * target.RowBytes, row.Length);
        }

        return result;
    }

    /// <summary>Whole pixels with an even size, as the video encoder needs it.</summary>
    private static Rect Snap(Rect region)
    {
        var x = Math.Floor(region.X);
        var y = Math.Floor(region.Y);
        var width = Math.Floor((region.Right - x) / 2) * 2;
        var height = Math.Floor((region.Bottom - y) / 2) * 2;
        return new Rect(x, y, width, height);
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
        }
    }

    public void Dispose()
    {
        _overlay.Detach();
        Window.Close();
        Dispatcher.UIThread.RunJobs();
        _services.GetRequiredService<DataFileKeeper<DeviceMemory>>().FlushAsync().Wait(TimeSpan.FromSeconds(2));
        _services.Dispose();
        _engine.Dispose();
    }
}

/// <summary>The finger and the key cap, drawn by Avalonia above the app; they never take input.</summary>
internal sealed class Overlay
{
    private const double FingerSize = 34;

    private readonly Canvas _canvas = new() { IsHitTestVisible = false };
    private readonly Ellipse _finger = new()
    {
        Width = FingerSize,
        Height = FingerSize,
        Stroke = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
        StrokeThickness = 2.5,
        IsVisible = false,
    };
    private readonly TextBlock _keyText = new() { FontSize = 22, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White };
    private readonly Border _key;
    private Rect _region;
    private bool _below;

    public Overlay()
    {
        _key = new Border
        {
            Child = _keyText,
            Background = new SolidColorBrush(Color.FromArgb(215, 30, 36, 44)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(255, 120, 130, 142)),
            BorderThickness = new Thickness(1, 1, 1, 3),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 6),
            IsVisible = false,
        };
        _canvas.Children.Add(_finger);
        _canvas.Children.Add(_key);
    }

    public void Attach(Window window)
    {
        var layer = OverlayLayer.GetOverlayLayer(window) ?? throw new InvalidOperationException("The window has no overlay layer.");
        layer.Children.Add(_canvas);
    }

    public void Detach() => (_canvas.Parent as Panel)?.Children.Remove(_canvas);

    /// <summary>The key cap sits at the top or bottom right of the filmed region, where the app shows nothing important.</summary>
    public void Place(Rect region, bool below)
    {
        _region = region;
        _below = below;
    }

    public void ShowFinger(Point point, bool pressed)
    {
        _finger.Fill = new SolidColorBrush(pressed ? Color.FromArgb(150, 40, 40, 40) : Color.FromArgb(70, 40, 40, 40));
        _finger.IsVisible = true;
        Canvas.SetLeft(_finger, point.X - FingerSize / 2);
        Canvas.SetTop(_finger, point.Y - FingerSize / 2);
    }

    public void HideFinger() => _finger.IsVisible = false;

    public void ShowKey(string name)
    {
        _keyText.Text = name;
        _key.IsVisible = true;
        _key.Measure(Size.Infinity);
        Canvas.SetLeft(_key, _region.Right - _key.DesiredSize.Width - 20);
        Canvas.SetTop(_key, _below ? _region.Bottom - _key.DesiredSize.Height - 16 : _region.Top + 16);
    }

    public void HideKey() => _key.IsVisible = false;
}

/// <summary>A clock that only moves on with the frames, so the video shows exactly what the frames add up to.</summary>
internal sealed class GuideTime : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Interlocked.Read(ref _ticks);

    public void Advance(TimeSpan by) => Interlocked.Add(ref _ticks, by.Ticks);
}

/// <summary>
/// An output device that plays nothing, although it says it is one: the audio graph runs only when a frame asks for it, on the caller's thread.
/// So the position of the player and the beat of the metronome match the frames exactly.
/// </summary>
internal sealed class SteppedOutput : IAudioOutput
{
    private const int SampleRate = 48000;
    private const int BlockFrames = 160;

    private AudioCallback? _callback;
    private float[] _buffer = [];
    private double _owed;

    public string? DeviceName => null;

    public bool HasDevice => true; // so the status bar shows the default device, as on a normal start

    public string? SelectedDevice { get; set; }

    public IReadOnlyList<string> DeviceNames() => [];

    public TimeSpan Period => TimeSpan.FromSeconds((double)BlockFrames / SampleRate);

    public int MixSampleRate => SampleRate;

    public void Open(int sampleRate, int channels, AudioCallback callback)
    {
        _buffer = new float[BlockFrames * channels];
        _callback = callback;
    }

    public void Advance(TimeSpan by)
    {
        if (_callback is not { } callback)
        {
            return;
        }

        for (_owed += by.TotalSeconds * SampleRate; _owed >= BlockFrames; _owed -= BlockFrames)
        {
            callback(_buffer);
        }
    }

    public void Close() => _callback = null;

    public void Dispose() => Close();
}

/// <summary>
/// Instead of the microphone: an alto saxophone holding a written F♯, sounding A. Like a real player it starts a little
/// flat, finds the pitch within a few seconds and keeps a slight vibrato.
/// </summary>
internal sealed class ToneInput : IAudioInput
{
    public string? DeviceName => "Microphone";

    private const double Frequency = 440;
    private InputRing? _ring;
    private long _sample;
    private double _phase;

    public int SampleRate => 48000;

    public IReadOnlyList<string> DeviceNames() => ["Microphone"];

    public bool Open(string? deviceName, InputRing ring)
    {
        _ring = ring;
        return true;
    }

    public void Close() => _ring = null;

    public void Advance(TimeSpan by)
    {
        if (_ring is not { } ring)
        {
            return;
        }

        var samples = new float[(int)(by.TotalSeconds * SampleRate)];
        for (var i = 0; i < samples.Length; i++, _sample++)
        {
            var t = (double)_sample / SampleRate;
            var cents = -35 * Math.Exp(-t / 1.6) + 2 + 4 * Math.Sin(2 * Math.PI * 5.5 * t) + 2 * Math.Sin(2 * Math.PI * 0.7 * t);
            _phase += 2 * Math.PI * Frequency * Math.Pow(2, cents / 1200) / SampleRate;
            samples[i] = (float)(0.25 * Math.Sin(_phase) + 0.12 * Math.Sin(2 * _phase) + 0.06 * Math.Sin(3 * _phase));
        }

        ring.Write(samples, channels: 1);
    }
}

/// <summary>The folder dialogs, answered without asking.</summary>
internal sealed class FixedPicker(string? answer) : IFolderPicker, IClickFilePicker
{
    public Task<string?> PickFolderAsync() => Task.FromResult(answer);

    public Task<string?> PickAsync() => Task.FromResult(answer);
}

/// <summary>Never goes online; the guide only shows the button.</summary>
internal sealed class NoUpdates : IUpdateService
{
    public string? InstalledVersion => null;

    public Uri ReleasesPage { get; } = new("https://github.com/beckaxel/just-practise/releases");

    public bool IsRestartPending => false;

    public Task<string?> CheckAsync(CancellationToken cancellationToken) => Task.FromResult<string?>(null);

    public Task DownloadAsync(IProgress<int> progress, CancellationToken cancellationToken) => Task.CompletedTask;

    public void ApplyAfterExit()
    {
    }
}

/// <summary>Turns the frames into a short silent MP4 with ffmpeg (H.264, plays in every browser).</summary>
internal sealed class Encoder : IDisposable
{
    private readonly Process _ffmpeg;
    private readonly Stream _input;
    private readonly byte[] _row;

    public Encoder(string path, int width, int height, int framesPerSecond)
    {
        _row = new byte[width * 4];
        var start = new ProcessStartInfo("ffmpeg")
        {
            RedirectStandardInput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in new[]
        {
            "-y", "-loglevel", "error",
            "-f", "rawvideo", "-pix_fmt", "bgra", "-s", $"{width}x{height}", "-r", framesPerSecond.ToString(CultureInfo.InvariantCulture), "-i", "-",
            "-an", "-c:v", "libx264", "-preset", "slow", "-tune", "animation", "-crf", "26", "-pix_fmt", "yuv420p",
            "-movflags", "+faststart", path,
        })
        {
            start.ArgumentList.Add(argument);
        }

        _ffmpeg = Process.Start(start) ?? throw new InvalidOperationException("ffmpeg did not start.");
        _input = _ffmpeg.StandardInput.BaseStream;
    }

    public static bool IsAvailable()
    {
        try
        {
            using var probe = Process.Start(new ProcessStartInfo("ffmpeg", "-version") { RedirectStandardOutput = true, UseShellExecute = false });
            probe?.WaitForExit();
            return probe?.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    public void Write(WriteableBitmap frame)
    {
        using var pixels = frame.Lock();
        for (var line = 0; line < pixels.Size.Height; line++)
        {
            System.Runtime.InteropServices.Marshal.Copy(pixels.Address + line * pixels.RowBytes, _row, 0, _row.Length);
            _input.Write(_row);
        }
    }

    public void Dispose()
    {
        _input.Dispose();
        var errors = _ffmpeg.StandardError.ReadToEnd();
        _ffmpeg.WaitForExit();
        if (_ffmpeg.ExitCode != 0)
        {
            throw new InvalidOperationException($"ffmpeg failed: {errors}");
        }

        _ffmpeg.Dispose();
    }
}

/// <summary>
/// A short demo piece, synthesized so it is free to use: a ii-V-I-vi in C at 104 BPM with an intro,
/// a verse, a louder chorus and an ending, so the waveform shows its parts. Two takes of the same song show how the
/// library groups them; a second song stands next to it.
/// </summary>
internal static class DemoMusic
{
    private const int Rate = 44100;
    private const double Bpm = 104;
    private const int Bars = 26;

    /// <summary>Where a bar starts, in seconds; bar 0 is the first.</summary>
    public static double Bar(int bar) => bar * 4 * 60 / Bpm;

    /// <summary>The length of the demo piece in seconds, with its last chord ringing out.</summary>
    public static double Length => Bar(Bars) + 2;

    /// <summary>A setup that sets practice markers at these bars.</summary>
    public static Action<GuideSession> Markers(params int[] bars) => session =>
    {
        foreach (var bar in bars)
        {
            session.Shell.Player.AddMarkerAt(Bar(bar));
        }
    };

    public const string Piece = "Blue Morning";
    public const string SelectedFile = Piece + " - Demo.wav";

    /// <summary>A short clap for the own sounds of the metronome, next to the music folder, not in it.</summary>
    public const string ClickFile = "Clap.wav";

    public static string Write(string directory)
    {
        Directory.CreateDirectory(directory);
        Wav(Path.Combine(directory, SelectedFile), Song(melody: true));
        Wav(Path.Combine(directory, "Blue Morning - Playalong.wav"), Song(melody: false));
        Wav(Path.Combine(directory, "Slow Blues.wav"), Song(melody: true, bars: 12, chorusFrom: 99));
        var clap = new float[Rate / 5];
        Noise(clap, 0, 0.15, 0.8, new Random(3));
        Wav(Path.Combine(directory, "..", ClickFile), clap);
        return directory;
    }

    // Bars: 4 intro, 8 verse, 8 chorus, 4 verse, 2 ending.
    private static float[] Song(bool melody, int bars = Bars, int chorusFrom = 12)
    {
        var beat = 60 / Bpm;
        var bar = 4 * beat;
        var samples = new float[(int)((Bar(bars) + 2) * Rate)];
        int[][] chords = [[62, 65, 69, 72], [55, 59, 62, 65], [60, 64, 67, 71], [57, 60, 64, 67]]; // Dm7 G7 Cmaj7 Am7
        int[] bass = [38, 43, 36, 45];
        int[] tune = [74, 72, 69, 67, 69, 72, 74, 76, 77, 76, 74, 72, 71, 69, 67, 65];
        var random = new Random(7);
        for (var b = 0; b < bars; b++)
        {
            var start = b * bar;
            var chord = chords[b % 4];
            var intro = b < 4;
            var chorus = b >= chorusFrom && b < chorusFrom + 8;
            var ending = b >= bars - 2;
            var level = intro ? 0.35 : chorus ? 1.0 : ending ? 0.5 : 0.65;

            foreach (var note in chord)
            {
                Tone(samples, start, bar * 0.95, Hz(note), 0.05 * level, attack: 0.08, harmonics: 3);
            }

            if (intro)
            {
                continue;
            }

            for (var q = 0; q < 4; q++)
            {
                var t = start + q * beat;
                Tone(samples, t, beat * 0.9, Hz(bass[b % 4] + (q % 2 == 0 ? 0 : 7)), 0.22 * level, attack: 0.01, harmonics: 4);
                Kick(samples, t, (q % 2 == 0 ? 0.5 : 0.25) * level);
                Noise(samples, t + beat / 2, 0.04, 0.05 * level, random);
                if (q % 2 == 1)
                {
                    Noise(samples, t, 0.12, 0.18 * level, random);
                }
            }

            if (melody && !ending)
            {
                for (var e = 0; e < 4; e++)
                {
                    var note = tune[(b * 4 + e) % tune.Length] + (chorus ? 12 : 0);
                    Tone(samples, start + e * beat, beat * 0.85, Hz(note), (chorus ? 0.1 : 0.07) * level, attack: 0.02, harmonics: 2);
                }
            }
        }

        var peak = samples.Max(Math.Abs);
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = samples[i] / peak * 0.8f;
        }

        return samples;
    }

    private static double Hz(int midi) => 440 * Math.Pow(2, (midi - 69) / 12.0);

    private static void Tone(float[] samples, double start, double length, double frequency, double gain, double attack, int harmonics)
    {
        var first = (int)(start * Rate);
        var count = (int)(length * Rate);
        for (var i = 0; i < count && first + i < samples.Length; i++)
        {
            var t = (double)i / Rate;
            var envelope = Math.Min(1, t / attack) * Math.Exp(-2.5 * t / length) * Math.Min(1, (length - t) * 50);
            var value = 0.0;
            for (var h = 1; h <= harmonics; h++)
            {
                value += Math.Sin(2 * Math.PI * frequency * h * t) / h;
            }

            samples[first + i] += (float)(gain * envelope * value);
        }
    }

    private static void Kick(float[] samples, double start, double gain)
    {
        var first = (int)(start * Rate);
        var phase = 0.0;
        for (var i = 0; i < Rate * 0.25 && first + i < samples.Length; i++)
        {
            var t = (double)i / Rate;
            phase += 2 * Math.PI * (50 + 90 * Math.Exp(-t * 30)) / Rate;
            samples[first + i] += (float)(gain * Math.Exp(-t * 14) * Math.Sin(phase));
        }
    }

    private static void Noise(float[] samples, double start, double length, double gain, Random random)
    {
        var first = (int)(start * Rate);
        for (var i = 0; i < length * Rate && first + i < samples.Length; i++)
        {
            var t = (double)i / Rate;
            samples[first + i] += (float)(gain * Math.Exp(-t / length * 5) * (random.NextDouble() * 2 - 1));
        }
    }

    private static void Wav(string path, float[] samples)
    {
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write("RIFF"u8);
        writer.Write(36 + samples.Length * 2);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(Rate);
        writer.Write(Rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(samples.Length * 2);
        foreach (var sample in samples)
        {
            writer.Write((short)Math.Clamp(sample * short.MaxValue, short.MinValue, short.MaxValue));
        }
    }
}
