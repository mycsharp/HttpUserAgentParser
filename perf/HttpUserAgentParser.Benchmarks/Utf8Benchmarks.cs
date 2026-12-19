// Copyright © https://myCSharp.de - all rights reserved

using System.Text;
using BenchmarkDotNet.Attributes;
using MyCSharp.HttpUserAgentParser;
using Parser = MyCSharp.HttpUserAgentParser.HttpUserAgentParser;

namespace HttpUserAgentParser.Benchmarks;

[MemoryDiagnoser]
public class Utf8Benchmarks
{
    private const int Operations = MixedWorkloadBenchmarks.OperationsPerInvoke;
    private byte[][] _headers;

    [Params("All", "Browsers", "Snapshot", "IIS", "Unicode", "Long")]
    public string Workload { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        string prefix = Workload switch
        {
            "Unicode" => "東京/é 🚀 ",
            "Long" => new string('x', 1024) + " ",
            _ => string.Empty,
        };
        _headers = [.. MixedWorkloadBenchmarks.CreateWorkload(Workload).Select(h => Encoding.UTF8.GetBytes(prefix + h))];
        if (DecodeAndParse() != ParseUtf8())
        {
            throw new InvalidOperationException("The UTF-8 and string workloads produced different checksums.");
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
    public int DecodeAndParse()
    {
        int sum = 0;
        foreach (byte[] header in _headers)
        {
            HttpUserAgentInformation result = Parser.Parse(Encoding.UTF8.GetString(header));
            sum += (int)result.Type + (result.Name?.Length ?? 0) + (result.Version?.Length ?? 0)
                + (result.Platform?.Name.Length ?? 0) + (result.MobileDeviceType?.Length ?? 0);
        }

        return sum;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int ParseUtf8()
    {
        int sum = 0;
        foreach (byte[] header in _headers)
        {
            HttpUserAgentUtf8Information result = Parser.ParseUtf8(header);
            sum += (int)result.Type + (result.Name?.Length ?? 0) + result.Version.Length
                + (result.Platform?.Name.Length ?? 0) + (result.MobileDeviceType?.Length ?? 0);
        }

        return sum;
    }
}
