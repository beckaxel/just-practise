using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using JustPractise.App.Controls;
using JustPractise.App.FileBrowser;
using JustPractise.App.Localization;
using JustPractise.App.Shell;
using JustPractise.App.Shell.ScreenSaver;
using JustPractise.App.Updates;
using JustPractise.Audio;
using JustPractise.Core.Settings;
using JustPractise.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace JustPractise.App;

public sealed partial class App : Application
{
    private ServiceProvider? _services;

    /// <summary>Die laufende Instanz; meldet, wenn die App ein zweites Mal gestartet wurde.</summary>
    internal SingleInstance? Instance { get; set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            StartupProbe.Mark("avalonia");
            _services = CompositionRoot.Build();
            var translator = _services.GetRequiredService<Translator>();
            StartupProbe.Mark("translations");
            _services.GetRequiredService<IAudioDevice>(); // öffnet das Gerät; hier nur vorgezogen, um es einzeln zu messen
            StartupProbe.Mark("audio");
            UseCulture(translator.Culture);
            translator.PropertyChanged += OnLanguageChanged;
            TrExtension.Current = translator; // vor dem ersten Fenster, damit XAML die Texte findet

            var theme = _services.GetRequiredService<ThemeChoice>();
            UseTheme(theme.Theme); // vor dem ersten Fenster, sonst blitzt es kurz im anderen Design auf
            theme.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ThemeChoice.Theme))
                {
                    UseTheme(theme.Theme);
                }
            };

            var isNewInterface = desktop.Args?.Contains(NewMainWindow.Argument) == true;
            if (isNewInterface)
            {
                UseDisplaySize(_services.GetRequiredService<DisplaySize>()); // vor dem ersten Fenster, damit es gleich die richtige Größe hat
            }

            desktop.MainWindow = isNewInterface
                ? _services.GetRequiredService<NewMainWindow>()
                : _services.GetRequiredService<MainWindow>();
            StartupProbe.Mark("window");
            StartupProbe.Attach(desktop.MainWindow, desktop);
            _services.GetRequiredService<KeepScreenAwake>().Attach(desktop.MainWindow);
            if (Instance is { } instance)
            {
                Action bringToFront = desktop.MainWindow is NewMainWindow window ? window.BringToFront : ((MainWindow)desktop.MainWindow).BringToFront;
                instance.ActivationRequested += (_, _) => Dispatcher.UIThread.Post(bringToFront);
            }
            LinuxDesktopIntegration.Start();
            _services.GetRequiredService<UpdatesViewModel>().RestartRequested += (_, _) => desktop.Shutdown();
            _ = _services.GetRequiredService<FileBrowserViewModel>().StartAsync();
            var shell = _services.GetRequiredService<MainWindowViewModel>();
            var ticker = DispatcherTimer.Run(() => { shell.Tick(); return true; }, TimeSpan.FromMilliseconds(33));
            desktop.Exit += (_, _) =>
            {
                ticker.Dispose();
                // Noch nicht geschriebene Änderungen sichern: Gedächtnis (z. B. letzter Ordner), Einstellungen und Sidecar-Datei.
                Task.WhenAll(
                        _services.GetRequiredService<DataFileKeeper<DeviceMemory>>().FlushAsync(),
                        _services.GetRequiredService<DataFileKeeper<AppSettings>>().FlushAsync(),
                        shell.Player.FlushAsync())
                    .Wait(TimeSpan.FromSeconds(2));
                _services.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Alle Fenster und Popups folgen der Anzeigegröße, auch wenn sie schon offen sind.</summary>
    public void UseDisplaySize(DisplaySize size)
    {
        ArgumentNullException.ThrowIfNull(size);
        DisplayScaler.ScalePopups();
        Resources[DisplayScaler.ResourceKey] = size.Scale;
        size.PropertyChanged += (_, _) => Resources[DisplayScaler.ResourceKey] = size.Scale;
    }

    private static void OnLanguageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is Translator translator && e.PropertyName == nameof(Translator.Language))
        {
            UseCulture(translator.Culture);
        }
    }

    private void UseTheme(Theme theme) => RequestedThemeVariant = theme switch
    {
        Theme.Light => ThemeVariant.Light,
        Theme.Dark => ThemeVariant.Dark,
        _ => ThemeVariant.Default, // folgt dem System, auch wenn es zwischendurch wechselt
    };

    /// <summary>Die Sprache der Oberfläche legt auch das Format von Zahlen und Datumsangaben fest.</summary>
    private static void UseCulture(CultureInfo culture)
    {
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }
}
