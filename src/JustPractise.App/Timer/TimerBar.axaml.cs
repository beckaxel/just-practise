using System.ComponentModel;
using Avalonia.Controls;

namespace JustPractise.App.Timer;

/// <summary>
/// Der Balken des Übetimers: leert sich wie eine Sanduhr, darin die verbleibende Zeit, in der Farbe des Zustands.
/// Höhe und Schriftgröße gibt vor, wer ihn einsetzt.
/// </summary>
public sealed partial class TimerBar : UserControl
{
    private TimerViewModel? _viewModel;

    public TimerBar()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (_viewModel is not null)
            {
                _viewModel.PropertyChanged -= OnViewModelChanged;
            }

            _viewModel = DataContext as TimerViewModel;
            if (_viewModel is not null)
            {
                _viewModel.PropertyChanged += OnViewModelChanged;
            }

            UpdateFill();
        };
        Track.SizeChanged += (_, _) => UpdateFill();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TimerViewModel.Fraction))
        {
            UpdateFill();
        }
    }

    /// <summary>Der gefüllte Teil zeigt, wie viel noch übrig ist.</summary>
    private void UpdateFill() => Fill.Width = Track.Bounds.Width * Math.Clamp(_viewModel?.Fraction ?? 1, 0, 1);
}
