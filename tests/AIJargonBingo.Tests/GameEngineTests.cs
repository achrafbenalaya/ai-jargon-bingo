using System.Text.Json;
using AIJargonBingo.Core;

namespace AIJargonBingo.Tests;

public class GameEngineTests
{
    private static readonly QuestionCatalog Catalog = TestContent.LoadCatalog();

    [Fact]
    public void FirstClassicRoundUsesGuidedFileOrder()
    {
        var engine = CreateEngine();

        var round = engine.Start(1, GameMode.Classic, seed: 11);

        Assert.Equal(Catalog.GetLevel(1).Select(question => question.Id), round.TileIds);
        Assert.Equal(new[] { "q01", "q02", "q03" }, round.ClueOrder.Take(3));
        Assert.Equal("q01", engine.CurrentClue!.Id);
        Assert.True(engine.Progress.GuidedClassicRoundPlayed);
    }

    [Fact]
    public void SeededShuffleIsRepeatableAndKeepsIndependentIdPermutations()
    {
        var firstEngine = CreateEngine(new PlayerProgress { GuidedClassicRoundPlayed = true });
        var secondEngine = CreateEngine(new PlayerProgress { GuidedClassicRoundPlayed = true });

        var first = firstEngine.Start(1, GameMode.Classic, seed: 431);
        var second = secondEngine.Start(1, GameMode.Classic, seed: 431);
        var levelIds = Catalog.GetLevel(1).Select(question => question.Id).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(first.TileIds, second.TileIds);
        Assert.Equal(first.ClueOrder, second.ClueOrder);
        Assert.Equal(levelIds, first.TileIds.ToHashSet(StringComparer.Ordinal));
        Assert.Equal(levelIds, first.ClueOrder.ToHashSet(StringComparer.Ordinal));
        Assert.Equal(9, first.TileIds.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(9, first.ClueOrder.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void IncorrectChoiceAndHintArePenalizedOnceAndFeedbackBlocksInput()
    {
        var engine = CreateEngine();
        engine.Start(1, GameMode.Classic, seed: 3);

        Assert.False(engine.Next());
        Assert.Equal(SelectionOutcome.Incorrect, engine.Select("q04"));
        Assert.Equal(90, engine.Score);
        Assert.Equal(new[] { "q01" }, engine.ActiveRound!.RetriedClueIds);
        Assert.Equal(RoundPhase.Explained, engine.ActiveRound!.Phase);
        Assert.Equal("q04", engine.FeedbackQuestion!.Id);
        Assert.Equal(SelectionOutcome.Ignored, engine.Select("q05"));
        Assert.Equal(90, engine.Score);

        Assert.True(engine.Next());
        Assert.Equal(RoundPhase.Asking, engine.ActiveRound.Phase);
        Assert.Equal(SelectionOutcome.Ignored, engine.Select("q04"));
        Assert.Equal(90, engine.Score);
        Assert.Equal(new[] { "q01" }, engine.ActiveRound.RetriedClueIds);

        Assert.True(engine.Hint());
        Assert.Equal(85, engine.Score);
        Assert.False(engine.Hint());
        Assert.Equal(85, engine.Score);
        Assert.Equal(SelectionOutcome.Correct, engine.Select("q01"));
        Assert.Equal(85, engine.Score);
        Assert.Equal(SelectionOutcome.Ignored, engine.Select("q01"));
        Assert.Equal(85, engine.Score);

        Assert.True(engine.Next());
        Assert.Empty(engine.ActiveRound.WrongIdsThisClue);
        Assert.False(engine.ActiveRound.HintUsed);
        Assert.Equal("q02", engine.CurrentClue!.Id);
    }

    [Fact]
    public void ClassicRecognizesEveryWinningLine()
    {
        var winningLines = new[]
        {
            new[] { 0, 1, 2 },
            new[] { 3, 4, 5 },
            new[] { 6, 7, 8 },
            new[] { 0, 3, 6 },
            new[] { 1, 4, 7 },
            new[] { 2, 5, 8 },
            new[] { 0, 4, 8 },
            new[] { 2, 4, 6 }
        };

        foreach (var line in winningLines)
        {
            var tileOrder = Catalog.GetLevel(1).Select(question => question.Id).ToArray();
            var lineIds = line.Select(position => tileOrder[position]).ToArray();
            var clueOrder = lineIds.Concat(tileOrder.Where(id => !lineIds.Contains(id, StringComparer.Ordinal))).ToArray();
            var engine = CreatePermutationEngine(tileOrder, clueOrder, 1);
            engine.Start(1, GameMode.Classic, seed: 1);

            for (var index = 0; index < lineIds.Length; index++)
            {
                Assert.Equal(lineIds[index], engine.CurrentClue!.Id);
                Assert.Equal(SelectionOutcome.Correct, engine.Select(lineIds[index]));
                if (index < lineIds.Length - 1)
                {
                    Assert.False(engine.IsWin());
                    Assert.Empty(engine.WinningPositions());
                    Assert.True(engine.Next());
                }
            }

            Assert.True(engine.IsWin());
            Assert.Equal(line, engine.WinningPositions());
            Assert.True(engine.SeeResults());
        }
    }

    [Fact]
    public void AFinalTileCanCompleteTwoLinesButResultsCommitOnlyOnce()
    {
        var tileOrder = Catalog.GetLevel(1).Select(question => question.Id).ToArray();
        var positions = new[] { 0, 2, 6, 8, 4 };
        var firstClues = positions.Select(position => tileOrder[position]).ToArray();
        var clueOrder = firstClues.Concat(tileOrder.Except(firstClues, StringComparer.Ordinal)).ToArray();
        var engine = CreatePermutationEngine(tileOrder, clueOrder, 1);
        engine.Start(1, GameMode.Classic, seed: 1);

        for (var index = 0; index < firstClues.Length; index++)
        {
            Assert.Equal(SelectionOutcome.Correct, engine.Select(firstClues[index]));
            if (index < firstClues.Length - 1)
            {
                Assert.False(engine.IsWin());
                Assert.True(engine.Next());
            }
        }

        Assert.True(engine.IsWin());
        Assert.Equal(new[] { 0, 4, 8 }, engine.WinningPositions());
        Assert.True(engine.SeeResults());
        Assert.False(engine.SeeResults());
        Assert.Equal(100, engine.Progress.GetBestScore(1, GameMode.Classic));
        Assert.Equal(2, engine.Progress.HighestUnlockedLevel);
    }

    [Fact]
    public void FullBoardRequiresAllNineAndKeepsItsBestScoreSeparate()
    {
        var engine = CreateEngine();
        Assert.Throws<InvalidOperationException>(() => engine.Start(1, GameMode.FullBoard, seed: 5));
        CompleteGuidedClassic(engine);

        var classicBest = engine.Progress.GetBestScore(1, GameMode.Classic);
        var round = engine.Start(1, GameMode.FullBoard, seed: 29);
        Assert.Equal(100, classicBest);

        for (var index = 0; index < QuestionCatalog.QuestionsPerLevel; index++)
        {
            var clueId = engine.CurrentClue!.Id;
            if (index == 0)
            {
                var wrongId = round.TileIds.First(id => !StringComparer.Ordinal.Equals(id, clueId));
                Assert.Equal(SelectionOutcome.Incorrect, engine.Select(wrongId));
                Assert.True(engine.Next());
                Assert.Equal(SelectionOutcome.Correct, engine.Select(clueId));
            }
            else
            {
                Assert.Equal(SelectionOutcome.Correct, engine.Select(clueId));
            }

            if (index < QuestionCatalog.QuestionsPerLevel - 1)
            {
                Assert.False(engine.IsWin());
                Assert.True(engine.Next());
            }
            else
            {
                Assert.True(engine.IsWin());
                Assert.Equal(Enumerable.Range(0, 9), engine.WinningPositions());
            }
        }

        Assert.True(engine.SeeResults());
        Assert.Equal(100, engine.Progress.GetBestScore(1, GameMode.Classic));
        Assert.Equal(90, engine.Progress.GetBestScore(1, GameMode.FullBoard));
        Assert.Equal(9, engine.Progress.DistinctTermsSeen);
    }

    [Fact]
    public void ScoreClampsAtZeroAndZeroStillCompletesAndUnlocks()
    {
        var engine = CreateEngine();
        engine.Start(1, GameMode.Classic, seed: 7);
        var round = engine.ActiveRound!;

        ApplyWrongChoices(engine, round.TileIds.Where(id => id != "q01"));
        Assert.Equal(20, engine.Score);
        Assert.True(engine.Hint());
        Assert.Equal(15, engine.Score);
        Assert.Equal(SelectionOutcome.Correct, engine.Select("q01"));
        Assert.True(engine.Next());

        ApplyWrongChoices(engine, round.TileIds.Where(id => id != "q01" && id != "q02"));
        Assert.Equal(0, engine.Score);
        Assert.Equal(SelectionOutcome.Correct, engine.Select("q02"));
        Assert.True(engine.Next());
        Assert.Equal(SelectionOutcome.Correct, engine.Select("q03"));
        Assert.True(engine.IsWin());
        Assert.True(engine.SeeResults());

        Assert.Equal(0, engine.Progress.GetBestScore(1, GameMode.Classic));
        Assert.Equal(2, engine.Progress.HighestUnlockedLevel);
        Assert.Equal(2, engine.Progress.GetNextLevelAfterClassicCompletion(1));
        Assert.Null(engine.Progress.GetBestScore(2, GameMode.Classic));
    }

    [Theory]
    [InlineData(5, 6)]
    [InlineData(10, null)]
    public void ClassicCompletionRespectsLevelBoundaries(int level, int? nextLevel)
    {
        var levelIds = Catalog.GetLevel(level).Select(question => question.Id).ToArray();
        var progress = new PlayerProgress
        {
            HighestUnlockedLevel = level,
            GuidedClassicRoundPlayed = true
        };
        var engine = CreatePermutationEngine(levelIds, levelIds, level, progress);
        engine.Start(level, GameMode.Classic, seed: 17);

        foreach (var id in levelIds.Take(3))
        {
            Assert.Equal(SelectionOutcome.Correct, engine.Select(id));
            if (id != levelIds[2])
            {
                Assert.True(engine.Next());
            }
        }

        Assert.True(engine.IsWin());
        Assert.True(engine.SeeResults());
        Assert.Equal(nextLevel ?? level, progress.HighestUnlockedLevel);
        Assert.Equal(nextLevel, progress.GetNextLevelAfterClassicCompletion(level));
        if (nextLevel is null)
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Start(11, GameMode.Classic, seed: 1));
        else
            Assert.NotNull(new GameEngine(Catalog, progress).Start(nextLevel.Value, GameMode.Classic, seed: 1));
    }

    [Fact]
    public void NewRoundCannotReplaceAnUnfinishedRoundWithoutAbandoningIt()
    {
        var engine = CreateEngine();
        engine.Start(1, GameMode.Classic, seed: 1);

        Assert.Throws<InvalidOperationException>(() => engine.Start(1, GameMode.Classic, seed: 2));
        Assert.True(engine.AbandonActiveRound());
        Assert.Null(engine.ActiveRound);
        Assert.NotNull(engine.Start(1, GameMode.Classic, seed: 2));
    }

    [Fact]
    public void ResumeRestoresMidClueAndPendingExplanation()
    {
        var engine = CreateEngine();
        engine.Start(1, GameMode.Classic, seed: 1);
        Assert.Equal(SelectionOutcome.Incorrect, engine.Select("q09"));
        Assert.True(engine.Next());
        Assert.True(engine.Hint());

        var restoredAfterWrong = Restore(engine.Progress);
        var resumedAfterWrong = new GameEngine(Catalog, restoredAfterWrong);
        Assert.NotNull(resumedAfterWrong.Resume());
        Assert.Equal("q01", resumedAfterWrong.CurrentClue!.Id);
        Assert.Equal(85, resumedAfterWrong.Score);
        Assert.Contains("q09", resumedAfterWrong.ActiveRound!.WrongIdsThisClue);
        Assert.True(resumedAfterWrong.ActiveRound.HintUsed);
        Assert.Equal(SelectionOutcome.Ignored, resumedAfterWrong.Select("q09"));
        Assert.Equal(SelectionOutcome.Correct, resumedAfterWrong.Select("q01"));

        var restoredDuringFeedback = Restore(resumedAfterWrong.Progress);
        var resumedDuringFeedback = new GameEngine(Catalog, restoredDuringFeedback);
        Assert.Equal(RoundPhase.Explained, resumedDuringFeedback.Resume()!.Phase);
        Assert.Equal("q01", resumedDuringFeedback.FeedbackQuestion!.Id);
        Assert.True(resumedDuringFeedback.ActiveRound!.PendingIsCorrect);
        Assert.True(resumedDuringFeedback.Next());
        Assert.Equal("q02", resumedDuringFeedback.CurrentClue!.Id);
        Assert.Empty(resumedDuringFeedback.ActiveRound.WrongIdsThisClue);
        Assert.False(resumedDuringFeedback.ActiveRound.HintUsed);
    }

    [Fact]
    public void ResultsCommitOnlyOnceAfterAWinAndWorseReplayDoesNotLowerBest()
    {
        var engine = CreateEngine();
        CompleteGuidedClassic(engine);
        Assert.Equal(100, engine.Progress.GetBestScore(1, GameMode.Classic));

        var replay = engine.Start(1, GameMode.Classic, seed: 21);
        Assert.True(replay.HasPreviousBestSnapshot);
        Assert.Equal(100, replay.PreviousBest);
        do
        {
            Assert.True(engine.Hint());
            Assert.Equal(SelectionOutcome.Correct, engine.Select(engine.CurrentClue!.Id));
            if (engine.IsWin())
            {
                break;
            }

            Assert.True(engine.Next());
        }
        while (replay.CurrentClueIndex < replay.ClueOrder.Count);

        Assert.True(engine.IsWin());
        Assert.True(engine.SeeResults());
        Assert.False(engine.SeeResults());
        Assert.Equal(100, engine.Progress.GetBestScore(1, GameMode.Classic));
    }

    private static GameEngine CreateEngine(
        PlayerProgress? progress = null,
        Func<int?, IRandomSource>? randomSourceFactory = null) =>
        new(Catalog, progress, randomSourceFactory);

    private static GameEngine CreatePermutationEngine(
        IReadOnlyList<string> tileOrder,
        IReadOnlyList<string> clueOrder,
        int level,
        PlayerProgress? progress = null)
    {
        var fileOrder = Catalog.GetLevel(level).Select(question => question.Id).ToArray();
        var randomValues = GetShuffleChoices(fileOrder, tileOrder)
            .Concat(GetShuffleChoices(fileOrder, clueOrder))
            .ToArray();
        var source = new SequenceRandomSource(randomValues);
        progress ??= new PlayerProgress
        {
            HighestUnlockedLevel = level,
            GuidedClassicRoundPlayed = true
        };
        return CreateEngine(progress, _ => source);
    }

    private static int[] GetShuffleChoices(IReadOnlyList<string> fileOrder, IReadOnlyList<string> desiredOrder)
    {
        var working = fileOrder.ToList();
        var choices = new List<int>();
        for (var index = working.Count - 1; index > 0; index--)
        {
            var swapIndex = working.FindIndex(0, index + 1,
                id => StringComparer.Ordinal.Equals(id, desiredOrder[index]));
            Assert.InRange(swapIndex, 0, index);
            choices.Add(swapIndex);
            (working[index], working[swapIndex]) = (working[swapIndex], working[index]);
        }

        Assert.Equal(desiredOrder, working);
        return choices.ToArray();
    }

    private static void CompleteGuidedClassic(GameEngine engine)
    {
        engine.Start(1, GameMode.Classic, seed: 1);
        foreach (var id in new[] { "q01", "q02", "q03" })
        {
            Assert.Equal(SelectionOutcome.Correct, engine.Select(id));
            if (id != "q03")
            {
                Assert.True(engine.Next());
            }
        }

        Assert.True(engine.IsWin());
        Assert.True(engine.SeeResults());
    }

    private static void ApplyWrongChoices(GameEngine engine, IEnumerable<string> wrongIds)
    {
        var ids = wrongIds.ToArray();
        foreach (var (id, index) in ids.Select((id, index) => (id, index)))
        {
            Assert.Equal(SelectionOutcome.Incorrect, engine.Select(id));
            if (index < ids.Length - 1)
            {
                Assert.True(engine.Next());
            }
        }

        Assert.True(engine.Next());
    }

    private static PlayerProgress Restore(PlayerProgress progress)
    {
        var json = JsonSerializer.Serialize(progress);
        return JsonSerializer.Deserialize<PlayerProgress>(json)
            ?? throw new InvalidDataException("Progress round-trip returned null.");
    }

    private sealed class SequenceRandomSource(IEnumerable<int> values) : IRandomSource
    {
        private readonly Queue<int> _values = new(values);

        public int Next(int exclusiveMax)
        {
            if (!_values.TryDequeue(out var value) || value < 0 || value >= exclusiveMax)
            {
                throw new InvalidOperationException("The deterministic test random source has no valid next value.");
            }

            return value;
        }
    }
}
