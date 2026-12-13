using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Exercises;

public sealed partial class ToneSettingsView : UserControl
{
    public static readonly StyledProperty<ICommand?> TryCommandProperty =
        AvaloniaProperty.Register<ToneSettingsView, ICommand?>(nameof(TryCommand));

    public ToneSettingsView() => InitializeComponent();

    /// <summary>Was der Knopf „Probe“ tut: einen Ton der Aufgabe spielen, damit man hört, ob das Gerät klingt.</summary>
    public ICommand? TryCommand
    {
        get => GetValue(TryCommandProperty);
        set => SetValue(TryCommandProperty, value);
    }
}
