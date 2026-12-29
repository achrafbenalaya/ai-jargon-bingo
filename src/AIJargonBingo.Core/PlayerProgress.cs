namespace AIJargonBingo.Core;

public sealed class PlayerProgress
{
    public int SchemaVersion { get; set; } = 1;
    public string ContentVersion { get; set; } = "1";
    public string Language { get; set; } = "en-US";
    public string Theme { get; set; } = "System";
    public bool SoundEnabled { get; set; }
    public bool WelcomeDismissed { get; set; }
    public int HighestUnlockedLevel { get; set; } = 1;
    public Dictionary<int, int?> BestClassic { get; set; } = CreateEmptyScores();
    public Dictionary<int, int?> BestFull { get; set; } = CreateEmptyScores();
    public HashSet<int> ClassicCompletedLevels { get; set; } = [];
    public HashSet<string> SeenIds { get; set; } = new(StringComparer.Ordinal);
    public bool GuidedClassicRoundPlayed { get; set; }
    public RoundState? ActiveRound { get; set; }

    public int DistinctTermsSeen => SeenIds.Count;

    public int? GetBestScore(int level, GameMode mode)
    {
        ValidateLevel(level);
        var scores = GetScores(mode);
        return scores.TryGetValue(level, out var score) ? score : null;
    }

    public int? GetNextLevelAfterClassicCompletion(int completedLevel)
    {
        ValidateLevel(completedLevel);
        return ClassicCompletedLevels.Contains(completedLevel) && completedLevel < QuestionCatalog.LevelCount
            ? completedLevel + 1
            : null;
    }

    internal void RecordMatch(string id) => SeenIds.Add(id);

    internal void RecordCompletion(RoundState round)
    {
        var scores = GetScores(round.Mode);
        var previousBest = scores.TryGetValue(round.Level, out var score) ? score : null;
        if (previousBest is null || round.Score > previousBest.Value)
        {
            scores[round.Level] = round.Score;
        }

        if (round.Mode == GameMode.Classic)
        {
            ClassicCompletedLevels.Add(round.Level);
            HighestUnlockedLevel = Math.Max(
                HighestUnlockedLevel,
                Math.Min(round.Level + 1, QuestionCatalog.LevelCount));
        }
    }

    private Dictionary<int, int?> GetScores(GameMode mode) =>
        mode switch
        {
            GameMode.Classic => BestClassic,
            GameMode.FullBoard => BestFull,
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };

    private static Dictionary<int, int?> CreateEmptyScores() =>
        Enumerable.Range(1, QuestionCatalog.LevelCount)
            .ToDictionary(level => level, _ => (int?)null);

    private static void ValidateLevel(int level)
    {
        if (level is < 1 or > QuestionCatalog.LevelCount)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be between 1 and {QuestionCatalog.LevelCount}.");
        }
    }
}
