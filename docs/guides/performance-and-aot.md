---
title: Performance & Native AOT
description: Explore .NET 11 parser benchmarks, library comparisons against UAParser and DeviceDetector.NET, zero-allocation hot-path patterns, and Native AOT & trimming verification.
---

# Performance & Native AOT

Parsing time and allocations depend on the input, the requested fields and whether the result is cached.

- **No regular expressions on the parse path** — detection uses vectorized searches (`SearchValues<string>` on .NET 9+) and a 128-bit shared rule index.
- **Borrowed spans** — [`ParseSpan`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentParser.ParseSpan(System.ReadOnlySpan{System.Char})), `ParseUtf8` and the borrowed-version overload of `TryGetBrowser` avoid string allocations. Pool misses and telemetry can allocate.
- **Native AOT & trimming** — continuously verified in CI across .NET 8, 9, 10 and 11 on both Linux and Windows.

---

## .NET 11 Parser Benchmarks

BenchmarkDotNet 0.16.0-preview.2 measures Release builds on Windows 10 x64 with an AMD Ryzen 9 9950X, .NET SDK 11.0.101 and runtime 11.0.1. Each case uses three process launches with four warm-up and eight measurement iterations per launch, targeting 200 ms per iteration.

The table reports time and managed allocation per uncached `Parse(string)` call. Each mixed workload cycles through its inputs in order for 5,280 headers per invocation. The API snapshot contains 60 headers from useragents.me. Googlebot and OAI-AdsBot each use a single repeated header.

| Input | Mean | StdDev | Allocated |
| --- | ---: | ---: | ---: |
| Full catalog (96) | 163.54 ns | 3.177 ns | 17 B |
| Browsers (44) | 255.90 ns | 10.502 ns | 37 B |
| Crawlers (48) | 84.76 ns | 2.612 ns | 0 B |
| Unknown clients (4) | 86.66 ns | 2.922 ns | 0 B |
| API snapshot (60) | 214.23 ns | 7.576 ns | 29 B |
| Googlebot | 11.55 ns | 0.392 ns | 0 B |
| OAI-AdsBot | 146.29 ns | 5.514 ns | 0 B |

The standalone detectors run on the full catalog. `GetBrowser` returns the version as a string. The three-argument `TryGetBrowser` overload returns a slice of the input.

| Detector | Mean | StdDev | Allocated |
| --- | ---: | ---: | ---: |
| `GetPlatform` | 77.30 ns | 1.351 ns | 0 B |
| `GetMobileDevice` | 116.71 ns | 5.101 ns | 0 B |
| `GetBrowser` | 93.47 ns | 1.423 ns | 18 B |
| `TryGetBrowser` with a borrowed version | 92.72 ns | 3.468 ns | 0 B |

---

## Library Comparison on .NET 11

The benchmark passes two fixed strings to MyCSharp, UAParser 3.1.47 and DeviceDetector.NET 6.5.0. One identifies Chrome 90 on Windows 10. The other starts with `APIs-Google`. Times are means per call after warm-up. Allocations cover managed memory per call.

<div class="chart-card">
  <img class="chart-light" src="../benchmarks/library-comparison-net11.svg" alt="Mean call times for Chrome on Windows and APIs-Google on a logarithmic scale. The table gives times and allocations for each operation.">
  <img class="chart-dark" src="../benchmarks/library-comparison-net11-dark.svg" alt="Mean call times for Chrome on Windows and APIs-Google on a logarithmic scale. The table gives times and allocations for each operation.">
</div>

| Library | Operation | Chrome on Windows | Allocated | APIs-Google | Allocated |
| --- | --- | ---: | ---: | ---: | ---: |
| MyCSharp | Parse | 430.27 ns | 48 B | 108.03 ns | 0 B |
| UAParser | Reuse compiled parser + parse | 143.89 µs | 37,400 B | 121.98 µs | 45,832 B |
| UAParser | GetDefault + parse | 11.37 ms | 11,653,552 B | 11.40 ms | 12,010,118 B |
| DeviceDetector.NET | Create detector + parse | 6.94 ms | 5,529,261 B | 8.38 ms | 10,123,023 B |
| MyCSharp | Result cache hit | 19.85 ns | 0 B | 13.17 ns | 0 B |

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
