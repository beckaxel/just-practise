using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Shell;

/// <summary>Eine Einstellung im Einstellungsfenster, samt der Wörter, unter denen die Suche sie findet.</summary>
public sealed class SettingItem : Decorator
{
    public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<SettingItem, string?>(nameof(Title));

    public static readonly StyledProperty<string?> KeywordsProperty = AvaloniaProperty.Register<SettingItem, string?>(nameof(Keywords));

    public static readonly StyledProperty<bool> IsAvailableProperty = AvaloniaProperty.Register<SettingItem, bool>(nameof(IsAvailable), true);

    /// <summary>Die Einstellung gibt es hier; sonst bleibt sie verborgen, auch für die Suche.</summary>
    public bool IsAvailable
    {
        get => GetValue(IsAvailableProperty);
        set => SetValue(IsAvailableProperty, value);
    }

    /// <summary>Wie die Einstellung heißt.</summary>
    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Weitere Suchwörter, die nicht auf dem Bildschirm stehen.</summary>
    public string? Keywords
    {
        get => GetValue(KeywordsProperty);
        set => SetValue(KeywordsProperty, value);
    }
}

/// <summary>Eine Gruppe von <see cref="SettingItem"/> im Einstellungsfenster; links führt ein Eintrag zu ihr.</summary>
public sealed class SettingsSection : StackPanel
{
    public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<SettingsSection, string?>(nameof(Title));

    public static readonly StyledProperty<Avalonia.Media.Geometry?> IconProperty =
        AvaloniaProperty.Register<SettingsSection, Avalonia.Media.Geometry?>(nameof(Icon));

    public static readonly StyledProperty<bool> IsAvailableProperty = AvaloniaProperty.Register<SettingsSection, bool>(nameof(IsAvailable), true);

    public static readonly StyledProperty<bool> IsCurrentProperty = AvaloniaProperty.Register<SettingsSection, bool>(nameof(IsCurrent));

    public SettingsGroup Group { get; set; }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public Avalonia.Media.Geometry? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Die Gruppe gibt es hier; sonst bleibt sie verborgen, auch für die Suche.</summary>
    public bool IsAvailable
    {
        get => GetValue(IsAvailableProperty);
        set => SetValue(IsAvailableProperty, value);
    }

    /// <summary>Diese Gruppe steht gerade oben im Fenster.</summary>
    public bool IsCurrent
    {
        get => GetValue(IsCurrentProperty);
        set => SetValue(IsCurrentProperty, value);
    }

    /// <summary>Zeigt nur, was zur Suche passt; trifft sie den Namen der Gruppe, alles darin.</summary>
    public void Filter(string? query)
    {
        var any = false;
        foreach (var item in Children.OfType<SettingItem>())
        {
            item.IsVisible = item.IsAvailable && SettingsSearch.Matches(query, Title, item.Title, item.Keywords);
            any |= item.IsVisible;
        }

        IsVisible = any && IsAvailable;
    }
}

/// <summary>Ein Eintrag der Navigation links.</summary>
public sealed record SettingsLink(SettingsSection Section);
