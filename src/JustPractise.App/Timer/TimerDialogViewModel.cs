using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace JustPractise.App.Timer;

/// <summary>Eine eigene Zeit für den Übetimer: Regler und Textfeld zeigen dieselben Minuten.</summary>
public sealed partial class TimerDialogViewModel : ObservableObject
{
    private bool _typing;

    public TimerDialogViewModel(int minutes)
    {
        Minutes = minutes;
        Text = Format(minutes);
    }

    [ObservableProperty]
    public partial int Minutes { get; set; }

    /// <summary>Der Inhalt des Textfelds; was keine erlaubte Zeit ist, lässt sich nicht starten.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    public partial string Text { get; set; }

    public bool CanStart => TryParse(Text, out _);

    partial void OnMinutesChanged(int value)
    {
        if (!_typing)
        {
            Text = Format(value);
        }
    }

    partial void OnTextChanged(string value)
    {
        if (TryParse(value, out var minutes))
        {
            _typing = true; // Der Regler folgt, ohne dem Tippenden den Text umzuschreiben.
            Minutes = minutes;
            _typing = false;
        }
    }

    private static string Format(int minutes) => minutes.ToString(CultureInfo.InvariantCulture);

    private static bool TryParse(string? text, out int minutes) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out minutes)
        && minutes is >= TimerViewModel.MinMinutes and <= TimerViewModel.MaxMinutes;
}
