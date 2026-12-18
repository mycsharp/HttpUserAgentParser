// Copyright © https://myCSharp.de - all rights reserved

using BenchmarkDotNet.Attributes;
using MyCSharp.HttpUserAgentParser.Providers;
using MyCSharp.HttpUserAgentParser.TestHelpers;

namespace HttpUserAgentParser.Benchmarks;

[MemoryDiagnoser]
public class CacheWorkloadBenchmarks
{
    private const int Operations = 20_000;
    private const int HotKeys = 100;
    private HttpUserAgentParserCachedProvider _provider;
    private string[] _headers;

    [Params(1, 4)]
    public int Workers { get; set; }

    [Params(0, 10, 100)]
    public int UniquePercent { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _provider = new HttpUserAgentParserCachedProvider(maxCacheEntries: 1024);
        string browser = UserAgentCatalog.Browsers[0].UserAgent;
        string[] hot = new string[HotKeys];
        for (int i = 0; i < hot.Length; i++)
        {
            hot[i] = $"{browser} Hot/{i}";
            _provider.Parse(hot[i]);
        }

        // Even the mixed workload cycles through more distinct keys than fit in the cache.
        // Rotation evicts the hot keys too, so the actual miss rate may exceed UniquePercent.
        _headers = new string[Operations];
        for (int i = 0; i < Operations; i++)
        {
            _headers[i] = i % 10 < UniquePercent / 10 ? $"{browser} Cold/{i}" : hot[i % HotKeys];
        }
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public void Parse()
    {
        if (Workers == 1)
        {
            ParseBatch(0);
            return;
        }

        Parallel.For(0, Workers, ParseBatch);
    }

    private void ParseBatch(int worker)
    {
        int batchSize = Operations / Workers;
        int start = worker * batchSize;
        foreach (string header in _headers.AsSpan(start, batchSize))
        {
            _provider.Parse(header);
        }
    }
}

// Keep rotation pressure high even on machines with many logical processors.
[MemoryDiagnoser]
public class CacheRotationBenchmarks
{
    private const int Operations = 16_384;
    private readonly HttpUserAgentParserCachedProvider _provider = new(maxCacheEntries: 8);
    private readonly string[] _headers = Enumerable.Range(0, Operations).Select(static i => $"Chrome/{i}").ToArray();

    [Params(1, 16)]
    public int Workers { get; set; }

    [Benchmark(OperationsPerInvoke = Operations)]
    public void Rotate()
    {
        int batch = Operations / Workers;
        Parallel.For(0, Workers, worker =>
        {
            foreach (string header in _headers.AsSpan(worker * batch, batch))
            {
                _provider.Parse(header);
            }
        });
    }
}
