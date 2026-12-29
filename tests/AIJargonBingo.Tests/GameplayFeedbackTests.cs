using AIJargonBingo.Core;

namespace AIJargonBingo.Tests;

public sealed class GameplayFeedbackTests
{
    [Fact]
    public void ExpressionsFollowGameTransitions()
    {
        var engine = new GameEngine(TestContent.LoadCatalog());
        engine.Start(1, GameMode.Classic, 1);
        Assert.Equal(GameplayFeedback.Attentive, GameplayFeedbackMapping.ForRound(engine.ActiveRound));

        var wrong = engine.Select("q04");
        Assert.Equal(GameplayFeedback.Incorrect, GameplayFeedbackMapping.ForSelection(wrong));
        Assert.Equal(GameplayFeedback.Incorrect, GameplayFeedbackMapping.ForRound(engine.ActiveRound));
        Assert.Equal(SelectionOutcome.Ignored, engine.Select("q05"));
        Assert.Null(GameplayFeedbackMapping.ForSelection(SelectionOutcome.Ignored));
        Assert.True(engine.Next());
        Assert.Equal(GameplayFeedback.Attentive, GameplayFeedbackMapping.ForRound(engine.ActiveRound));

        foreach (var id in new[] { "q01", "q02", "q03" })
        {
            Assert.Equal(GameplayFeedback.Correct, GameplayFeedbackMapping.ForSelection(engine.Select(id)));
            Assert.Equal(GameplayFeedback.Correct, GameplayFeedbackMapping.ForRound(engine.ActiveRound));
            if (!engine.IsWin()) Assert.True(engine.Next());
        }

        Assert.True(engine.SeeResults());
        Assert.Equal(GameplayFeedback.Complete, GameplayFeedbackMapping.ForRound(engine.ActiveRound));
    }

    [Theory]
    [InlineData(GameplayFeedback.Attentive, true, false)]
    [InlineData(GameplayFeedback.Correct, true, true)]
    [InlineData(GameplayFeedback.Incorrect, true, true)]
    [InlineData(GameplayFeedback.Complete, true, true)]
    [InlineData(GameplayFeedback.Correct, false, false)]
    [InlineData(GameplayFeedback.Incorrect, false, false)]
    [InlineData(GameplayFeedback.Complete, false, false)]
    [InlineData(null, true, false)]
    public void SoundRequiresEnabledSettingAndActualFeedback(GameplayFeedback? feedback, bool enabled, bool expected) =>
        Assert.Equal(expected, GameplayFeedbackMapping.ShouldPlay(feedback, enabled));
}
