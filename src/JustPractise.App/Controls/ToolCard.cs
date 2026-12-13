using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace JustPractise.App.Controls;

/// <summary>
/// Eine Werkzeugkarte im Werkzeugbereich: oben klein Symbol und Name, rechts das Zahnrad für die Einstellungen,
/// darunter groß das Werkzeug. Das Aussehen steht in <c>Styles/Tools.axaml</c>.
/// </summary>
public sealed class ToolCard : ContentControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<ToolCard, string?>(nameof(Title));

    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<ToolCard, Geometry?>(nameof(Icon));

    /// <summary>Klappt die Einstellungen des Werkzeugs auf.</summary>
    public static readonly StyledProperty<ICommand?> OpenCommandProperty =
        AvaloniaProperty.Register<ToolCard, ICommand?>(nameof(OpenCommand));

    public static readonly StyledProperty<string?> OpenTipProperty =
        AvaloniaProperty.Register<ToolCard, string?>(nameof(OpenTip));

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

    public ICommand? OpenCommand
    {
        get => GetValue(OpenCommandProperty);
        set => SetValue(OpenCommandProperty, value);
    }

    public string? OpenTip
    {
        get => GetValue(OpenTipProperty);
        set => SetValue(OpenTipProperty, value);
    }
}
