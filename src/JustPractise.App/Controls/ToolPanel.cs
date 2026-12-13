using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>
/// Die aufgeklappten Einstellungen eines Werkzeugs: oben der Name und rechts ein Chevron zum Einklappen, darunter der
/// Inhalt. Das Aussehen steht in <c>Styles/Tools.axaml</c>.
/// </summary>
public sealed class ToolPanel : ContentControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<ToolPanel, string?>(nameof(Title));

    public static readonly StyledProperty<ICommand?> CloseCommandProperty =
        AvaloniaProperty.Register<ToolPanel, ICommand?>(nameof(CloseCommand));

    public static readonly StyledProperty<string?> CloseTipProperty =
        AvaloniaProperty.Register<ToolPanel, string?>(nameof(CloseTip));

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public ICommand? CloseCommand
    {
        get => GetValue(CloseCommandProperty);
        set => SetValue(CloseCommandProperty, value);
    }

    public string? CloseTip
    {
        get => GetValue(CloseTipProperty);
        set => SetValue(CloseTipProperty, value);
    }
}
