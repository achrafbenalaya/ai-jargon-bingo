namespace AIJargonBingo.Core;

public sealed class PracticeExercise
{
    public static IReadOnlyList<string> TileIds { get; } =
        Array.AsReadOnly(new[] { "q01", "q02", "q05", "q03", "q06", "q09", "q07", "q08", "q04" });

    public bool Completed { get; private set; }

    public SelectionOutcome Select(string id)
    {
        if (Completed || !TileIds.Contains(id) || id is "q01" or "q02")
            return SelectionOutcome.Ignored;
        if (id != "q05")
            return SelectionOutcome.Incorrect;
        Completed = true;
        return SelectionOutcome.Correct;
    }
}
