---
title: Getting Started & Core Parser
description: Install MyCSharp.HttpUserAgentParser, parse User-Agent strings or zero-allocation ReadOnlySpan<char> headers, use standalone detectors, and configure custom robot rules.
---

# Getting Started & Core Parser

`MyCSharp.HttpUserAgentParser` is a high-performance, allocation-conscious HTTP `User-Agent` parser for **.NET 8, 9, 10 and 11**. It detects browsers, versions, operating system platforms, mobile devices, robots/crawlers, embedded hosts and device categories — without running regular expressions on the parse path, and with full **trimming** and **Native AOT** compatibility.

## Installation

Install the core NuGet package:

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
    // Inspect everything without allocating any strings
    HttpUserAgentDeviceCategory device = parsed.GetDeviceCategory(); // Desktop
    Console.WriteLine($"Chrome {parsed.Version} on {device}");
}

// Materialize a heap copy only when the result must outlive the input buffer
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

## Standalone Zero-Allocation Detectors

If you only need a single dimension (for example, checking whether a header is a robot or extracting just the browser name and version), use the standalone methods on [`HttpUserAgentParser`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentParser). Every detector provides both `string` and `ReadOnlySpan<char>` overloads:

| Method | Return / Output | Notes |
| --- | --- | --- |
| `GetPlatform` / `TryGetPlatform` | `HttpUserAgentPlatformInformation?` | 0 B allocations on `ReadOnlySpan<char>` |
| `GetBrowser` / `TryGetBrowser` | `(string Name, string? Version)?` or `out string? name, out ReadOnlySpan<char> version` | Span `TryGetBrowser` allocates **0 B** |
| `GetRobot` / `TryGetRobot` | `string?` | 0 B allocations on `ReadOnlySpan<char>` |
| `GetMobileDevice` / `TryGetMobileDevice` | `string?` | 0 B allocations on `ReadOnlySpan<char>` |

```csharp
using MyCSharp.HttpUserAgentParser;

ReadOnlySpan<char> header =
    "Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 " +
    "(KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1";

if (HttpUserAgentParser.TryGetBrowser(header, out string? browser, out ReadOnlySpan<char> version))
{
    Console.WriteLine($"{browser} {version}"); // Safari 18.1 (0 B allocated)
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

`HttpUserAgentParser.Parse` and `ParseSpan` evaluate rules in a deterministic order:

1. **Robots** — Search engine crawlers (`Googlebot`, `Bingbot`, `Applebot`, `Bravebot`, `DuckDuckBot`, `YandexBot`), SEO crawlers (`AhrefsSiteAudit`, `SemrushBot`, `Screaming Frog`), and AI crawlers/fetchers (`GPTBot`, `ChatGPT-User`, `OAI-SearchBot`, `OAI-AdsBot`, `ClaudeBot`, `PerplexityBot`, `KimiBot`, `DeepSeekBot`, `ChatGLM-Spider`, `Amazonbot`, `Bytespider`, `CCBot`, etc.). When a robot matches, parsing returns immediately with `Type = Robot`.
2. **Platform** — Windows (`Windows 10`, `Windows 8.1`, `Windows 7`, …), macOS (`Mac OS X` / `Macintosh`), iOS, Android, ChromeOS, Linux, Unix, BlackBerry, Symbian and others.
3. **Mobile device** — Specific devices and manufacturers before operating systems before mobile browsers before generic tokens (e.g. a Samsung phone reports `"Samsung"`, an Android phone without a manufacturer token reports `"Android"`).
4. **Browser & version** — Chrome, Edge, Firefox, Safari, Opera, Samsung Internet, Amazon Silk, Yandex Browser, UC Browser, DuckDuckGo, Whale, QQ Browser, Huawei Browser, Miui Browser, Instagram, Facebook (`FBAV`), Vivaldi and others.

### Token Boundaries & IIS Encoding

- **First match wins** in every rule list.
- Browser and version tokens only match at the **start of a token** (beginning of the header or after a space, tab, `+`, `;`, `(`, `)` or `,`), so `Knowledge/1.0` is never misread as Edge and `VendorVersion/1.0` is never misread as a version token.
- `+` is treated as a space for **IIS URL-encoded logs** (`Mozilla/5.0+(Windows+NT+10.0)+Chrome/131.0`). Other percent-encodings such as `%20` should be decoded before parsing (e.g. via `WebUtility.UrlDecode`).
- Brave and Vivaldi may send a Chrome-only header, which parses as Chrome; headers containing a `Vivaldi/` token identify Vivaldi. Headless Chrome parses as Chrome. iPadOS sends the macOS user agent by default.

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
> - `SetRobots` updates the active rule set process-wide, including existing instances of both built-in cache providers (`HttpUserAgentParserCachedProvider` and `HttpUserAgentParserMemoryCachedProvider`).
> - Only a complete, unchanged `DefaultRobots` prefix retains built-in `RobotCategory` and `RobotOperator` metadata. Custom entries always report `RobotCategory = Unknown` and `RobotOperator = null`.
> - Built-in product keys `GPTBot/`, `OAI-SearchBot/` and `PerplexityBot/` require a token start (so `NotGPTBot/1.0` is ignored). Custom keys and URL keys match case-insensitive substrings.

## Source-Generated Regular Expressions

The parser itself **does not execute regular expressions**. For custom matching scenarios, [`HttpUserAgentStatics.Platforms`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentStatics.Platforms), [`HttpUserAgentStatics.Browsers`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentStatics.Browsers) and [`HttpUserAgentPlatformInformation.Regex`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentPlatformInformation.Regex) expose compile-time `[GeneratedRegex]` instances:

- Created lazily on first use (no startup cost if unused).
- Trimming and Native AOT compatible (no `RegexOptions.Compiled` runtime codegen).
- Culture-invariant case-insensitive matching (`RegexOptions.IgnoreCase`), so `LINUX` matches `linux` even under `tr-TR`.
- Browser patterns capture the version string in group `1`.

## Next Steps

- [Robots, Devices & Hosts](classification.md) — Explore robot categories, device form factors and WebView/Electron detection.
- [Caching & MemoryCache](caching.md) — Choose the right caching provider for your workload.
- [ASP.NET Core Integration](aspnetcore.md) — Parse incoming HTTP requests with per-request caching.
