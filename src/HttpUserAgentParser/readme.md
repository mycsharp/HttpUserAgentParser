# MyCSharp.HttpUserAgentParser

Fast HTTP User-Agent parsing for .NET.

- Detection uses vectorized searches (`SearchValues<string>` on .NET 9+) and a shared 128-bit rule index without running regular expressions.
- `ParseSpan` and `ParseUtf8` borrow the header and version from the input. `TryGetBrowser(ReadOnlySpan<char>, out string?, out ReadOnlySpan<char>)` returns the version as a slice.
- Trimming and Native AOT compatible
- Detects browsers and in-app WebViews including Amazon Silk, DuckDuckGo, Whale, QQ Browser, Huawei Browser, Miui Browser, Instagram and Facebook (`FBAV`), and search, SEO and AI crawlers including Bravebot, Screaming Frog SEO Spider, KimiBot, DeepSeekBot, ChatGLM-Spider and OAI-AdsBot

Repository:
https://github.com/mycsharp/HttpUserAgentParser

## Install

```bash
dotnet add package MyCSharp.HttpUserAgentParser
```

## Quick start (no DI)

```csharp
string userAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/90.0.4430.212 Safari/537.36";
HttpUserAgentInformation info = HttpUserAgentParser.Parse(userAgent);
// or: HttpUserAgentInformation.Parse(userAgent)
```

## Parse a borrowed header

```csharp
HttpUserAgentSpanInformation parsed = HttpUserAgentParser.ParseSpan(userAgent.AsSpan());
bool hasVersion = !parsed.Version.IsEmpty;
HttpUserAgentInformation copy = parsed.ToHttpUserAgentInformation(); // optional copy for storage
```

The stack-only result borrows the trimmed header and version from the input. Missing versions are empty spans. Missing names, platforms and mobile device types are null. Keep the buffer unchanged until you finish reading the result. Call `ToHttpUserAgentInformation()` before reusing the buffer or crossing an `await`.

Typical calls allocate no managed memory after warm-up with telemetry disabled. IIS headers containing `+` and more than 512 trimmed characters use a temporary pooled buffer that may allocate on a pool miss.

## Parse UTF-8 bytes

Use `ParseUtf8` when a log reader or network pipeline already provides a complete UTF-8 header.

```csharp
ReadOnlySpan<byte> header = "  東京+Chrome/131.0+Electron/33.0.0  "u8;
HttpUserAgentUtf8Information result = HttpUserAgentParser.ParseUtf8(header);
bool isChrome131 = result.Name == "Chrome" && result.Version.SequenceEqual("131.0"u8);
HttpUserAgentHost host = result.GetHost(out ReadOnlySpan<byte> hostVersion);
HttpUserAgentInformation copy = result.ToHttpUserAgentInformation(); // optional, for storage
```

The `readonly ref struct` borrows the trimmed `UserAgent`, browser `Version` and Electron version
directly from the original bytes. Missing versions are empty spans. Keep the buffer unchanged
until you finish reading the result. Call `ToHttpUserAgentInformation()` before returning the
buffer to a pool or crossing an `await`. It copies the header and version without repeating detection.

Valid UTF-8 follows the same rules as `Parse(string)`, including Unicode whitespace, custom robots
and IIS plus signs. Empty or whitespace-only input produces `Unknown`. Malformed or incomplete
UTF-8 throws `ArgumentException`. Assemble split sequences before parsing.

Each call uses a 1 KiB stack buffer for up to 512 UTF-16 code units after ASCII trimming.
The ASCII path widens the bytes for the shared matchers and reuses offsets directly. For
multibyte input, the parser checks whether the decoded text fits, validates UTF-8 and maps
version offsets back to bytes. IIS headers use the remaining space for a plus-decoded copy.
When space runs out, the parser rents an array, which may allocate on a pool miss. No decoded
header string is needed for detection. `GetHost` and `GetDeviceCategory` decode on demand.
Formatting, explicit copies, first use and telemetry listeners may allocate.

## Isolated robot rules

Built-in product names must start a token. `Googlebot-Image` matches `Googlebot`. `NotGooglebot` does not. URL fragments and custom keys match substrings.

Create one immutable `HttpUserAgentRobotSet` per configuration and share it across providers.
`ExtendDefaults` appends rules after the built-ins. `Create` uses only the supplied rules,
so `Create([])` disables robot detection. `Default` always selects the built-in rules.

