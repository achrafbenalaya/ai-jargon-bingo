namespace AIJargonBingo.Core;

public sealed class QuestionCatalog
{
    public const int LevelCount = 10;
    public const int QuestionsPerLevel = 9;

    private readonly IReadOnlyList<Question> _questions;
    private readonly IReadOnlyDictionary<string, Question> _byId;
    private readonly IReadOnlyDictionary<int, IReadOnlyList<Question>> _byLevel;

    internal QuestionCatalog(IReadOnlyList<Question> questions)
    {
        var copy = questions.ToArray();
        _questions = Array.AsReadOnly(copy);
        _byId = copy.ToDictionary(question => question.Id, StringComparer.Ordinal);
        _byLevel = copy
            .GroupBy(question => question.Level)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<Question>)Array.AsReadOnly(group.ToArray()));
    }

    public IReadOnlyList<Question> Questions => _questions;

    public Question GetById(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return _byId.TryGetValue(id, out var question)
            ? question
            : throw new KeyNotFoundException($"Question ID '{id}' is not in the catalog.");
    }

    public IReadOnlyList<Question> GetLevel(int level)
    {
        if (level is < 1 or > LevelCount)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be between 1 and {LevelCount}.");
        }

        return _byLevel[level];
    }
}
