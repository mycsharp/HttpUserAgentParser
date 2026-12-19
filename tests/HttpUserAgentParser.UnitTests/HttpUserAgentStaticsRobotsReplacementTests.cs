// Copyright © https://myCSharp.de - all rights reserved

using System.Collections;
using System.Diagnostics.Metrics;
using MyCSharp.HttpUserAgentParser.Providers;
using MyCSharp.HttpUserAgentParser.Telemetry;
using MyCSharp.HttpUserAgentParser.TestHelpers;
using MyCSharp.HttpUserAgentParser.UnitTests.Telemetry;
using Xunit;

namespace MyCSharp.HttpUserAgentParser.UnitTests;

/// <summary>
/// <see cref="HttpUserAgentStatics.SetRobots"/> changes process-wide state, so these tests run in the non-parallel collection
/// and restore the default robots afterwards.
/// </summary>
[Collection(TelemetryCollection.Name)]
public sealed class HttpUserAgentStaticsRobotsReplacementTests : IDisposable
{
    private const string Chrome = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Safari/537.36";

    public void Dispose() => HttpUserAgentRules.SetRobotSet(HttpUserAgentRules.DefaultRobotSet);

    [Fact]
    public void Utf8_Provider_Uses_The_Same_Rule_Snapshot_As_Character_Input()
    {
        HttpUserAgentParserDefaultProvider global = new();
        HttpUserAgentParserDefaultProvider local = HttpUserAgentParserDefaultProvider.Create(HttpUserAgentRobotSet.Create([("Böt Agent", "Local")]));
        const string Header = "BÖT+Agent Chrome/1";
        ReadOnlySpan<byte> bytes = "BÖT+Agent Chrome/1"u8;
        HttpUserAgentStatics.SetRobots([("Böt Agent", "Global")]);
        Assert.Equal("Global", global.ParseUtf8(bytes).Name);
        Assert.Equal("Local", local.ParseUtf8(bytes).Name);
        Assert.Equal(local.Parse(Header), local.ParseUtf8(bytes).ToHttpUserAgentInformation());

        HttpUserAgentStatics.SetRobots([]);
        Assert.Equal("Chrome", global.ParseUtf8(bytes).Name);
        Assert.Equal("Local", local.ParseUtf8(bytes).Name);
    }

    [Fact]
    public void Utf8_Preserves_Custom_Rule_Priority_And_Borrowed_Metadata()
    {
        HttpUserAgentStatics.SetRobots([("C++Bot", "Literal"), ("C  Bot", "Spaces"), ("Böt Agent", "Unicode")]);
        HttpUserAgentUtf8Information literal = HttpUserAgentParser.ParseUtf8("Chrome/1+C++Bot"u8);
        Assert.Equal("Literal", literal.Name);
        Assert.Equal(HttpUserAgentParser.Parse("Chrome/1+C++Bot"), literal.ToHttpUserAgentInformation());
        Assert.Equal(HttpUserAgentParser.Parse("BÖT+Agent"), HttpUserAgentParser.ParseUtf8("BÖT+Agent"u8).ToHttpUserAgentInformation());
        HttpUserAgentStatics.SetRobots([("C  Bot", "Spaces"), ("C++Bot", "Literal")]);
        Assert.Equal("Spaces", HttpUserAgentParser.ParseUtf8("C++Bot"u8).Name);
        Assert.Equal("Literal", literal.ToHttpUserAgentInformation().Name);
        Assert.Null(literal.RobotOperator);
    }

    [Fact]
    public void Metadata_Follows_The_Winning_Rule_Across_Replacements()
    {
        const string Header = "Googlebot/2.1";
        HttpUserAgentParserCachedProvider provider = new();
        HttpUserAgentSpanInformation original = HttpUserAgentParser.ParseSpan(Header);
        HttpUserAgentInformation cached = provider.Parse(Header);
        Assert.Equal("Google", cached.RobotOperator);

        HttpUserAgentStatics.SetRobots([("googlebot", "Googlebot")]);
        HttpUserAgentInformation custom = provider.Parse(Header);
        Assert.True(custom.IsRobot());
        Assert.Equal(cached.Name, custom.Name);
        Assert.NotEqual(cached, custom);
        Assert.Equal(HttpUserAgentRobotCategory.Unknown, custom.RobotCategory);
        Assert.Null(custom.RobotOperator);
        Assert.Equal(cached, original.ToHttpUserAgentInformation());

        HttpUserAgentStatics.SetRobots([.. HttpUserAgentStatics.DefaultRobots, ("GPTBot/", "GPTBot"), ("C++Bot", "Googlebot")]);
        Assert.Equal(cached, provider.Parse(Header));
        Assert.Equal("OpenAI", provider.Parse("GPTBot/1").RobotOperator);
        Assert.Null(provider.Parse("NotGPTBot/1").RobotOperator);
        Assert.Null(provider.Parse("C++Bot").RobotOperator);
        Assert.Equal("Google", provider.Parse("C++Bot Googlebot").RobotOperator);
    }

