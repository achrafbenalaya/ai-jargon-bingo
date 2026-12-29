using System.Runtime.InteropServices;
using System.Text;
using AIJargonBingo.Core;

namespace AIJargonBingo_App.Services;

public static class ShareContent
{
    // Set only after the actual Store listing has been verified.
    public const string? VerifiedStoreProductId = null;
    public const string LinkedInUrl = "https://www.linkedin.com/feed/";
    public const string XUrl = "https://x.com/compose/post";

    public static string Build(RoundState round, string level, string mode, string hints, string legend, string challenge, string? storeProductId)
    {
        var matched = round.MatchedIds.ToHashSet(StringComparer.Ordinal);
        var text = new StringBuilder()
            .AppendLine("AI Jargon Bingo")
            .AppendLine($"{level} · {mode} · {round.Score}/100")
            .AppendLine(hints);
        for (var row = 0; row < 3; row++)
        {
            text.AppendLine(string.Join(" ", round.TileIds.Skip(row * 3).Take(3)
                .Select(id => matched.Contains(id) ? "■" : "□")));
        }
        text.AppendLine(legend).Append(challenge);
        var url = StoreUrl(storeProductId);
        if (url is not null) text.AppendLine().Append(url);
        return text.ToString();
    }

    public static string? StoreUrl(string? productId)
    {
        if (productId is null) return null;
        if (productId.Length != 12 || productId.Any(c => !char.IsAsciiLetterOrDigit(c)))
            throw new ArgumentException("Store product ID must contain exactly 12 ASCII letters or digits.", nameof(productId));
        return $"https://apps.microsoft.com/detail/{productId}";
    }
}

public enum ShareActionResult { Succeeded, Cancelled, Failed }

public static class ShareAction
{
    public static async Task<ShareActionResult> RunAsync(Func<Task<bool>> action, bool falseIsCancellation = false)
    {
        try
        {
            return await action() ? ShareActionResult.Succeeded :
                falseIsCancellation ? ShareActionResult.Cancelled : ShareActionResult.Failed;
        }
        catch (Exception exception) when (exception is COMException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return ShareActionResult.Failed;
        }
    }
}
