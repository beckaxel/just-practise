using Avalonia.Input;

namespace JustPractise.App.Shortcuts;

/// <summary>Was ein Tastenkürzel auslöst.</summary>
public enum ShortcutAction
{
    PlayPause,
    ToStart,
    SeekBack,
    SeekForward,
    AddMarker,
    DeleteMarker,
    PreviousSection,
    NextSection,
    ToggleLoop,
    TempoDown,
    TempoUp,
    VolumeUp,
    VolumeDown,
    MetronomeStartStop,
    MetronomeFaster,
    MetronomeSlower,
    MetronomeMuchFaster,
    MetronomeMuchSlower,
    MetronomeTap,
    OpenSettings,
    ToggleFullScreen,
    TimerStartPause,
    TimerReset,
    TimerLonger,
    TimerShorter,
    TunerToggle,
    TimerSettings,
    MetronomeSettings,
    TunerSettings,
    ShowPlayer,
    ShowTimer,
    ShowMetronome,
    ShowTuner,
}

/// <summary>
/// Die feste Standardbelegung der ersten Version (siehe funktionen.md, Abschnitt „Standardbelegung“).
/// </summary>
/// <remarks>
/// Benannte Tasten (Leertaste, Pfeile, Pos1, Einfg, Entf, Bild, L, M, Enter) gelten über die Taste. <c>[</c> und <c>]</c> gelten über das
/// erzeugte Zeichen, weil sie je nach Tastaturbelegung auf anderen Tasten liegen (deutsch mit AltGr). <c>+</c> und
/// <c>−</c> gelten über die Taste, damit Umschalt dazu die großen Schritte gibt (auf der deutschen Tastatur ergäbe
/// Umschalt++ sonst <c>*</c>); der Ziffernblock zählt mit.
/// </remarks>
public static class Shortcut
{
    public static ShortcutAction? Match(Key key, KeyModifiers modifiers, string? symbol)
    {
        switch (symbol)
        {
            case "[":
                return ShortcutAction.TempoDown;
            case "]":
                return ShortcutAction.TempoUp;
        }

        var shift = modifiers == KeyModifiers.Shift;
        if (modifiers == KeyModifiers.Control)
        {
            // Strg+2 bis Strg+4: Einstellungen von Übetimer, Metronom und Stimmgerät (Strg+1 wäre der Player, der keine hat)
            return key switch
            {
                Key.OemComma => ShortcutAction.OpenSettings,
                Key.D2 or Key.NumPad2 => ShortcutAction.TimerSettings,
                Key.D3 or Key.NumPad3 => ShortcutAction.MetronomeSettings,
                Key.D4 or Key.NumPad4 => ShortcutAction.TunerSettings,
                _ => null,
            };
        }

        if (modifiers == KeyModifiers.None && key == Key.F11)
        {
            return ShortcutAction.ToggleFullScreen;
        }

        if (modifiers is not (KeyModifiers.None or KeyModifiers.Shift))
        {
            return null;
        }

        return key switch
        {
            Key.OemPlus or Key.Add => shift ? ShortcutAction.MetronomeMuchFaster : ShortcutAction.MetronomeFaster,
            Key.OemMinus or Key.Subtract => shift ? ShortcutAction.MetronomeMuchSlower : ShortcutAction.MetronomeSlower,
            Key.T when shift => ShortcutAction.TimerReset,
            Key.Up when shift => ShortcutAction.TimerLonger,
            Key.Down when shift => ShortcutAction.TimerShorter,
            _ when shift => null,
            Key.Space => ShortcutAction.PlayPause,
            Key.Home => ShortcutAction.ToStart,
            Key.Left => ShortcutAction.SeekBack,
            Key.Right => ShortcutAction.SeekForward,
            Key.Insert => ShortcutAction.AddMarker,
            Key.Delete => ShortcutAction.DeleteMarker,
            Key.PageUp => ShortcutAction.PreviousSection,
            Key.PageDown => ShortcutAction.NextSection,
            Key.Up => ShortcutAction.VolumeUp,
            Key.Down => ShortcutAction.VolumeDown,
            Key.L => ShortcutAction.ToggleLoop,
            Key.M => ShortcutAction.MetronomeStartStop,
            Key.Enter => ShortcutAction.MetronomeTap,
            Key.T => ShortcutAction.TimerStartPause,
            Key.S => ShortcutAction.TunerToggle,
            Key.D1 or Key.NumPad1 => ShortcutAction.ShowPlayer,
            Key.D2 or Key.NumPad2 => ShortcutAction.ShowTimer,
            Key.D3 or Key.NumPad3 => ShortcutAction.ShowMetronome,
            Key.D4 or Key.NumPad4 => ShortcutAction.ShowTuner,
            _ => null,
        };
    }

    /// <summary>In einem Textfeld wirken nur Kürzel mit Strg; die anderen Tasten gehen in das Feld.</summary>
    public static bool WorksInTextInput(KeyModifiers modifiers) => modifiers.HasFlag(KeyModifiers.Control);
}
