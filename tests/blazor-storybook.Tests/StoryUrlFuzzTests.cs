using System.Globalization;
using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryUrlFuzzTests
{
    private const int Seed = 20240917;

    private const string IdFirstChars = "abcdefghijklmnopqrstuvwxyz0123456789";
    private const string IdChars = "abcdefghijklmnopqrstuvwxyz0123456789_-";

    private static readonly double[] Scales = { 1.0, 1.5, 2.0, 0.75, 3.0, 1.25 };

    private static readonly char[] ParseAlphabet =
    {
        '/', '?', '&', '=', '#', '%', '+', '.', '-', '_', 'a', 'z', 'A', '0', '9', ' ', '\0', '\t',
        'é', 'K', 'K', '\uD800', 'w', 'h', 'd', 'p', 'r',
    };

    [Fact]
    public void ForStory_ThenTryParse_RoundTrips()
    {
        string[] basePaths = { "/", "/storybook", "docs/sb/", " /a/b " };
        var rng = new Random(Seed);

        for (int i = 0; i < 2000; i++)
        {
            string basePath = basePaths[i % basePaths.Length];
            var storyUrl = new StoryUrl(new StorybookOptions { BasePath = basePath });
            string id = RandomId(rng);
            Viewport? viewport = i % 5 == 0 ? null : RandomViewport(rng);

            AssertRoundTrip(storyUrl, basePath, id, viewport);
        }
    }

    [Fact]
    public void ForStory_ThenTryParse_RoundTrips_UnderTurkishAndGermanCulture()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        var rng = new Random(Seed);

        try
        {
            foreach (string cultureName in new[] { "tr-TR", "de-DE" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

                for (int i = 0; i < 200; i++)
                {
                    var storyUrl = new StoryUrl(new StorybookOptions { BasePath = "/storybook" });
                    string id = RandomId(rng);
                    Viewport viewport = RandomViewport(rng);
                    string url = storyUrl.ForStory(id, viewport);
                    string context = $"culture={cultureName} {Describe("/storybook", id, viewport, url)}";

                    Assert.True(!url.Contains(',', StringComparison.Ordinal), context);

                    if (viewport.DeviceScaleFactor == 1.5)
                    {
                        Assert.True(url.Contains("dpr=1.5", StringComparison.Ordinal), context);
                    }

                    AssertRoundTrip(storyUrl, "/storybook", id, viewport);
                }
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void TryParse_ArbitraryInput_NeverThrows()
    {
        var storyUrl = new StoryUrl(new StorybookOptions { BasePath = "/storybook" });
        var rng = new Random(Seed);

        for (int i = 0; i < 5000; i++)
        {
            int length = rng.Next(0, 81);
            var chars = new char[length];

            for (int j = 0; j < length; j++)
            {
                chars[j] = ParseAlphabet[rng.Next(ParseAlphabet.Length)];
            }

            string input = new string(chars);

            if (rng.Next(2) == 0)
            {
                input = "/storybook/story/" + input;
            }

            string? storyId = null;
            Viewport? viewport = null;
            bool parsed = false;
            Exception? exception = Record.Exception(() => parsed = storyUrl.TryParse(input, out storyId, out viewport));
            string context = $"input=\"{Escape(input)}\"";

            Assert.True(exception is null, $"{context} threw {exception}");

            if (parsed)
            {
                Assert.True(StoryId.IsValid(storyId), $"{context} returned invalid storyId \"{Escape(storyId ?? "<null>")}\"");
                Assert.True(storyId == StoryId.Normalize(storyId!), $"{context} returned non-normalized storyId \"{Escape(storyId!)}\"");
            }
            else
            {
                Assert.True(storyId is null && viewport is null, $"{context} returned false but set out values");
            }
        }
    }

    [Theory]
    [InlineData("/storybook/story/a%", false, null)]
    [InlineData("/storybook/story/%zz", false, null)]
    [InlineData("/storybook/story/a%2Fb", true, "a/b")]
    [InlineData("/storybook/story/a%2F%2Fb", true, "a/b")]
    [InlineData("/storybook/story/a%00b", false, null)]
    public void TryParse_MalformedPercentEscapes_ReturnFalseOrValid(string input, bool expectedParsed, string? expectedId)
    {
        var storyUrl = new StoryUrl(new StorybookOptions { BasePath = "/storybook" });

        bool parsed = storyUrl.TryParse(input, out string? storyId, out Viewport? viewport);

        Assert.True(parsed == expectedParsed, $"input=\"{Escape(input)}\" expected parsed={expectedParsed} but was {parsed}");
        Assert.True(storyId == expectedId, $"input=\"{Escape(input)}\" expected storyId={expectedId ?? "<null>"} but was {storyId ?? "<null>"}");
        Assert.Null(viewport);
    }

    [Theory]
    [InlineData("/storybook/story/button?w=99999999999&h=1")]
    [InlineData("/storybook/story/button?w=1&h=1&dpr=1e400")]
    [InlineData("/storybook/story/button?w=1&h=1&dpr=NaN")]
    [InlineData("/storybook/story/button?w=+5&h=5")]
    [InlineData("/storybook/story/button?w=٥&h=5")]
    public void TryParse_HugeNumbers_ReturnFalse(string input)
    {
        var storyUrl = new StoryUrl(new StorybookOptions { BasePath = "/storybook" });

        bool parsed = storyUrl.TryParse(input, out string? storyId, out Viewport? viewport);

        Assert.True(!parsed, $"input=\"{Escape(input)}\" unexpectedly parsed");
        Assert.Null(storyId);
        Assert.Null(viewport);
    }

    [Fact]
    public void TryParse_DuplicateKeys_FirstWins()
    {
        var storyUrl = new StoryUrl(new StorybookOptions { BasePath = "/storybook" });

        bool parsed = storyUrl.TryParse("/storybook/story/button?w=10&h=20&w=30", out _, out Viewport? viewport);

        Assert.True(parsed, "input=\"/storybook/story/button?w=10&h=20&w=30\" did not parse");
        Assert.Equal(new Viewport(10, 20), viewport);
    }

    private static void AssertRoundTrip(StoryUrl storyUrl, string basePath, string id, Viewport? viewport)
    {
        string url = storyUrl.ForStory(id, viewport);
        string context = Describe(basePath, id, viewport, url);

        bool parsed = storyUrl.TryParse(url, out string? storyId, out Viewport? parsedViewport);

        Assert.True(parsed, context);
        Assert.True(storyId == id, $"{context} parsed storyId \"{storyId}\"");
        Assert.True(parsedViewport == viewport, $"{context} parsed viewport {parsedViewport}");
    }

    private static string RandomId(Random rng)
    {
        int segmentCount = rng.Next(1, 6);
        var segments = new string[segmentCount];

        for (int i = 0; i < segmentCount; i++)
        {
            int tailLength = rng.Next(0, 12);
            var chars = new char[tailLength + 1];
            chars[0] = IdFirstChars[rng.Next(IdFirstChars.Length)];

            for (int j = 1; j <= tailLength; j++)
            {
                chars[j] = IdChars[rng.Next(IdChars.Length)];
            }

            segments[i] = new string(chars);
        }

        return string.Join('/', segments);
    }

    private static Viewport RandomViewport(Random rng)
    {
        int width = rng.Next(1, 10001);
        int height = rng.Next(1, 10001);
        double scale = Scales[rng.Next(Scales.Length)];

        return new Viewport(width, height, scale);
    }

    private static string Describe(string basePath, string id, Viewport? viewport, string url) =>
        $"basePath=\"{Escape(basePath)}\" id=\"{id}\" viewport={viewport?.ToString() ?? "<null>"} url=\"{Escape(url)}\"";

    private static string Escape(string value) =>
        string.Concat(value.Select(c => c is >= ' ' and <= '~' ? c.ToString() : $"\\u{(int)c:X4}"));
}
