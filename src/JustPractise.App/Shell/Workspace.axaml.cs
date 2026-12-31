using Avalonia.Controls;
using JustPractise.App.Controls;

namespace JustPractise.App.Shell;

/// <summary>
/// Alles unter der Kopfzeile der neuen Oberfläche: links die Bibliothek, rechts Player oder Übung und die eingeblendeten
/// Werkzeuge als Karten. Die aufgeklappte Karte nimmt die ganze freie Höhe.
/// </summary>
public sealed partial class Workspace : UserControl
{
    /// <summary>So breit bleiben Trenner und rechter Bereich mindestens; schmaler passen Player und Übung nicht mehr.</summary>
    private const double MinMainWidth = 556;

    public Workspace()
    {
        InitializeComponent();
        Main.SizeChanged += (_, _) => ShareHeight();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is NewMainWindowViewModel { Strips: var strips } viewModel)
            {
                LibraryColumn.Attach(viewModel.Shell.LibraryPane, Body.ColumnDefinitions[0], Splitter, Body, MinMainWidth);
                foreach (var (strip, _) in Tools(strips))
                {
                    strip.PropertyChanged += (_, e) =>
                    {
                        if (e.PropertyName == nameof(ToolStrip.IsBelow))
                        {
                            Place(strips);
                        }

                        ShareHeight();
                    };
                }

                Place(strips);
                ShareHeight();
            }
        };
    }

    /// <summary>Die Werkzeuge mit ihren Karten in der Reihenfolge, in der sie am selben Platz stehen.</summary>
    private (ToolStrip Strip, Border Card)[] Tools(ToolStrips strips) =>
        [(strips.Tuner, TunerStrip), (strips.Circle, CircleStrip), (strips.Metronome, MetronomeStrip)];

    /// <summary>Stellt jedes Werkzeug über oder unter den Player.</summary>
    private void Place(ToolStrips strips)
    {
        var tools = Tools(strips);
        Cards.Children.Clear();
        Cards.Children.AddRange(tools.Where(tool => !tool.Strip.IsBelow).Select(tool => tool.Card));
        Cards.Children.Add(MainCard);
        Cards.Children.AddRange(tools.Where(tool => tool.Strip.IsBelow).Select(tool => tool.Card));
    }

    /// <summary>Die freie Höhe gehört dem aufgeklappten Werkzeug, sonst dem Player oder der Übung.</summary>
    private void ShareHeight()
    {
        if (DataContext is NewMainWindowViewModel { Strips: var strips })
        {
            Cards.Filler = Tools(strips).FirstOrDefault(tool => tool.Strip is { IsVisible: true, IsExpanded: true }).Card ?? (Control)MainCard;
            Cards.ViewportHeight = Main.Bounds.Height - Cards.Margin.Bottom;
        }
    }
}
