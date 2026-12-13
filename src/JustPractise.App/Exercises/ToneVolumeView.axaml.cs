using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Exercises;

public sealed partial class ToneVolumeView : UserControl
{
    public static readonly StyledProperty<bool> ShowsKeyboardProperty =
        AvaloniaProperty.Register<ToneVolumeView, bool>(nameof(ShowsKeyboard));

    public ToneVolumeView() => InitializeComponent();

    /// <summary>Die Klaviertastatur ist zu sehen; nur dann gibt es den Knopf für ihren Ton.</summary>
    public bool ShowsKeyboard
    {
        get => GetValue(ShowsKeyboardProperty);
        set => SetValue(ShowsKeyboardProperty, value);
    }
}
