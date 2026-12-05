using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Metadata;
using JustPractise.Core.Workspace;

namespace JustPractise.App.Workspace;

/// <summary>Wählt die Vorlage einer Kachel nach ihrem Werkzeug; in XAML mit dem Namen des Werkzeugs als Schlüssel.</summary>
public sealed class ToolTemplates : IDataTemplate
{
    [Content]
    public Dictionary<ToolKind, IDataTemplate> Templates { get; } = [];

    public Control? Build(object? param) =>
        param is ToolTileViewModel tile && Templates.TryGetValue(tile.Kind, out var template) ? template.Build(param) : null;

    public bool Match(object? data) => data is ToolTileViewModel;
}
