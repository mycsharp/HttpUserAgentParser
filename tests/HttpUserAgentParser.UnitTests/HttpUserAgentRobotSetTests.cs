// Copyright © https://myCSharp.de - all rights reserved

using Microsoft.Extensions.DependencyInjection;
using MyCSharp.HttpUserAgentParser.DependencyInjection;
using MyCSharp.HttpUserAgentParser.Providers;
using MyCSharp.HttpUserAgentParser.TestHelpers;
using Xunit;

namespace MyCSharp.HttpUserAgentParser.UnitTests;

public sealed class HttpUserAgentRobotSetTests
{
    [Fact]
    public void Rules_Are_Snapshotted_Once_And_Can_Be_Shared()
    {
        (string Key, string Value)[] source = [("Log Spider", "First"), ("C++Bot", "Literal"), ("Chrome", "Last")];
        HttpUserAgentRobotSet rules = HttpUserAgentRobotSet.Create(source);
        HttpUserAgentRobotSet extended = HttpUserAgentRobotSet.ExtendDefaults(source);
        Array.Clear(source);

        HttpUserAgentParserDefaultProvider parser = HttpUserAgentParserDefaultProvider.Create(rules);
        HttpUserAgentParserCachedProvider cached = HttpUserAgentParserCachedProvider.Create(rules);
        HttpUserAgentParserDefaultProvider combined = HttpUserAgentParserDefaultProvider.Create(extended);
        foreach (string prefix in new[] { "", new string('x', 520) + " " })
        {
            string header = prefix + "Chrome/1 c++BOT LOG+spider";
            Assert.Equal("First", parser.Parse(header).Name);
            Assert.Equal("First", cached.Parse(header).Name);
            Assert.Equal("First", combined.Parse(header).Name);
            Assert.Equal(parser.Parse(header), parser.ParseSpan(header).ToHttpUserAgentInformation());
            Assert.Equal("Literal", parser.Parse(prefix + "Chrome/1 C++Bot").Name);
            Assert.Equal("Last", parser.Parse(prefix + "Chrome/1 C  Bot").Name);
        }

        Assert.False(parser.Parse("Googlebot").IsRobot());
        Assert.Equal("Google", combined.Parse("Chrome/1 Googlebot").RobotOperator);
    }

    [Fact]
    public void Built_In_Boundaries_Preserve_Url_And_Custom_Substrings_Across_Input_Formats()
    {
        HttpUserAgentParserDefaultProvider custom = HttpUserAgentParserDefaultProvider.Create(
            HttpUserAgentRobotSet.Create([("googlebot", "Custom")]));
        HttpUserAgentParserDefaultProvider extended = HttpUserAgentParserDefaultProvider.Create(
            HttpUserAgentRobotSet.ExtendDefaults([("bingbot", "Extension")]));

        foreach (string prefix in new[] { "", "東京 ", new string('x', 520) + " " })
        {
            string header = prefix + "NotGooglebot+NotBingbot/1.0 Chrome/131";
            Assert.Equal("Chrome", HttpUserAgentParser.Parse(header).Name);
            Assert.Equal("Custom", custom.Parse(header).Name);
            Assert.Equal("Extension", extended.Parse(header).Name);
            Assert.Equal("Extension", extended.ParseSpan(header).Name);
            Assert.Equal("Extension", extended.ParseUtf8(System.Text.Encoding.UTF8.GetBytes(header)).Name);
            Assert.Equal("GPTBot", extended.Parse(header + " https://openai.com/gptbot").Name);
        }
    }

