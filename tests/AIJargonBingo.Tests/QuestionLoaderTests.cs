using System.Text.Json.Nodes;
using AIJargonBingo.Core;

namespace AIJargonBingo.Tests;

public class QuestionLoaderTests
{
    [Fact]
    public void LoadsTheFiveBilingualLevels()
    {
        var catalog = TestContent.LoadCatalog();

        Assert.Equal(45, catalog.Questions.Count);
        Assert.All(
            Enumerable.Range(1, QuestionCatalog.LevelCount),
            level => Assert.Equal(9, catalog.GetLevel(level).Count));
        Assert.Equal("Data", catalog.GetById("q01").GetText(GameLanguage.English).Term);
        Assert.Equal("Données", catalog.GetById("q01").GetText(GameLanguage.French).Term);
    }

    [Fact]
    public void RejectsWrongQuestionCount()
    {
        var questions = JsonNode.Parse(TestContent.ReadQuestionsJson())!.AsArray();
        questions.RemoveAt(questions.Count - 1);

        Assert.Throws<InvalidDataException>(() => QuestionLoader.Load(questions.ToJsonString()));
    }

    [Fact]
    public void RejectsDuplicateIds()
    {
        var questions = JsonNode.Parse(TestContent.ReadQuestionsJson())!.AsArray();
        questions[1]!["id"] = questions[0]!["id"]!.GetValue<string>();

        Assert.Throws<InvalidDataException>(() => QuestionLoader.Load(questions.ToJsonString()));
    }

    [Fact]
    public void RejectsMissingLocalizedText()
    {
        var questions = JsonNode.Parse(TestContent.ReadQuestionsJson())!.AsArray();
        questions[0]!["fr"]!["clue"] = " ";

        Assert.Throws<InvalidDataException>(() => QuestionLoader.Load(questions.ToJsonString()));
    }
}
