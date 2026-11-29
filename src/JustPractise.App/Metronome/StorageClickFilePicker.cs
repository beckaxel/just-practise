using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using JustPractise.App.Localization;
using JustPractise.Core.Pieces;

namespace JustPractise.App.Metronome;

/// <summary>Öffnet den Dateidialog des Systems über das Hauptfenster, mit den Audioformaten des Players.</summary>
public sealed class StorageClickFilePicker(Translator translator) : IClickFilePicker
{
    public async Task<string?> PickAsync()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: TopLevel window })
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
