---
title: HTTP User-Agent parsing for .NET
description: High-performance, allocation-conscious HTTP User-Agent parsing for .NET 8–11 with string, character span and UTF-8 APIs, robot/device/host classification, ASP.NET Core integration, MemoryCache, and Native AOT support.
_layout: landing
---

<section class="hp-hero">
<div class="hp-hero-copy">
<div class="hp-badges">
<span class="hp-badge hp-badge-accent">main · .NET 8 – 11</span>
<span class="hp-badge">Native AOT &amp; Trimming</span>
<span class="hp-badge">UTF-8 &amp; char spans</span>
<span class="hp-badge">100% runtime line coverage</span>
</div>
<h1>HTTP User-Agent parsing for .NET</h1>
<p class="hp-lead">Detect browsers, platforms, mobile devices, device categories, embedded hosts and AI/search crawlers from a single HTTP header — with vectorized searches, zero regex execution on the parse path, and modular ASP.NET Core &amp; caching packages.</p>
<div class="hp-actions">
<a class="hp-btn hp-btn-primary" href="guides/getting-started.md">Get Started</a>
<a class="hp-btn hp-btn-secondary" href="xref:MyCSharp.HttpUserAgentParser">API Reference</a>
<a class="hp-btn hp-btn-ghost" href="guides/performance-and-aot.md">Benchmarks</a>
</div>
<p>Examples target <a href="guides/getting-started.md#installation">packages built from main</a>. The command below installs the published NuGet version.</p>
<div class="hp-install-bar" aria-label="Install core package">
<span class="hp-install-prompt">$</span>
<code>dotnet add package MyCSharp.HttpUserAgentParser</code>
</div>
</div>
<div class="hp-hero-visual">
<div class="hp-logo-frame">
<img src="../res/httpuseragentparser-logo.png" width="216" height="216" alt="MyCSharp.HttpUserAgentParser logo">
</div>
</div>
</section>

<section class="hp-metrics" aria-label="Key performance metrics">
<div class="hp-metric">
<span class="hp-metric-value">142.49 ns</span>
<span class="hp-metric-label">Mean uncached parse</span>
<span class="hp-metric-sub">.NET 11 full 96-agent catalog</span>
</div>
<div class="hp-metric">
<span class="hp-metric-value">0 B</span>
<span class="hp-metric-label">Managed allocations</span>
<span class="hp-metric-sub">Typical <code>ParseSpan</code> calls after warm-up</span>
</div>
<div class="hp-metric">
<span class="hp-metric-value">19.58 ns</span>
<span class="hp-metric-label">Dictionary cache hit</span>
<span class="hp-metric-sub">Chrome on Windows · .NET 11 · 0 B</span>
</div>
<div class="hp-metric">
<span class="hp-metric-value">.NET 8–11</span>
<span class="hp-metric-label">Native AOT verified</span>
<span class="hp-metric-sub">Strong-named &amp; SourceLink enabled</span>
</div>
</section>

<section class="hp-section">
<div class="hp-section-head">
<h2>Parse a header or read it from a request</h2>
<p>Use <code>Parse</code> for a result you can store. Use <code>ParseSpan</code> or <code>ParseUtf8</code> to inspect a header while its buffer is available.</p>
</div>
<div class="hp-code-grid">
<div class="hp-code-panel">
<div class="hp-code-header">
<span class="hp-code-title">Full Parse, Device &amp; Robot Classification</span>
<span class="hp-code-tag">C#</span>
</div>

```csharp
using MyCSharp.HttpUserAgentParser;

var header =
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
    "Chrome/131.0.0.0 Safari/537.36";

var client = HttpUserAgentParser.Parse(header);

Console.WriteLine(client.Name);                // Chrome
Console.WriteLine(client.Version);             // 131.0.0.0
Console.WriteLine(client.Platform?.Name);      // Windows 10
Console.WriteLine(client.GetDeviceCategory()); // Desktop

var bot = HttpUserAgentParser.ParseSpan("GPTBot/1.0");
Console.WriteLine(bot.RobotCategory);          // AiTraining
Console.WriteLine(bot.RobotOperator);          // OpenAI
```

</div>
<div class="hp-code-panel">
<div class="hp-code-header">
<span class="hp-code-title">ASP.NET Core + MemoryCache + Minimal API</span>
<span class="hp-code-tag">Program.cs</span>
</div>

```csharp
using MyCSharp.HttpUserAgentParser.AspNetCore;
using MyCSharp.HttpUserAgentParser.AspNetCore.DependencyInjection;
using MyCSharp.HttpUserAgentParser.MemoryCache.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddHttpUserAgentMemoryCachedParser(options =>
    {
        options.CacheOptions.SizeLimit = 2048;
        options.CacheEntryOptions.SlidingExpiration = TimeSpan.FromHours(1);
    })
    .AddHttpUserAgentParserAccessor();

var app = builder.Build();
app.MapGet("/client", (HttpContext ctx, IHttpUserAgentParserAccessor ua) =>
    ua.Get(ctx) is { } info
        ? Results.Ok(new { info.Name, info.Version, Device = info.GetDeviceCategory().ToString() })
        : Results.NoContent());
app.Run();
```

