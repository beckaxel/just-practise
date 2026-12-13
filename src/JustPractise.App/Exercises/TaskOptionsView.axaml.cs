using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Exercises;

/// <summary>Die Einstellungen einer Übung mit gestellten Aufgaben, siehe <see cref="TaskOptions"/>.</summary>
public sealed partial class TaskOptionsView : UserControl
{
    /// <summary>Die Überschrift über dem, was gefragt wird, z. B. „Intervalle“.</summary>
    public static readonly StyledProperty<string?> KindsTitleProperty =
        AvaloniaProperty.Register<TaskOptionsView, string?>(nameof(KindsTitle));

    /// <summary>In so vielen Spalten steht, was gefragt wird.</summary>
    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<TaskOptionsView, int>(nameof(Columns), 5);

    /// <summary>Spielt einen Ton zur Probe.</summary>
    public static readonly StyledProperty<ICommand?> TryCommandProperty =
        AvaloniaProperty.Register<TaskOptionsView, ICommand?>(nameof(TryCommand));

    public TaskOptionsView() => InitializeComponent();

    public string? KindsTitle
    {
        get => GetValue(KindsTitleProperty);
        set => SetValue(KindsTitleProperty, value);
    }

    public int Columns
    {
        get => GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    public ICommand? TryCommand
    {
        get => GetValue(TryCommandProperty);
        set => SetValue(TryCommandProperty, value);
    }
}
