// Copyright © https://myCSharp.de - all rights reserved

using MyCSharp.HttpUserAgentParser.Providers;
using MyCSharp.HttpUserAgentParser.TestHelpers;
using Xunit;
using Category = MyCSharp.HttpUserAgentParser.HttpUserAgentRobotCategory;

namespace MyCSharp.HttpUserAgentParser.UnitTests;

public sealed class RobotMetadataTests
{
    [Theory]
    [InlineData("GPTBot/1 GOOGLEBOT", "Googlebot", Category.SearchIndexing, "Google")]
    [InlineData("bingbot/2", "BingBot", Category.SearchIndexing, "Microsoft")]
    [InlineData("GPTBot/1", "GPTBot", Category.AiTraining, "OpenAI")]
    [InlineData("openai.com/gptbot", "GPTBot", Category.AiTraining, "OpenAI")]
    [InlineData("OAI-SearchBot/1", "OAI-SearchBot", Category.AiSearch, "OpenAI")]
    [InlineData("GPTBot/1 +https://openai.com/searchbot", "OAI-SearchBot", Category.AiSearch, "OpenAI")]
    [InlineData("ChatGPT-User/1", "ChatGPT-User", Category.UserInitiatedRetrieval, "OpenAI")]
    [InlineData("OAI-AdsBot/1", "OAI-AdsBot", Category.Unknown, "OpenAI")]
    [InlineData("ClaudeBot/1", "ClaudeBot", Category.AiTraining, "Anthropic")]
    [InlineData("Claude-SearchBot/1;+claudebot@anthropic.com", "Claude-SearchBot", Category.AiSearch, "Anthropic")]
    [InlineData("Claude-User/1;+claudebot@anthropic.com", "Claude-User", Category.UserInitiatedRetrieval, "Anthropic")]
    [InlineData("PerplexityBot/1", "PerplexityBot", Category.AiSearch, "Perplexity")]
    [InlineData("perplexity.ai/perplexitybot", "PerplexityBot", Category.AiSearch, "Perplexity")]
    [InlineData("Perplexity-User", "Perplexity-User", Category.UserInitiatedRetrieval, "Perplexity")]
    [InlineData("facebookexternalhit/1.1", "Facebook", Category.SocialPreview, "Meta")]
    [InlineData("meta-externalfetcher/1.1", "meta-externalfetcher", Category.UserInitiatedRetrieval, "Meta")]
    [InlineData("meta-externalagent/1.1", "meta-externalagent", Category.Unknown, "Meta")]
    [InlineData("Mozilla/5.0 (compatible; Google-Read-Aloud)", "Google-Read-Aloud", Category.UserInitiatedRetrieval, "Google")]
    [InlineData("FeedFetcher-Google; (+http://www.google.com/feedfetcher.html)", "FeedFetcher-Google", Category.UserInitiatedRetrieval, "Google")]
    [InlineData("Mozilla/5.0 (compatible; Google-InspectionTool/1.0)", "Google-InspectionTool", Category.Unknown, "Google")]
    [InlineData("Mozilla/5.0 (compatible; YandexBot/3.0; +http://yandex.com/bots)", "YandexBot", Category.SearchIndexing, "Yandex")]
    [InlineData("Mozilla/5.0 (compatible; Yahoo! Slurp; http://help.yahoo.com/help/us/ysearch/slurp)", "Slurp", Category.SearchIndexing, "Yahoo")]
    [InlineData("DuckDuckBot/1.1; (+http://duckduckgo.com/duckduckbot.html)", "DuckDuckBot", Category.SearchIndexing, "DuckDuckGo")]
    [InlineData("DuckAssistBot/1.2; (+http://duckduckgo.com/duckassistbot.html)", "DuckAssistBot", Category.AiSearch, "DuckDuckGo")]
    [InlineData("Mozilla/5.0 (compatible; SeekportBot; +bot.seekport.com)", "SeekportBot", Category.SearchIndexing, "SISTRIX")]
    [InlineData("MistralAI-User/1.0", "MistralAI-User", Category.UserInitiatedRetrieval, "Mistral AI")]
    [InlineData("Mozilla/5.0 (compatible) AI2Bot (+https://www.allenai.org/crawler)", "AI2Bot", Category.AiTraining, "Ai2")]
    [InlineData("Applebot/0.1", "Applebot", Category.Unknown, "Apple")]
    [InlineData("Amazonbot/0.1", "Amazonbot", Category.Unknown, "Amazon")]
    [InlineData("Mozilla/5.0 (compatible; SemrushBot/7~bl; +http://www.semrush.com/bot.html)", "SEMRush", Category.Seo, "Semrush")]
    [InlineData("Mozilla/5.0 (compatible; DotBot/1.2; +https://opensiteexplorer.org/dotbot; help@moz.com)", "DotBot", Category.Unknown, "Moz")]
    [InlineData("Screaming Frog SEO Spider/25.1", "Screaming Frog SEO Spider", Category.Seo, "Screaming Frog")]
    [InlineData("AhrefsBot", "Ahrefs", Category.Unknown, "Ahrefs")]
    [InlineData("AhrefsSiteAudit", "Ahrefs Site Audit", Category.Seo, "Ahrefs")]
    [InlineData("Uptimebot", "Uptimebot", Category.Monitoring, "Uptime.com")]
    [InlineData("CCBot/2.0 (https://commoncrawl.org/faq/)", "CCBot", Category.Unknown, "Common Crawl")]
    [InlineData("archive.org/details/archive.org_bot", "archive.org", Category.Archiving, "Internet Archive")]
    [InlineData("Turnitin GPTBot/1", "Turnitin", Category.Unknown, "Turnitin")]
    [InlineData("lycos GPTBot/1", "Lycos", Category.Unknown, null)]
    public void Metadata_Matches_The_Highest_Priority_Rule(string header, string name, Category category, string? expectedOperator)
    {
        HttpUserAgentInformation parsed = HttpUserAgentParser.Parse(header);
        Assert.True(parsed.IsRobot());
        Assert.Equal(name, parsed.Name);
        Assert.Equal(name, HttpUserAgentParser.GetRobot(header));
        Assert.Equal(category, parsed.RobotCategory);
        Assert.Equal(expectedOperator, parsed.RobotOperator);

        HttpUserAgentSpanInformation span = HttpUserAgentParser.ParseSpan(header);
        Assert.Equal(category, span.RobotCategory);
        Assert.Equal(expectedOperator, span.RobotOperator);
        Assert.Equal(parsed, span.ToHttpUserAgentInformation());

        HttpUserAgentParserCachedProvider cache = new();
        Assert.Equal(parsed, cache.Parse(header));
        Assert.True(cache.HasCacheEntry(header));
        Assert.Equal(parsed, cache.Parse(header));
    }

