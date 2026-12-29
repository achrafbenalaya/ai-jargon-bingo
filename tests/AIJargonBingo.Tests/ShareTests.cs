using System.Runtime.InteropServices;
using AIJargonBingo.Core;
using AIJargonBingo_App.Services;

namespace AIJargonBingo.Tests;

public sealed class ShareTests
{
    [Theory]
    [InlineData(GameMode.Classic, "AI basics", "Classic", "Hints: 1", "Can you beat my score?")]
    [InlineData(GameMode.FullBoard, "AI basics", "Full board", "Hints: 1", "Can you beat my score?")]
    [InlineData(GameMode.Classic, "Bases de l’IA", "Classique", "Aides : 1", "Peux-tu battre mon score ?")]
    [InlineData(GameMode.FullBoard, "Bases de l’IA", "Grille complète", "Aides : 1", "Peux-tu battre mon score ?")]
    public void TextIncludesScoreHintsAndBoardWithoutUnconfiguredStoreUrl(
        GameMode mode, string level, string modeName, string hints, string challenge)
    {
        var round = new RoundState
        {
            Mode = mode, HintsUsed = 1,
            TileIds = Enumerable.Range(1, 9).Select(i => $"q{i}").ToList(),
            MatchedIds = ["q1", "q3", "q5"]
        };
        var text = ShareContent.Build(round, level, modeName, hints, "Legend", challenge, null);
        Assert.Contains($"{level} · {modeName} · 95/100", text);
        Assert.Contains(hints, text);
        Assert.Contains($"■ □ ■{Environment.NewLine}□ ■ □{Environment.NewLine}□ □ □", text);
        Assert.Contains(challenge, text);
        Assert.DoesNotContain("http", text);
    }

    [Fact]
    public void OnlyWellFormedStoreIdCanBeUsed()
    {
        Assert.Equal("https://apps.microsoft.com/detail/9ABCDEFGHIJK", ShareContent.StoreUrl("9ABCDEFGHIJK"));
        Assert.Null(ShareContent.StoreUrl(null));
        Assert.Throws<ArgumentException>(() => ShareContent.StoreUrl("../../../bad"));
        Assert.Throws<ArgumentException>(() => ShareContent.StoreUrl(""));
        var round = new RoundState { TileIds = Enumerable.Range(1, 9).Select(i => $"q{i}").ToList() };
        var text = ShareContent.Build(round, "Level 1", "Classic", "Hints: 0", "Legend", "Challenge", "9ABCDEFGHIJK");
        Assert.EndsWith("https://apps.microsoft.com/detail/9ABCDEFGHIJK", text);
    }

    [Fact]
    public void ZeroScoreAppearsInShareText()
    {
        var round = new RoundState
        {
            TotalErrors = 10,
            TileIds = Enumerable.Range(1, 9).Select(i => $"q{i}").ToList()
        };
        var text = ShareContent.Build(round, "Level 1", "Classic", "Hints: 0", "Legend", "Challenge", null);
        Assert.Contains("Classic · 0/100", text);
    }

    [Fact]
    public async Task ClipboardFailureAndCancelledPickerAreReported()
    {
        Assert.Equal(ShareActionResult.Failed,
            await ShareAction.RunAsync(() => throw new COMException("clipboard unavailable")));
        Assert.Equal(ShareActionResult.Cancelled,
            await ShareAction.RunAsync(() => Task.FromResult(false), falseIsCancellation: true));
        Assert.Equal(ShareActionResult.Failed,
            await ShareAction.RunAsync(() => Task.FromResult(false)));
        Assert.Equal(ShareActionResult.Failed,
            await ShareAction.RunAsync(() => Task.FromException<bool>(new IOException("network unavailable"))));
        Assert.Equal(ShareActionResult.Succeeded,
            await ShareAction.RunAsync(() => Task.FromResult(true)));
    }

    [Theory]
    [InlineData(ShareContent.LinkedInUrl, "www.linkedin.com", "/feed/")]
    [InlineData(ShareContent.XUrl, "x.com", "/compose/post")]
    public void SocialLinksContainNoResultOrQuery(string value, string host, string path)
    {
        var uri = new Uri(value);
        Assert.Equal(Uri.UriSchemeHttps, uri.Scheme);
        Assert.Equal(host, uri.Host);
        Assert.Equal(path, uri.AbsolutePath);
        Assert.Equal("", uri.Query);
    }
}