    [Fact]
    public void Robots_Lists_A_Read_Only_Snapshot_In_Priority_Order()
    {
        (string Key, string Value)[] source = [("Log Spider", "First"), ("C++Bot", "Literal")];
        HttpUserAgentRobotSet rules = HttpUserAgentRobotSet.Create(source);
        source[0] = ("Changed", "Changed");

        Assert.Equal([("Log Spider", "First"), ("C++Bot", "Literal")], rules.Robots);
        Assert.True(Assert.IsAssignableFrom<ICollection<(string Key, string Value)>>(rules.Robots).IsReadOnly);
        Assert.IsNotType<(string Key, string Value)[]>(rules.Robots);
        Assert.Same(rules.Robots, ((System.Collections.ICollection)rules.Robots).SyncRoot);
        Assert.Equal(HttpUserAgentStatics.DefaultRobots, HttpUserAgentRobotSet.Default.Robots);
        Assert.Equal([.. HttpUserAgentStatics.DefaultRobots, ("Log Spider", "First")],
            HttpUserAgentRobotSet.ExtendDefaults([("Log Spider", "First")]).Robots);
        Assert.Empty(HttpUserAgentRobotSet.Create([]).Robots);
    }

    [Fact]
    public void Extended_Rules_Preserve_Built_In_Metadata_And_Token_Boundaries()
    {
        HttpUserAgentParserDefaultProvider parser = HttpUserAgentParserDefaultProvider.Create(HttpUserAgentRobotSet.ExtendDefaults([("GPTBot/", "Custom")]));
        Assert.Equal("OpenAI", parser.Parse("GPTBot/1").RobotOperator);
        HttpUserAgentInformation custom = parser.Parse("NotGPTBot/1");
        Assert.Equal("Custom", custom.Name);
        Assert.Null(custom.RobotOperator);
        Assert.True(custom.IsRobot());
    }

    [Fact]
    public void Empty_Replacement_Disables_Robots_And_Empty_Extension_Reuses_Defaults()
    {
        Assert.Same(HttpUserAgentRobotSet.Default, HttpUserAgentRobotSet.ExtendDefaults([]));
        HttpUserAgentParserDefaultProvider empty = HttpUserAgentParserDefaultProvider.Create(HttpUserAgentRobotSet.Create([]));
        Assert.False(empty.Parse("Googlebot").IsRobot());
        Assert.Equal("Chrome", empty.Parse("Chrome/1").Name);
        HttpUserAgentParserDefaultProvider parser = HttpUserAgentParserDefaultProvider.Create(HttpUserAgentRobotSet.Default);
        foreach (string header in UserAgentCatalog.All)
        {
            Assert.Equal(HttpUserAgentParser.Parse(header), parser.Parse(header));
            Assert.Equal(parser.Parse(header), parser.ParseSpan(header).ToHttpUserAgentInformation());
        }
    }

    [Fact]
    public void Extension_Uses_The_Same_Built_In_Rules_On_Indexed_And_Fallback_Paths()
    {
        HttpUserAgentParserDefaultProvider builtIn = HttpUserAgentParserDefaultProvider.Create(HttpUserAgentRobotSet.Default);
        HttpUserAgentParserDefaultProvider extended = HttpUserAgentParserDefaultProvider.Create(HttpUserAgentRobotSet.ExtendDefaults(
            [("C++Bot", "Literal"), ("Log Spider", "Decoded"), ("Spider", "Partial")]));
        foreach (string prefix in new[] { "", "é ", new string('x', 520) + " " })
        {
            foreach ((string key, _) in HttpUserAgentStatics.DefaultRobots)
            {
                string header = prefix + "C++Bot log+spider " + key;
                Assert.Equal(builtIn.Parse(header), extended.Parse(header));
            }

            Assert.Equal("Literal", extended.Parse(prefix + "log+spider C++Bot").Name);
            Assert.Equal("Decoded", extended.Parse(prefix + "log+spider").Name);
        }
    }

