---
title: Getting Started & Core Parser
description: Install MyCSharp.HttpUserAgentParser, parse User-Agent strings, character spans or UTF-8 bytes, use standalone detectors, and configure custom robot rules.
---

# Getting Started & Core Parser

`MyCSharp.HttpUserAgentParser` is a high-performance, allocation-conscious HTTP `User-Agent` parser for **.NET 8, 9, 10 and 11**. It detects browsers, versions, operating system platforms, mobile devices, robots/crawlers, embedded hosts and device categories — without running regular expressions on the parse path, and with full **trimming** and **Native AOT** compatibility.

## Installation

The documentation and examples target [`main`](https://github.com/mycsharp/HttpUserAgentParser/tree/main). The latest [published NuGet release](https://github.com/mycsharp/HttpUserAgentParser/releases/latest) can have a smaller API.

For new applications use .NET 10 LTS or .NET 11. The packages also target .NET 8 and 9 for compatibility. [Microsoft support](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) for both ended on November 10, 2026.

### Build packages from main

From a checkout of `main`, use the SDK specified in `global.json` to pack the solution into a local feed. Run the following PowerShell commands from the repository root. Replace the project path with your application project. The commit suffix isolates each build from published packages in the NuGet cache.

```powershell
$version = "4.0.0-local.g$(git rev-parse --short HEAD)"
$feed = Join-Path $PWD "artifacts/local"
dotnet pack MyCSharp.HttpUserAgentParser.slnx -c Release -o $feed "-p:Version=$version"
$project = "path/to/YourApp.csproj"
dotnet add $project package MyCSharp.HttpUserAgentParser --version $version --no-restore
dotnet restore $project --configfile ./eng/NuGet.Local.config
dotnet build $project --no-restore
```

For the ASP.NET Core or MemoryCache examples, add the corresponding package IDs with the same `--version $version --no-restore` arguments before restoring. The local configuration maps `MyCSharp.HttpUserAgentParser*` to `artifacts/local` and other packages to NuGet.org. Use the same configuration for subsequent restores. If your application uses private feeds, add the local source and its mapping to your own configuration instead.

### Install the published package

For the version available on NuGet.org, use

```shell
dotnet add package MyCSharp.HttpUserAgentParser
```

If you also want `IMemoryCache` caching or ASP.NET Core request integration, see [Caching & MemoryCache](caching.md) and [ASP.NET Core Integration](aspnetcore.md).

## Quick Start

Call [`HttpUserAgentParser.Parse`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentParser.Parse(System.String)) (or its alias [`HttpUserAgentInformation.Parse`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentInformation.Parse(System.String))) directly with any `User-Agent` header string:

```csharp
using MyCSharp.HttpUserAgentParser;

string userAgent =
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
    "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

HttpUserAgentInformation info = HttpUserAgentParser.Parse(userAgent);

Console.WriteLine(info.Type);                  // Browser
Console.WriteLine(info.Name);                  // Chrome
Console.WriteLine(info.Version);               // 131.0.0.0
Console.WriteLine(info.Platform?.Name);        // Windows 10
Console.WriteLine(info.Platform?.PlatformType);// Windows
Console.WriteLine(info.MobileDeviceType);      // (null)
Console.WriteLine(info.IsBrowser());           // True
Console.WriteLine(info.IsMobile());            // False
Console.WriteLine(info.IsRobot());             // False
Console.WriteLine(info.GetDeviceCategory());   // Desktop
Console.WriteLine(info.GetHost());             // Unknown
```

### Parsed Result Properties

[`HttpUserAgentInformation`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentInformation) is a `readonly struct` implementing `IEquatable<HttpUserAgentInformation>`.

| Member | Type | Description |
| --- | --- | --- |
| `UserAgent` | `string` | Trimmed input header string (preserving original `+` characters). |
| `Type` | [`HttpUserAgentType`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentType) | High-level classification: `Browser`, `Robot` or `Unknown`. |
| `Name` | `string?` | Detected browser or robot name (e.g. `"Chrome"`, `"Googlebot"`), or `null` when `Type` is `Unknown`. |
| `Version` | `string?` | Browser version string (e.g. `"131.0.0.0"`), or `null` for robots and unknown agents. |
| `Platform` | [`HttpUserAgentPlatformInformation?`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentPlatformInformation) | Operating system details (`Name`, `PlatformType`, `Regex`), or `null` for robots / unrecognized platforms. |
| `MobileDeviceType` | `string?` | Mobile device/vendor token (e.g. `"Apple iPhone"`, `"Samsung"`, `"Android"`), or `null` for non-mobile agents. |
| `RobotCategory` | [`HttpUserAgentRobotCategory`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentRobotCategory) | Claimed purpose of a recognized robot (e.g. `SearchIndexing`, `AiTraining`), or `Unknown`. |
| `RobotOperator` | `string?` | Claimed operator/company name (e.g. `"Google"`, `"OpenAI"`), or `null`. |
| `GetDeviceCategory()` | [`HttpUserAgentDeviceCategory`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentDeviceCategory) | On-demand device form factor (`Desktop`, `Smartphone`, `Tablet`, `SmartTV`, `GameConsole`, `Unknown`). |
| `GetHost()` / `GetHost(out ReadOnlySpan<char>)` | [`HttpUserAgentHost`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentHost) | On-demand embedded host detection (`AndroidWebView`, `Electron`, `Unknown`) plus optional Electron version span. |

Convenience extension methods from [`HttpUserAgentInformationExtensions`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentInformationExtensions) — `IsBrowser()`, `IsRobot()`, `IsUnknown()`, `IsMobile()` and `IsType(...)` — pass the struct by `in` reference to avoid defensive copies.

## Zero-Allocation Parsing with `ParseSpan`

When parsing headers from log lines, pooled `char[]` buffers, or high-throughput pipelines where you do not want to allocate strings for the trimmed header or version, use [`HttpUserAgentParser.ParseSpan`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentParser.ParseSpan(System.ReadOnlySpan{System.Char})).

```csharp
using MyCSharp.HttpUserAgentParser;

ReadOnlySpan<char> logLine = "UA: Mozilla/5.0+(Windows+NT+10.0)+Chrome/131.0.0.0";
HttpUserAgentSpanInformation parsed = HttpUserAgentParser.ParseSpan(logLine[4..]);

if (parsed.IsBrowser() && parsed.Name == "Chrome" && parsed.Version.StartsWith("131."))
{
    HttpUserAgentDeviceCategory device = parsed.GetDeviceCategory(); // Desktop
    Console.WriteLine($"Chrome {parsed.Version} on {device}");
}

// Copy the header and version if the result must outlive the input buffer.
HttpUserAgentInformation stored = parsed.ToHttpUserAgentInformation();
```

### Lifetime & Allocation Guarantees

- [`HttpUserAgentSpanInformation`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentSpanInformation) is a **`readonly ref struct`** whose `UserAgent` and `Version` properties are slices of your input span.
- Missing versions are empty spans (`parsed.Version.IsEmpty`). Missing `Name`, `Platform` and `MobileDeviceType` values are `null`.
- All helpers (`IsRobot()`, `IsBrowser()`, `IsUnknown()`, `IsMobile()`, `IsType(...)`, `GetHost(...)`, `GetDeviceCategory()`, `ToString()`) behave identically to `HttpUserAgentInformation`.
- Call `parsed.ToHttpUserAgentInformation()` before returning a buffer to a pool, storing the result in a cache, or crossing an `await` boundary. It copies the header and version strings **without re-running detection**.
- After warm-up with telemetry disabled, typical `ParseSpan` calls allocate **0 bytes**. For IIS-encoded headers containing `+`, up to 512 trimmed characters are decoded on the stack; longer `+`-encoded headers rent a temporary array from `ArrayPool<char>.Shared`.

> [!IMPORTANT]
> Keep the backing buffer alive and unmodified for the entire lifetime of `HttpUserAgentSpanInformation`. If you already have a `string` and need to retain the result, `Parse(string)` can reuse the existing string directly when it needs no trimming.

## Parse UTF-8 bytes

When a log reader already provides a complete UTF-8 header, use
[`ParseUtf8`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentParser.ParseUtf8(System.ReadOnlySpan{System.Byte}))
to avoid allocating a decoded header string.

```csharp
using MyCSharp.HttpUserAgentParser;

ReadOnlySpan<byte> header = "  東京+Chrome/131.0+Electron/33.0.0  "u8;
var client = HttpUserAgentParser.ParseUtf8(header);
bool isChrome131 = client.Name == "Chrome" && client.Version.SequenceEqual("131.0"u8);
var host = client.GetHost(out ReadOnlySpan<byte> hostVersion); // Electron, 33.0.0
```

The [UTF-8 result](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentUtf8Information)
borrows the trimmed header and both versions from the original bytes. Missing versions
are empty. Keep the buffer unchanged or call `ToHttpUserAgentInformation()` for an owned copy.
Empty input gives `Unknown`. Malformed or incomplete UTF-8 throws `ArgumentException`.

A 1 KiB stack buffer holds up to 512 UTF-16 code units. For IIS headers the decoded
copy can use the remaining space. Larger inputs rent temporary storage, which may allocate
on a pool miss. Host and device checks decode the bytes again when requested.

## Standalone Detectors

If you only need a single dimension (for example, checking whether a header is a robot or extracting just the browser name and version), use the standalone methods on [`HttpUserAgentParser`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentParser). Every detector accepts both `string` and `ReadOnlySpan<char>`. The allocation figures below apply after warm-up with telemetry disabled. Long IIS inputs can allocate on a pool miss.

| Method | Return / Output | Notes |
| --- | --- | --- |
| `GetPlatform` / `TryGetPlatform` | `HttpUserAgentPlatformInformation?` | 0 B on typical span input |
| `GetBrowser` / `TryGetBrowser` | `(string Name, string? Version)?` or `out string? name, out ReadOnlySpan<char> version` | Use the borrowed version overload to avoid allocating a version string |
| `GetRobot` / `TryGetRobot` | `string?` | 0 B allocations on `ReadOnlySpan<char>` |
| `GetMobileDevice` / `TryGetMobileDevice` | `string?` | 0 B allocations on `ReadOnlySpan<char>` |

```csharp
using MyCSharp.HttpUserAgentParser;

ReadOnlySpan<char> header =
    "Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 " +
    "(KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1";

if (HttpUserAgentParser.TryGetBrowser(header, out string? browser, out ReadOnlySpan<char> version))
{
    Console.WriteLine($"{browser} {version}"); // Safari 18.1
}

if (HttpUserAgentParser.TryGetPlatform(header, out HttpUserAgentPlatformInformation? platform))
{
    Console.WriteLine($"{platform.Value.Name} ({platform.Value.PlatformType})"); // iOS (IOS)
}

if (HttpUserAgentParser.TryGetMobileDevice(header, out string? device))
{
    Console.WriteLine(device); // Apple iPhone
}
```

## Detection Order & Parsing Rules

`Parse`, `ParseSpan` and `ParseUtf8` evaluate rules in a deterministic order:

1. **Robots** — Search engine crawlers (`Googlebot`, `Bingbot`, `Applebot`, `Bravebot`, `DuckDuckBot`, `YandexBot`), SEO crawlers (`AhrefsSiteAudit`, `SemrushBot`, `Screaming Frog`), and AI crawlers/fetchers (`GPTBot`, `ChatGPT-User`, `OAI-SearchBot`, `OAI-AdsBot`, `ClaudeBot`, `PerplexityBot`, `KimiBot`, `DeepSeekBot`, `ChatGLM-Spider`, `Amazonbot`, `Bytespider`, `CCBot`, etc.). When a robot matches, parsing returns immediately with `Type = Robot`.
2. **Platform** — Windows (`Windows 10`, `Windows 8.1`, `Windows 7`, …), macOS (`Mac OS X` / `Macintosh`), iOS, Android, ChromeOS, Linux, Unix, BlackBerry, Symbian and others.
3. **Mobile device** — Specific devices and manufacturers before operating systems before mobile browsers before generic tokens (e.g. a Samsung phone reports `"Samsung"`, an Android phone without a manufacturer token reports `"Android"`).
4. **Browser & version** — Chrome, Edge, Firefox, Safari, Opera, Samsung Internet, Amazon Silk, Yandex Browser, UC Browser, DuckDuckGo, Whale, QQ Browser, Huawei Browser, Miui Browser, Instagram, Facebook (`FBAV`), Vivaldi and others.

### Token Boundaries & IIS Encoding

- **First match wins** in every rule list.
- Browser and version tokens only match at the **start of a token** (beginning of the header or after a space, tab, `+`, `;`, `(`, `)` or `,`), so `Knowledge/1.0` is never misread as Edge and `VendorVersion/1.0` is never misread as a version token.
- `+` is treated as a space for **IIS URL-encoded logs** (`Mozilla/5.0+(Windows+NT+10.0)+Chrome/131.0`). Other percent-encodings such as `%20` should be decoded before parsing (e.g. via `WebUtility.UrlDecode`).
- Brave and Vivaldi may send a Chrome-only header, which parses as Chrome; headers containing a `Vivaldi/` token identify Vivaldi. Headless Chrome parses as Chrome. iPadOS sends the macOS user agent by default.

## Isolated robot rules

Create an immutable [robot set](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentRobotSet) once
per configuration. `ExtendDefaults` gives built-in rules priority. `Create` replaces them.

```csharp
using MyCSharp.HttpUserAgentParser;
using MyCSharp.HttpUserAgentParser.Providers;

var rules = HttpUserAgentRobotSet.ExtendDefaults([("Log Spider", "Internal crawler")]);
var local = HttpUserAgentParserDefaultProvider.Create(rules);
var partner = HttpUserAgentParserDefaultProvider.Create(
    HttpUserAgentRobotSet.Create([("Log Spider", "Partner crawler")]));

var a = local.ParseUtf8("Log+Spider/1.0"u8); // Internal crawler
var b = partner.ParseSpan("Log+Spider/1.0"); // Partner crawler
```

Both providers keep their own configuration across calls to `SetRobots`.
See [caching and dependency injection](caching.md#fixed-robot-rules) for registration options.

## Custom Robot Rules (`SetRobots`)

You can extend or replace the built-in robot rule list at application startup using [`HttpUserAgentStatics.SetRobots`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentStatics.SetRobots(System.Collections.Generic.IEnumerable{System.ValueTuple{System.String,System.String}})).

```csharp
using MyCSharp.HttpUserAgentParser;

// Keep all built-in robots (preserving their category & operator metadata) and append custom entries
HttpUserAgentStatics.SetRobots([
    .. HttpUserAgentStatics.DefaultRobots,
    ("MyInternalHealthCheck", "Internal Health Check"),
    ("PartnerSyncBot/", "Partner Sync Bot")
]);
```

> [!NOTE]
> - `SetRobots` updates the active rule set process-wide, including existing providers that follow the global configuration. Providers with an explicit rule set are unaffected.
> - Only a complete, unchanged `DefaultRobots` prefix retains built-in `RobotCategory` and `RobotOperator` metadata. Custom entries always report `RobotCategory = Unknown` and `RobotOperator = null`.
> - Built-in product keys must start a token. `Googlebot-News` matches `Googlebot`, while `NotGooglebot` and `NotGPTBot/1.0` do not match those products. Custom keys and URL keys match case-insensitive substrings.

## Source-Generated Regular Expressions

The [ordered definitions](https://github.com/mycsharp/HttpUserAgentParser/blob/main/src/HttpUserAgentParser/UserAgent.rules)
generate the detection tables and public regex mappings at build time.
The [rule guide](https://github.com/mycsharp/HttpUserAgentParser/blob/main/docs/rule-generation.md)
explains the separate priorities, version tokens and diagnostics.

The parser itself **does not execute regular expressions**. For custom matching scenarios, [`HttpUserAgentStatics.Platforms`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentStatics.Platforms), [`HttpUserAgentStatics.Browsers`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentStatics.Browsers) and [`HttpUserAgentPlatformInformation.Regex`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentPlatformInformation.Regex) expose compile-time `[GeneratedRegex]` instances:

- The browser patterns are created when `HttpUserAgentStatics` initializes. Each platform pattern is created on first access to its `Regex` property.
- Trimming and Native AOT compatible (no `RegexOptions.Compiled` runtime codegen).
- Culture-invariant case-insensitive matching (`RegexOptions.IgnoreCase`), so `LINUX` matches `linux` even under `tr-TR`.
- Browser patterns capture the version string in group `1`.

## Next Steps

- [Robots, Devices & Hosts](classification.md) — Explore robot categories, device form factors and WebView/Electron detection.
- [Caching & MemoryCache](caching.md) — Choose the right caching provider for your workload.
- [ASP.NET Core Integration](aspnetcore.md) — Parse incoming HTTP requests with per-request caching.
