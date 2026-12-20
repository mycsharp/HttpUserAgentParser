# MyCSharp.HttpUserAgentParser.AspNetCore

ASP.NET Core integration for MyCSharp.HttpUserAgentParser.

Repository:
https://github.com/mycsharp/HttpUserAgentParser

## Install

```bash
dotnet add package MyCSharp.HttpUserAgentParser.AspNetCore
```

## Quick start

Register a provider (any of the available ones) and then add the accessor:

The accessor reads the `User-Agent` header of a request, parses it using the registered provider, and caches the result per request in `HttpContext.Items` for subsequent `Get` calls. Use `AddHttpUserAgentParserContextAccessor()` alone when you need both interfaces. The two built-in registrations share one singleton in either order. Custom registrations are preserved and keyed accessors keep independent request caches.

There are two options.

- `AddHttpUserAgentParserAccessor()` registers `IHttpUserAgentParserAccessor`: you pass the `HttpContext` (`Get(httpContext)`). Recommended.
- `AddHttpUserAgentParserContextAccessor()` registers `IHttpUserAgentParserContextAccessor` and `IHttpContextAccessor`: `Get()` uses the current request, `Get(httpContext)` works as well. Useful in services without access to the `HttpContext`; `IHttpContextAccessor` has a small cost on every request.

```csharp
using MyCSharp.HttpUserAgentParser.AspNetCore.DependencyInjection;
using MyCSharp.HttpUserAgentParser.DependencyInjection;

builder.Services
    .AddHttpUserAgentParser()
    .AddHttpUserAgentParserAccessor();
```

For a bounded cache shared across requests, install
[MyCSharp.HttpUserAgentParser.MemoryCache](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.MemoryCache)
and use `AddHttpUserAgentMemoryCachedParser()` in place of `AddHttpUserAgentParser()`.

Usage with the `HttpContext`:

```csharp
public sealed class MyController(IHttpUserAgentParserAccessor accessor) : ControllerBase
{
	[HttpGet]
	public HttpUserAgentInformation? Get() => accessor.Get(HttpContext); // null without (or with an empty) User-Agent header
}

// Minimal API
app.MapGet("/ua", (HttpContext context, IHttpUserAgentParserAccessor accessor) => accessor.Get(context));
```

Usage with the current request (`AddHttpUserAgentParserContextAccessor()`):

```csharp
public sealed class MyService(IHttpUserAgentParserContextAccessor accessor)
{
	public bool IsRobot() => accessor.Get()?.IsRobot() ?? false; // null outside of a request or without User-Agent header
}
```

The package is trimming and Native AOT compatible.

### Just read the header

If you only want the raw User-Agent string:

```csharp
string? ua = HttpContext.GetUserAgentString();
```

### Isolated robot rules

The accessors use the unkeyed `IHttpUserAgentParserProvider`. To parse with
[isolated robot rules](https://github.com/mycsharp/HttpUserAgentParser#isolated-robot-rules),
pass the rule set to its registration:

```csharp
HttpUserAgentRobotSet rules = HttpUserAgentRobotSet.ExtendDefaults([("Log Spider", "Internal crawler")]);
services
	.AddHttpUserAgentCachedParser(rules)
	.AddHttpUserAgentParserAccessor();
```

For keyed providers, register a keyed accessor for each key. Each accessor keeps its own per-request cache entry:

```csharp
services.AddKeyedSingleton<IHttpUserAgentParserProvider>("partner",
	(_, _) => HttpUserAgentParserCachedProvider.Create(HttpUserAgentRobotSet.Create([("Log Spider", "Partner crawler")])));
services.AddKeyedSingleton<IHttpUserAgentParserAccessor>("partner",
	(sp, key) => new HttpUserAgentParserAccessor(sp.GetRequiredKeyedService<IHttpUserAgentParserProvider>(key)));

app.MapGet("/partner", (HttpContext context, [FromKeyedServices("partner")] IHttpUserAgentParserAccessor accessor)
	=> accessor.Get(context)?.Name);
```

## Telemetry (EventCounters)

Telemetry is **modular** and **opt-in**.

### Enable (Fluent API)

```csharp
services
	.AddHttpUserAgentParser()
	.AddHttpUserAgentParserAccessor()
	.WithAspNetCoreTelemetry();
```

> The accessor registration returns the same options object, so you can chain this after any parser registration.

### EventSource + counters

EventSource: `MyCSharp.HttpUserAgentParser.AspNetCore` (constant: `HttpUserAgentParserAspNetCoreEventSource.EventSourceName`)

- `useragent-present` (incrementing)
- `useragent-missing` (incrementing)

### Monitor with dotnet-counters

```bash
dotnet-counters monitor --process-id <pid> MyCSharp.HttpUserAgentParser.AspNetCore
```

## Telemetry (native Meters)

This package can also emit native `System.Diagnostics.Metrics` instruments.

### Enable meters (Fluent API)

```csharp
services
	.AddHttpUserAgentParser()
	.AddHttpUserAgentParserAccessor()
	.WithAspNetCoreMeterTelemetry();
```

Pass your own `Meter` to `WithAspNetCoreMeterTelemetry(meter)` to record to it. A later registration with another meter
replaces the previous one, which then neither records nor reports values; a meter that is registered again reuses its instruments.
The meter the package creates itself (without argument or with a prefix) is reused for the same name and disposed when another
meter replaces it; a measurement that runs exactly during that switch may be lost. Meters you pass in are never disposed.

### Meter + instruments

Meter: `mycsharp.http_user_agent_parser.aspnetcore` (the prefix `mycsharp.` can be changed with `WithAspNetCoreMeterTelemetryPrefix(...)`)

- `user_agent.present` (counter)
- `user_agent.missing` (counter)

These counters measure header reads. A value containing only whitespace counts as present even though the accessor returns `null`. Each direct call to `GetUserAgentString()` reads the header again. A cached `Get` result avoids the read.

## Export to OpenTelemetry / Application Insights

Collect via OpenTelemetry EventCounters instrumentation:

```csharp
using OpenTelemetry.Metrics;

metrics.AddEventCountersInstrumentation(options =>
{
	options.AddEventSources(HttpUserAgentParserAspNetCoreEventSource.EventSourceName);
});
```

Then export using your preferred exporter (OTLP, Prometheus, Azure Monitor / Application Insights, …).

### Export native meters to OpenTelemetry

If you enabled **native meters** (see above), collect them via `AddMeter(...)`:

```csharp
using OpenTelemetry.Metrics;

metrics.AddMeter("mycsharp.http_user_agent_parser.aspnetcore");
```
