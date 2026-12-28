using Avalonia.Controls;

namespace JustPractise.App.Practice;

public sealed partial class AnswerPadsView : UserControl
{
    public AnswerPadsView()
    {
        InitializeComponent();
        DraftButtons.Attach(Staff);
    }
}
