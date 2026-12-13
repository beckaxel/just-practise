using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Localization;

namespace JustPractise.App.Shell;

/// <summary>
/// Die Hilfe auf der Website: Bedienungsanleitung und Tastenkürzel zum Drucken, auf Deutsch, wenn die Oberfläche
/// deutsch ist, sonst auf Englisch. Geöffnet wird sie im Browser; die App selbst geht dafür nicht ins Netz.
/// </summary>
public sealed class HelpLinks : ObservableObject
{
    private const string Root = "https://beckaxel.github.io/just-practise/";

    private readonly Translator _translator;

    public HelpLinks(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        _translator = translator;
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                OnPropertyChanged(string.Empty);
            }
        };
    }

    public Uri Website => Page("");

    public Uri Guide => Page("guide.html");

    public Uri Shortcuts => Page("shortcuts.html");

    private Uri Page(string name) => new(Root + (_translator.Language == "de" ? "de/" : "") + name);
}
