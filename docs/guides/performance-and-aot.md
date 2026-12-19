---
title: Performance & Native AOT
description: Explore .NET 11 parser benchmarks, library comparisons against UAParser and DeviceDetector.NET, zero-allocation hot-path patterns, and Native AOT & trimming verification.
---

# Performance & Native AOT

Parsing time and allocations depend on the input, the requested fields and whether the result is cached.

- **No regular expressions on the parse path** — detection uses vectorized searches (`SearchValues<string>` on .NET 9+) and a shared index with a 128-bit mask per rule table. For each eligible key the index selects an uncommon three-character sequence at each alignment. Exact comparisons confirm candidates.
- **Borrowed spans** — [`ParseSpan`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentParser.ParseSpan(System.ReadOnlySpan{System.Char})), `ParseUtf8` and the borrowed-version overload of `TryGetBrowser` avoid string allocations. Pool misses and telemetry can allocate.
- **Native AOT & trimming** — continuously verified in CI across .NET 8, 9, 10 and 11 on both Linux and Windows.

---

## .NET 11 Parser Benchmarks

BenchmarkDotNet 0.16.0-preview.2 measures Release builds on Windows 10 x64 with an AMD Ryzen 9 9950X, .NET SDK 11.0.101 and runtime 11.0.1. Each case uses three process launches with four warm-up and eight measurement iterations per launch, targeting 200 ms per iteration.

The table reports time and managed allocation per uncached `Parse(string)` call. Each mixed workload cycles through its inputs in order for 5,280 headers per invocation. The API snapshot contains 60 headers from useragents.me. Googlebot and OAI-AdsBot each use a single repeated header.

| Input | Mean | StdDev | Allocated |
| --- | ---: | ---: | ---: |
| Full catalog (96) | 142.49 ns | 7.041 ns | 17 B |
| Browsers (44) | 193.59 ns | 3.261 ns | 37 B |
| Crawlers (48) | 87.08 ns | 1.100 ns | 0 B |
| Unknown clients (4) | 81.70 ns | 1.207 ns | 0 B |
| API snapshot (60) | 175.93 ns | 9.024 ns | 29 B |
| Googlebot | 14.32 ns | 1.592 ns | 0 B |
| OAI-AdsBot | 133.42 ns | 3.809 ns | 0 B |

The standalone detectors run on the full catalog. `GetBrowser` returns the version as a string. The three-argument `TryGetBrowser` overload returns a slice of the input.

| Detector | Mean | StdDev | Allocated |
| --- | ---: | ---: | ---: |
| `GetPlatform` | 82.56 ns | 3.105 ns | 0 B |
| `GetMobileDevice` | 116.55 ns | 3.199 ns | 0 B |
| `GetBrowser` | 87.18 ns | 3.587 ns | 18 B |
| `TryGetBrowser` with a borrowed version | 82.88 ns | 1.707 ns | 0 B |

---

## Library Comparison on .NET 11

BenchmarkDotNet ShortRun (three launches, four warm-ups and eight measured iterations per launch) comparing `MyCSharp.HttpUserAgentParser` against UAParser 3.1.47 and DeviceDetector.NET 6.5.2.1.

<div class="chart-card">
  <img class="chart-light" src="../benchmarks/library-comparison-net11.svg" alt="Mean parse times for Chrome on Windows and APIs-Google by library and operation on .NET 11">
  <img class="chart-dark" src="../benchmarks/library-comparison-net11-dark.svg" alt="Mean parse times for Chrome on Windows and APIs-Google by library and operation on .NET 11">
</div>

