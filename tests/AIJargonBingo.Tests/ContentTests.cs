using System.Text.Json;
using AIJargonBingo_App.Services;

namespace AIJargonBingo.Tests;

public class ContentTests
{
    [Fact]
    public void ContentContainsTenLevelsOfNineQuestions()
    {
        var questions = LoadQuestions();
        var questionsByLevel = questions
            .GroupBy(question => question.GetProperty("level").GetInt32())
            .ToDictionary(group => group.Key, group => group.Count());

        Assert.Equal(90, questions.Length);
        Assert.Equal(Enumerable.Range(1, 10), questionsByLevel.Keys.Order());
        Assert.All(questionsByLevel.Values, count => Assert.Equal(9, count));
    }

    [Fact]
    public void QuestionIdsAreUnique()
    {
        var ids = LoadQuestions()
            .Select(question => question.GetProperty("id").GetString())
            .ToArray();

        Assert.All(ids, Assert.NotNull);
        Assert.Equal(ids.Length, ids.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void EveryCatalogTermHasAnIdBasedIcon()
    {
        var ids = LoadQuestions().Select(question => question.GetProperty("id").GetString()!).ToArray();
        var icons = ids.ToDictionary(id => id, TermIcons.Glyph);
        Assert.All(icons.Values, glyph => Assert.False(string.IsNullOrWhiteSpace(glyph)));
        Assert.Equal(icons, ids.Reverse().ToDictionary(id => id, TermIcons.Glyph));
        Assert.Throws<InvalidDataException>(() => TermIcons.Glyph("unknown"));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void DisplayedTermsAreUniqueWithinEachLevel(string language)
    {
        var questions = LoadQuestions();

        foreach (var level in questions.Select(question => question.GetProperty("level").GetInt32()).Distinct())
        {
            var terms = questions
                .Where(question => question.GetProperty("level").GetInt32() == level)
                .Select(question => question.GetProperty(language).GetProperty("term").GetString())
                .ToArray();

            Assert.All(terms, Assert.NotNull);
            Assert.Equal(terms.Length, terms.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void EveryLocalizedFieldIsPresent(string language)
    {
        var questions = LoadQuestions();

        foreach (var question in questions)
        {
            var localizedQuestion = question.GetProperty(language);
            foreach (var field in new[] { "term", "clue", "hint", "explanation" })
            {
                Assert.False(
                    string.IsNullOrWhiteSpace(localizedQuestion.GetProperty(field).GetString()),
                    $"Question {question.GetProperty("id").GetString()} has no {language}.{field} text.");
            }

        }
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void EveryQuestionHasCompleteOfflineLearningDetails(string language)
    {
        foreach (var question in LoadQuestions())
        {
            var learning = question.GetProperty(language).GetProperty("learning");
            foreach (var field in new[] { "meaning", "example", "watchOut", "sourceName", "sourceUrl", "reviewedOn" })
                Assert.False(string.IsNullOrWhiteSpace(learning.GetProperty(field).GetString()));
            Assert.True(Uri.TryCreate(learning.GetProperty("sourceUrl").GetString(), UriKind.Absolute, out var url));
            Assert.Equal(Uri.UriSchemeHttps, url!.Scheme);
            Assert.True(DateOnly.TryParseExact(learning.GetProperty("reviewedOn").GetString(), "yyyy-MM-dd", out _));
        }
    }

    private static JsonElement[] LoadQuestions()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Content", "questions.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.EnumerateArray().Select(question => question.Clone()).ToArray();
    }
}
