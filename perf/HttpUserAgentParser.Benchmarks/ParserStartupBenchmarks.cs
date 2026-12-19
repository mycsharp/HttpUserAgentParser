// Copyright © https://myCSharp.de - all rights reserved

#if BENCHMARK_BASELINE
extern alias Baseline;
#endif

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using MyCSharp.HttpUserAgentParser;
using Parser = MyCSharp.HttpUserAgentParser.HttpUserAgentParser;

namespace HttpUserAgentParser.Benchmarks;

// Each sample gets a fresh process. Keep compatibility initialization separate from the parser.
[SimpleJob(RunStrategy.ColdStart, launchCount: 12, warmupCount: 0, iterationCount: 1, invocationCount: 1)]
public class ParserStartupBenchmarks
{
    private const string Header = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0 Safari/537.36";

    [Benchmark]
    public string FirstParse() => Parser.Parse(Header).Name;

    [Benchmark]
    public int FirstCompatibilityAccess() => HttpUserAgentStatics.Browsers.Count + HttpUserAgentStatics.Platforms.Count;

#if BENCHMARK_BASELINE
    [Benchmark]
    public string PreviousFirstParse() => Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentParser.Parse(Header).Name;

    [Benchmark]
    public int PreviousFirstCompatibilityAccess() => Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentStatics.Browsers.Count
        + Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentStatics.Platforms.Count;
#endif
}
