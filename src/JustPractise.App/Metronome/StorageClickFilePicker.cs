using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using JustPractise.App.Localization;
using JustPractise.Core.Pieces;

namespace JustPractise.App.Metronome;

/// <summary>Öffnet den Dateidialog des Systems über dem aktiven Fenster, mit den Audioformaten des Players.</summary>
public sealed class StorageClickFilePicker(Translator translator) : IClickFilePicker
{
    public async Task<string?> PickAsync()
    {
        // Über dem Fenster, aus dem die Frage kommt, z. B. den Einstellungen.
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop
            || (desktop.Windows.FirstOrDefault(candidate => candidate.IsActive) ?? desktop.MainWindow) is not { } window)
        {
            return null;
        }

        var audio = new FilePickerFileType(translator.Get("metronome.audioFiles"))
        {
            Patterns = [.. AudioFiles.SupportedExtensions.Select(extension => "*" + extension)],
        };
        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = translator.Get("metronome.chooseSoundFile"),
            AllowMultiple = false,
            FileTypeFilter = [audio],
        });

        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }
}