| Library | Measured Operation | Chrome on Windows | Allocated | APIs-Google | Allocated |
| --- | --- | ---: | ---: | ---: | ---: |
| **MyCSharp** | `Parse` | **245.19 ns** | **48 B** | **93.80 ns** | **0 B** |
| **MyCSharp** | Result cache hit | **19.58 ns** | **0 B** | **14.72 ns** | **0 B** |
| UAParser | Reused compiled parser | 137,828.53 ns | 37,400 B | 130,776.50 ns | 45,832 B |
| UAParser | `GetDefault` + `Parse` | 11,400,249.48 ns | 11,653,491 B | 10,276,622.73 ns | 12,010,118 B |
| DeviceDetector.NET | New detector + `Parse` | 974,029.51 ns | 192,704 B | 543,453.63 ns | 315,204 B |

MyCSharp `Parse` reads the header on each call. A result cache hit in `HttpUserAgentParserCachedProvider` returns a stored result for the exact string. UAParser parses on every call, either with a shared compiled parser or with `GetDefault()` inside the measurement. The DeviceDetector.NET measurement includes construction, parsing and reading the client, OS, device, brand and model.

The operations return different information and include different setup costs. Use the rows that match how your application calls each library.

---

## Choosing a parsing method

- **Repeated headers.** Use [the dictionary cache](caching.md) when many requests share the same header. Use the MemoryCache provider for time-based expiration. With mostly unique headers, measure cache misses and eviction costs before choosing a cache.
- **Borrowed input.** Use `ParseSpan` for characters and `ParseUtf8` for a complete UTF-8 header. Use `Parse(string)` when the result needs to outlive the input buffer.
- **Optional classification.** Call `GetDeviceCategory()` and `GetHost()` only when needed. UTF-8 results decode the header again for these checks.
- **Single fields.** The [standalone detectors](getting-started.md#standalone-detectors) let you check a robot, browser, platform or mobile device independently.

---

## Running Benchmarks Locally

Run these commands from the repository root to reproduce the measurements.

```shell
# Library comparison
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*LibraryComparison*" --launchCount 3 --warmupCount 4 --iterationCount 8 --iterationTime 200

# Parser, standalone detectors and robot rule sets
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*MixedWorkloadBenchmarks.Parse" "*HttpUserAgentParserBenchmarks.Parse*Googlebot*" "*HttpUserAgentParserBenchmarks.Parse*OAI-AdsBot*" "*DetectorWorkloadBenchmarks.*" "*RobotRule*Benchmarks.*" --launchCount 3 --warmupCount 4 --iterationCount 8 --iterationTime 200
```

The [robot rule benchmarks](https://github.com/mycsharp/HttpUserAgentParser/blob/main/docs/benchmarks/robot-rules.md) cover setup, uncached parsing and dictionary cache hits for providers with fixed or process-wide rules.

To measure full results, UTF-8 input or cache contention, select one of these suites.

```shell
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*FullResultBenchmarks*" --warmupCount 3 --iterationCount 9 --iterationTime 200 --launchCount 3
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*Utf8Benchmarks*"
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*CacheWorkloadBenchmarks*" "*CacheRotationBenchmarks*" --job short
```

---

## Native AOT & Trimming

All three NuGet packages are annotated with `<IsAotCompatible>true</IsAotCompatible>`. Every pull request and `main` build publishes and executes `tests/HttpUserAgentParser.NativeAot.Smoke` on **Linux (`linux-x64`) and Windows (`win-x64`) across .NET 8, 9, 10 and 11**:

```shell
dotnet publish tests/HttpUserAgentParser.NativeAot.Smoke -c Release -f net11.0 -r linux-x64
```

The smoke test roots all three assemblies so every trimming or AOT warning fails the publish, and verifies at runtime:

- Parsing of browsers, platforms, mobile devices, robots, device categories and hosts
- Source-generated regular expressions on [`HttpUserAgentStatics`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentStatics)
- Dependency Injection with both cached providers and both ASP.NET Core accessors
- Native `System.Diagnostics.Metrics` meters via `MeterListener`
- `EventCounters` via `EventListener` (requires `<EventSourceSupport>true</EventSourceSupport>` in Native AOT apps)
