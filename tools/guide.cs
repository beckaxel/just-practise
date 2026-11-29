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
using JustPractise.App.Localization;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Shell;
using JustPractise.App.Shell.ScreenSaver;
using JustPractise.App.Updates;
using JustPractise.Audio;
using JustPractise.Audio.Engine;
using JustPractise.Audio.Player;
using JustPractise.Audio.Tuner;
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
            using (var session = new GuideSession(Path.Combine(work.FullName, $"{language}-{scene.Id}"), music, language))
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
internal sealed record Scene(
    string Id,
    string Title,
    Func<GuideSession, Rect> Region,
    Action<GuideSession> Script,
    Action<GuideSession>? Setup = null);

/// <summary>The scenes of the user guide, one for each how-to on the website.</summary>
internal static class Scenes
{
    public static IReadOnlyList<Scene> All { get; } =
    [
        new("set-sections", "Set practice sections",
            session => session.Bounds<PlayerView>(),
            session =>
            {
                session.Wait(0.6);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.WaitUntilPosition(DemoMusic.Bar(4) - 0.15); // the end of the intro
                session.Tap(session.Center(session.ByTip("player.addMarker")));
                session.WaitUntilPosition(DemoMusic.Bar(8) - 0.1); // the middle of the verse
                session.Key(Key.Insert, "Insert", "Einfg");
                session.Wait(0.8);
                session.Tap(session.Center(session.ByTip("player.playPause")));
                session.DoubleTap(session.At(session.ByName<WaveformControl>("Waveform"), DemoMusic.Bar(12) / DemoMusic.Length, 0.5));
                session.Wait(1.5);
            },
            session => session.Shell.Player.PositionSeconds = DemoMusic.Bar(4) - 2.5),
    ];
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

    public GuideSession(string directory, string sourceMusic, string language)
    {
        _language = language;
        var config = Directory.CreateDirectory(Path.Combine(directory, "config")).FullName;
        var music = Path.Combine(directory, "Music");
        CopyDirectory(sourceMusic, music);
        var location = new AppDataLocation(config);
        var settings = location.Settings();
        settings.Load();
        settings.TrySave(new AppSettings { Language = new LanguageSettings { Ui = language } });
        var device = location.Device();
        device.Load();
        device.TrySave(new DeviceMemory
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
            services.AddSingleton<IClickFilePicker>(new FixedPicker(null));
            services.AddSingleton<IScreenSaverInhibitor, NoScreenSaverInhibitor>();
            services.AddSingleton<IUpdateService, NoUpdates>();
        });

        _translator = _services.GetRequiredService<Translator>();
        CultureInfo.CurrentCulture = _translator.Culture;
        CultureInfo.CurrentUICulture = _translator.Culture;
        TrExtension.Current = _translator;
        _shell = _services.GetRequiredService<MainWindowViewModel>();
        Window = _services.GetRequiredService<MainWindow>();
        Window.Width = 1280;
        Window.Height = 800;
        Window.Show();
        _overlay.Attach(Window);
        _ = _services.GetRequiredService<FileBrowserViewModel>().StartAsync();
    }

    public MainWindow Window { get; }

    /// <summary>Waits until the demo piece is loaded, runs the scene's setup and finds the filmed region.</summary>
    public void Prepare(Scene scene)
    {
        Until(() => _shell.Player.IsReady && _shell.Player.Waveform is not null, TimeSpan.FromSeconds(20), "the demo piece to load");
        scene.Setup?.Invoke(this);
        Wait(0.3);
        _region = Snap(scene.Region(this).Inflate(12).Intersect(new Rect(Window.ClientSize)));
        _overlay.Place(_region);
    }

    public void Record(Scene scene, string target, bool frames)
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
    public Control ByTip(string key)
    {
        var text = _translator.Get(key);
        return Window.GetVisualDescendants().OfType<Control>()
            .FirstOrDefault(control => control.IsEffectivelyVisible && ToolTip.GetTip(control) as string == text)
            ?? throw new InvalidOperationException($"No visible control with the tooltip {key} (\"{text}\").");
    }

    public Rect Bounds(Control control) =>
        control.TransformToVisual(Window) is { } transform ? new Rect(control.Bounds.Size).TransformToAABB(transform) : default;

    public Rect Bounds<T>() where T : Control => Bounds(Visible<T>());

    public Point Center(Control control) => Bounds(control).Center;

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

    /// <summary>A finger moves to a point, taps it and lifts again.</summary>
    public void Tap(Point point)
    {
        Approach(point);
        Press(point);
        Wait(0.12);
        Release(point);
        Wait(0.25);
    }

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
    public void Key(Key key, string english, string german, string? symbol = null)
    {
        _overlay.HideFinger();
        _overlay.ShowKey(_language == "de" ? german : english);
        Window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, symbol);
        Wait(0.15);
        Window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, symbol);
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
        else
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

    /// <summary>The key cap sits at the top right of the filmed region, where the app shows nothing important.</summary>
    public void Place(Rect region) => _region = region;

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
        Canvas.SetTop(_key, _region.Top + 16);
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

/// <summary>Instead of the microphone: an alto saxophone holding a written F♯, sounding A a few cents sharp.</summary>
internal sealed class ToneInput : IAudioInput
{
    private const double Frequency = 441.6;
    private InputRing? _ring;
    private long _sample;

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
            var phase = 2 * Math.PI * Frequency * t;
            samples[i] = (float)(0.25 * Math.Sin(phase) + 0.12 * Math.Sin(2 * phase) + 0.06 * Math.Sin(3 * phase));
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

    public const string Piece = "Blue Morning";
    public const string SelectedFile = Piece + " - Demo.wav";

    public static string Write(string directory)
    {
        Directory.CreateDirectory(directory);
        Wav(Path.Combine(directory, SelectedFile), Song(melody: true));
        Wav(Path.Combine(directory, "Blue Morning - Playalong.wav"), Song(melody: false));
        Wav(Path.Combine(directory, "Slow Blues.wav"), Song(melody: true, bars: 12, chorusFrom: 99));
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
