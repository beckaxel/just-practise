using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace JustPractise.App.Workspace;

public sealed partial class ToolTileView : UserControl
{
    /// <summary>Ab diesem Verhältnis von Breite zu Höhe der Anzeige gilt die Kachel als breit.</summary>
    public const double WideAspect = 2.2;

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<ToolTileView, string?>(nameof(Title));

    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<ToolTileView, Geometry?>(nameof(Icon));

    /// <summary>Die Anzeige des Werkzeugs, z. B. Tempo, Schlaganzeige und Start/Stopp.</summary>
    public static readonly StyledProperty<object?> DisplayProperty =
        AvaloniaProperty.Register<ToolTileView, object?>(nameof(Display));

    /// <summary>Die Einstellungen des Werkzeugs; das Zahnrad blendet sie statt der Anzeige ein.</summary>
    public static readonly StyledProperty<object?> SettingsProperty =
        AvaloniaProperty.Register<ToolTileView, object?>(nameof(Settings));

    public static readonly StyledProperty<string?> SettingsTipProperty =
        AvaloniaProperty.Register<ToolTileView, string?>(nameof(SettingsTip));

    public ToolTileView()
    {
        InitializeComponent();

        // Die Anzeige ist so hoch wie der sichtbare Teil der Kachel, aber nie niedriger als ihre Mindesthöhe; dann
        // scrollt sie.
        DisplayScroller.PropertyChanged += (_, e) =>
        {
            if (e.Property == ScrollViewer.ViewportProperty)
            {
                var viewport = DisplayScroller.Viewport;
                // Erst die Form, denn sie kann die Mindesthöhe ändern (der Player braucht breit weniger Höhe).
                Classes.Set("wide", viewport.Height > 0 && viewport.Width >= WideAspect * viewport.Height);
                DisplayHost.Height = Math.Max(viewport.Height, (Display as Control)?.MinHeight ?? 0);
            }
        };
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public Geometry? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public object? Display
    {
        get => GetValue(DisplayProperty);
        set => SetValue(DisplayProperty, value);
    }

    public object? Settings
    {
        get => GetValue(SettingsProperty);
        set => SetValue(SettingsProperty, value);
    }

    public string? SettingsTip
    {
        get => GetValue(SettingsTipProperty);
        set => SetValue(SettingsTipProperty, value);
    }
}
