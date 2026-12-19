---
title: ASP.NET Core Integration
description: Parse the incoming HTTP User-Agent header in Minimal APIs, MVC controllers, and middleware with per-request HttpContext.Items caching and Native AOT support.
---

# ASP.NET Core Integration

`MyCSharp.HttpUserAgentParser.AspNetCore` integrates the parser cleanly into ASP.NET Core requests. It reads the strongly typed `HttpRequest.Headers.UserAgent` property (which Kestrel serves from a pre-parsed known-header field), parses it using your registered [`IHttpUserAgentParserProvider`](xref:MyCSharp.HttpUserAgentParser.Providers.IHttpUserAgentParserProvider), and caches the result per request inside `HttpContext.Items`.

Repeated calls within the same HTTP request **never re-parse** and **never emit duplicate telemetry events**.

## Installation

Install the ASP.NET Core integration package (and optionally `MemoryCache` for bounded cross-request caching):

```shell
dotnet add package MyCSharp.HttpUserAgentParser.AspNetCore
dotnet add package MyCSharp.HttpUserAgentParser.MemoryCache
```

## Choosing an Accessor

| Registration | Service Interface | Usage | Recommendation |
| --- | --- | --- | --- |
| [`AddHttpUserAgentParserAccessor()`](xref:MyCSharp.HttpUserAgentParser.AspNetCore.DependencyInjection.HttpUserAgentParserDependencyInjectionOptionsExtensions.AddHttpUserAgentParserAccessor(MyCSharp.HttpUserAgentParser.DependencyInjection.HttpUserAgentParserDependencyInjectionOptions)) | [`IHttpUserAgentParserAccessor`](xref:MyCSharp.HttpUserAgentParser.AspNetCore.IHttpUserAgentParserAccessor) | `accessor.Get(httpContext)` | **Recommended** whenever `HttpContext` is available (Minimal APIs, MVC, middleware, filters). Zero `IHttpContextAccessor` overhead. |
| [`AddHttpUserAgentParserContextAccessor()`](xref:MyCSharp.HttpUserAgentParser.AspNetCore.DependencyInjection.HttpUserAgentParserDependencyInjectionOptionsExtensions.AddHttpUserAgentParserContextAccessor(MyCSharp.HttpUserAgentParser.DependencyInjection.HttpUserAgentParserDependencyInjectionOptions)) | [`IHttpUserAgentParserContextAccessor`](xref:MyCSharp.HttpUserAgentParser.AspNetCore.IHttpUserAgentParserContextAccessor) | `accessor.Get()` and `accessor.Get(httpContext)` | Useful in deep application services without direct `HttpContext` access. Registers `IHttpContextAccessor` (adds a small per-request `AsyncLocal` cost). |

> [!TIP]
> `AddHttpUserAgentParserContextAccessor()` also registers `IHttpUserAgentParserAccessor` if none is registered yet, so both interfaces resolve to the same singleton accessor.

## Registration in `Program.cs`

Chain the accessor registration directly after any parser provider (`AddHttpUserAgentParser`, `AddHttpUserAgentCachedParser`, or `AddHttpUserAgentMemoryCachedParser`):

```csharp
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.AspNetCore;
using MyCSharp.HttpUserAgentParser.AspNetCore.DependencyInjection;
using MyCSharp.HttpUserAgentParser.MemoryCache.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddHttpUserAgentMemoryCachedParser(options =>
    {
        options.CacheOptions.SizeLimit = 2048;
        options.CacheEntryOptions.SlidingExpiration = TimeSpan.FromHours(1);
    })
    .AddHttpUserAgentParserAccessor();

var app = builder.Build();

app.MapGet("/client-info", (HttpContext context, IHttpUserAgentParserAccessor accessor) =>
{
    HttpUserAgentInformation? info = accessor.Get(context);
    if (info is null)
    {
        return Results.Ok(new { Detected = false });
    }

    HttpUserAgentInformation client = info.Value;
    return Results.Ok(new
    {
        Detected = true,
        Type = client.Type.ToString(),
        client.Name,
        client.Version,
        Platform = client.Platform?.Name,
        Device = client.GetDeviceCategory().ToString(),
        Host = client.GetHost().ToString(),
        RobotCategory = client.RobotCategory.ToString(),
        client.RobotOperator
    });
});

app.Run();
```

## Usage Patterns

### MVC Controller

```csharp
using Microsoft.AspNetCore.Mvc;
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.AspNetCore;

[ApiController]
[Route("api/[controller]")]
public sealed class DiagnosticsController(IHttpUserAgentParserAccessor accessor) : ControllerBase
{
    [HttpGet("user-agent")]
    public ActionResult<object> GetUserAgent()
    {
        // Returns null when the request has no User-Agent header or only whitespace
        HttpUserAgentInformation? info = accessor.Get(HttpContext);
        if (info is null)
        {
            return NoContent();
        }

        return Ok(new
        {
            Browser = info.Value.Name,
            info.Value.Version,
            IsMobile = info.Value.IsMobile(),
            Device = info.Value.GetDeviceCategory().ToString()
        });
    }
}
```

### Custom Middleware (e.g. Blocking AI Training Crawlers)

Because [`IHttpUserAgentParserAccessor`](xref:MyCSharp.HttpUserAgentParser.AspNetCore.IHttpUserAgentParserAccessor) caches the parsed result in `HttpContext.Items`, inspecting the client in middleware and again inside downstream endpoints parses the header only once:

```csharp
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.AspNetCore;

app.Use(async (HttpContext context, RequestDelegate next) =>
{
    var accessor = context.RequestServices.GetRequiredService<IHttpUserAgentParserAccessor>();
    HttpUserAgentInformation? info = accessor.Get(context);

    if (info is { RobotCategory: HttpUserAgentRobotCategory.AiTraining })
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    await next(context);
});
```

### Ambient Request Access in Services

When using `AddHttpUserAgentParserContextAccessor()`:

```csharp
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.AspNetCore;

public sealed class RequestGuardService(IHttpUserAgentParserContextAccessor accessor)
{
    public bool IsCurrentRequestFromRobot()
    {
        // Returns null outside an HTTP request or when no User-Agent header is present
        return accessor.Get()?.IsRobot() ?? false;
    }
}
```

### Reading Only the Raw Header

If you only need the raw `User-Agent` header value without parsing it, call [`HttpContextExtensions.GetUserAgentString`](xref:MyCSharp.HttpUserAgentParser.AspNetCore.HttpContextExtensions.GetUserAgentString(Microsoft.AspNetCore.Http.HttpContext)):

```csharp
using MyCSharp.HttpUserAgentParser.AspNetCore;

string? rawHeader = httpContext.GetUserAgentString();
```

## Native AOT Compatibility

`MyCSharp.HttpUserAgentParser.AspNetCore` is fully **trimming and Native AOT compatible** and is verified in CI across .NET 8, 9, 10 and 11.

## Next Steps

- [Telemetry & Observability](telemetry.md) — Track `user_agent.present` and `user_agent.missing` metrics with OpenTelemetry or `dotnet-counters`.
- [Robots, Devices & Hosts](classification.md) — Learn how robot categories, device categories, and WebView/Electron host detection work.
