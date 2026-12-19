---
title: Caching & MemoryCache
description: Compare the three IHttpUserAgentParserProvider implementations, configure ConcurrentDictionary rotation or IMemoryCache expiration and size limits, and build custom providers.
---

# Caching & MemoryCache

In web applications and APIs, the same `User-Agent` headers arrive repeatedly across thousands of requests. Parsing through [`IHttpUserAgentParserProvider`](xref:MyCSharp.HttpUserAgentParser.Providers.IHttpUserAgentParserProvider) lets you switch caching strategies through Dependency Injection without changing consumer code.

## Choosing a Provider

| Provider | Package | Cache Strategy | Default Limit | Expiration | Best For |
| --- | --- | --- | --- | --- | --- |
| [`HttpUserAgentParserDefaultProvider`](xref:MyCSharp.HttpUserAgentParser.Providers.HttpUserAgentParserDefaultProvider) | `MyCSharp.HttpUserAgentParser` | None (parses every call) | — | — | Log pipelines, batch processing, highly unique headers |
| [`HttpUserAgentParserCachedProvider`](xref:MyCSharp.HttpUserAgentParser.Providers.HttpUserAgentParserCachedProvider) | `MyCSharp.HttpUserAgentParser` | Bounded `ConcurrentDictionary` with atomic generation rotation | `10,000` entries | None (rotates on a miss when full) | Services with repeated headers that need a bounded cache without expiration policies |
| [`HttpUserAgentParserMemoryCachedProvider`](xref:MyCSharp.HttpUserAgentParser.MemoryCache.HttpUserAgentParserMemoryCachedProvider) | `MyCSharp.HttpUserAgentParser.MemoryCache` | Isolated `IMemoryCache` | `256` entries (`SizeLimit`) | `1 day` sliding | Web apps needing sliding/absolute expiration, size caps, priority or eviction callbacks |

> [!NOTE]
> All DI registration extensions are idempotent (`TryAddSingleton`) and register the provider as a singleton for [`IHttpUserAgentParserProvider`](xref:MyCSharp.HttpUserAgentParser.Providers.IHttpUserAgentParserProvider). Both cached providers key by the exact header string (`StringComparison.Ordinal`) and, by default, invalidate cached entries when [`HttpUserAgentStatics.SetRobots`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentStatics.SetRobots(System.Collections.Generic.IEnumerable{System.ValueTuple{System.String,System.String}})) is called.

---

## Fixed robot rules

Pass a [robot set](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentRobotSet) to keep a provider
independent of later calls to `SetRobots`. Choose one registration per container.

```csharp
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.DependencyInjection;

var rules = HttpUserAgentRobotSet.ExtendDefaults([("Log Spider", "Internal crawler")]);
builder.Services.AddHttpUserAgentCachedParser(rules, maxCacheEntries: 4096);
```

For an uncached provider use `AddHttpUserAgentParser(rules)`. For the MemoryCache package use
`AddHttpUserAgentMemoryCachedParser(options => options.RobotSet = rules)`.
Each cached provider owns its own entries.

## Consuming `IHttpUserAgentParserProvider`

Inject [`IHttpUserAgentParserProvider`](xref:MyCSharp.HttpUserAgentParser.Providers.IHttpUserAgentParserProvider) into any service:

```csharp
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.Providers;

public sealed class ClientAnalyticsService(IHttpUserAgentParserProvider parser)
{
    public string Summarize(string userAgent)
    {
        HttpUserAgentInformation info = parser.Parse(userAgent);
        return info.IsRobot()
            ? $"Bot: {info.Name} ({info.RobotCategory})"
            : $"{info.Name ?? "Unknown"} on {info.GetDeviceCategory()}";
    }
}
```

---

## Option 1: No Cache (`AddHttpUserAgentParser`)

Registers [`HttpUserAgentParserDefaultProvider`](xref:MyCSharp.HttpUserAgentParser.Providers.HttpUserAgentParserDefaultProvider) with zero cache memory overhead:

