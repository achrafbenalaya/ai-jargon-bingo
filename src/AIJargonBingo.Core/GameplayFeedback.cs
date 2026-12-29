namespace AIJargonBingo.Core;

public enum GameplayFeedback
{
    Attentive,
    Correct,
    Incorrect,
    Complete
}

public static class GameplayFeedbackMapping
{
    public static GameplayFeedback ForRound(RoundState? round) => round switch
    {
        { Phase: RoundPhase.Complete } => GameplayFeedback.Complete,
        { Phase: RoundPhase.Explained, PendingIsCorrect: true } => GameplayFeedback.Correct,
        { Phase: RoundPhase.Explained, PendingIsCorrect: false } => GameplayFeedback.Incorrect,
        _ => GameplayFeedback.Attentive
    };

    public static GameplayFeedback? ForSelection(SelectionOutcome outcome) => outcome switch
    {
        SelectionOutcome.Correct => GameplayFeedback.Correct,
        SelectionOutcome.Incorrect => GameplayFeedback.Incorrect,
        _ => null
    };

    public static bool ShouldPlay(GameplayFeedback? feedback, bool soundEnabled) =>
        soundEnabled && feedback is GameplayFeedback.Correct or GameplayFeedback.Incorrect or GameplayFeedback.Complete;
}
