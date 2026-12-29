namespace AIJargonBingo.Core;

public sealed record LocalizedQuestion(
    string Term,
    string Clue,
    string Hint,
    string Explanation,
    LearningDetails? Learning = null);

public sealed record LearningDetails(
    string Meaning,
    string Example,
    string WatchOut,
    string SourceName,
    string SourceUrl,
    string ReviewedOn);

public sealed record Question(
    string Id,
    int Level,
    LocalizedQuestion? En,
    LocalizedQuestion? Fr)
{
    public LocalizedQuestion GetText(GameLanguage language) =>
        language switch
        {
            GameLanguage.English => En ?? throw new InvalidDataException($"Question '{Id}' has no English text."),
            GameLanguage.French => Fr ?? throw new InvalidDataException($"Question '{Id}' has no French text."),
            _ => throw new ArgumentOutOfRangeException(nameof(language))
        };
}

public enum GameLanguage
{
    English,
    French
}
