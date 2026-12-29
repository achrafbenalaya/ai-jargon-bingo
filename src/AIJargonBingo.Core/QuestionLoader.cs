using System.Text.Json;

namespace AIJargonBingo.Core;

public static class QuestionLoader
{
    public static QuestionCatalog Load(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        Question?[] questions;
        try
        {
            questions = JsonSerializer.Deserialize(json, BingoJsonContext.Default.QuestionArray)
                ?? throw new InvalidDataException("Question content must be a JSON array.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("Question content is not valid JSON for the expected schema.", exception);
        }

        if (questions.Length != QuestionCatalog.LevelCount * QuestionCatalog.QuestionsPerLevel)
        {
            throw new InvalidDataException("Question content must contain exactly 45 questions.");
        }

        var validated = new List<Question>(questions.Length);
        foreach (var question in questions)
        {
            if (question is null)
            {
                throw new InvalidDataException("Question content cannot contain null entries.");
            }

            ValidateQuestion(question);
            validated.Add(question);
        }

        if (validated.Select(question => question.Id).Distinct(StringComparer.Ordinal).Count() != validated.Count)
        {
            throw new InvalidDataException("Question IDs must be unique.");
        }

        foreach (var level in Enumerable.Range(1, QuestionCatalog.LevelCount))
        {
            var levelQuestions = validated.Where(question => question.Level == level).ToArray();
            if (levelQuestions.Length != QuestionCatalog.QuestionsPerLevel)
            {
                throw new InvalidDataException($"Level {level} must contain exactly nine questions.");
            }

            ValidateUniqueTerms(levelQuestions, level, GameLanguage.English);
            ValidateUniqueTerms(levelQuestions, level, GameLanguage.French);
        }

        return new QuestionCatalog(validated);
    }

    private static void ValidateQuestion(Question question)
    {
        if (string.IsNullOrWhiteSpace(question.Id))
        {
            throw new InvalidDataException("Every question must have a nonempty ID.");
        }

        if (question.Level is < 1 or > QuestionCatalog.LevelCount)
        {
            throw new InvalidDataException($"Question '{question.Id}' has an invalid level.");
        }

        ValidateText(question.En, question.Id, "en");
        ValidateText(question.Fr, question.Id, "fr");
    }

    private static void ValidateText(LocalizedQuestion? text, string id, string language)
    {
        if (text is null ||
            string.IsNullOrWhiteSpace(text.Term) ||
            string.IsNullOrWhiteSpace(text.Clue) ||
            string.IsNullOrWhiteSpace(text.Hint) ||
            string.IsNullOrWhiteSpace(text.Explanation))
        {
            throw new InvalidDataException($"Question '{id}' must have nonempty {language} term, clue, hint, and explanation text.");
        }
    }

    private static void ValidateUniqueTerms(IEnumerable<Question> questions, int level, GameLanguage language)
    {
        var terms = questions
            .Select(question => question.GetText(language).Term.Trim())
            .ToArray();
        if (terms.Distinct(StringComparer.OrdinalIgnoreCase).Count() != terms.Length)
        {
            throw new InvalidDataException($"Displayed {language} terms must be unique within level {level}.");
        }
    }
}
