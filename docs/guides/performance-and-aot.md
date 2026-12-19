---
title: Performance & Native AOT
description: Explore .NET 11 parser benchmarks, library comparisons against UAParser and DeviceDetector.NET, zero-allocation hot-path patterns, and Native AOT & trimming verification.
---

# Performance & Native AOT

`MyCSharp.HttpUserAgentParser` is engineered for predictable, sub-microsecond parsing and minimal allocations:

- **No regular expressions on the parse path** — detection uses vectorized searches (`SearchValues<string>` on .NET 9+) and a 128-bit shared rule index.
- **Borrowed spans** — [`ParseSpan`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentParser.ParseSpan(System.ReadOnlySpan{System.Char})), `ParseUtf8` and the borrowed-version overload of `TryGetBrowser` avoid string allocations. Pool misses and telemetry can allocate.
- **Native AOT & trimming** — continuously verified in CI across .NET 8, 9, 10 and 11 on both Linux and Windows.

---

## .NET 11 Parser Benchmarks

Mean time per uncached header on Windows 10 x64, AMD Ryzen 9 9950X, .NET 11.0.0. Each mixed workload processes 5,280 headers per invocation with equal weight per distinct header. The API snapshot contains 60 captured user agents.

| Workload | v3.1.9 | Current Parser | Time Change | Allocated per Parse |
| --- | ---: | ---: | ---: | ---: |
| Catalog browsers (44) | 314.93 ns | **233.07 ns** | −26.0% | 37 B |
| Catalog crawlers (48) | 366.10 ns | **83.96 ns** | −77.1% | 0 B |
| Full catalog (96) | 372.54 ns | **143.52 ns** | −61.5% | 17 B |
| API snapshot (60) | 424.54 ns | **198.03 ns** | −53.4% | 29 B |
| Googlebot | 15.16 ns | **12.64 ns** | −16.6% | 0 B |
| OAI-AdsBot | 812.68 ns | **132.55 ns** | −83.7% | 0 B |

Standalone detectors on .NET 11 (`DetectorWorkloadBenchmarks`, full catalog):
- `GetPlatform`: **78.06 ns** (−26.7%, **0 B**)
- `GetMobileDevice`: **118.87 ns** (−21.5%, **0 B**)
- `TryGetBrowser(ReadOnlySpan<char>, ...)`: **0 B** allocated (vs. 18 B for `GetBrowser`)

---

## Library Comparison on .NET 11

BenchmarkDotNet ShortRun (three warm-ups, three measured iterations) comparing `MyCSharp.HttpUserAgentParser` against UAParser 3.1.47 and DeviceDetector.NET 6.5.0.

<div class="chart-card">
  <img class="chart-light" src="../benchmarks/library-comparison-net11.svg" alt="Mean parse times for Chrome on Windows and APIs-Google by library and operation on .NET 11">
  <img class="chart-dark" src="../benchmarks/library-comparison-net11-dark.svg" alt="Mean parse times for Chrome on Windows and APIs-Google by library and operation on .NET 11">
</div>

| Library | Measured Operation | Chrome on Windows | Allocated | APIs-Google | Allocated |
| --- | --- | ---: | ---: | ---: | ---: |
| **MyCSharp** | `Parse` | **257.80 ns** | **48 B** | **101.34 ns** | **0 B** |
| **MyCSharp** | Result cache hit | **19.24 ns** | **0 B** | **13.03 ns** | **0 B** |
| UAParser | Reused compiled parser | 124,078.83 ns | 37,400 B | 106,577.78 ns | 45,832 B |
| UAParser | `GetDefault` + `Parse` | 10,004,667.19 ns | 11,653,583 B | 9,319,852.60 ns | 12,010,118 B |
| DeviceDetector.NET | New detector + `Parse` | 6,198,998.44 ns | 5,529,304 B | 7,764,429.43 ns | 10,123,039 B |

---

## Hot-Path Best Practices

1. **Use caching in web apps**: Register `AddHttpUserAgentCachedParser()` (in-process rotation) to turn repeated headers into ~19 ns, 0 B lookups, or `AddHttpUserAgentMemoryCachedParser()` (`IMemoryCache`) when you need expiration or size limits.
2. **Choose the input format you already have.** Use `ParseSpan` with characters or `ParseUtf8` with complete UTF-8 headers.
3. **Call `GetDeviceCategory()` and `GetHost()` only when needed**: Both run on demand and add zero cost to `Parse` / `ParseSpan` when unused.
4. **Use standalone `TryGet*` methods when you only need one signal**: Checking `TryGetRobot` or `TryGetBrowser(span, out var name, out var version)` avoids running unrelated detectors.
5. **Keep telemetry off unless observed**: All telemetry paths are gated behind a fast boolean check when disabled.

---

## Running Benchmarks Locally

Run the BenchmarkDotNet suites from the repository root:

```shell
# Core parser & mixed workloads
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*HttpUserAgentParserBenchmarks.Parse" "*MixedWorkloadBenchmarks.Parse" --job short --warmupCount 3 --iterationCount 5 --iterationTime 250 --launchCount 3

# Library comparison (MyCSharp vs UAParser vs DeviceDetector.NET)
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*LibraryComparison*"

# Parse vs ParseSpan full-result comparison
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*FullResultBenchmarks*" --warmupCount 3 --iterationCount 9 --iterationTime 200 --launchCount 3

# UTF-8 bytes versus decoding to a string first
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*Utf8Benchmarks*"

# Cache concurrency & rotation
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
