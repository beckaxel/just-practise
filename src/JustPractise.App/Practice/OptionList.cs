using CommunityToolkit.Mvvm.ComponentModel;

namespace JustPractise.App.Practice;

/// <summary>Eine Wahl, von der immer genau eine Möglichkeit gilt; sie steht als Dropdown da.</summary>
public sealed partial class OptionList : ObservableObject
{
    private readonly Action<int> _changed;

    /// <param name="changed">Der Übende hat etwas anderes gewählt; <see cref="Load"/> meldet nichts.</param>
    public OptionList(IEnumerable<int> values, Action<int> changed)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(changed);
        _changed = changed;
        Options = [.. values.Select(value => new OptionChoice(value, Choose))];
        Value = Options[0].Value;
        Load(Value);
    }

    public IReadOnlyList<OptionChoice> Options { get; }

    [ObservableProperty]
    public partial int Value { get; private set; }

    /// <summary>Der Name der jetzigen Wahl.</summary>
    [ObservableProperty]
    public partial string CurrentText { get; private set; } = "";

    public void Choose(int value)
    {
        if (value != Value)
        {
            Load(value);
            _changed(value);
        }
    }

    /// <summary>Zeigt, was gespeichert ist, ohne es als Änderung zu melden.</summary>
    public void Load(int value)
    {
        Value = value;
        foreach (var option in Options)
        {
            option.IsSelected = option.Value == value;
        }

        ShowText();
    }

    /// <summary>Benennt die Möglichkeiten in der Sprache der Oberfläche.</summary>
    public void Describe(Func<int, string> title)
    {
        ArgumentNullException.ThrowIfNull(title);
        foreach (var option in Options)
        {
            option.Title = title(option.Value);
        }

        ShowText();
    }

    private void ShowText() => CurrentText = Options.FirstOrDefault(option => option.IsSelected)?.Title ?? "";
}
