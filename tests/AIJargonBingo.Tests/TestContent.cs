using AIJargonBingo.Core;

namespace AIJargonBingo.Tests;

internal static class TestContent
{
    private static readonly string QuestionsPath = Path.Combine(
        AppContext.BaseDirectory,
        "Content",
        "questions.json");

    public static string ReadQuestionsJson() => File.ReadAllText(QuestionsPath);

    public static QuestionCatalog LoadCatalog() => QuestionLoader.Load(ReadQuestionsJson());
}
