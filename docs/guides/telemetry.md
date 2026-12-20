---
title: Telemetry & Observability
description: Enable opt-in System.Diagnostics.Metrics Meters or EventCounters across all three packages, export to OpenTelemetry, Prometheus, and Application Insights, and monitor live with dotnet-counters.
---

# Telemetry & Observability

Telemetry across all three packages is **opt-in** and **modular**:

- **Off by default** — Hot paths check an enable flag and skip timing and counter updates while disabled.
- **Modular per package** — Telemetry settings are static per package. Enabling or replacing a meter affects all providers of that package, including those in other DI containers.
- **Dual support** — Choose modern native **`System.Diagnostics.Metrics` Meters** (recommended for OpenTelemetry and Native AOT) or classic **`EventCounters`**.

---

## Native Meters (`System.Diagnostics.Metrics`)

Native meters are the recommended observability mechanism for modern .NET, OpenTelemetry, Prometheus, Azure Monitor, and Native AOT applications.

### Enabling Meters via Fluent DI

```csharp
using MyCSharp.HttpUserAgentParser.AspNetCore.DependencyInjection;
using MyCSharp.HttpUserAgentParser.DependencyInjection;
using MyCSharp.HttpUserAgentParser.MemoryCache.DependencyInjection;

builder.Services
    .AddHttpUserAgentMemoryCachedParser()
    .AddHttpUserAgentParserAccessor()
    .WithMeterTelemetry()            // Core parser meters (optional)
    .WithMemoryCacheMeterTelemetry() // IMemoryCache hit/miss/size meters
    .WithAspNetCoreMeterTelemetry(); // ASP.NET Core header present/missing meters
```

### Meter Names & Instruments

| Package | Default Meter Name | Instrument | Kind | Unit | Notes |
| --- | --- | --- | --- | --- | --- |
| Core | `mycsharp.http_user_agent_parser` | `parse.requests` | Counter | `{call}` | Total `Parse`, `ParseSpan` and `ParseUtf8` calls |
| Core | `mycsharp.http_user_agent_parser` | `parse.duration` | Histogram | `s` | Parse duration in seconds |
| Core | `mycsharp.http_user_agent_parser` | `cache.hit` | Counter | `{call}` | `HttpUserAgentParserCachedProvider` hits |
| Core | `mycsharp.http_user_agent_parser` | `cache.miss` | Counter | `{call}` | `HttpUserAgentParserCachedProvider` misses |
| Core | `mycsharp.http_user_agent_parser` | `cache.size` | ObservableGauge | `{entry}` | Entries across all live `CachedProvider` instances |
| MemoryCache | `mycsharp.http_user_agent_parser.memorycache` (`HttpUserAgentParserMemoryCachedProvider.MeterName`) | `cache.hit` | Counter | `{call}` | `IMemoryCache` provider hits |
| MemoryCache | `mycsharp.http_user_agent_parser.memorycache` | `cache.miss` | Counter | `{call}` | `IMemoryCache` provider misses |
| MemoryCache | `mycsharp.http_user_agent_parser.memorycache` | `cache.size` | ObservableGauge | `{entry}` | Entries across all live `MemoryCachedProvider` instances |
| ASP.NET Core | `mycsharp.http_user_agent_parser.aspnetcore` | `user_agent.present` | Counter | `{call}` | Reads returning at least one header value |
| ASP.NET Core | `mycsharp.http_user_agent_parser.aspnetcore` | `user_agent.missing` | Counter | `{call}` | Reads returning no header values |

These counters measure header reads. A value containing only whitespace counts as present even though the accessor returns `null`. Each direct call to `GetUserAgentString()` reads the header again. A cached `Get` result avoids the read.

### Custom Meter Prefix or Custom `Meter` Instance

Customize the default `mycsharp.` prefix with `WithMeterTelemetryPrefix`, `WithMemoryCacheMeterTelemetryPrefix`, or `WithAspNetCoreMeterTelemetryPrefix`:

```csharp
using MyCSharp.HttpUserAgentParser.DependencyInjection;

builder.Services
    .AddHttpUserAgentParser()
    .WithMeterTelemetryPrefix("acme."); // -> "acme.http_user_agent_parser"
    // Pass "" to remove the prefix:    -> "http_user_agent_parser"
```

Prefix validation rules:
- `""` (empty string) removes the prefix.
- Otherwise, the prefix must consist of **ASCII letters or digits** followed by a trailing **`.`** (e.g. `"acme."`).

You can also pass your own `System.Diagnostics.Metrics.Meter` instance to `WithMeterTelemetry(meter)`, `WithMemoryCacheMeterTelemetry(meter)`, or `WithAspNetCoreMeterTelemetry(meter)`:

