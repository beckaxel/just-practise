using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using JustPractise.App.Exercises;
using JustPractise.Core.Exercises;
using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Keys;

/// <summary>Eine Note eines Stufenakkords.</summary>
/// <param name="Accidental">das Vorzeichen vor der Note (0 = Auflösungszeichen); <c>null</c>, wenn die Vorzeichnung es schon sagt</param>
public sealed record StaffChordNote(WrittenNote Note, int? Accidental);

/// <summary>Was <see cref="DegreeStaff"/> zeigt: auf jeder Stufe einen Akkord.</summary>
/// <param name="Fifths">die Vorzeichnung: positiv Kreuze, negativ Be</param>
public sealed record StaffDegrees(Clef Clef, int Fifths, IReadOnlyList<IReadOnlyList<StaffChordNote>> Chords)
{
    /// <summary>So viele Spalten wie eine Tonleiter mit sieben Stufen samt Oktave, damit jeder Akkord unter seinem Ton steht.</summary>
    public const int Columns = 8;

    /// <summary>Jeder Akkord steht für sich: Ein Vorzeichen gilt nicht für die nächsten weiter.</summary>
    public static StaffDegrees Create(IEnumerable<IReadOnlyList<WrittenNote>> chords, Clef clef, int fifths)
    {
        var signature = ScaleScore.SignatureLetters(fifths);
        return new StaffDegrees(clef, fifths, [.. chords.Select(chord => (IReadOnlyList<StaffChordNote>)[.. chord.Select(Note)])]);

        StaffChordNote Note(WrittenNote note) => new(note, note.Alter == (signature.Contains(note.Letter) ? Math.Sign(fifths) : 0) ? null : note.Alter);
    }
}

/// <summary>Die Stufenakkorde in einem Notensystem, jeder genau unter seinem Ton in der <see cref="ScaleStaff"/> darüber.</summary>
public sealed class DegreeStaff : Control
{
    public static readonly StyledProperty<StaffDegrees?> DegreesProperty = AvaloniaProperty.Register<DegreeStaff, StaffDegrees?>(nameof(Degrees));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<DegreeStaff>();

    /// <summary>Platz über und unter der Mittellinie in Zwischenräumen; mehr nur, wenn eine Note es braucht.</summary>
    private const double Reach = 3.7;

    static DegreeStaff()
    {
        AffectsRender<DegreeStaff>(DegreesProperty, ForegroundProperty);
        AffectsMeasure<DegreeStaff>(DegreesProperty);
    }

    public StaffDegrees? Degrees
    {
        get => GetValue(DegreesProperty);
        set => SetValue(DegreesProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Degrees is not { } degrees)
        {
            return default;
        }

        var width = double.IsInfinity(availableSize.Width) ? 600 : availableSize.Width;
        var (above, below) = Extent(degrees);
        return new Size(width, (above + below) * StaffColumns.Create(degrees.Fifths, StaffDegrees.Columns, width).Space);
    }

    public override void Render(DrawingContext context)
    {
        if (Degrees is not { } degrees || Bounds.Width <= 0)
        {
            return;
        }

        var brush = Foreground ?? Brushes.Black;
        var columns = StaffColumns.Create(degrees.Fifths, StaffDegrees.Columns, Bounds.Width);
        var paint = new StaffPainter(context, brush, columns.Space, Extent(degrees).Above * columns.Space);
        paint.Header(degrees.Clef, degrees.Fifths, Bounds.Width);
        var shift = Shift(degrees.Clef);
        for (var i = 0; i < degrees.Chords.Count; i++)
        {
            paint.Chord([.. degrees.Chords[i].Select(item => (item.Note.Step + shift, item.Accidental, brush))], columns.HeadX(i));
        }
    }

    /// <summary>Ein ♭ ragt weiter über seine Note hinaus als der Kopf.</summary>
    private static (double Above, double Below) Extent(StaffDegrees degrees)
    {
        var shift = Shift(degrees.Clef);
        var notes = degrees.Chords.SelectMany(chord => chord).ToList();
        return (
            notes.Select(item => (item.Accidental is null ? 0.8 : 1.8) - StepOffset(item.Note.Step + shift)).Append(Reach).Max(),
            notes.Select(item => 0.8 + StepOffset(item.Note.Step + shift)).Append(Reach).Max());
    }
}

/// <summary>
/// Stellt etwas zu jedem Stufenakkord (Stufe, Symbol, Knopf) mittig über oder unter seine Noten in der
/// <see cref="DegreeStaff"/>. Berührten sich zwei Nachbarn, werden alle gleich viel kleiner.
/// </summary>
public sealed class DegreePanel : Panel
{
    public static readonly StyledProperty<StaffDegrees?> DegreesProperty = AvaloniaProperty.Register<DegreePanel, StaffDegrees?>(nameof(Degrees));

    private const double Gap = 3;

    static DegreePanel() => AffectsMeasure<DegreePanel>(DegreesProperty);

    public StaffDegrees? Degrees
    {
        get => GetValue(DegreesProperty);
        set => SetValue(DegreesProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 600 : availableSize.Width;
        foreach (var child in Children)
        {
            child.Measure(Size.Infinity);
        }

        return new Size(width, Tallest * Scale(Columns(width)));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var columns = Columns(finalSize.Width);
        var scale = Scale(columns);
        for (var i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            var center = (columns.HeadX(i) + (WholeWidth / 2)) * columns.Space;
            child.RenderTransformOrigin = RelativePoint.TopLeft;
            child.RenderTransform = scale < 1 ? new ScaleTransform(scale, scale) : null;
            child.Arrange(new Rect(center - (child.DesiredSize.Width * scale / 2), 0, child.DesiredSize.Width, Tallest));
        }

        return finalSize;
    }

    private double Tallest => Children.Select(child => child.DesiredSize.Height).DefaultIfEmpty().Max();

    private double Scale(StaffColumns columns)
    {
        // Zwei Nachbarn teilen sich den Platz: Neben einem schmalen darf ein breiter über seine Spalte hinausragen.
        var widths = Children.Select(child => child.DesiredSize.Width).ToList();
        var widest = widths.Zip(widths.Skip(1), (left, right) => (left + right) / 2).DefaultIfEmpty().Max();
        return widest <= 0 ? 1 : Math.Clamp(((columns.Slot * columns.Space) - Gap) / widest, 0.1, 1);
    }

    private StaffColumns Columns(double width) => StaffColumns.Create(Degrees?.Fifths ?? 0, StaffDegrees.Columns, width);
}
