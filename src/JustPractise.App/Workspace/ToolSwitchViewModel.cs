using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.Core.Workspace;

namespace JustPractise.App.Workspace;

/// <summary>Ein Werkzeug im Tab „Werkzeuge“ mit seinem Schalter; beim Player ist er immer an und gesperrt.</summary>
public sealed class ToolSwitchViewModel : ObservableObject
{
    private readonly Action<ToolKind, bool> _switch;
    private bool _isOn;

    public ToolSwitchViewModel(ToolKind kind, bool isOn, Action<ToolKind, bool> @switch)
    {
        Kind = kind;
        _isOn = isOn;
        _switch = @switch;
    }

    public ToolKind Kind { get; }

    public bool CanSwitch => Kind != ToolKind.Player;

    /// <summary>Das Werkzeug steht im Arbeitsbereich; Umschalten nimmt es auf oder heraus.</summary>
    public bool IsOn
    {
        get => _isOn;
        set
        {
            if (value != _isOn && CanSwitch)
            {
                _switch(Kind, value);
            }
        }
    }

    /// <summary>Der Arbeitsbereich meldet, ob das Werkzeug drin steht.</summary>
    internal void Update(bool isOn) => SetProperty(ref _isOn, isOn, nameof(IsOn));
}