```csharp
using Microsoft.Extensions.DependencyInjection;
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.DependencyInjection;
using MyCSharp.HttpUserAgentParser.Providers;

var internalRules = HttpUserAgentRobotSet.ExtendDefaults([("Log Spider", "Internal crawler")]);
var partnerRules = HttpUserAgentRobotSet.Create([("Log Spider", "Partner crawler")]);

var local = HttpUserAgentParserDefaultProvider.Create(internalRules);
var partner = HttpUserAgentParserCachedProvider.Create(partnerRules, maxCacheEntries: 512);

const string header = "Log+Spider/1.0";
string? first = local.ParseSpan(header).Name; // Internal crawler
string? fromBytes = local.ParseUtf8("Log+Spider/1.0"u8).Name; // Internal crawler
string? second = partner.Parse(header).Name;  // Partner crawler
```

The factories validate and copy the input at setup. Null or empty keys and null names are invalid.
Rules match in list order, ignoring case. A space also matches an IIS-encoded `+`. A literal `+`
matches the original header. Built-in rules retain their metadata and product boundaries when
the complete default list comes first.

Static calls and providers created without an explicit rule set follow `HttpUserAgentStatics.SetRobots`.
A configured provider keeps its rules for its lifetime, including cache hits, misses and rotations.
Derived providers pass the rule set to the protected base constructor.
Each cache belongs to one provider. No tenant identifier is needed in the header or cache key.
The static `HttpUserAgentParser` methods, including `GetRobot` and `TryGetRobot`, and
`HttpUserAgentInformation.Parse` always use the process-wide rules. `rules.Robots` lists the
entries of a set in priority order.

For one configuration per DI container, pass the rule set to **one** of the registration methods.
These helpers keep the first unkeyed registration of `IHttpUserAgentParserProvider`.
Pass the rule set to the provider registration explicitly. Registering `HttpUserAgentRobotSet` as a service alone has no effect.

```csharp
var appServices = new ServiceCollection();
appServices.AddHttpUserAgentParser(internalRules);
// Or use appServices.AddHttpUserAgentCachedParser(partnerRules, maxCacheEntries: 512);
```

For two configurations in the same container, use .NET keyed singletons. This example uses the
same rules and header as above and requires `Microsoft.Extensions.DependencyInjection`.

```csharp
var services = new ServiceCollection();
services.AddKeyedSingleton<IHttpUserAgentParserProvider>("internal",
    (_, _) => HttpUserAgentParserDefaultProvider.Create(internalRules));
services.AddKeyedSingleton<IHttpUserAgentParserProvider>("partner",
    (_, _) => HttpUserAgentParserCachedProvider.Create(partnerRules));

using var container = services.BuildServiceProvider();
var a = container.GetRequiredKeyedService<IHttpUserAgentParserProvider>("internal");
var b = container.GetRequiredKeyedService<IHttpUserAgentParserProvider>("partner");
string? internalName = a.Parse(header).Name; // Internal crawler
string? partnerName = b.Parse(header).Name;  // Partner crawler
```

## Classifying robots

`Parse`, `ParseSpan`, `ParseUtf8` and both cache providers expose the same robot metadata. The labels describe
what the user agent claims. They cannot verify the caller's identity or intent.

```csharp
var bot = HttpUserAgentParser.ParseSpan("GPTBot/1.0");
bool training = bot.RobotCategory == HttpUserAgentRobotCategory.AiTraining;
string? company = bot.RobotOperator; // "OpenAI"
```

`RobotOperator` names the company a robot claims to come from. It is set when the operator
documents the robot or when the user agent names the operator by product, domain or contact address.
`RobotCategory` is set only when the operator documents a single purpose. Otherwise it is `Unknown`,
even for a known operator. For example, `AhrefsBot` supplies both marketing data and a search engine,
so its category is `Unknown` and its operator is `"Ahrefs"`. Non-robots, unrecognized bots and robots
without a documented operator, such as Lycos or Ask Jeeves, return `Unknown` and `null`.

Use `IsRobot()` to distinguish a recognized but unclassified robot. The first matching rule wins.
With `SetRobots`, only a complete, unchanged `DefaultRobots` prefix keeps its metadata.
Custom entries always return `Unknown` and `null`, even when they reuse a built-in name.
A result keeps the labels of the rules it was parsed with. Equality compares the metadata, so two
results for the same header are unequal when their rules assign different metadata.

