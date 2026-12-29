using System.Text.Json.Serialization;

namespace AIJargonBingo.Core;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    WriteIndented = true)]
[JsonSerializable(typeof(Question[]))]
[JsonSerializable(typeof(PlayerProgress))]
[JsonSerializable(typeof(RoundState))]
public partial class BingoJsonContext : JsonSerializerContext;
