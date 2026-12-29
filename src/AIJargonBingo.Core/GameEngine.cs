namespace AIJargonBingo.Core;

public sealed class GameEngine
{
    private static readonly int[][] ClassicWinningLines =
    [
        [0, 1, 2],
        [3, 4, 5],
        [6, 7, 8],
        [0, 3, 6],
        [1, 4, 7],
        [2, 5, 8],
        [0, 4, 8],
        [2, 4, 6]
    ];

    private readonly QuestionCatalog _catalog;
    private readonly Func<int?, IRandomSource> _randomSourceFactory;

    public GameEngine(
        QuestionCatalog catalog,
        PlayerProgress? progress = null,
        Func<int?, IRandomSource>? randomSourceFactory = null)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        Progress = progress ?? new PlayerProgress();
        _randomSourceFactory = randomSourceFactory
            ?? (seed => new SeededRandomSource(seed ?? Random.Shared.Next()));
    }

    public PlayerProgress Progress { get; }
    public RoundState? ActiveRound => Progress.ActiveRound;
    public int Score => ActiveRound?.Score ?? 0;
    public Question? CurrentClue => GetQuestionAt(ActiveRound?.CurrentClueIndex);
    public Question? FeedbackQuestion => ActiveRound?.PendingTermId is { } id ? _catalog.GetById(id) : null;

    public RoundState Start(int level, GameMode mode, int? seed = null)
    {
        var levelQuestions = _catalog.GetLevel(level);
        if (mode is not (GameMode.Classic or GameMode.FullBoard))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        if (level > Progress.HighestUnlockedLevel)
        {
            throw new InvalidOperationException($"Level {level} is locked.");
        }

        if (mode == GameMode.FullBoard && !Progress.ClassicCompletedLevels.Contains(level))
        {
            throw new InvalidOperationException("Full board is available only after completing the level in Classic mode.");
        }

        if (Progress.ActiveRound is { Phase: not RoundPhase.Complete })
        {
            throw new InvalidOperationException("An unfinished round must be resumed or explicitly abandoned before starting another.");
        }

        var fileOrderIds = levelQuestions.Select(question => question.Id).ToList();
        var guidedRound = level == 1 && mode == GameMode.Classic && !Progress.GuidedClassicRoundPlayed;
        List<string> tileIds;
        List<string> clueOrder;

        if (guidedRound)
        {
            tileIds = fileOrderIds.ToList();
            clueOrder = fileOrderIds.ToList();
            Progress.GuidedClassicRoundPlayed = true;
        }
        else
        {
            var random = _randomSourceFactory(seed)
                ?? throw new InvalidOperationException("The random source factory returned null.");
            tileIds = fileOrderIds.ToList();
            clueOrder = fileOrderIds.ToList();
            Shuffle(tileIds, random);
            Shuffle(clueOrder, random);
        }

        var round = new RoundState
        {
            Level = level,
            Mode = mode,
            Seed = seed,
            TileIds = tileIds,
            ClueOrder = clueOrder,
            HasPreviousBestSnapshot = true,
            PreviousBest = Progress.GetBestScore(level, mode)
        };
        Progress.ActiveRound = round;
        return round;
    }

    public RoundState? Resume()
    {
        if (ActiveRound is not { } round)
        {
            return null;
        }

        ValidateRound(round);
        return round;
    }

    public SelectionOutcome Select(string termId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(termId);
        if (ActiveRound is not { Phase: RoundPhase.Asking } round)
        {
            return SelectionOutcome.Ignored;
        }

        if (!round.TileIds.Contains(termId, StringComparer.Ordinal))
        {
            throw new ArgumentException($"Term ID '{termId}' is not on this board.", nameof(termId));
        }

        if (round.MatchedIds.Contains(termId, StringComparer.Ordinal) ||
            round.WrongIdsThisClue.Contains(termId, StringComparer.Ordinal))
        {
            return SelectionOutcome.Ignored;
        }

        var isCorrect = StringComparer.Ordinal.Equals(termId, round.ClueOrder[round.CurrentClueIndex]);
        round.PendingTermId = termId;
        round.PendingIsCorrect = isCorrect;
        round.Phase = RoundPhase.Explained;

        if (isCorrect)
        {
            round.MatchedIds.Add(termId);
            Progress.RecordMatch(termId);
            return SelectionOutcome.Correct;
        }

        round.WrongIdsThisClue.Add(termId);
        round.TotalErrors++;
        var clueId = round.ClueOrder[round.CurrentClueIndex];
        if (!round.RetriedClueIds.Contains(clueId, StringComparer.Ordinal))
            round.RetriedClueIds.Add(clueId);
        return SelectionOutcome.Incorrect;
    }

    public bool Hint()
    {
        if (ActiveRound is not { Phase: RoundPhase.Asking, HintUsed: false } round)
        {
            return false;
        }

        round.HintUsed = true;
        round.HintsUsed++;
        return true;
    }

    public bool Next()
    {
        if (ActiveRound is not { Phase: RoundPhase.Explained } round)
        {
            return false;
        }

        if (round.PendingIsCorrect == false)
        {
            ClearPendingFeedback(round);
            round.Phase = RoundPhase.Asking;
            return true;
        }

        if (round.PendingIsCorrect != true || IsWin() || round.CurrentClueIndex >= round.ClueOrder.Count - 1)
        {
            return false;
        }

        round.CurrentClueIndex++;
        round.WrongIdsThisClue.Clear();
        round.HintUsed = false;
        ClearPendingFeedback(round);
        round.Phase = RoundPhase.Asking;
        return true;
    }

    public bool SeeResults()
    {
        if (ActiveRound is not { } round ||
            round.Phase != RoundPhase.Explained ||
            round.PendingIsCorrect != true ||
            !IsWin())
        {
            return false;
        }

        round.Phase = RoundPhase.Complete;
        round.ResultsCommitted = true;
        Progress.RecordCompletion(round);
        return true;
    }

    public bool IsWin()
    {
        if (ActiveRound is not { } round)
        {
            return false;
        }

        if (round.Mode == GameMode.FullBoard)
        {
            return round.MatchedIds.Count == QuestionCatalog.QuestionsPerLevel;
        }

        var matched = new HashSet<string>(round.MatchedIds, StringComparer.Ordinal);
        return ClassicWinningLines.Any(line => line.All(position =>
            position < round.TileIds.Count && matched.Contains(round.TileIds[position])));
    }

    public IReadOnlyList<int> WinningPositions()
    {
        if (ActiveRound is not { } round || !IsWin()) return [];
        if (round.Mode == GameMode.FullBoard) return Enumerable.Range(0, round.TileIds.Count).ToArray();
        var matched = round.MatchedIds.ToHashSet(StringComparer.Ordinal);
        return ClassicWinningLines.First(line => line.All(position => matched.Contains(round.TileIds[position]))).ToArray();
    }

    public bool AbandonActiveRound()
    {
        if (ActiveRound is null || ActiveRound.Phase == RoundPhase.Complete)
        {
            return false;
        }

        Progress.ActiveRound = null;
        return true;
    }

    private Question? GetQuestionAt(int? index)
    {
        if (ActiveRound is not { } round || index is null || index < 0 || index >= round.ClueOrder.Count)
        {
            return null;
        }

        return _catalog.GetById(round.ClueOrder[index.Value]);
    }

    private void ValidateRound(RoundState round)
    {
        if (round.Level is < 1 or > QuestionCatalog.LevelCount ||
            round.Mode is not (GameMode.Classic or GameMode.FullBoard) ||
            round.Phase is not (RoundPhase.Asking or RoundPhase.Explained or RoundPhase.Complete))
        {
            throw new InvalidDataException("The saved round has invalid level, mode, or phase values.");
        }

        var ids = _catalog.GetLevel(round.Level).Select(question => question.Id).ToHashSet(StringComparer.Ordinal);
        if (!IsPermutation(round.TileIds, ids) || !IsPermutation(round.ClueOrder, ids))
        {
            throw new InvalidDataException("Saved tile and clue orders must be permutations of the level's question IDs.");
        }

        if (round.CurrentClueIndex < 0 || round.CurrentClueIndex >= round.ClueOrder.Count ||
            round.TotalErrors < 0 ||
            round.TotalErrors > QuestionCatalog.QuestionsPerLevel * (QuestionCatalog.QuestionsPerLevel - 1) ||
            round.HintsUsed < 0 ||
            round.HintsUsed > QuestionCatalog.QuestionsPerLevel)
        {
            throw new InvalidDataException("The saved round has invalid counters or clue index.");
        }

        if (round.RetriedClueIds is null || round.RetriedClueIds.Distinct(StringComparer.Ordinal).Count() != round.RetriedClueIds.Count ||
            round.RetriedClueIds.Any(id => !ids.Contains(id)) ||
            round.PreviousBest is < 0 or > 100)
            throw new InvalidDataException("The saved round has invalid retry or personal-best information.");

        var matched = round.MatchedIds.ToHashSet(StringComparer.Ordinal);
        var wrong = round.WrongIdsThisClue.ToHashSet(StringComparer.Ordinal);
        if (matched.Count != round.MatchedIds.Count ||
            wrong.Count != round.WrongIdsThisClue.Count ||
            !matched.IsSubsetOf(ids) ||
            !wrong.IsSubsetOf(ids) ||
            matched.Overlaps(wrong) ||
            round.TotalErrors < wrong.Count ||
            (round.HintUsed && round.HintsUsed == 0))
        {
            throw new InvalidDataException("The saved round has invalid match, penalty, or hint state.");
        }

        if (round.Phase == RoundPhase.Asking &&
            (round.PendingTermId is not null || round.PendingIsCorrect is not null))
        {
            throw new InvalidDataException("An asking round cannot contain pending feedback.");
        }

        if (round.Phase is RoundPhase.Explained or RoundPhase.Complete)
        {
            if (round.PendingTermId is null || round.PendingIsCorrect is null)
            {
                throw new InvalidDataException("An explained round must retain its pending feedback.");
            }

            var currentClueId = round.ClueOrder[round.CurrentClueIndex];
            var pendingIsMatched = matched.Contains(round.PendingTermId);
            var pendingIsWrong = wrong.Contains(round.PendingTermId);
            if (round.PendingIsCorrect == true &&
                (!StringComparer.Ordinal.Equals(round.PendingTermId, currentClueId) || !pendingIsMatched))
            {
                throw new InvalidDataException("Saved correct feedback does not match the current clue.");
            }

            if (round.PendingIsCorrect == false && (pendingIsMatched || !pendingIsWrong))
            {
                throw new InvalidDataException("Saved incorrect feedback is not recorded as a wrong tile.");
            }
        }

        var expectedMatchedCount = round.CurrentClueIndex +
            (round.PendingIsCorrect == true ? 1 : 0);
        if (round.MatchedIds.Count != expectedMatchedCount)
        {
            throw new InvalidDataException("The saved match count does not agree with the clue position.");
        }

        if (round.ResultsCommitted != (round.Phase == RoundPhase.Complete) ||
            (round.Phase == RoundPhase.Complete && !IsWin()))
        {
            throw new InvalidDataException("Saved results must be committed exactly once after a winning round.");
        }
    }

    private static bool IsPermutation(IEnumerable<string> values, HashSet<string> expected)
    {
        var array = values.ToArray();
        return array.Length == expected.Count &&
            array.Distinct(StringComparer.Ordinal).Count() == array.Length &&
            array.All(expected.Contains);
    }

    private static void ClearPendingFeedback(RoundState round)
    {
        round.PendingTermId = null;
        round.PendingIsCorrect = null;
    }

    private static void Shuffle(List<string> values, IRandomSource random)
    {
        for (var index = values.Count - 1; index > 0; index--)
        {
            var otherIndex = random.Next(index + 1);
            if (otherIndex < 0 || otherIndex > index)
            {
                throw new InvalidOperationException("The random source returned an out-of-range index.");
            }

            (values[index], values[otherIndex]) = (values[otherIndex], values[index]);
        }
    }
}
