using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>Das Design der Oberfläche: wie das System, hell oder dunkel. Ein Wechsel gilt sofort und bleibt gespeichert.</summary>
public sealed partial class ThemeChoice : ObservableObject
{
    private readonly DataFileKeeper<AppSettings> _settings;

    public ThemeChoice(DataFileKeeper<AppSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        Theme = settings.Value.Appearance.EffectiveTheme;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSystem), nameof(IsLight), nameof(IsDark))]
    public partial Theme Theme { get; private set; }

    public bool IsSystem
    {
        get => Theme == Theme.System;
        set => Use(Theme.System, value);
    }

    public bool IsLight
    {
        get => Theme == Theme.Light;
        set => Use(Theme.Light, value);
    }

    public bool IsDark
    {
        get => Theme == Theme.Dark;
        set => Use(Theme.Dark, value);
    }

    /// <summary>Das Abwählen des bisherigen Eintrags im Menü ändert nichts; es zählt nur der neu gewählte.</summary>
    private void Use(Theme theme, bool chosen)
    {
        if (!chosen || theme == Theme)
        {
            return;
        }

        Theme = theme;
        _settings.Update(settings => settings with { Appearance = settings.Appearance.WithTheme(theme) });
    }
}
