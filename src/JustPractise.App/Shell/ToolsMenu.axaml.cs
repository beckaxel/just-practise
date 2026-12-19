using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using JustPractise.Core.Tools;

namespace JustPractise.App.Shell;

/// <summary>
/// Schalter für die Werkzeuge; die Zeilen stehen in der Reihenfolge des Werkzeugbereichs. Wer eine Zeile an ihrem
/// Griff zieht, setzt das Werkzeug an die Stelle unter dem Finger, die Karten rücken sofort mit.
/// </summary>
public sealed partial class ToolsMenu : UserControl
{
    private readonly Dictionary<ToolKind, Control> _rows;
    private ToolArea? _area;
    private ToolKind? _dragged;

    public ToolsMenu()
    {
        InitializeComponent();
        _rows = new()
        {
            [ToolKind.RootGenerator] = RootGeneratorRow,
            [ToolKind.Tuner] = TunerRow,
            [ToolKind.Metronome] = MetronomeRow,
            [ToolKind.Timer] = TimerRow,
        };
        DataContextChanged += (_, _) =>
        {
            if (_area is not null)
            {
                _area.PropertyChanged -= OnAreaChanged;
            }

            _area = DataContext as ToolArea;
            if (_area is not null)
            {
                _area.PropertyChanged += OnAreaChanged;
                Arrange(Rows.Children, _rows, _area.Arrangement.Order);
            }
        };
        Rows.AddHandler(PointerPressedEvent, OnPressed);
        Rows.AddHandler(PointerMovedEvent, OnMoved);
        Rows.AddHandler(PointerReleasedEvent, OnReleased);
        Rows.AddHandler(PointerCaptureLostEvent, (_, _) => EndDrag());
    }

    /// <summary>Bringt die Elemente in <paramref name="children"/> in die Reihenfolge der Werkzeuge.</summary>
    public static void Arrange(Avalonia.Controls.Controls children, IReadOnlyDictionary<ToolKind, Control> controls, IReadOnlyList<ToolKind> order)
    {
        ArgumentNullException.ThrowIfNull(children);
        ArgumentNullException.ThrowIfNull(controls);
        ArgumentNullException.ThrowIfNull(order);
        for (var i = 0; i < order.Count; i++)
        {
            if (controls.TryGetValue(order[i], out var control) && children.IndexOf(control) is var at and >= 0 && at != i)
            {
                children.Move(at, i);
            }
        }
    }

    private void OnAreaChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ToolArea.Arrangement) && _area is not null)
        {
            Arrange(Rows.Children, _rows, _area.Arrangement.Order);
        }
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        var handle = (e.Source as Visual)?.GetSelfAndVisualAncestors().OfType<Border>()
            .FirstOrDefault(border => border.Classes.Contains("handle"));
        _dragged = handle is null
            ? null
            : _rows.Where(row => row.Value.IsVisualAncestorOf(handle)).Select(row => (ToolKind?)row.Key).FirstOrDefault();
        if (_dragged is null)
        {
            return;
        }

        _rows[_dragged.Value].Classes.Add("dragged");
        e.Pointer.Capture(Rows);
        e.Handled = true;
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_dragged is not { } tool || _area is null)
        {
            return;
        }

        var y = e.GetPosition(Rows).Y;
        var row = Rows.Children.Count == 0 ? 1 : Rows.Bounds.Height / Rows.Children.Count;
        _area.Move(tool, (int)Math.Floor(y / row));
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_dragged is not null)
        {
            e.Pointer.Capture(null);
            EndDrag();
        }
    }

    private void EndDrag()
    {
        if (_dragged is { } tool)
        {
            _rows[tool].Classes.Remove("dragged");
            _dragged = null;
        }
    }
}
