using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace JustPractise.App.Practice;

public sealed partial class AnswerPadsView : UserControl
{
    private DraftButtonsView? _draftButtons;

    public AnswerPadsView() => InitializeComponent();

    /// <summary>Die Knöpfe an einer mit dem Finger gesetzten Note liegen im Rahmen der Übung, damit die Karte sie nicht abschneidet.</summary>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _draftButtons = this.FindAncestorOfType<PracticeView>()?.DraftButtons;
        _draftButtons?.Attach(Staff);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _draftButtons?.Detach(Staff);
        _draftButtons = null;
    }
}
