using Avalonia.Controls;
using Avalonia.Threading;

namespace JustPractise.App.Practice;

public sealed partial class AnswerPadsView : UserControl
{
    public AnswerPadsView()
    {
        InitializeComponent();

        // In einem niedrigen Fenster lägen die Knöpfe zum Entwurf sonst unter dem Rand; erst nach dem Layout ist Platz für sie.
        DraftButtons.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && DraftButtons.IsVisible)
            {
                Dispatcher.UIThread.Post(() => DraftButtons.BringIntoView(), DispatcherPriority.Background);
            }
        };
    }
}