    [Fact]
    public void Invalid_Rules_And_Arguments_Fail_During_Setup()
    {
        Assert.Throws<ArgumentNullException>(() => HttpUserAgentRobotSet.Create(null!));
        Assert.Throws<ArgumentNullException>(() => HttpUserAgentRobotSet.ExtendDefaults(null!));
        foreach ((string key, string value) in new[] { ("", "Empty"), (null!, "Null"), ("bot", null!) })
        {
            Assert.Throws<ArgumentException>(() => HttpUserAgentRobotSet.Create([(key, value)]));
            Assert.Throws<ArgumentException>(() => HttpUserAgentRobotSet.ExtendDefaults([(key, value)]));
        }

        Assert.Throws<ArgumentNullException>(() => HttpUserAgentParserDefaultProvider.Create(null!));
        Assert.Throws<ArgumentNullException>(() => HttpUserAgentParserCachedProvider.Create(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => HttpUserAgentParserCachedProvider.Create(HttpUserAgentRobotSet.Default, 0));
        ServiceCollection services = new();
        Assert.Throws<ArgumentNullException>(() => services.AddHttpUserAgentParser(null!));
        Assert.Throws<ArgumentNullException>(() => services.AddHttpUserAgentCachedParser(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => services.AddHttpUserAgentCachedParser(HttpUserAgentRobotSet.Default, 0));
        Assert.Empty(services);
    }

    [Fact]
    public void Registered_Rule_Set_Is_Never_Injected_Implicitly()
    {
        HttpUserAgentRobotSet rules = HttpUserAgentRobotSet.Create([("Chrome", "Isolated")]);
        Func<IServiceCollection, HttpUserAgentParserDependencyInjectionOptions>[] registrations =
        [
            static services => services.AddHttpUserAgentParser(),
            static services => services.AddHttpUserAgentCachedParser(),
            static services => services.AddHttpUserAgentParser<HttpUserAgentParserDefaultProvider>(),
            static services => services.AddHttpUserAgentParser<HttpUserAgentParserCachedProvider>(),
        ];

        foreach (Func<IServiceCollection, HttpUserAgentParserDependencyInjectionOptions> register in registrations)
        {
            ServiceCollection services = new();
            services.AddSingleton(rules);
            register(services);
            using ServiceProvider container = services.BuildServiceProvider();
            Assert.Equal("Chrome", container.GetRequiredService<IHttpUserAgentParserProvider>().Parse("Chrome/1").Name);
        }
    }

    [Fact]
    public void Derived_Providers_Can_Use_Fixed_Rules()
    {
        HttpUserAgentRobotSet rules = HttpUserAgentRobotSet.Create([("Chrome", "Derived")]);
        Assert.Equal("Derived", new DerivedParser(rules).Parse("Chrome/1").Name);
        DerivedCache cache = new(rules);
        Assert.Equal(1, cache.MaxCacheEntries);
        Assert.Equal("Derived", cache.Parse("Chrome/1").Name);
        Assert.Equal("Derived", cache.Parse("Chrome/2").Name);
    }

    private sealed class DerivedParser(HttpUserAgentRobotSet robots) : HttpUserAgentParserDefaultProvider(robots);

    private sealed class DerivedCache(HttpUserAgentRobotSet robots) : HttpUserAgentParserCachedProvider(robots, maxCacheEntries: 1);

    [Fact]
    public void Separate_Service_Collections_Keep_Their_Own_First_Registration()
    {
        ServiceCollection first = new();
        ServiceCollection second = new();
        first.AddHttpUserAgentParser(HttpUserAgentRobotSet.Create([("Tenant", "One")]));
        first.AddHttpUserAgentCachedParser(HttpUserAgentRobotSet.Default);
        second.AddHttpUserAgentCachedParser(HttpUserAgentRobotSet.Create([("Tenant", "Two")]), maxCacheEntries: 1);
        second.AddHttpUserAgentParser(HttpUserAgentRobotSet.Default);
        using ServiceProvider a = first.BuildServiceProvider();
        using ServiceProvider b = second.BuildServiceProvider();
        IHttpUserAgentParserProvider parser = a.GetRequiredService<IHttpUserAgentParserProvider>();
        IHttpUserAgentParserProvider cache = b.GetRequiredService<IHttpUserAgentParserProvider>();
        Assert.IsType<HttpUserAgentParserDefaultProvider>(parser);
        Assert.Equal(1, Assert.IsType<HttpUserAgentParserCachedProvider>(cache).MaxCacheEntries);
        Assert.Equal("One", parser.Parse("Tenant").Name);
        Assert.Equal("Two", cache.Parse("Tenant").Name);
        Assert.Same(cache, b.GetRequiredService<IHttpUserAgentParserProvider>());
    }
}