The [project readme](https://github.com/mycsharp/HttpUserAgentParser#classifying-robots) lists every
classification with its source.

## Detecting Android WebView and Electron

`Parse`, `ParseSpan` and `ParseUtf8` results offer an optional `GetHost` check. It runs only when called and leaves the browser name and version unchanged.

```csharp
var desktop = HttpUserAgentParser.Parse("Chrome/128.0.1 Electron/32.2.3 Safari/537.36");
HttpUserAgentHost host = desktop.GetHost(out ReadOnlySpan<char> version);
// Chrome 128.0.1 running in Electron 32.2.3

var mobile = HttpUserAgentParser.ParseSpan("Mozilla/5.0 (Linux; Android 14; Pixel 8; wv) Chrome/125.0");
bool webView = mobile.GetHost() == HttpUserAgentHost.AndroidWebView;
```

The Electron version is a slice of the header. `ParseUtf8` results expose it through `GetHost(out ReadOnlySpan<byte> version)`. It consists of digits separated by single dots and can end with a prerelease suffix such as `-beta.5`. Other hosts return an empty version. An `Electron/` product reports `Electron` even if no browser is recognized. `GetHost()` skips the version and also works in `async` methods, which cannot declare a `ReadOnlySpan<char>` local before C# 13.

Android WebView requires a separate `wv` field in the Android platform comment. This marker cannot identify the app. Facebook and Instagram keep their existing browser results and can also report Android WebView when the marker is present.

Recognized robots, conflicting markers and headers without explicit evidence return `Unknown`. An app can omit these markers or send a custom header, so `Unknown` also covers undetectable embedded browsers.

## Classifying devices

`Parse`, `ParseSpan` and `ParseUtf8` results offer `GetDeviceCategory()`. It runs only when called and leaves
`Platform`, `MobileDeviceType` and `IsMobile()` unchanged. Direct parsing and both cache providers
return the same category for the same header.

```csharp
var info = HttpUserAgentParser.Parse(
    "Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Safari/537.36");

HttpUserAgentDeviceCategory device = info.GetDeviceCategory(); // Tablet: Chrome omits "Mobile" on tablets
bool mobile = info.IsMobile();                                  // true, MobileDeviceType is "Android"

string layout = device switch
{
    HttpUserAgentDeviceCategory.Smartphone => "compact",
    HttpUserAgentDeviceCategory.Tablet or HttpUserAgentDeviceCategory.Desktop => "wide",
    _ => "responsive", // SmartTV, GameConsole and Unknown
};
```

The category describes the device the header reports and cannot verify it. Game console and TV markers
come first, then `iPad` and Firefox's `Tablet`, then phone and `Mobi` markers. Android without a mobile
marker is a tablet only with a Chromium `Chrome/` token, otherwise `Unknown`. `Desktop` requires
`Windows NT`, `Macintosh`, `X11`, `CrOS` or a legacy Windows token, so a missing mobile marker alone
never implies a desktop. Robots and unrecognized clients return `Unknown`. iPadOS desktop-class
browsing, Android desktop sites and Samsung DeX return `Desktop`.

The [project readme](https://github.com/mycsharp/HttpUserAgentParser#classifying-devices) lists the
rules, the ambiguous cases and their sources.

## Regular expressions

The parser itself does not execute regular expressions. `HttpUserAgentStatics.Platforms`, `HttpUserAgentStatics.Browsers`
and `HttpUserAgentPlatformInformation.Regex` provide source-generated regular expressions (`[GeneratedRegex]`) for your own
matching; the browser regexes are created when `HttpUserAgentStatics` is first used, a platform regex on first access. They use `RegexOptions.IgnoreCase` with culture-invariant case mapping and
no `RegexOptions.Compiled`, because the source generator already emits the matching code.

## Native AOT

The package is trimming and Native AOT compatible. EventCounters (`WithTelemetry()`) need
`<EventSourceSupport>true</EventSourceSupport>` in Native AOT apps; native meters work without it.

## Dependency injection

If you want to inject a parser (e.g., in ASP.NET Core), use `IHttpUserAgentParserProvider`.

### No cache

```csharp
services
	.AddHttpUserAgentParser();
```

### ConcurrentDictionary cache

```csharp
services
	.AddHttpUserAgentCachedParser(); // default limit: 10,000 entries
// or: .AddHttpUserAgentCachedParser(maxCacheEntries: 4096);
// or: .AddHttpUserAgentParser<HttpUserAgentParserCachedProvider>();
```

`HttpUserAgentParserCachedProvider` swaps in an empty dictionary on the first miss after reaching `MaxCacheEntries` (default `10_000`). Concurrent writers can temporarily exceed the threshold. Entries have no time-based expiration.
The key is the exact user agent string (ordinal). For web applications that need expiration or fine-grained eviction policies, use
[MyCSharp.HttpUserAgentParser.MemoryCache](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.MemoryCache).
All DI registration extensions are idempotent (`TryAddSingleton`).

## Telemetry (EventCounters)

Telemetry is:

- **Opt-in**: disabled by default (keeps hot path overhead-free)
- **Low overhead**: counters are only written when a listener is attached

### Enable telemetry (Fluent API)

```csharp
services
	.AddHttpUserAgentParser()
	.WithTelemetry();
```

### EventSource + counters

EventSource: `MyCSharp.HttpUserAgentParser` (constant: `HttpUserAgentParserEventSource.EventSourceName`)

- `parse-requests` (incrementing)
- `parse-duration` (s, event counter)
- `cache-hit` (incrementing, `HttpUserAgentParserCachedProvider`)
- `cache-miss` (incrementing, `HttpUserAgentParserCachedProvider`)
- `cache-size` (polling, `HttpUserAgentParserCachedProvider`): the entries of all live providers of the package, including entries cached before telemetry was enabled

### Monitor with dotnet-counters

```bash
dotnet-counters monitor --process-id <pid> MyCSharp.HttpUserAgentParser
```

## Telemetry (native Meters)

In addition to EventCounters, this package can emit **native** `System.Diagnostics.Metrics` instruments.

Telemetry is:

- **Opt-in**: disabled by default (keeps hot path overhead-free)
- **Low overhead**: measurements are only recorded when enabled

### Enable meters (Fluent API)

```csharp
services
	.AddHttpUserAgentParser()
	.WithMeterTelemetry();
```

Pass your own `Meter` to `WithMeterTelemetry(meter)` to record to it. A later registration with another meter replaces the
previous one, which then neither records nor reports values; a meter that is registered again reuses its instruments.
The meter the package creates itself (without argument or with a prefix) is reused for the same name and disposed when another
meter replaces it; a measurement that runs exactly during that switch may be lost. Meters you pass in are never disposed.
The core and the MemoryCache package need separate meters (both create `cache.hit`, `cache.miss` and `cache.size`, and a meter keeps
its instruments): a meter that one of them has used is rejected by the other with an `ArgumentException`, also after a switch.

### Meter + instruments

Meter: `mycsharp.http_user_agent_parser` (the prefix `mycsharp.` can be changed with `WithMeterTelemetryPrefix(...)`)

- `parse.requests` (counter)
- `parse.duration` (histogram, s)
- `cache.hit` (counter)
- `cache.miss` (counter)
- `cache.size` (observable gauge): the entries of all live providers of the package, including entries cached before telemetry was enabled

## Export to OpenTelemetry

You can collect these EventCounters via OpenTelemetry metrics and export them (OTLP, Prometheus, Azure Monitor, …).

Packages you typically need:

- `OpenTelemetry`
- `OpenTelemetry.Exporter.OpenTelemetryProtocol` (or another exporter)
- `OpenTelemetry.Instrumentation.EventCounters`

Example (minimal):

```csharp
using OpenTelemetry.Metrics;
using MyCSharp.HttpUserAgentParser.Telemetry;

builder.Services.AddOpenTelemetry()
	.WithMetrics(metrics =>
	{
		metrics
			.AddEventCountersInstrumentation(options =>
			{
				options.AddEventSources(HttpUserAgentParserEventSource.EventSourceName);
			})
			.AddOtlpExporter();
	});
```

> If you also use the MemoryCache/AspNetCore packages, add their EventSource names too.

### Export native meters to OpenTelemetry

If you enabled **native meters** (see above), collect them via `AddMeter(...)`:

```csharp
using OpenTelemetry.Metrics;

builder.Services.AddOpenTelemetry()
	.WithMetrics(metrics =>
	{
		metrics
			.AddMeter("mycsharp.http_user_agent_parser")
			.AddOtlpExporter();
	});
```

## Export to Application Insights

There are two common approaches:

### 1) Recommended: OpenTelemetry → Application Insights

Collect with OpenTelemetry (see above) and export to Azure Monitor / Application Insights using an Azure Monitor exporter.
This keeps your pipeline consistent and avoids custom listeners.

Typical packages (names may differ by version):

- `OpenTelemetry`
- `OpenTelemetry.Instrumentation.EventCounters`
- `Azure.Monitor.OpenTelemetry.Exporter`

### 2) Custom EventListener → TelemetryClient

If you prefer a direct listener, you can attach an `EventListener` and forward values as custom metrics.

High-level idea:

- Enable the EventSource
- Parse the `EventCounters` payload
- Track as Application Insights metrics

Notes:

- This is best-effort telemetry (caches can race)
- Keep aggregation intervals reasonable (e.g. 10s)
