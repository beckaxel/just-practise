using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>Ein Akkordsymbol wie in Noten üblich: Grundton und „m“ in voller Größe, alles Weitere klein und hochgestellt.</summary>
public sealed class ChordSymbol : UserControl
{
    public static readonly StyledProperty<string?> RootProperty = AvaloniaProperty.Register<ChordSymbol, string?>(nameof(Root));

    public static readonly StyledProperty<ChordKind> ChordProperty = AvaloniaProperty.Register<ChordSymbol, ChordKind>(nameof(Chord));

    /// <summary>So groß ist das Hochgestellte im Verhältnis zum Grundton.</summary>
    private const double RaisedSize = 0.64;

    private readonly TextBlock _base = new();
    private readonly TextBlock _raised = new() { VerticalAlignment = VerticalAlignment.Top };

    public ChordSymbol()
    {
        Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { _base, _raised } };
        Show();
    }

    /// <summary>Der Name des Grundtons, z. B. „F♯“.</summary>
    public string? Root
    {
        get => GetValue(RootProperty);
        set => SetValue(RootProperty, value);
    }

    public ChordKind Chord
    {
        get => GetValue(ChordProperty);
        set => SetValue(ChordProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == RootProperty || change.Property == ChordProperty || change.Property == FontSizeProperty)
        {
            Show();
        }
    }

    private void Show()
    {
        _base.Text = Root + Chords.Quality(Chord);
        _raised.Text = Chords.Extension(Chord);
        _raised.FontSize = FontSize * RaisedSize;
    }
}
