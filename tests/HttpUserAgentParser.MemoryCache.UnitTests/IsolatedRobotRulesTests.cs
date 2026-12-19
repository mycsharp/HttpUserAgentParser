// Copyright © https://myCSharp.de - all rights reserved

using Microsoft.Extensions.DependencyInjection;
using MyCSharp.HttpUserAgentParser.MemoryCache.DependencyInjection;
using MyCSharp.HttpUserAgentParser.MemoryCache.UnitTests.Telemetry;
using MyCSharp.HttpUserAgentParser.Providers;
using Xunit;

namespace MyCSharp.HttpUserAgentParser.MemoryCache.UnitTests;

[Collection(TelemetryCollection.Name)]
public sealed class IsolatedRobotRulesTests : IDisposable
{
    public void Dispose() => HttpUserAgentStatics.SetRobots(HttpUserAgentStatics.DefaultRobots);

    [Fact]
    public void Keyed_Providers_Are_Isolated_During_Concurrent_Parsing_And_Global_Updates()
    {
        const string Header = "Chrome/1 Log+Spider C++Bot";
        ServiceCollection services = new();
        string[] names = ["Direct A", "Direct B", "Dictionary A", "Dictionary B", "Memory A", "Memory B"];
        for (int i = 0; i < names.Length; i++)
        {
            HttpUserAgentRobotSet rules = i % 2 == 0
                ? HttpUserAgentRobotSet.ExtendDefaults([("Log Spider", names[i])])
                : HttpUserAgentRobotSet.Create([("C++Bot", names[i])]);
            services.AddKeyedSingleton<IHttpUserAgentParserProvider>(i, (_, key) => (int)key! switch
            {
                0 or 1 => HttpUserAgentParserDefaultProvider.Create(rules),
                2 or 3 => HttpUserAgentParserCachedProvider.Create(rules, maxCacheEntries: 1),
                _ => new HttpUserAgentParserMemoryCachedProvider(new() { RobotSet = rules }),
            });
        }

        using ServiceProvider container = services.BuildServiceProvider();
        IHttpUserAgentParserProvider[] providers = [.. Enumerable.Range(0, names.Length)
            .Select(i => container.GetRequiredKeyedService<IHttpUserAgentParserProvider>(i))];
        HttpUserAgentParserDefaultProvider global = new();
        HttpUserAgentStatics.SetRobots([("Chrome", "Global")]);
        Assert.Equal("Global", global.ParseSpan(Header).Name);

        Parallel.For(0, 256, iteration =>
        {
            if (iteration % 32 == 0)
            {
                HttpUserAgentStatics.SetRobots([("Chrome", "Changed")]);
            }

            string other = Header + iteration.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (int j = 0; j < providers.Length; j++)
            {
                int index = (j + iteration) % providers.Length;
                IHttpUserAgentParserProvider provider = providers[index];
                Assert.Equal(names[index], provider.Parse(Header).Name);
                Assert.Equal(names[index], provider.Parse(other).Name);
                Assert.Equal(names[index], provider.Parse(Header).Name);
            }
        });

        Assert.Equal("Changed", global.Parse(Header).Name);
        Assert.Equal("Changed", HttpUserAgentParser.Parse(Header).Name);
        Assert.Equal("Changed", HttpUserAgentParser.ParseSpan(Header).Name);
    }

    [Fact]
    public void Fixed_Caches_Keep_Hits_And_Rules_Across_Global_Changes()
    {
        const string Header = "Chrome/119.0.1234";
        HttpUserAgentStatics.SetRobots([("Chrome", "Global")]);
        ServiceCollection services = new();
        services.AddHttpUserAgentMemoryCachedParser(options => options.RobotSet = HttpUserAgentRobotSet.Default);
        using ServiceProvider container = services.BuildServiceProvider();
        IHttpUserAgentParserProvider memory = container.GetRequiredService<IHttpUserAgentParserProvider>();
        HttpUserAgentParserCachedProvider dictionary = HttpUserAgentParserCachedProvider.Create(HttpUserAgentRobotSet.Default, maxCacheEntries: 1);
        HttpUserAgentInformation first = memory.Parse(Header);
        HttpUserAgentInformation other = dictionary.Parse(Header);
        Assert.NotNull(first.Version);
        Assert.NotNull(other.Version);
        container.GetRequiredService<HttpUserAgentParserMemoryCachedProviderOptions>().RobotSet =
            HttpUserAgentRobotSet.Create([("Chrome", "Later")]);

        HttpUserAgentStatics.SetRobots([("Chrome", "New global")]);
        Assert.Equal("New global", HttpUserAgentParser.Parse(Header).Name);
        Assert.Same(first.Version, memory.Parse(Header).Version);
        Assert.Same(other.Version, dictionary.Parse(Header).Version);
        Assert.Equal("Chrome", memory.Parse("Chrome/2").Name);
        Assert.Equal("Chrome", dictionary.Parse("Chrome/2").Name);
        Assert.False(dictionary.HasCacheEntry(Header));
        Assert.Equal("Chrome", dictionary.Parse(Header).Name);
    }
}