    [Theory]
    [InlineData("Chrome/130")]
    [InlineData("NotGPTBot/1")]
    [InlineData("")]
    public void Non_Robots_Have_No_Metadata(string header)
    {
        HttpUserAgentInformation parsed = HttpUserAgentParser.Parse(header);
        Assert.False(parsed.IsRobot());
        Assert.Equal(Category.Unknown, parsed.RobotCategory);
        Assert.Null(parsed.RobotOperator);
        Assert.Equal(parsed, HttpUserAgentParser.ParseSpan(header).ToHttpUserAgentInformation());
    }

    public static TheoryData<string> CatalogUserAgents =>
        [.. UserAgentCatalog.All
            .Concat(UserAgentsMeSnapshot.Cases.Select(static sample => sample.UserAgent))
            .Distinct(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(CatalogUserAgents))]
    public void Metadata_Is_Independent_Of_The_Parse_Path(string header)
    {
        HttpUserAgentInformation parsed = HttpUserAgentParser.Parse(header);
        HttpUserAgentSpanInformation span = HttpUserAgentParser.ParseSpan(header);
        HttpUserAgentInformation iisEncoded = HttpUserAgentParser.Parse(header.Replace(' ', '+'));

        Assert.Equal(parsed.RobotCategory, span.RobotCategory);
        Assert.Same(parsed.RobotOperator, span.RobotOperator);
        Assert.Equal(parsed.Name, iisEncoded.Name);
        Assert.Equal(parsed.RobotCategory, iisEncoded.RobotCategory);
        Assert.Same(parsed.RobotOperator, iisEncoded.RobotOperator);
        if (!parsed.IsRobot())
        {
            Assert.Equal(Category.Unknown, parsed.RobotCategory);
            Assert.Null(parsed.RobotOperator);
        }
    }

    [Fact]
    public void Rule_Ids_Fit_In_A_Byte()
        => Assert.InRange(HttpUserAgentRules.DefaultRobots.Length, 1, byte.MaxValue);

    [Fact]
    public void Rules_With_The_Same_Name_Share_Metadata()
    {
        Dictionary<string, (Category Category, string? Operator)> byName = new(StringComparer.Ordinal);
        for (int i = 0; i < HttpUserAgentRules.DefaultRobots.Length; i++)
        {
            (Category, string?) metadata = GetMetadata(i);
            string name = HttpUserAgentRules.DefaultRobots[i].Value;
            if (!byName.TryAdd(name, metadata))
            {
                Assert.Equal(byName[name], metadata);
            }
        }
    }

    [Fact]
    public void Categorized_Rules_Name_A_Trimmed_Operator()
    {
        for (int i = 0; i < HttpUserAgentRules.DefaultRobots.Length; i++)
        {
            (Category category, string? robotOperator) = GetMetadata(i);
            if (category != Category.Unknown)
            {
                Assert.NotNull(robotOperator);
            }

            if (robotOperator is not null)
            {
                Assert.False(string.IsNullOrWhiteSpace(robotOperator));
                Assert.Equal(robotOperator.Trim(), robotOperator);
            }
        }
    }

    private static (Category Category, string? Operator) GetMetadata(int index)
    {
        byte id = HttpUserAgentRules.DefaultRobotSet.GetRobotId(index);
        Assert.Equal(index + 1, id);
        return (HttpUserAgentRules.GetRobotCategory(id), HttpUserAgentRules.GetRobotOperator(id));
    }
}