    [Fact]
    public void Default_Span_Provider_Follows_Replacements_And_Preserves_Literal_Plus_Priority()
    {
        HttpUserAgentParserDefaultProvider provider = new();
        const string Header = "Reader+Bot C++Bot Chrome/1";
        HttpUserAgentStatics.SetRobots([("Other", "Unused"), ("C++Bot", "First"), ("Reader+Bot", "Second")]);
        Assert.Equal("First", provider.ParseSpan(Header).Name);
        Assert.Equal("Second", provider.ParseSpan("Reader+Bot").Name);

        HttpUserAgentStatics.SetRobots([("Reader Bot", "Decoded")]);
        Assert.Equal("Decoded", provider.ParseSpan(Header).Name);
        Assert.Equal(provider.Parse(Header), provider.ParseSpan(Header).ToHttpUserAgentInformation());
    }

    [Theory]
    [InlineData("AhrefsBot", "Ahrefs", false)]
    [InlineData("lycos", "Lycos", true)]
    public void Equality_Depends_On_Public_Metadata_Not_Rule_Ids(string key, string name, bool equal)
    {
        HttpUserAgentInformation original = HttpUserAgentParser.Parse(key);
        HttpUserAgentStatics.SetRobots([(key, name)]);
        HttpUserAgentInformation custom = HttpUserAgentParser.Parse(key);

        Assert.Equal(HttpUserAgentRobotCategory.Unknown, original.RobotCategory);
        Assert.Equal(HttpUserAgentRobotCategory.Unknown, custom.RobotCategory);
        Assert.Null(custom.RobotOperator);
        Assert.Equal(equal, original.Equals(custom));
        Assert.Equal(equal, new HashSet<HttpUserAgentInformation> { original }.Contains(custom));
    }

    [Fact]
    public void Large_Custom_Rule_Indexes_Cannot_Alias_Built_In_Metadata()
    {
        HttpUserAgentStatics.SetRobots([.. HttpUserAgentStatics.DefaultRobots,
            .. Enumerable.Range(0, 300).Select(static i => ($"Custom-{i:D3}!", "Googlebot"))]);

        HttpUserAgentSpanInformation result = HttpUserAgentParser.ParseSpan("Custom-299!");
        Assert.True(result.IsRobot());
        Assert.Equal("Googlebot", result.Name);
        Assert.Null(result.RobotOperator);
        Assert.Equal(HttpUserAgentRobotCategory.Unknown, result.RobotCategory);
    }

    [Fact]
    public void Robots_Are_The_Defaults_And_Read_Only()
    {
        Assert.Same(HttpUserAgentRules.DefaultRobotSet, HttpUserAgentRules.RobotSet);
        Assert.Equal(HttpUserAgentStatics.DefaultRobots, HttpUserAgentStatics.Robots);
        Assert.Equal(HttpUserAgentRules.DefaultRobots, HttpUserAgentStatics.Robots);
        Assert.IsNotType<(string Key, string Value)[]>(HttpUserAgentStatics.Robots, exactMatch: false);
        Assert.Throws<NotSupportedException>(() => ((IList<(string Key, string Value)>)HttpUserAgentStatics.Robots)[0] = ("x", "y"));
        Assert.Same(HttpUserAgentStatics.Robots, ((ICollection)HttpUserAgentStatics.Robots).SyncRoot);
    }

    [Fact]
    public void Cached_Provider_Uses_The_Current_Robot_Rules()
    {
        HttpUserAgentParserCachedProvider provider = new();
        Assert.Equal(HttpUserAgentType.Browser, provider.Parse(Chrome).Type);

        HttpUserAgentStatics.SetRobots([("Chrome", "Custom")]);
        Assert.False(provider.HasCacheEntry(Chrome));
        Assert.Equal(0, provider.CacheEntryCount);
        Assert.Equal("Custom", provider.Parse(Chrome).Name);

        HttpUserAgentStatics.SetRobots([]);
        Assert.Equal(HttpUserAgentType.Browser, provider.Parse(Chrome).Type);
        Assert.Equal(1, provider.CacheEntryCount);
    }

