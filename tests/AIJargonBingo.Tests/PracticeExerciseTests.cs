using AIJargonBingo.Core;
using System.Text.Json;

namespace AIJargonBingo.Tests;

public sealed class PracticeExerciseTests
{
    [Fact]
    public void PracticeUsesLevelOneIdsAndNeverMutatesGameProgress()
    {
        var catalog = TestContent.LoadCatalog();
        var engine = new GameEngine(catalog);
        engine.Start(1, GameMode.Classic, 1);
        var before = JsonSerializer.Serialize(engine.Progress, BingoJsonContext.Default.PlayerProgress);
        var practice = new PracticeExercise();

        Assert.Equal(9, PracticeExercise.TileIds.Distinct().Count());
        Assert.All(PracticeExercise.TileIds, id => Assert.Equal(1, catalog.GetById(id).Level));
        Assert.Equal("Chatbot", catalog.GetById(PracticeExercise.TileIds[2]).GetText(GameLanguage.English).Term);
        Assert.Equal("Agent de dialogue", catalog.GetById(PracticeExercise.TileIds[2]).GetText(GameLanguage.French).Term);
        Assert.Equal(SelectionOutcome.Ignored, practice.Select("q01"));
        Assert.Equal(SelectionOutcome.Incorrect, practice.Select("q03"));
        Assert.False(practice.Completed);
        Assert.Equal(SelectionOutcome.Correct, practice.Select("q05"));
        Assert.True(practice.Completed);
        Assert.Equal(SelectionOutcome.Ignored, practice.Select("q05"));
        Assert.Equal(before, JsonSerializer.Serialize(engine.Progress, BingoJsonContext.Default.PlayerProgress));
    }
}
