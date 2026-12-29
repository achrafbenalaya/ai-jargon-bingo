using System.Text.Json.Nodes;
using AIJargonBingo.Core;

namespace AIJargonBingo.Tests;

public class QuestionLoaderTests
{
    [Fact]
    public void LoadsTheTenBilingualLevels()
    {
        var catalog = TestContent.LoadCatalog();

        Assert.Equal(90, catalog.Questions.Count);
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

    [Fact]
    public void LoadsBilingualLearningDetails()
    {
        var question = TestContent.LoadCatalog().GetById("q01");

        Assert.NotNull(question.GetText(GameLanguage.English).Learning);
        Assert.NotNull(question.GetText(GameLanguage.French).Learning);
        Assert.NotNull(TestContent.LoadCatalog().GetById("q02").GetText(GameLanguage.English).Learning);
    }

    [Theory]
    [InlineData("meaning", "")]
    [InlineData("sourceUrl", "http://example.com")]
    [InlineData("reviewedOn", "not-a-date")]
    public void RejectsInvalidLearningDetails(string field, string value)
    {
        var questions = JsonNode.Parse(TestContent.ReadQuestionsJson())!.AsArray();
        questions[0]!["en"]!["learning"]![field] = value;

        Assert.Throws<InvalidDataException>(() => QuestionLoader.Load(questions.ToJsonString()));
    }

    [Fact]
    public void RejectsLearningDetailsInOnlyOneLanguage()
    {
        var questions = JsonNode.Parse(TestContent.ReadQuestionsJson())!.AsArray();
        questions[0]!["fr"]!.AsObject().Remove("learning");

        Assert.Throws<InvalidDataException>(() => QuestionLoader.Load(questions.ToJsonString()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    public void RejectsMissingLearningDetails(int index)
    {
        var questions = JsonNode.Parse(TestContent.ReadQuestionsJson())!.AsArray();
        questions[index]!["en"]!.AsObject().Remove("learning");
        questions[index]!["fr"]!.AsObject().Remove("learning");

        Assert.Throws<InvalidDataException>(() => QuestionLoader.Load(questions.ToJsonString()));
    }
}
