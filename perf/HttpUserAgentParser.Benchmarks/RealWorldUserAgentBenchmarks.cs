// Copyright © https://myCSharp.de - all rights reserved

#if BENCHMARK_BASELINE
extern alias Baseline;
#endif

using BenchmarkDotNet.Attributes;
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.TestHelpers;
using Parser = MyCSharp.HttpUserAgentParser.HttpUserAgentParser;

namespace HttpUserAgentParser.Benchmarks;

/// <summary>Cost of checking the host on ordinary browsers, IIS logs and explicit host markers.</summary>
[MemoryDiagnoser]
public class BrowserHostBenchmarks
{
    private string[] _headers;
    private HttpUserAgentInformation[] _parsed = [];

    [Params("Browsers", "IISBrowsers", "Embedded", "IISEmbedded")]
    public string Workload { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _headers = MixedWorkloadBenchmarks.CreateWorkload("Browsers");
        if (Workload is "Embedded" or "IISEmbedded")
        {
            for (int i = 0; i < _headers.Length; i++)
            {
                _headers[i] = i % 2 == 0
                    ? "Mozilla/5.0 (Linux; Android 14; Pixel 8; wv) AppleWebKit/537.36 Chrome/125.0 Mobile Safari/537.36"
                    : "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 MyApp/1.0 Chrome/128.0.1 Electron/32.2.3 Safari/537.36";
            }
        }

        if (Workload is "IISBrowsers" or "IISEmbedded")
        {
            _headers = Array.ConvertAll(_headers, static header => header.Replace(' ', '+'));
        }

        _parsed = Array.ConvertAll(_headers, Parser.Parse);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = MixedWorkloadBenchmarks.OperationsPerInvoke)]
    public int ParseSpan()
    {
        int sum = 0;
        foreach (string header in _headers)
        {
            sum += Parser.ParseSpan(header).Version.Length;
        }

        return sum;
    }

    [Benchmark(OperationsPerInvoke = MixedWorkloadBenchmarks.OperationsPerInvoke)]
    public int ParseSpanWithHost()
    {
        int sum = 0;
        foreach (string header in _headers)
        {
            HttpUserAgentSpanInformation result = Parser.ParseSpan(header);
            sum += result.Version.Length + (int)result.GetHost(out ReadOnlySpan<char> version) + version.Length;
        }

        return sum;
    }

    /// <summary>The host check alone, on results that were parsed before.</summary>
    [Benchmark(OperationsPerInvoke = MixedWorkloadBenchmarks.OperationsPerInvoke)]
    public int GetHost()
    {
        int sum = 0;
        foreach (HttpUserAgentInformation result in _parsed)
        {
            sum += (int)result.GetHost(out ReadOnlySpan<char> version) + version.Length;
        }

        return sum;
    }
}

/// <summary>Cost of the device category on the catalog, the observed headers and IIS logs.</summary>
[MemoryDiagnoser]
public class DeviceCategoryBenchmarks
{
    private string[] _headers;
    private HttpUserAgentInformation[] _parsed = [];

    [Params("Browsers", "Snapshot", "All", "IIS")]
    public string Workload { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _headers = MixedWorkloadBenchmarks.CreateWorkload(Workload);
        _parsed = Array.ConvertAll(_headers, Parser.Parse);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = MixedWorkloadBenchmarks.OperationsPerInvoke)]
    public int ParseSpan()
    {
        int sum = 0;
        foreach (string header in _headers)
        {
            sum += Parser.ParseSpan(header).Version.Length;
        }

        return sum;
    }

    [Benchmark(OperationsPerInvoke = MixedWorkloadBenchmarks.OperationsPerInvoke)]
    public int ParseSpanWithDeviceCategory()
    {
        int sum = 0;
        foreach (string header in _headers)
        {
            HttpUserAgentSpanInformation result = Parser.ParseSpan(header);
            sum += result.Version.Length + (int)result.GetDeviceCategory();
        }

        return sum;
    }

    /// <summary>The device category alone, on results that were parsed before.</summary>
    [Benchmark(OperationsPerInvoke = MixedWorkloadBenchmarks.OperationsPerInvoke)]
    public int GetDeviceCategory()
    {
        int sum = 0;
        foreach (HttpUserAgentInformation result in _parsed)
        {
            sum += (int)result.GetDeviceCategory();
        }

        return sum;
    }
}

/// <summary>
/// Parses the browser user agents of <see cref="UserAgentCatalog"/>: the most used browsers in their current and previous version.
/// </summary>
[MemoryDiagnoser]
public class BrowserUserAgentBenchmarks
{
    [ParamsSource(nameof(GetUserAgents))]
    public BrowserUserAgent Data { get; set; }

