using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Exercises;

/// <summary>
/// Eine Note auf einem runden Knopf unter dem Notensystem, mit ♭, ohne Vorzeichen oder mit ♯. Ein Tipp wählt sie wie ein Knopf; ziehen lässt sie
/// sich mit Finger, Maus und Stift in das Notensystem <see cref="Staff"/>, wo sie beim Loslassen stehen bleibt. Außerhalb
/// losgelassen, geschieht nichts.
/// </summary>
public sealed class NoteTile : Button
{
    /// <summary>−1 = ♭, 0 = keines, +1 = ♯.</summary>
    public static readonly StyledProperty<int> AccidentalProperty = AvaloniaProperty.Register<NoteTile, int>(nameof(Accidental));

    public static readonly StyledProperty<StaffInput?> StaffProperty = AvaloniaProperty.Register<NoteTile, StaffInput?>(nameof(Staff));

    /// <summary>So viele Zwischenräume hoch ist der Knopf: So passen Note und Vorzeichen mit etwas Rand in den Kreis, auch die Ecke oben am ♭.</summary>
    private const double SpacesHigh = 5.6;

    private bool _isDragging;

    public NoteTile()
    {
        Padding = default;
        HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center;
        VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center;
        Content = new Face(this);

        // Beim Anfassen bekommt sie den Fokus; scrollte die Übung dann zu ihr, verrutschte das Notensystem unter dem Finger.
        AddHandler(RequestBringIntoViewEvent, (_, e) => e.Handled = true);
    }

    public int Accidental
    {
        get => GetValue(AccidentalProperty);
        set => SetValue(AccidentalProperty, value);
    }

    public StaffInput? Staff
    {
        get => GetValue(StaffProperty);
        set => SetValue(StaffProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(Button);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            e.PreventGestureRecognition(); // sonst scrollte der Finger die Übung, statt die Note zu ziehen
            _isDragging = true;
            Command?.Execute(CommandParameter); // schon beim Ziehen leuchtet die gezogene, nicht die vorher gewählte
            Staff?.BeginDrag(Accidental);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_isDragging && Staff is { } staff)
        {
            staff.Drag(e.GetPosition(staff).Y);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_isDragging)
        {
            _isDragging = false;
            Staff?.Drop();
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_isDragging)
        {
            _isDragging = false;
            Staff?.CancelDrag();
        }
    }

    /// <summary>Die Note, mittig auf dem Knopf und in seiner Schriftfarbe.</summary>
    private sealed class Face : Control
    {
        private readonly NoteTile _tile;

        public Face(NoteTile tile)
        {
            _tile = tile;
            tile.PropertyChanged += (_, e) =>
            {
                if (e.Property == AccidentalProperty)
                {
                    InvalidateVisual();
                }
                else if (e.Property == HeightProperty)
                {
                    InvalidateMeasure();
                }
            };
        }

        private double Space => _tile.Height / SpacesHigh;

        /// <summary>Der Knopf ist rund: Note und Vorzeichen brauchen nur die Mitte.</summary>
        protected override Size MeasureOverride(Size availableSize) => new(3.4 * Space, 3 * Space);

        public override void Render(DrawingContext context)
        {
            var accidental = _tile.Accidental;
            var paint = new StaffPainter(context, Avalonia.Controls.Documents.TextElement.GetForeground(this) ?? Brushes.Black, Space, Bounds.Height / 2);
            var space = accidental == 0 ? 0 : 1.35; // Vorzeichen und Abstand zur Note
            var left = ((Bounds.Width / Space) - WholeWidth - space) / 2;
            if (accidental != 0)
            {
                paint.Glyph(AccidentalGlyph(accidental), left, MiddleStep);
            }

            paint.Glyph(NoteheadWhole, left + space, MiddleStep);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == Avalonia.Controls.Documents.TextElement.ForegroundProperty)
            {
                InvalidateVisual();
            }
        }
    }
}