    [Fact]
    public void Delayed_Rotation_Refreshes_An_Already_Replaced_Generation_With_Stale_Rules()
    {
        HttpUserAgentParserCachedProvider provider = new(maxCacheEntries: 1);
        provider.Parse("Firefox/1");
        HttpUserAgentParserCachedProvider.Cache observed = provider.GetCurrentCache();
        provider.Parse(Chrome);

        HttpUserAgentStatics.SetRobots([("Chrome", "New robot")]);
        HttpUserAgentParserCachedProvider.Cache refreshed = provider.Rotate(observed);
        Assert.Same(HttpUserAgentRules.RobotSet, refreshed.Robots);
        Assert.Equal(0, refreshed.Count);
        Assert.Equal("New robot", provider.Parse(Chrome).Name);
    }

    [Fact]
    public void Rule_Change_During_A_Cache_Miss_Keeps_The_Two_Generations_Separate()
    {
        HttpUserAgentParserCachedProvider provider = new();
        using Meter meter = new("robots.concurrent");
        using MeterListener listener = new()
        {
            InstrumentPublished = (instrument, target) =>
            {
                if (instrument.Meter == meter && string.Equals(instrument.Name, "parse.requests", StringComparison.Ordinal))
                {
                    target.EnableMeasurementEvents(instrument);
                }
            },
        };
        int requests = 0;
        listener.SetMeasurementEventCallback<long>((_, _, _, _) =>
        {
            if (++requests == 1)
            {
                HttpUserAgentStatics.SetRobots([("Chrome", "New robot")]);
                Assert.Equal("New robot", provider.Parse(Chrome).Name);
            }
        });
        listener.Start();

        try
        {
            HttpUserAgentParserTelemetry.EnableMeters(meter);
            Assert.Equal("Chrome", provider.Parse(Chrome).Name);
            Assert.Equal("New robot", provider.Parse(Chrome).Name);
            Assert.Equal(2, requests);
        }
        finally
        {
            HttpUserAgentParserTelemetry.ResetForTests();
        }
    }

    [Fact]
    public void Span_Result_Keeps_The_Matching_Rule_After_Replacement()
    {
        // The first rule is checked before decoding; the others must match the literal header ("C++Bot")
        // or the IIS-decoded one ("My Bot").
        const string literal = "  Chrome/1+C++Bot/1 ";
        const string decoded = "Chrome/1+My+Bot/1";
        HttpUserAgentStatics.SetRobots([("First", "First"), ("C++Bot", "Literal"), ("My Bot", "Decoded")]);
        HttpUserAgentInformation expectedLiteral = HttpUserAgentParser.Parse(literal);
        HttpUserAgentInformation expectedDecoded = HttpUserAgentParser.Parse(decoded);

        HttpUserAgentSpanInformation literalResult = HttpUserAgentParser.ParseSpan(literal);
        HttpUserAgentSpanInformation decodedResult = HttpUserAgentParser.ParseSpan(decoded);
        HttpUserAgentStatics.SetRobots([]);

        // Results carry the matched rule's data, so replacing the rules affects only later parses.
        Assert.Equal("Literal", literalResult.Name);
        Assert.Equal("Decoded", decodedResult.Name);
        Assert.Equal(expectedLiteral, literalResult.ToHttpUserAgentInformation());
        Assert.Equal(expectedDecoded, decodedResult.ToHttpUserAgentInformation());
        Assert.Equal(HttpUserAgentType.Browser, HttpUserAgentParser.ParseSpan(literal).Type);
    }

    [Fact]
    public void SetRobots_Extends_The_Defaults()
    {
        HttpUserAgentStatics.SetRobots([.. HttpUserAgentStatics.DefaultRobots, ("CustomTestCrawler", "Custom crawler")]);

        Assert.Equal("Custom crawler", HttpUserAgentParser.GetRobot("customtestcrawler/1.0"));
        Assert.Equal("Googlebot", HttpUserAgentParser.GetRobot("customtestcrawler/1.0 googlebot/2.1")); // priority order
        Assert.Equal("BingBot", HttpUserAgentParser.GetRobot("Mozilla/5.0 (compatible; bingbot/2.0)"));
        Assert.Null(HttpUserAgentParser.GetRobot(Chrome));
        Assert.Equal(HttpUserAgentType.Robot, HttpUserAgentParser.Parse("customtestcrawler/1.0").Type);
    }

    [Fact]
    public void Default_Crawler_Boundaries_Do_Not_Restrict_Custom_Substrings()
    {
        const string header = "NotGPTBot/1";
        HttpUserAgentStatics.SetRobots([.. HttpUserAgentStatics.DefaultRobots, ("GPTBot/", "Custom")]);
        Assert.Equal("Custom", HttpUserAgentParser.Parse(header).Name);
        Assert.Equal("GPTBot", HttpUserAgentParser.GetRobot("GPTBot/1"));

        HttpUserAgentStatics.SetRobots([("Other", "Other"), ("GPTBot/", "Custom")]);
        Assert.Equal("Custom", HttpUserAgentParser.GetRobot(header));

        HttpUserAgentStatics.SetRobots(HttpUserAgentStatics.DefaultRobots);
        Assert.Null(HttpUserAgentParser.GetRobot(header));
    }