    public static IEnumerable<BrowserUserAgent> GetUserAgents() => UserAgentCatalog.Browsers;

    [Benchmark]
    public string Parse() => Parser.Parse(Data.UserAgent).Name;

#if BENCHMARK_BASELINE
    [Benchmark(Baseline = true)]
    public string ParseBaseline() => Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentParser.Parse(Data.UserAgent).Name;
#endif
}

/// <summary>
/// Parses the search engine, SEO and AI crawler user agents of <see cref="UserAgentCatalog"/>.
/// </summary>
[MemoryDiagnoser]
public class RobotUserAgentBenchmarks
{
    [ParamsSource(nameof(GetUserAgents))]
    public RobotUserAgent Data { get; set; }

    public static IEnumerable<RobotUserAgent> GetUserAgents() => UserAgentCatalog.Robots;

    [Benchmark]
    public string Parse() => Parser.Parse(Data.UserAgent).Name;

#if BENCHMARK_BASELINE
    [Benchmark(Baseline = true)]
    public string ParseBaseline() => Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentParser.Parse(Data.UserAgent).Name;
#endif
}

/// <summary>
/// Parses a mixed workload of real-world user agents in one loop, like a server that sees many different clients.
/// </summary>
/// <remarks>
/// Single user agent benchmarks let Dynamic PGO specialize the code for exactly one input;
/// a mixed workload is closer to production. The reported time is per parsed user agent.
/// </remarks>
[MemoryDiagnoser]
public class MixedWorkloadBenchmarks
{
    // A whole number of passes over the 44, 48, 4, 96 and 60 entry workloads.
    internal const int OperationsPerInvoke = 5280;

    private string[] _userAgents;

    [Params("Browsers", "Robots", "Unknown", "All", "Snapshot")]
    public string Workload { get; set; }

    [GlobalSetup]
    public void Setup() => _userAgents = CreateWorkload(Workload);

    internal static string[] CreateWorkload(string workload)
    {
        IReadOnlyList<string> source = workload switch
        {
            "Browsers" => [.. UserAgentCatalog.Browsers.Select(static ua => ua.UserAgent)],
            "Robots" => [.. UserAgentCatalog.Robots.Select(static ua => ua.UserAgent)],
            "Unknown" => UserAgentCatalog.Unknown,
            "Snapshot" => [.. UserAgentsMeSnapshot.Cases.Select(static ua => ua.UserAgent)],
            "IIS" => [.. UserAgentCatalog.All.Select(static ua => "  " + ua.Replace(' ', '+') + "  ")],
            _ => UserAgentCatalog.All,
        };

        // Repeat the workload to a fixed number of operations, so the per-operation time is comparable between workloads.
        return [.. Enumerable.Range(0, OperationsPerInvoke).Select(i => source[i % source.Count])];
    }

    [Benchmark(OperationsPerInvoke = OperationsPerInvoke)]
    public int Parse()
    {
        int robots = 0;
        foreach (string userAgent in _userAgents)
        {
            if (Parser.Parse(userAgent).Type == MyCSharp.HttpUserAgentParser.HttpUserAgentType.Robot)
            {
                robots++;
            }
        }

        return robots;
    }

    [Benchmark(OperationsPerInvoke = OperationsPerInvoke)]
    public int ParseSpan()
    {
        int robots = 0;
        foreach (string userAgent in _userAgents)
        {
            if (Parser.ParseSpan(userAgent).Type == MyCSharp.HttpUserAgentParser.HttpUserAgentType.Robot)
            {
                robots++;
            }
        }

        return robots;
    }

    [Benchmark(OperationsPerInvoke = OperationsPerInvoke)]
    public int ParseSpanWithRobotMetadata()
    {
        int sum = 0;
        foreach (string userAgent in _userAgents)
        {
            HttpUserAgentSpanInformation result = Parser.ParseSpan(userAgent);
            sum += (int)result.RobotCategory + (result.RobotOperator?.Length ?? 0);
        }

        return sum;
    }

#if BENCHMARK_BASELINE
    [Benchmark(Baseline = true, OperationsPerInvoke = OperationsPerInvoke)]
    public int ParseBaseline()
    {
        int robots = 0;
        foreach (string userAgent in _userAgents)
        {
            if (Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentParser.Parse(userAgent).Type == Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentType.Robot)
            {
                robots++;
            }
        }

        return robots;
    }
#endif
}

/// <summary>
/// Reads all result fields, including the platform and the borrowed version, without formatting them.
/// </summary>
[MemoryDiagnoser]
public class FullResultBenchmarks
{
    private const int Operations = MixedWorkloadBenchmarks.OperationsPerInvoke;
    private string[] _headers;

