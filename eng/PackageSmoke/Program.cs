// Copyright © https://myCSharp.de - all rights reserved

using System;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using MyCSharp.HttpUserAgentParser.AspNetCore;
using MyCSharp.HttpUserAgentParser.AspNetCore.DependencyInjection;
using MyCSharp.HttpUserAgentParser.MemoryCache.DependencyInjection;

ServiceCollection services = new();
services.AddHttpUserAgentMemoryCachedParser().AddHttpUserAgentParserContextAccessor();
using ServiceProvider provider = services.BuildServiceProvider();
DefaultHttpContext request = new();
request.Request.Headers.UserAgent = "Chrome/131.0";
IHttpUserAgentParserAccessor accessor = provider.GetRequiredService<IHttpUserAgentParserAccessor>();
if (accessor.Get(request)?.Name != "Chrome")
{
    throw new InvalidOperationException("The packaged ASP.NET Core, cache and parser failed to parse Chrome.");
}