```csharp
using MyCSharp.HttpUserAgentParser.DependencyInjection;

builder.Services.AddHttpUserAgentParser();
```

---

## Option 2: In-Process `ConcurrentDictionary` Cache

Registers [`HttpUserAgentParserCachedProvider`](xref:MyCSharp.HttpUserAgentParser.Providers.HttpUserAgentParserCachedProvider), which ships inside the core package:

```csharp
using MyCSharp.HttpUserAgentParser.DependencyInjection;

// Omit the argument for the default limit of 10,000 entries.
builder.Services.AddHttpUserAgentCachedParser(maxCacheEntries: 4096);
```

### How Rotation Works

`HttpUserAgentParserCachedProvider` swaps in an empty dictionary on the first miss after reaching `MaxCacheEntries` (default `10_000`). Concurrent writers can temporarily exceed the threshold. Entries have no time-based expiration. With a limit of two, the sequence `A, B, A, C` gives two misses, a hit for `A`, then a miss for `C` that replaces the generation containing `A` and `B`.

---

## Option 3: `IMemoryCache` Provider (`MemoryCache` Package)

For sliding or absolute expiration, eviction policies or size budgets, use the `MemoryCache` package. For the examples [install the package from `main`](getting-started.md#installation). To use the published package, run

```shell
dotnet add package MyCSharp.HttpUserAgentParser.MemoryCache
```

Register and configure [`HttpUserAgentParserMemoryCachedProviderOptions`](xref:MyCSharp.HttpUserAgentParser.MemoryCache.HttpUserAgentParserMemoryCachedProviderOptions):

```csharp
using Microsoft.Extensions.Caching.Memory;
using MyCSharp.HttpUserAgentParser.MemoryCache.DependencyInjection;

builder.Services.AddHttpUserAgentMemoryCachedParser(options =>
{
    // Maximum number of unique User-Agent entries (default: 256)
    options.CacheOptions.SizeLimit = 2048;

    // Sliding expiration per entry (default: 1 day)
    options.CacheEntryOptions.SlidingExpiration = TimeSpan.FromMinutes(60);

    // Optional absolute upper lifetime and cache priority
    options.CacheEntryOptions.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
    options.CacheEntryOptions.Priority = CacheItemPriority.Normal;
});
```

### Lifecycle & Behavior Details

- **Isolated cache**: `HttpUserAgentParserMemoryCachedProvider` owns its own internal `MemoryCache` instance, completely separate from your application's shared `IMemoryCache`.
- **Automatic disposal**: Because the provider implements `IDisposable` and is registered as a singleton, the DI container disposes the provider and its cache on application shutdown.
- **Entry size**: Every entry receives all configured `CacheEntryOptions` (expiration tokens, eviction callbacks, priority) and uses application-defined size units. The default size is `1` per entry regardless of header length unless `CacheEntryOptions.Size` is explicitly set.
- **Best-effort concurrency**: Concurrent misses for the same uncached header can parse in parallel; telemetry counters are best-effort.

---

## Custom Providers

You can register your own [`IHttpUserAgentParserProvider`](xref:MyCSharp.HttpUserAgentParser.Providers.IHttpUserAgentParserProvider) implementation (for example, backed by a distributed cache or hybrid cache) while preserving trimming and Native AOT compatibility:

```csharp
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.DependencyInjection;
using MyCSharp.HttpUserAgentParser.Providers;

builder.Services.AddHttpUserAgentParser<CustomUserAgentProvider>();

public sealed class CustomUserAgentProvider : IHttpUserAgentParserProvider
{
    public HttpUserAgentInformation Parse(string userAgent)
    {
        // Add custom pre-processing or caching here
        return HttpUserAgentParser.Parse(userAgent);
    }
}
```

## Next Steps

- [ASP.NET Core Integration](aspnetcore.md) — Combine your chosen cache provider with per-request ASP.NET Core accessors.
- [Telemetry & Observability](telemetry.md) — Track `cache.hit`, `cache.miss` and `cache.size` metrics.
