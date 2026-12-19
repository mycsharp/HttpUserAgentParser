// Copyright © https://myCSharp.de - all rights reserved

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using MyCSharp.HttpUserAgentParser.AspNetCore.DependencyInjection;
using MyCSharp.HttpUserAgentParser.DependencyInjection;
using MyCSharp.HttpUserAgentParser.Providers;
using Xunit;

namespace MyCSharp.HttpUserAgentParser.AspNetCore.UnitTests;

public sealed class IsolatedRobotRulesAccessorTests
{
    private const string Header = "Log+Spider/1.0";

    [Fact]
    public void Unkeyed_Accessor_Uses_The_Registered_Rule_Set()
    {
        ServiceCollection services = new();
        services.AddHttpUserAgentCachedParser(HttpUserAgentRobotSet.ExtendDefaults([("Log Spider", "Internal crawler")]))
            .AddHttpUserAgentParserAccessor();
        using ServiceProvider container = services.BuildServiceProvider();

        IHttpUserAgentParserAccessor accessor = container.GetRequiredService<IHttpUserAgentParserAccessor>();
        Assert.Equal("Internal crawler", accessor.Get(HttpContextTestHelpers.GetHttpContext(Header))?.Name);
    }

    [Fact]
    public void Keyed_Accessors_Keep_Separate_Rules_And_Request_Caches()
    {
        ServiceCollection services = new();
        foreach ((string key, HttpUserAgentRobotSet rules) in new[]
        {
            ("internal", HttpUserAgentRobotSet.ExtendDefaults([("Log Spider", "Internal crawler")])),
            ("partner", HttpUserAgentRobotSet.Create([("Log Spider", "Partner crawler")])),
        })
        {
            services.AddKeyedSingleton<IHttpUserAgentParserProvider>(key, (_, _) => HttpUserAgentParserCachedProvider.Create(rules));
            services.AddKeyedSingleton<IHttpUserAgentParserAccessor>(key,
                (sp, k) => new HttpUserAgentParserAccessor(sp.GetRequiredKeyedService<IHttpUserAgentParserProvider>(k)));
        }

        using ServiceProvider container = services.BuildServiceProvider();
        HttpContext context = HttpContextTestHelpers.GetHttpContext(Header);
        IHttpUserAgentParserAccessor internalAccessor = container.GetRequiredKeyedService<IHttpUserAgentParserAccessor>("internal");
        IHttpUserAgentParserAccessor partnerAccessor = container.GetRequiredKeyedService<IHttpUserAgentParserAccessor>("partner");

        // The same request is read by both accessors; neither may return the other's cached result.
        Assert.Equal("Internal crawler", internalAccessor.Get(context)?.Name);
        Assert.Equal("Partner crawler", partnerAccessor.Get(context)?.Name);
        Assert.Equal("Internal crawler", internalAccessor.Get(context)?.Name);
    }
}
