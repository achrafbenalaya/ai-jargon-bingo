using System.Text.Json;
using System.Text.Json.Nodes;
using AIJargonBingo.Core;

namespace AIJargonBingo_App.Services;

public enum ProgressLoadStatus
{
    Loaded,
    New,
    InvalidRound,
    Corrupt,
    Unavailable,
    UnsupportedVersion
}

public sealed record ProgressLoadResult(PlayerProgress Progress, ProgressLoadStatus Status, string? Detail = null);

public sealed class LocalProgressStore(string directory)
{
    private readonly string _path = Path.Combine(directory, "progress.json");
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public async Task<ProgressLoadResult> LoadAsync(QuestionCatalog catalog)
    {
        string json;
        try
        {
            json = await File.ReadAllTextAsync(_path);
        }
        catch (FileNotFoundException)
        {
            return new(new PlayerProgress(), ProgressLoadStatus.New);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new(new PlayerProgress(), ProgressLoadStatus.Unavailable, exception.Message);
        }

        PlayerProgress? progress;
        string? invalidRound = null;
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("schemaVersion", out var schema) ||
                schema.ValueKind != JsonValueKind.Number ||
                !schema.TryGetInt32(out var version))
                throw new JsonException("Missing schema version.");
            if (version != 1)
                return new(new PlayerProgress(), ProgressLoadStatus.UnsupportedVersion, version.ToString());
            var root = document.RootElement;
            string[] required = ["contentVersion", "language", "theme", "highestUnlockedLevel", "bestClassic",
                "bestFull", "classicCompletedLevels", "seenIds", "guidedClassicRoundPlayed", "activeRound"];
            if (required.Any(name => !root.TryGetProperty(name, out _)))
                throw new JsonException("Missing progress fields.");

            var savedRound = root.GetProperty("activeRound");
            var progressNode = JsonNode.Parse(json)!.AsObject();
            progressNode.Remove("activeRound");
            progress = progressNode.Deserialize(BingoJsonContext.Default.PlayerProgress);
            if (progress is null || !IsValidProgress(progress, catalog))
                throw new JsonException("Invalid progress values.");

            if (!root.TryGetProperty("welcomeDismissed", out _))
                progress.WelcomeDismissed = true;

            if (progress.ClassicCompletedLevels.Contains(5))
                progress.HighestUnlockedLevel = Math.Max(progress.HighestUnlockedLevel, 6);

            if (savedRound.ValueKind != JsonValueKind.Null)
            {
                string[] roundFields = ["level", "mode", "seed", "tileIds", "clueOrder", "currentClueIndex",
                    "matchedIds", "wrongIdsThisClue", "totalErrors", "hintsUsed", "hintUsed", "phase",
                    "pendingTermId", "pendingIsCorrect", "resultsCommitted"];
                try
                {
                    if (savedRound.ValueKind != JsonValueKind.Object ||
                        roundFields.Any(name => !savedRound.TryGetProperty(name, out _)))
                        throw new JsonException("Missing or invalid round fields.");
                    progress.ActiveRound = savedRound.Deserialize(BingoJsonContext.Default.RoundState)
                        ?? throw new JsonException("Invalid saved round.");
                }
                catch (JsonException exception)
                {
                    invalidRound = exception.Message;
                }
            }
        }
        catch (JsonException exception)
        {
            try
            {
                var quarantine = $"{_path}.corrupt-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}";
                File.Move(_path, quarantine);
                return new(new PlayerProgress(), ProgressLoadStatus.Corrupt, quarantine);
            }
            catch (Exception quarantineError) when (quarantineError is IOException or UnauthorizedAccessException)
            {
                return new(new PlayerProgress(), ProgressLoadStatus.Unavailable, $"{exception.Message} {quarantineError.Message}");
            }
        }

        if (invalidRound is not null)
            return new(progress, ProgressLoadStatus.InvalidRound, invalidRound);

        if (progress.ActiveRound is { } round)
        {
            try
            {
                if (round.TileIds is null || round.ClueOrder is null ||
                    round.MatchedIds is null || round.WrongIdsThisClue is null)
                    throw new InvalidDataException("A saved round collection is missing.");
                new GameEngine(catalog, progress).Resume();
            }
            catch (InvalidDataException exception)
            {
                progress.ActiveRound = null;
                return new(progress, ProgressLoadStatus.InvalidRound, exception.Message);
            }
        }

        return new(progress, ProgressLoadStatus.Loaded);
    }

    public async Task SaveAsync(PlayerProgress progress)
    {
        var snapshot = JsonSerializer.Serialize(progress, BingoJsonContext.Default.PlayerProgress);
        await _writeLock.WaitAsync();
        try
        {
            var temp = _path + ".tmp";
            await File.WriteAllTextAsync(temp, snapshot);
            File.Move(temp, _path, true);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private static bool IsValidProgress(PlayerProgress progress, QuestionCatalog catalog)
    {
        if (progress.SchemaVersion != 1 || progress.ContentVersion != "1" ||
            progress.Language is not ("en-US" or "fr-FR") ||
            progress.Theme is not ("System" or "Light" or "Dark") ||
            progress.HighestUnlockedLevel is < 1 or > QuestionCatalog.LevelCount ||
            progress.BestClassic is null || progress.BestFull is null ||
            progress.SeenIds is null || progress.ClassicCompletedLevels is null)
            return false;

        var ids = catalog.Questions.Select(question => question.Id).ToHashSet(StringComparer.Ordinal);
        return ValidScores(progress.BestClassic) && ValidScores(progress.BestFull) &&
            progress.SeenIds.All(ids.Contains) &&
            progress.ClassicCompletedLevels.All(level => level is >= 1 and <= QuestionCatalog.LevelCount);
    }

    private static bool ValidScores(Dictionary<int, int?> scores) =>
        scores.All(pair => pair.Key is >= 1 and <= QuestionCatalog.LevelCount &&
            (pair.Value is null or >= 0 and <= 100));
}
