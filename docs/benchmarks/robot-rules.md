# Robot rule sets and provider performance on .NET 11

BenchmarkDotNet 0.16.0-preview.2 measures Release builds on Windows 10 x64 with an AMD Ryzen 9 9950X, .NET SDK 11.0.101 and runtime 11.0.1. Each case uses three process launches with four warm-up and eight measurement iterations per launch, targeting 200 ms per iteration. The tables report the mean time, standard deviation and managed allocations per operation.

## Creating a rule set

Each operation copies the same three rules (`Log Spider`, `C++Bot` and `TenantBot`) and builds a matcher. The built-in tables are initialized before measurement. Applications can share one immutable rule set across providers.

| Operation | Mean | StdDev | Allocated |
| --- | ---: | ---: | ---: |
| Replace built-ins with `Create` | 524.3 ns | 23.29 ns | 2.67 KB |
| Append rules with `ExtendDefaults` | 1,400.6 ns | 87.45 ns | 10.72 KB |

BenchmarkDotNet flags multiple clusters of timings for `ExtendDefaults`. Allow for variation when estimating setup cost.

## Parsing without a cache

Each invocation cycles through the 96 catalog headers for 5,280 parses. Times and allocations are per header. The benchmark reads the result type. Browser version strings account for the managed allocations.

| Rules | Mean | StdDev | Allocated |
| --- | ---: | ---: | ---: |
| Process-wide defaults | 163.65 ns | 2.903 ns | 17 B |
| Fixed defaults | 165.78 ns | 3.459 ns | 17 B |
| Fixed defaults plus `TenantBot` | 163.17 ns | 3.944 ns | 17 B |

The parameterless `HttpUserAgentParserDefaultProvider` follows the process-wide rules. The fixed providers use `HttpUserAgentParserDefaultProvider.Create` with either `HttpUserAgentRobotSet.Default` or `HttpUserAgentRobotSet.ExtendDefaults`. No header in this workload matches `TenantBot`.

## Dictionary cache hits

The benchmark fills each `HttpUserAgentParserCachedProvider` before timing the same 5,280 lookups. Each hit returns the stored result. These measurements exclude misses, insertions and cache rotation.

| Rules | Mean | StdDev | Allocated |
| --- | ---: | ---: | ---: |
| Process-wide defaults | 14.10 ns | 0.268 ns | 0 B |
| Fixed defaults | 13.96 ns | 0.214 ns | 0 B |

## Reproduction

Run the following command from the repository root.

```shell
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*RobotRule*Benchmarks.*" --launchCount 3 --warmupCount 4 --iterationCount 8 --iterationTime 200
```