    [Params("Browsers", "Robots", "Unknown", "All", "Snapshot", "IIS")]
    public string Workload { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _headers = MixedWorkloadBenchmarks.CreateWorkload(Workload);
        int expected = Parse();
        if (expected != ParseSpan())
        {
            throw new InvalidOperationException("The string and span workloads produced different checksums.");
        }
#if BENCHMARK_BASELINE
        if (expected != ParseBaseline())
        {
            throw new InvalidOperationException("The baseline produced a different checksum.");
        }
#endif
    }

#if BENCHMARK_BASELINE
    [Benchmark(OperationsPerInvoke = Operations)]
#else
    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
#endif
    public int Parse()
    {
        int sum = 0;
        foreach (string header in _headers)
        {
            HttpUserAgentInformation result = Parser.Parse(header);
            sum += (int)result.Type + result.UserAgent.Length + (result.Name?.Length ?? 0)
                + (result.Version?.Length ?? 0) + (result.Platform?.Name.Length ?? 0) + (result.MobileDeviceType?.Length ?? 0);
        }

        return sum;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int ParseSpan()
    {
        int sum = 0;
        foreach (string header in _headers)
        {
            HttpUserAgentSpanInformation result = Parser.ParseSpan(header);
            sum += (int)result.Type + result.UserAgent.Length + (result.Name?.Length ?? 0)
                + result.Version.Length + (result.Platform?.Name.Length ?? 0) + (result.MobileDeviceType?.Length ?? 0);
        }

        return sum;
    }

#if BENCHMARK_BASELINE
    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
    public int ParseBaseline()
    {
        int sum = 0;
        foreach (string header in _headers)
        {
            Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentInformation result =
                Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentParser.Parse(header);
            sum += (int)result.Type + result.UserAgent.Length + (result.Name?.Length ?? 0)
                + (result.Version?.Length ?? 0) + (result.Platform?.Name.Length ?? 0) + (result.MobileDeviceType?.Length ?? 0);
        }

        return sum;
    }
#endif
}

/// <summary>
/// Benchmarks the standalone detector methods (<c>GetPlatform</c>, <c>GetMobileDevice</c>, <c>GetBrowser</c> and zero-allocation span <c>TryGetBrowser</c>)
/// over the mixed real-world workload.
/// </summary>
[MemoryDiagnoser]
public class DetectorWorkloadBenchmarks
{
    private const int OperationsPerInvoke = 5280;

    private string[] _userAgents;

    [GlobalSetup]
    public void Setup()
    {
        IReadOnlyList<string> source = UserAgentCatalog.All;
        _userAgents = [.. Enumerable.Range(0, OperationsPerInvoke).Select(i => source[i % source.Count])];
    }

    [Benchmark(OperationsPerInvoke = OperationsPerInvoke)]
    public int GetPlatform()
    {
        int found = 0;
        foreach (string userAgent in _userAgents)
        {
            if (Parser.GetPlatform(userAgent) is not null)
            {
                found++;
            }
        }

        return found;
    }

#if BENCHMARK_BASELINE
    [Benchmark(OperationsPerInvoke = OperationsPerInvoke)]
    public int GetPlatformBaseline()
    {
        int found = 0;
        foreach (string userAgent in _userAgents)
        {
            if (Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentParser.GetPlatform(userAgent) is not null)
            {
                found++;
            }
        }

        return found;
    }
#endif

    [Benchmark(OperationsPerInvoke = OperationsPerInvoke)]
    public int GetMobileDevice()
    {
        int found = 0;
        foreach (string userAgent in _userAgents)
        {
            if (Parser.GetMobileDevice(userAgent) is not null)
            {
                found++;
            }
        }

        return found;
    }

#if BENCHMARK_BASELINE
    [Benchmark(OperationsPerInvoke = OperationsPerInvoke)]
    public int GetMobileDeviceBaseline()
    {
        int found = 0;
        foreach (string userAgent in _userAgents)
        {
            if (Baseline::MyCSharp.HttpUserAgentParser.HttpUserAgentParser.GetMobileDevice(userAgent) is not null)
            {
                found++;
            }
        }

        return found;
    }
#endif

    [Benchmark(OperationsPerInvoke = OperationsPerInvoke)]
    public int GetBrowser()
    {
        int found = 0;
        foreach (string userAgent in _userAgents)
        {
            if (Parser.GetBrowser(userAgent) is not null)
            {
                found++;
            }
        }

        return found;
    }

    [Benchmark(OperationsPerInvoke = OperationsPerInvoke)]
    public int TryGetBrowserSpan()
    {
        int found = 0;
        foreach (string userAgent in _userAgents)
        {
            if (Parser.TryGetBrowser(userAgent.AsSpan(), out _, out _))
            {
                found++;
            }
        }

        return found;
    }
}
