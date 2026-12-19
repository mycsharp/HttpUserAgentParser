// Copyright © https://myCSharp.de - all rights reserved

#if BENCHMARK_BASELINE
extern alias Baseline;
#endif

using BenchmarkDotNet.Attributes;
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.Providers;

namespace HttpUserAgentParser.Benchmarks;

[MemoryDiagnoser]
public class RobotRuleSetupBenchmarks
{
    private static readonly (string Key, string Value)[] s_rules =
        [("Log Spider", "Log"), ("C++Bot", "Literal"), ("TenantBot", "Tenant")];

    [Benchmark]
    public HttpUserAgentRobotSet Replace() => HttpUserAgentRobotSet.Create(s_rules);

    [Benchmark]
    public HttpUserAgentRobotSet Extend() => HttpUserAgentRobotSet.ExtendDefaults(s_rules);
}

[MemoryDiagnoser]
public class RobotRuleBenchmarks
{
    private const int Operations = MixedWorkloadBenchmarks.OperationsPerInvoke;
    private readonly HttpUserAgentParserDefaultProvider _global = new();
    private readonly HttpUserAgentParserDefaultProvider _fixed = HttpUserAgentParserDefaultProvider.Create(HttpUserAgentRobotSet.Default);
    private readonly HttpUserAgentParserDefaultProvider _extended = HttpUserAgentParserDefaultProvider.Create(HttpUserAgentRobotSet.ExtendDefaults([("TenantBot", "Tenant")]));
    private readonly HttpUserAgentParserCachedProvider _globalCache = new();
    private readonly HttpUserAgentParserCachedProvider _fixedCache = HttpUserAgentParserCachedProvider.Create(HttpUserAgentRobotSet.Default);
    private string[] _headers;
#if BENCHMARK_BASELINE
    private readonly Baseline::MyCSharp.HttpUserAgentParser.Providers.HttpUserAgentParserDefaultProvider _previous = new();
    private readonly Baseline::MyCSharp.HttpUserAgentParser.Providers.HttpUserAgentParserCachedProvider _previousCache = new();
#endif

    [GlobalSetup]
    public void Setup()
    {
        _headers = MixedWorkloadBenchmarks.CreateWorkload("All");
        foreach (string header in _headers)
        {
            _globalCache.Parse(header);
            _fixedCache.Parse(header);
#if BENCHMARK_BASELINE
            _previousCache.Parse(header);
#endif
        }
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int Global() => Parse(_global);

    [Benchmark(OperationsPerInvoke = Operations)]
    public int Fixed() => Parse(_fixed);

    [Benchmark(OperationsPerInvoke = Operations)]
    public int Extended() => Parse(_extended);

    [Benchmark(OperationsPerInvoke = Operations)]
    public int GlobalHit() => Parse(_globalCache);

    [Benchmark(OperationsPerInvoke = Operations)]
    public int FixedHit() => Parse(_fixedCache);

    private int Parse<T>(T provider) where T : IHttpUserAgentParserProvider
    {
        int sum = 0;
        foreach (string header in _headers)
        {
            sum += (int)provider.Parse(header).Type;
        }

        return sum;
    }
#if BENCHMARK_BASELINE
    [Benchmark(OperationsPerInvoke = Operations)]
    public int Previous() => ParsePrevious(_previous);

    [Benchmark(OperationsPerInvoke = Operations)]
    public int PreviousHit() => ParsePrevious(_previousCache);

    private int ParsePrevious<T>(T provider) where T : Baseline::MyCSharp.HttpUserAgentParser.Providers.IHttpUserAgentParserProvider
    {
        int sum = 0;
        foreach (string header in _headers)
        {
            sum += (int)provider.Parse(header).Type;
        }

        return sum;
    }
#endif
}