> [!IMPORTANT]
> - Caller-supplied `Meter` instances are never disposed by the library.
> - Core and `MemoryCache` **must use separate `Meter` instances**, because both register `cache.hit`, `cache.miss` and `cache.size`. Passing a meter already used by one package to the other throws `ArgumentException`.
> - ASP.NET Core may share a `Meter` with either Core or `MemoryCache`.

### Exporting Native Meters to OpenTelemetry

Install `OpenTelemetry.Extensions.Hosting` and `OpenTelemetry.Exporter.OpenTelemetryProtocol`.

```csharp
using MyCSharp.HttpUserAgentParser.MemoryCache;
using OpenTelemetry.Metrics;

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics
            .AddMeter("mycsharp.http_user_agent_parser")
            .AddMeter(HttpUserAgentParserMemoryCachedProvider.MeterName)
            .AddMeter("mycsharp.http_user_agent_parser.aspnetcore")
            .AddOtlpExporter();
    });
```

---

## EventCounters (`EventSource`)

If you monitor services with `dotnet-counters` or `OpenTelemetry.Instrumentation.EventCounters`, enable EventCounters with the fluent `.With*Telemetry()` methods:

```csharp
using MyCSharp.HttpUserAgentParser.AspNetCore.DependencyInjection;
using MyCSharp.HttpUserAgentParser.DependencyInjection;
using MyCSharp.HttpUserAgentParser.MemoryCache.DependencyInjection;

builder.Services
    .AddHttpUserAgentMemoryCachedParser()
    .AddHttpUserAgentParserAccessor()
    .WithTelemetry()
    .WithMemoryCacheTelemetry()
    .WithAspNetCoreTelemetry();
```

### EventSource Names & Counters

| Package | EventSource Name (Constant) | Counters |
| --- | --- | --- |
| Core | `MyCSharp.HttpUserAgentParser` ([`HttpUserAgentParserEventSource.EventSourceName`](xref:MyCSharp.HttpUserAgentParser.Telemetry.HttpUserAgentParserEventSource.EventSourceName)) | `parse-requests`, `parse-duration` (s), `cache-hit`, `cache-miss`, `cache-size` |
| MemoryCache | `MyCSharp.HttpUserAgentParser.MemoryCache` ([`HttpUserAgentParserMemoryCacheEventSource.EventSourceName`](xref:MyCSharp.HttpUserAgentParser.MemoryCache.Telemetry.HttpUserAgentParserMemoryCacheEventSource.EventSourceName)) | `cache-hit`, `cache-miss`, `cache-size` |
| ASP.NET Core | `MyCSharp.HttpUserAgentParser.AspNetCore` ([`HttpUserAgentParserAspNetCoreEventSource.EventSourceName`](xref:MyCSharp.HttpUserAgentParser.AspNetCore.Telemetry.HttpUserAgentParserAspNetCoreEventSource.EventSourceName)) | `useragent-present`, `useragent-missing` |

### Live Monitoring with `dotnet-counters`

```shell
dotnet-counters monitor --process-id <pid> MyCSharp.HttpUserAgentParser
dotnet-counters monitor --process-id <pid> MyCSharp.HttpUserAgentParser.MemoryCache
dotnet-counters monitor --process-id <pid> MyCSharp.HttpUserAgentParser.AspNetCore
```

### Exporting EventCounters to OpenTelemetry & Application Insights

In addition to the hosting and OTLP exporter packages, install `OpenTelemetry.Instrumentation.EventCounters` (prerelease).

```csharp
using MyCSharp.HttpUserAgentParser.AspNetCore.Telemetry;
using MyCSharp.HttpUserAgentParser.MemoryCache.Telemetry;
using MyCSharp.HttpUserAgentParser.Telemetry;
using OpenTelemetry.Metrics;

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics
            .AddEventCountersInstrumentation(options =>
            {
                options.AddEventSources(
                    HttpUserAgentParserEventSource.EventSourceName,
                    HttpUserAgentParserMemoryCacheEventSource.EventSourceName,
                    HttpUserAgentParserAspNetCoreEventSource.EventSourceName);
            })
            .AddOtlpExporter(); // or AddAzureMonitorMetricExporter() for Application Insights
    });
```

> [!NOTE]
> **Native AOT & EventCounters**: Native `System.Diagnostics.Metrics` meters work out of the box in Native AOT apps. `EventCounters` rely on `EventSource`, which is disabled by default under Native AOT — add `<EventSourceSupport>true</EventSourceSupport>` to your app's `.csproj` if you use EventCounters in a Native AOT executable.
