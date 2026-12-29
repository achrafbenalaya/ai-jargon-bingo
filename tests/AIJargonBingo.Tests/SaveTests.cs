using AIJargonBingo.Core;
using AIJargonBingo_App.Services;
using System.Xml.Linq;

namespace AIJargonBingo.Tests;

public sealed class SaveTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"bingo-test-{Guid.NewGuid():N}");
    private readonly QuestionCatalog _catalog = TestContent.LoadCatalog();

    public SaveTests() => Directory.CreateDirectory(_directory);

    [Fact]
    public async Task WelcomeFlagPersistsAndMissingLegacyFlagMeansReturningPlayer()
    {
        var store = new LocalProgressStore(_directory);
        Assert.False((await store.LoadAsync(_catalog)).Progress.WelcomeDismissed);
        var engine = new GameEngine(_catalog);
        engine.Progress.BestClassic[1] = 0;
        engine.Start(1, GameMode.Classic, 1);
        engine.Select("q01");
        await store.SaveAsync(engine.Progress);
        Assert.False((await store.LoadAsync(_catalog)).Progress.WelcomeDismissed);

        var path = Path.Combine(_directory, "progress.json");
        var json = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
        json.Remove("welcomeDismissed");
        await File.WriteAllTextAsync(path, json.ToJsonString());

        var legacy = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Loaded, legacy.Status);
        Assert.True(legacy.Progress.WelcomeDismissed);
        Assert.Equal(0, legacy.Progress.BestClassic[1]);
        Assert.Equal(RoundPhase.Explained, legacy.Progress.ActiveRound!.Phase);
        Assert.Equal("q01", legacy.Progress.ActiveRound.PendingTermId);
        await store.SaveAsync(legacy.Progress);
        Assert.True((await store.LoadAsync(_catalog)).Progress.WelcomeDismissed);
    }

    [Fact]
    public async Task RetryAndPreviousBestSurviveSaveAndLegacyRoundsStillLoad()
    {
        var store = new LocalProgressStore(_directory);
        var engine = new GameEngine(_catalog);
        engine.Progress.BestClassic[1] = 0;
        engine.Start(1, GameMode.Classic, 1);
        engine.Select("q04");
        await store.SaveAsync(engine.Progress);
        var loaded = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Loaded, loaded.Status);
        Assert.Equal(new[] { "q01" }, loaded.Progress.ActiveRound!.RetriedClueIds);
        Assert.True(loaded.Progress.ActiveRound.HasPreviousBestSnapshot);
        Assert.Equal(0, loaded.Progress.ActiveRound.PreviousBest);

        var path = Path.Combine(_directory, "progress.json");
        var json = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
        var round = json["activeRound"]!.AsObject();
        round.Remove("retriedClueIds");
        round.Remove("hasPreviousBestSnapshot");
        round.Remove("previousBest");
        await File.WriteAllTextAsync(path, json.ToJsonString());

        loaded = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Loaded, loaded.Status);
        Assert.Empty(loaded.Progress.ActiveRound!.RetriedClueIds);
        Assert.False(loaded.Progress.ActiveRound.HasPreviousBestSnapshot);
        Assert.Equal(0, loaded.Progress.BestClassic[1]);
        Assert.Equal(RoundPhase.Explained, loaded.Progress.ActiveRound.Phase);
    }

    [Fact]
    public async Task SoundSettingPersistsAndOlderSavesDefaultToOff()
    {
        var store = new LocalProgressStore(_directory);
        await store.SaveAsync(new PlayerProgress { SoundEnabled = true });
        var loaded = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Loaded, loaded.Status);
        Assert.True(loaded.Progress.SoundEnabled);

        var path = Path.Combine(_directory, "progress.json");
        var json = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
        json.Remove("soundEnabled");
        await File.WriteAllTextAsync(path, json.ToJsonString());
        loaded = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Loaded, loaded.Status);
        Assert.False(loaded.Progress.SoundEnabled);
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("hint")]
    [InlineData("feedback")]
    public async Task RestoresRoundAtEachInteractivePhase(string phase)
    {
        var store = new LocalProgressStore(_directory);
        var engine = new GameEngine(_catalog);
        engine.Start(1, GameMode.Classic, 1);
        if (phase == "wrong")
            engine.Select("q04");
        else if (phase == "hint")
            engine.Hint();
        else
            engine.Select("q01");
        await store.SaveAsync(engine.Progress);

        var loaded = await store.LoadAsync(_catalog);
        var resumed = new GameEngine(_catalog, loaded.Progress);
        Assert.Equal(ProgressLoadStatus.Loaded, loaded.Status);
        Assert.NotNull(resumed.Resume());
        Assert.Equal(engine.Score, resumed.Score);
        Assert.Equal(engine.ActiveRound!.ClueOrder, resumed.ActiveRound!.ClueOrder);
        Assert.Equal(engine.ActiveRound.TileIds, resumed.ActiveRound.TileIds);
        Assert.Equal(engine.ActiveRound.Phase, resumed.ActiveRound.Phase);
        Assert.Equal(engine.ActiveRound.PendingTermId, resumed.ActiveRound.PendingTermId);
        Assert.Equal(engine.ActiveRound.HintUsed, resumed.ActiveRound.HintUsed);
    }

    [Fact]
    public async Task InvalidRoundDoesNotDiscardValidScoresOrSettings()
    {
        var store = new LocalProgressStore(_directory);
        var engine = new GameEngine(_catalog);
        engine.Start(1, GameMode.Classic, 1);
        engine.Progress.Language = "fr-FR";
        engine.Progress.Theme = "Dark";
        engine.Progress.BestClassic[1] = 0;
        engine.ActiveRound!.TileIds[0] = "unknown";
        await store.SaveAsync(engine.Progress);

        var loaded = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.InvalidRound, loaded.Status);
        Assert.Null(loaded.Progress.ActiveRound);
        Assert.Equal(0, loaded.Progress.BestClassic[1]);
        Assert.Equal("fr-FR", loaded.Progress.Language);
        Assert.Equal("Dark", loaded.Progress.Theme);
    }

    [Fact]
    public async Task MalformedJsonIsQuarantined()
    {
        var path = Path.Combine(_directory, "progress.json");
        await File.WriteAllTextAsync(path, "{not json");
        var loaded = await new LocalProgressStore(_directory).LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Corrupt, loaded.Status);
        Assert.False(File.Exists(path));
        Assert.Single(Directory.GetFiles(_directory, "progress.json.corrupt-*"));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{\"schemaVersion\":null}")]
    [InlineData("{\"schemaVersion\":1}")]
    public async Task InvalidRootOrMissingFieldsAreQuarantined(string json)
    {
        await File.WriteAllTextAsync(Path.Combine(_directory, "progress.json"), json);
        var loaded = await new LocalProgressStore(_directory).LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Corrupt, loaded.Status);
        Assert.Single(Directory.GetFiles(_directory, "progress.json.corrupt-*"));
    }

    [Fact]
    public async Task MalformedRoundFieldsPreserveOtherProgress()
    {
        var store = new LocalProgressStore(_directory);
        var engine = new GameEngine(_catalog);
        engine.Start(1, GameMode.Classic, 1);
        engine.Progress.Language = "fr-FR";
        engine.Progress.BestClassic[1] = 0;
        await store.SaveAsync(engine.Progress);
        var path = Path.Combine(_directory, "progress.json");
        var json = await File.ReadAllTextAsync(path);
        await File.WriteAllTextAsync(path, json.Replace("\"totalErrors\": 0", "\"totalErrors\": \"invalid\""));

        var loaded = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.InvalidRound, loaded.Status);
        Assert.Null(loaded.Progress.ActiveRound);
        Assert.Equal("fr-FR", loaded.Progress.Language);
        Assert.Equal(0, loaded.Progress.BestClassic[1]);
    }

    [Fact]
    public async Task FutureVersionIsNotQuarantined()
    {
        var path = Path.Combine(_directory, "progress.json");
        const string json = "{\"schemaVersion\":2}";
        await File.WriteAllTextAsync(path, json);
        var loaded = await new LocalProgressStore(_directory).LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.UnsupportedVersion, loaded.Status);
        Assert.Equal(json, await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task MissingDirectoryIsUnavailableRatherThanNew()
    {
        var store = new LocalProgressStore(Path.Combine(_directory, "missing"));
        Assert.Equal(ProgressLoadStatus.Unavailable, (await store.LoadAsync(_catalog)).Status);
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => store.SaveAsync(new PlayerProgress()));
    }

    [Fact]
    public async Task LockedSaveIsUnavailableAndCanBeReadAfterUnlocking()
    {
        var store = new LocalProgressStore(_directory);
        await store.SaveAsync(new PlayerProgress { Language = "fr-FR" });

        using (File.Open(Path.Combine(_directory, "progress.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var unavailable = await store.LoadAsync(_catalog);
            Assert.Equal(ProgressLoadStatus.Unavailable, unavailable.Status);
        }

        var loaded = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Loaded, loaded.Status);
        Assert.Equal("fr-FR", loaded.Progress.Language);
    }

    [Fact]
    public async Task LockedTemporaryFilePreservesSaveAndAllowsRetry()
    {
        var store = new LocalProgressStore(_directory);
        await store.SaveAsync(new PlayerProgress { Language = "fr-FR" });
        var updated = new PlayerProgress { Language = "en-US" };

        using (File.Open(Path.Combine(_directory, "progress.json.tmp"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            await Assert.ThrowsAnyAsync<IOException>(() => store.SaveAsync(updated));
            var loaded = await store.LoadAsync(_catalog);
            Assert.Equal(ProgressLoadStatus.Loaded, loaded.Status);
            Assert.Equal("fr-FR", loaded.Progress.Language);
        }

        await store.SaveAsync(updated);
        var retried = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Loaded, retried.Status);
        Assert.Equal("en-US", retried.Progress.Language);
    }

    [Theory]
    [InlineData("en-US", false, "Error code: 0x80070020.")]
    [InlineData("en-US", true, "Error code: 0x80070005.")]
    [InlineData("fr-FR", false, "Code d’erreur : 0x80070020.")]
    [InlineData("fr-FR", true, "Code d’erreur : 0x80070005.")]
    public void SaveFailureShowsLocalizedCodeWithoutExceptionDetails(
        string language, bool unauthorized, string expectedDetail)
    {
        var resources = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Strings", language, "Resources.resw"));
        string Resource(string name) => resources.Root!.Elements("data")
            .Single(element => (string?)element.Attribute("name") == name)
            .Element("value")!.Value;
        const string privateMessage = "Access denied to C:\\private\\progress.json";
        Exception exception = unauthorized
            ? new UnauthorizedAccessException(privateMessage)
            : new IOException(privateMessage, unchecked((int)0x80070020));

        var warning = SaveWarning.Format(Resource("SaveWarning"), Resource("SaveErrorCode"), exception);

        Assert.StartsWith(Resource("SaveWarning"), warning);
        Assert.EndsWith(expectedDetail, warning);
        Assert.DoesNotContain(privateMessage, warning);
        Assert.DoesNotContain("C:\\private", warning);
    }

    [Fact]
    public async Task SwitchingLanguageDoesNotChangeTheRound()
    {
        var store = new LocalProgressStore(_directory);
        var engine = new GameEngine(_catalog);
        engine.Start(1, GameMode.Classic, 1);
        engine.Hint();
        var tiles = engine.ActiveRound!.TileIds.ToArray();
        var clues = engine.ActiveRound.ClueOrder.ToArray();
        engine.Progress.Language = "fr-FR";
        await store.SaveAsync(engine.Progress);
        var loaded = await store.LoadAsync(_catalog);
        Assert.Equal("fr-FR", loaded.Progress.Language);
        Assert.Equal(95, loaded.Progress.ActiveRound!.Score);
        Assert.Equal(tiles, loaded.Progress.ActiveRound.TileIds);
        Assert.Equal(clues, loaded.Progress.ActiveRound.ClueOrder);
    }

    [Theory]
    [InlineData(true, 6)]
    [InlineData(false, 5)]
    public async Task LegacyFiveLevelSavePreservesProgressAndUnlocksOnlyWhenCompleted(bool completed, int expectedUnlocked)
    {
        var progress = new PlayerProgress
        {
            HighestUnlockedLevel = 5,
            GuidedClassicRoundPlayed = true,
            Language = "fr-FR",
            Theme = "Dark"
        };
        if (completed)
        {
            progress.ClassicCompletedLevels.Add(5);
            progress.BestClassic[5] = 0;
        }
        var engine = new GameEngine(_catalog, progress);
        engine.Start(5, GameMode.Classic, 42);
        engine.Hint();
        engine.Select(engine.CurrentClue!.Id);
        var tiles = engine.ActiveRound!.TileIds.ToArray();
        var clues = engine.ActiveRound.ClueOrder.ToArray();
        var pendingId = engine.ActiveRound.PendingTermId;
        var store = new LocalProgressStore(_directory);
        await store.SaveAsync(progress);

        var path = Path.Combine(_directory, "progress.json");
        var json = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
        foreach (var level in Enumerable.Range(6, 5))
        {
            json["bestClassic"]!.AsObject().Remove(level.ToString());
            json["bestFull"]!.AsObject().Remove(level.ToString());
        }
        await File.WriteAllTextAsync(path, json.ToJsonString());

        var loaded = await store.LoadAsync(_catalog);
        Assert.Equal(ProgressLoadStatus.Loaded, loaded.Status);
        Assert.Equal(expectedUnlocked, loaded.Progress.HighestUnlockedLevel);
        Assert.Equal(completed ? 0 : null, loaded.Progress.GetBestScore(5, GameMode.Classic));
        Assert.Equal("fr-FR", loaded.Progress.Language);
        Assert.Equal("Dark", loaded.Progress.Theme);
        Assert.Equal(95, loaded.Progress.ActiveRound!.Score);
        Assert.Equal(RoundPhase.Explained, loaded.Progress.ActiveRound.Phase);
        Assert.Equal(pendingId, loaded.Progress.ActiveRound.PendingTermId);
        Assert.Equal(tiles, loaded.Progress.ActiveRound.TileIds);
        Assert.Equal(clues, loaded.Progress.ActiveRound.ClueOrder);
        Assert.NotNull(new GameEngine(_catalog, loaded.Progress).Resume());
    }

    [Fact]
    public async Task AllLevelsUnlockAndBothModesSurviveSaveAndReload()
    {
        var store = new LocalProgressStore(_directory);
        var engine = new GameEngine(_catalog);

        for (var level = 1; level <= QuestionCatalog.LevelCount; level++)
        {
            if (level < QuestionCatalog.LevelCount)
                Assert.Throws<InvalidOperationException>(() => engine.Start(level + 1, GameMode.Classic, 1));
            Assert.Throws<InvalidOperationException>(() => engine.Start(level, GameMode.FullBoard, 1));

            foreach (var mode in new[] { GameMode.Classic, GameMode.FullBoard })
            {
                engine.Start(level, mode, seed: level);
                var matches = 0;
                do
                {
                    Assert.Equal(SelectionOutcome.Correct, engine.Select(engine.CurrentClue!.Id));
                    matches++;
                    if (engine.IsWin()) break;
                    Assert.True(engine.Next());
                }
                while (matches < QuestionCatalog.QuestionsPerLevel);

                Assert.True(engine.IsWin());
                if (mode == GameMode.FullBoard)
                    Assert.Equal(QuestionCatalog.QuestionsPerLevel, matches);
                Assert.True(engine.SeeResults());
                await store.SaveAsync(engine.Progress);

                var loaded = await store.LoadAsync(_catalog);
                Assert.Equal(ProgressLoadStatus.Loaded, loaded.Status);
                engine = new GameEngine(_catalog, loaded.Progress);
                Assert.Equal(RoundPhase.Complete, engine.Resume()!.Phase);
                Assert.Equal(100, engine.Progress.GetBestScore(level, mode));
                Assert.Contains(level, engine.Progress.ClassicCompletedLevels);
                Assert.Equal(Math.Min(level + 1, QuestionCatalog.LevelCount), engine.Progress.HighestUnlockedLevel);
            }
        }

        Assert.Equal(QuestionCatalog.LevelCount * QuestionCatalog.QuestionsPerLevel, engine.Progress.DistinctTermsSeen);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