    [Fact]
    public void SetRobots_Replaces_Keys_And_Names()
    {
        HttpUserAgentStatics.SetRobots([("ExampleBot", "Example"), ("bingbot", "Bing crawler")]);

        Assert.Equal("Example", HttpUserAgentParser.GetRobot("Mozilla/5.0 (compatible; ExampleBot/1.0)")); // first entry
        Assert.Equal("Bing crawler", HttpUserAgentParser.GetRobot("Mozilla/5.0 (compatible; bingbot/2.0)"));
        Assert.Null(HttpUserAgentParser.GetRobot("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)"));
        Assert.Null(HttpUserAgentParser.GetRobot(Chrome));
    }

    [Fact]
    public void Literal_And_Iis_Encoded_Robot_Keys_Respect_Their_Configured_Order()
    {
        HttpUserAgentStatics.SetRobots([("C++Bot", "Literal"), ("SEO Spider", "Encoded"), ("SEO+Spider", "Literal fallback")]);

        Assert.Equal("Literal", HttpUserAgentParser.GetRobot("seo+spider C++Bot"));
        Assert.Equal("Encoded", HttpUserAgentParser.GetRobot("seo+spider"));
        Assert.Equal("Literal", HttpUserAgentParser.GetRobot("c++bot"));
        Assert.Null(HttpUserAgentParser.GetRobot("C  Bot"));
    }

    [Fact]
    public void First_Rule_Can_Match_After_Decoding_And_Still_Outrank_Literal_Matches()
    {
        HttpUserAgentStatics.SetRobots([("Log Spider", "First"), ("C++Bot", "Literal"), ("Chrome", "Last")]);
        foreach ((string header, string expected) in new[] { ("C++Bot log+spider Chrome/1", "First"), ("Chrome/1 C++Bot", "Literal") })
        {
            Assert.Equal(expected, HttpUserAgentParser.Parse(header).Name);
            Assert.Equal(expected, HttpUserAgentParser.GetRobot(header));
        }
    }

    [Fact]
    public void SetRobots_Accepts_A_Single_Robot_And_No_Robots()
    {
        HttpUserAgentStatics.SetRobots([("ExampleBot", "Example")]);
        Assert.Equal("Example", HttpUserAgentParser.GetRobot("ExampleBot/1.0"));
        Assert.Null(HttpUserAgentParser.GetRobot("Mozilla/5.0 (compatible; bingbot/2.0)"));

        HttpUserAgentStatics.SetRobots([]);
        Assert.Empty(HttpUserAgentStatics.Robots);
        Assert.Null(HttpUserAgentParser.GetRobot("Mozilla/5.0 (compatible; Googlebot/2.1)"));
        Assert.Equal(HttpUserAgentType.Browser, HttpUserAgentParser.Parse(Chrome).Type);
    }

    [Fact]
    public void SetRobots_Keeps_No_Reference_To_The_Input()
    {
        (string Key, string Value)[] robots = [("ExampleBot", "Example")];
        HttpUserAgentStatics.SetRobots(robots);

        robots[0] = ("OtherBot", "Other");

        Assert.Equal("Example", HttpUserAgentParser.GetRobot("ExampleBot/1.0"));
        Assert.Null(HttpUserAgentParser.GetRobot("OtherBot/1.0"));
    }

    [Fact]
    public void SetRobots_With_The_Defaults_Detects_Like_The_Defaults()
    {
        string?[] expected = [.. UserAgentCatalog.All.Select(HttpUserAgentParser.GetRobot)];
        HttpUserAgentStatics.SetRobots([]);

        HttpUserAgentStatics.SetRobots(HttpUserAgentStatics.DefaultRobots);

        Assert.Equal(expected, UserAgentCatalog.All.Select(HttpUserAgentParser.GetRobot), StringComparer.Ordinal);
    }

    [Fact]
    public void SetRobots_Rejects_Invalid_Robots()
    {
        Assert.Throws<ArgumentNullException>(() => HttpUserAgentStatics.SetRobots(null!));
        Assert.Throws<ArgumentException>(() => HttpUserAgentStatics.SetRobots([("", "Empty")]));
        Assert.Throws<ArgumentException>(() => HttpUserAgentStatics.SetRobots([(null!, "Null")]));
        Assert.Throws<ArgumentException>(() => HttpUserAgentStatics.SetRobots([("bot", null!)]));

        Assert.Same(HttpUserAgentRules.DefaultRobotSet, HttpUserAgentRules.RobotSet); // unchanged
    }
}
