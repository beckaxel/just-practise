using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using JustPractise.App.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Knöpfe für eine mit dem Finger gesetzte Note, immer direkt an ihr: „höher“ darüber, „tiefer“ darunter und
/// darunter der Haken, der sie abgibt. Sie liegen über der ganzen Übung und dürfen deshalb auch über den Rand der Karte
/// ragen: So reicht der Platz in jeder Höhe, und sie müssen nie neben die Note ausweichen.
/// </summary>
public sealed partial class DraftButtonsView : UserControl
{
    public const double ButtonWidth = 64;
    public const double ButtonHeight = 44;

    /// <summary>Abstand zum Notenkopf und zwischen den Knöpfen.</summary>
    private const double Gap = 6;

    private StaffInput? _staff;

    public DraftButtonsView() => InitializeComponent();

    /// <summary>Das Notensystem, das jetzt zu sehen ist.</summary>
    public void Attach(StaffInput staff)
    {
        ArgumentNullException.ThrowIfNull(staff);
        Detach(_staff);
        _staff = staff;
        staff.PropertyChanged += OnStaffChanged;
        staff.LayoutUpdated += OnLayoutUpdated; // auch beim Scrollen und beim Wechsel der Eingabe
        Place();
    }

    public void Detach(StaffInput? staff)
    {
        if (staff is null || staff != _staff)
        {
            return;
        }

        staff.PropertyChanged -= OnStaffChanged;
        staff.LayoutUpdated -= OnLayoutUpdated;
        _staff = null;
        Place();
    }

    private void OnStaffChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == StaffInput.DraftProperty || e.Property == StaffInput.NotesProperty
            || e.Property == StaffInput.ClefProperty || e.Property == DataContextProperty)
        {
            Place();
        }
    }

    private void OnLayoutUpdated(object? sender, EventArgs e) => Place();

    private void Place()
    {
        DataContext = (_staff?.DataContext as AnswerPads)?.Staff;
        if (_staff is not { IsEffectivelyVisible: true, DraftHead: { } head } || _staff.TranslatePoint(default, this) is not { } corner)
        {
            Buttons.IsVisible = false;
            return;
        }

        Buttons.IsVisible = true;
        head = head.Translate(corner);
        var x = head.Center.X - (ButtonWidth / 2);
        var down = head.Bottom + Gap;
        Move(Up, x, head.Top - Gap - ButtonHeight);
        Move(Down, x, down);
        Move(Confirm, x, down + ButtonHeight + Gap);
    }

    private static void Move(Control button, double x, double y)
    {
        Canvas.SetLeft(button, x);
        Canvas.SetTop(button, y);
    }
}