</div>
</div>
</section>

<section class="hp-section">
<div class="hp-section-head">
<h2>Three modular NuGet packages</h2>
<p>Take only what your application needs. Every package targets .NET 8–11 and is verified for trimming and Native AOT.</p>
</div>
<div class="hp-packages">
<div class="hp-card hp-package-card">
<div class="hp-card-top">
<span class="hp-pill">Core</span>
<code>MyCSharp.HttpUserAgentParser</code>
</div>
<div class="hp-card-title">Core Parser</div>
<p>Zero-regex parsing for strings and borrowed spans, robot categories &amp; operators, device form factors, WebView/Electron host detection, and an in-process <code>ConcurrentDictionary</code> cache.</p>
<div class="hp-card-links">
<a href="guides/getting-started.md">Read guide →</a>
<a href="xref:MyCSharp.HttpUserAgentParser.HttpUserAgentParser">API docs</a>
</div>
</div>
<div class="hp-card hp-package-card">
<div class="hp-card-top">
<span class="hp-pill">Web</span>
<code>MyCSharp.HttpUserAgentParser.AspNetCore</code>
</div>
<div class="hp-card-title">ASP.NET Core Integration</div>
<p>Reads Kestrel's typed <code>User-Agent</code> header, parses via your registered provider, and caches the result per request in <code>HttpContext.Items</code> for Minimal APIs, MVC, and middleware.</p>
<div class="hp-card-links">
<a href="guides/aspnetcore.md">Read guide →</a>
<a href="xref:MyCSharp.HttpUserAgentParser.AspNetCore.IHttpUserAgentParserAccessor">API docs</a>
</div>
</div>
<div class="hp-card hp-package-card">
<div class="hp-card-top">
<span class="hp-pill">Caching</span>
<code>MyCSharp.HttpUserAgentParser.MemoryCache</code>
</div>
<div class="hp-card-title">MemoryCache Provider</div>
<p>Isolated <code>IMemoryCache</code> provider with configurable <code>SizeLimit</code>, sliding &amp; absolute expiration, automatic container disposal, and support for fixed or process-wide robot rules.</p>
<div class="hp-card-links">
<a href="guides/caching.md">Read guide →</a>
<a href="xref:MyCSharp.HttpUserAgentParser.MemoryCache.HttpUserAgentParserMemoryCachedProvider">API docs</a>
</div>
</div>
</div>
</section>

<section class="hp-section">
<div class="hp-section-head">
<h2>Parsing and integration guides</h2>
<p>Choose an input format, inspect the detection rules or configure telemetry.</p>
</div>
<div class="hp-features">
<div class="hp-card">
<div class="hp-card-title">Borrowed character and byte spans</div>
<p>Borrow headers and browser versions with <code>ParseSpan</code> for characters or <code>ParseUtf8</code> for bytes.</p>
<a class="hp-card-cta" href="guides/getting-started.md#zero-allocation-parsing-with-parsespan">Span guide →</a>
</div>
<div class="hp-card">
<div class="hp-card-title">Robot Purpose &amp; Operator</div>
<p>Distinguish <code>SearchIndexing</code>, <code>AiTraining</code>, <code>AiSearch</code>, <code>UserInitiatedRetrieval</code>, <code>Seo</code>, <code>SocialPreview</code>, <code>Monitoring</code> and <code>Archiving</code> crawlers with operator attribution.</p>
<a class="hp-card-cta" href="guides/classification.md#classifying-robots">Robot catalog →</a>
</div>
<div class="hp-card">
<div class="hp-card-title">On-Demand Device Categories</div>
<p>Classify <code>Desktop</code>, <code>Smartphone</code>, <code>Tablet</code>, <code>SmartTV</code> and <code>GameConsole</code> with strict priority rules and zero cost when not called.</p>
<a class="hp-card-cta" href="guides/classification.md#classifying-device-categories">Device rules →</a>
</div>
<div class="hp-card">
<div class="hp-card-title">Android WebView &amp; Electron</div>
<p>Detect embedded browser hosts and slice Electron versions via <code>GetHost</code> while keeping the underlying browser name and version intact.</p>
<a class="hp-card-cta" href="guides/classification.md#detecting-embedded-hosts-android-webview--electron">Host detection →</a>
</div>
<div class="hp-card">
<div class="hp-card-title">Opt-In Telemetry &amp; OpenTelemetry</div>
<p>Emit native <code>System.Diagnostics.Metrics</code> meters or <code>EventCounters</code> per package for OpenTelemetry, Prometheus, Azure Monitor and <code>dotnet-counters</code>.</p>
<a class="hp-card-cta" href="guides/telemetry.md">Telemetry guide →</a>
</div>
<div class="hp-card">
<div class="hp-card-title">Benchmarks &amp; Native AOT</div>
<p>Review .NET 11 benchmarks against UAParser and DeviceDetector.NET, plus our multi-OS Native AOT and trimming verification matrix.</p>
<a class="hp-card-cta" href="guides/performance-and-aot.md">Performance guide →</a>
</div>
</div>
</section>
