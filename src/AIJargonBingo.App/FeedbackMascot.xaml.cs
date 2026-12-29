using AIJargonBingo.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace AIJargonBingo_App;

public sealed partial class FeedbackMascot : UserControl
{
    public FeedbackMascot() => InitializeComponent();

    public void Wave()
    {
        if (!new Windows.UI.ViewManagement.UISettings().AnimationsEnabled) return;
        WaveArm.Visibility = Visibility.Visible;
        var animation = new DoubleAnimation
        {
            From = -12,
            To = 12,
            Duration = new Duration(TimeSpan.FromMilliseconds(150)),
            AutoReverse = true,
            RepeatBehavior = new RepeatBehavior(2)
        };
        Storyboard.SetTarget(animation, ArmRotation);
        Storyboard.SetTargetProperty(animation, "Angle");
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Completed += (_, _) => WaveArm.Visibility = Visibility.Collapsed;
        storyboard.Begin();
    }

    public void Show(GameplayFeedback feedback)
    {
        AttentiveMouth.Visibility = feedback == GameplayFeedback.Attentive ? Visibility.Visible : Visibility.Collapsed;
        HappyMouth.Visibility = feedback == GameplayFeedback.Correct ? Visibility.Visible : Visibility.Collapsed;
        ConcernedMouth.Visibility = feedback == GameplayFeedback.Incorrect ? Visibility.Visible : Visibility.Collapsed;
        CelebrationMouth.Visibility = feedback == GameplayFeedback.Complete ? Visibility.Visible : Visibility.Collapsed;
    }
}
