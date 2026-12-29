using AIJargonBingo.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AIJargonBingo_App;

public sealed partial class FeedbackMascot : UserControl
{
    public FeedbackMascot() => InitializeComponent();

    public void Show(GameplayFeedback feedback)
    {
        AttentiveMouth.Visibility = feedback == GameplayFeedback.Attentive ? Visibility.Visible : Visibility.Collapsed;
        HappyMouth.Visibility = feedback == GameplayFeedback.Correct ? Visibility.Visible : Visibility.Collapsed;
        ConcernedMouth.Visibility = feedback == GameplayFeedback.Incorrect ? Visibility.Visible : Visibility.Collapsed;
        CelebrationMouth.Visibility = feedback == GameplayFeedback.Complete ? Visibility.Visible : Visibility.Collapsed;
    }
}
