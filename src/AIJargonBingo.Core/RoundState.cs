using System.Text.Json.Serialization;

namespace AIJargonBingo.Core;

public sealed class RoundState
{
    public int Level { get; set; }
    public GameMode Mode { get; set; }
    public int? Seed { get; set; }
    public List<string> TileIds { get; set; } = [];
    public List<string> ClueOrder { get; set; } = [];
    public int CurrentClueIndex { get; set; }
    public List<string> MatchedIds { get; set; } = [];
    public List<string> WrongIdsThisClue { get; set; } = [];
    public List<string> RetriedClueIds { get; set; } = [];
    public int TotalErrors { get; set; }
    public int HintsUsed { get; set; }
    public bool HintUsed { get; set; }
    public RoundPhase Phase { get; set; } = RoundPhase.Asking;
    public string? PendingTermId { get; set; }
    public bool? PendingIsCorrect { get; set; }
    public bool ResultsCommitted { get; set; }
    public bool HasPreviousBestSnapshot { get; set; }
    public int? PreviousBest { get; set; }

    [JsonIgnore]
    public int Score => (int)Math.Clamp(100L - ((long)TotalErrors * 10) - ((long)HintsUsed * 5), 0L, 100L);
}
