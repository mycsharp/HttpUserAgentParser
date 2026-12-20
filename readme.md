<div align="center">

<img src="res/httpuseragentparser-logo.png" alt="HttpUserAgentParser logo: the myCSharp.de raccoon in a browser window, inspecting a user agent with a magnifying glass" width="180" />

# MyCSharp.HttpUserAgentParser

**Parsing HTTP User Agents with .NET**

Detects browsers, platforms, mobile devices and crawlers with low allocations.

[![Build](https://img.shields.io/github/actions/workflow/status/mycsharp/HttpUserAgentParser/main-build.yml?branch=main&logo=githubactions&logoColor=white&label=build)](https://github.com/mycsharp/HttpUserAgentParser/actions/workflows/main-build.yml)
[![Parser packages and generator with 100% line, branch and method coverage enforced in CI](https://img.shields.io/badge/coverage-100%25-brightgreen)](tests/HttpUserAgentParser.UnitTests/testconfig.json)
[![NuGet](https://img.shields.io/nuget/v/MyCSharp.HttpUserAgentParser?logo=nuget&label=nuget&color=004880)](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser)
[![NuGet downloads](https://img.shields.io/nuget/dt/MyCSharp.HttpUserAgentParser?logo=nuget&label=downloads&color=004880)](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser)
[![License: MIT](https://img.shields.io/github/license/mycsharp/HttpUserAgentParser?color=blue)](LICENSE)

[![.NET 8 | 9 | 10 | 11](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Native AOT compatible](https://img.shields.io/badge/Native%20AOT-compatible-512BD4?logo=dotnet&logoColor=white)](#native-aot-and-trimming)
[![Trimming compatible](https://img.shields.io/badge/trimming-compatible-512BD4?logo=dotnet&logoColor=white)](#native-aot-and-trimming)
[![Strong-named assemblies](https://img.shields.io/badge/strong--named-yes-blue)](https://learn.microsoft.com/dotnet/standard/assembly/strong-named)
[![SourceLink enabled](https://img.shields.io/badge/SourceLink-enabled-blue)](https://learn.microsoft.com/dotnet/standard/library-guidance/sourcelink)

[![GitHub stars](https://img.shields.io/github/stars/mycsharp/HttpUserAgentParser?logo=github)](https://github.com/mycsharp/HttpUserAgentParser/stargazers)
[![Last commit](https://img.shields.io/github/last-commit/mycsharp/HttpUserAgentParser/main?logo=github)](https://github.com/mycsharp/HttpUserAgentParser/commits/main)
[![Open issues](https://img.shields.io/github/issues/mycsharp/HttpUserAgentParser?logo=github)](https://github.com/mycsharp/HttpUserAgentParser/issues)

</div>

## Documentation

The documentation and examples target [`main`](https://github.com/mycsharp/HttpUserAgentParser/tree/main). The latest [published NuGet release](https://github.com/mycsharp/HttpUserAgentParser/releases/latest) can have a smaller API. [Build and install packages from `main`](docs/guides/getting-started.md#installation) to run all examples.

[Package guides and searchable API reference](https://mycsharp.github.io/HttpUserAgentParser/) · [Build the documentation locally](docs/README.md)

## NuGet

| Package | Version | Downloads | Install |
| --- | --- | --- | --- |
| **[MyCSharp.HttpUserAgentParser](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser)**<br><sub>Core parser</sub> | [![NuGet](https://img.shields.io/nuget/v/MyCSharp.HttpUserAgentParser?logo=nuget&label=nuget&color=004880)](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser) | [![Downloads](https://img.shields.io/nuget/dt/MyCSharp.HttpUserAgentParser?label=downloads&color=004880)](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser) | `dotnet add package MyCSharp.HttpUserAgentParser` |
| **[MyCSharp.HttpUserAgentParser.MemoryCache](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.MemoryCache)**<br><sub>Caching with `IMemoryCache`</sub> | [![NuGet](https://img.shields.io/nuget/v/MyCSharp.HttpUserAgentParser.MemoryCache?logo=nuget&label=nuget&color=004880)](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.MemoryCache) | [![Downloads](https://img.shields.io/nuget/dt/MyCSharp.HttpUserAgentParser.MemoryCache?label=downloads&color=004880)](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.MemoryCache) | `dotnet add package MyCSharp.HttpUserAgentParser.MemoryCache` |
| **[MyCSharp.HttpUserAgentParser.AspNetCore](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.AspNetCore)**<br><sub>ASP.NET Core integration</sub> | [![NuGet](https://img.shields.io/nuget/v/MyCSharp.HttpUserAgentParser.AspNetCore?logo=nuget&label=nuget&color=004880)](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.AspNetCore) | [![Downloads](https://img.shields.io/nuget/dt/MyCSharp.HttpUserAgentParser.AspNetCore?label=downloads&color=004880)](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.AspNetCore) | `dotnet add package MyCSharp.HttpUserAgentParser.AspNetCore` |

For new applications use .NET 10 LTS or .NET 11. The packages also target .NET 8 and 9 for compatibility. [Microsoft support](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) for both ended on November 10, 2026. Building the solution requires the SDK pinned in [global.json](global.json). CI enforces 100% line, branch and method coverage for the three runtime packages and the source generator.

## Usage

```csharp
using MyCSharp.HttpUserAgentParser;

string userAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/90.0.4430.212 Safari/537.36";
HttpUserAgentInformation info = HttpUserAgentParser.Parse(userAgent); // alias HttpUserAgentInformation.Parse()
```
returns
```csharp
UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/90.0.4430.212 Safari/537.36"
Type = HttpUserAgentType.Browser
Platform = {
    Name = "Windows 10",
    PlatformType = HttpUserAgentPlatformType.Windows
}
Name = "Chrome"
Version = "90.0.4430.212"
MobileDeviceType = null
```

### Parsing a borrowed header

Use `ParseSpan` to inspect a complete header in a log line or request buffer without creating strings for the header or version.

```csharp
ReadOnlySpan<char> line = "UA: Mozilla/5.0+(Windows+NT+10.0)+Chrome/131.0";
HttpUserAgentSpanInformation result = HttpUserAgentParser.ParseSpan(line[4..]);
bool isChrome131 = result.Name == "Chrome" && result.Version.SequenceEqual("131.0");

// Only copy if the result must outlive the input buffer.
HttpUserAgentInformation copy = result.ToHttpUserAgentInformation();
```

`UserAgent` is the trimmed input with its original plus signs. `Version` is a slice of that same input, empty when absent. Missing `Name`, `Platform` and `MobileDeviceType` values are null. An unrecognized client has type `Unknown` and may still have a platform or device. `IsType`, `IsRobot`, `IsBrowser`, `IsUnknown`, `IsMobile` and `ToString` work as they do for `HttpUserAgentInformation`.

The result is a `readonly ref struct`. Keep the input unchanged while using it. Call `ToHttpUserAgentInformation()` before returning a buffer to its pool, retaining the result in a cache or carrying it across an `await`. This copies the header and any version without repeating detection. If you already have a string and need a result that outlives the call, `Parse(string)` can reuse the original string.

After warm-up with telemetry disabled, typical headers allocate no managed memory. For IIS headers containing `+`, the parser decodes up to 512 trimmed characters on the stack. Longer encoded headers rent a temporary array, which may allocate on a pool miss. Neither returned span refers to this buffer. First-use initialization, telemetry listeners and explicit copies can allocate.

`ReadOnlySpan<char>` overloads are also available for `GetPlatform`, `TryGetPlatform`, `GetBrowser`, `TryGetBrowser`, `GetRobot`, `TryGetRobot`, `GetMobileDevice`, and `TryGetMobileDevice`. To inspect only the browser and its version, use the following overload.

```csharp
if (HttpUserAgentParser.TryGetBrowser(userAgent.AsSpan(), out string? name, out ReadOnlySpan<char> version))
{
    // zero allocations
}
```

### Parse UTF-8 bytes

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

### Classifying robots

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

| Category | Robots (operator) |
| --- | --- |
| SearchIndexing | Googlebot (Google), BingBot (Microsoft), Slurp (Yahoo), YandexBot and YandexImages (Yandex), DuckDuckBot (DuckDuckGo), Bravebot (Brave), SeznamBot (Seznam.cz), Sogou (Sogou), MojeekBot (Mojeek), SeekportBot (SISTRIX), 360Spider (Qihoo 360), YouBot (You.com) |
| AiTraining | GPTBot (OpenAI), ClaudeBot (Anthropic), AI2Bot (Ai2) |
| AiSearch | OAI-SearchBot (OpenAI), Claude-SearchBot (Anthropic), PerplexityBot (Perplexity), DuckAssistBot (DuckDuckGo) |
| UserInitiatedRetrieval | ChatGPT-User (OpenAI), Claude-User (Anthropic), Perplexity-User (Perplexity), meta-externalfetcher (Meta), MistralAI-User (Mistral AI), Google-Read-Aloud, FeedFetcher-Google and Google Web Light (Google) |
| SocialPreview | Facebook, the `facebookexternalhit` crawler (Meta) |
| Seo | Ahrefs Site Audit (Ahrefs), SEMRush and SiteAuditBot (Semrush), Majestic (Majestic), DataForSeoBot (DataForSEO), serpstatbot (Serpstat), Barkrowler (Babbar), SEOkicks (SEOkicks), Screaming Frog SEO Spider (Screaming Frog) |
| Monitoring | Uptimebot (Uptime.com, retired in 2019) |
| Archiving | archive.org (Internet Archive) |

The following robots have an operator and the category `Unknown`. Their operators document several
purposes, a purpose without a category, or none: Google (GoogleOther, Google-InspectionTool,
Google-CloudVertexBot, Storebot-Google, AdsBot Google, AdsBot Google Mobile, Mediapartners Google,
APIs Google, DuplexWeb-Google, Google Favicon); Microsoft (MSNBot, Bing Preview); Yahoo (Yahoo);
Meta (meta-externalagent, WhatsApp); OpenAI (OAI-AdsBot); Amazon (Amazonbot); Apple (Applebot);
Ahrefs (Ahrefs); Common Crawl (CCBot); Moz (DotBot, OpenSite, rogerbot); SISTRIX (Sistrix);
Baidu (Baiduspider); Naver (Naver Yeti); Huawei (PetalBot); Qwant (Qwantbot); VK (Mail.ru);
ByteDance (Bytespider); Moonshot AI (KimiBot); DeepSeek (DeepSeekBot); Zhipu AI (ChatGLM-Spider);
Cohere (cohere-ai); Diffbot (Diffbot); Turnitin (Turnitin); Trendiction (trendictionbot);
Awario (AwarioBot); CheckMark Network (CheckMark); Censys (CensysInspect);
driftnet.io (InternetMeasurement); BrightEdge (BrightEdge); ImageSift (ImagesiftBot);
ROIS-DS (Cotoyogi); Geedo (GeedoProductSearch); WebMeUp (BLEXBot); MegaIndex (MegaIndex).

Sources for the categories:
[Google common crawlers](https://developers.google.com/search/docs/crawling-indexing/google-common-crawlers),
[Google special-case crawlers](https://developers.google.com/search/docs/crawling-indexing/google-special-case-crawlers),
[Google user-triggered fetchers](https://developers.google.com/search/docs/crawling-indexing/google-user-triggered-fetchers),
[Bing](https://www.bing.com/webmasters/help/which-crawlers-does-bing-use-8c184ec0),
[Yahoo](https://help.yahoo.com/kb/SLN22600.html),
[Yandex](https://yandex.com/support/webmaster/en/robot-workings/check-yandex-robots),
[DuckDuckBot](https://duckduckgo.com/duckduckgo-help-pages/results/duckduckbot),
[DuckAssistBot](https://duckduckgo.com/duckduckgo-help-pages/results/duckassistbot),
[Brave](https://search.brave.com/help/brave-search-crawler),
[Seznam.cz](https://o-seznam.cz/napoveda/vyhledavani/en/seznambot-crawler/),
[Sogou](http://www.sogou.com/docs/help/webmasters.htm),
[Mojeek](https://www.mojeek.com/bot.html),
[Seekport](https://bot.seekport.com/),
[360](https://www.so.com/help/help_3_2.html),
[You.com](https://you.com/docs/youbot),
[OpenAI](https://developers.openai.com/api/docs/bots),
[Anthropic](https://support.claude.com/en/articles/8896518-does-anthropic-crawl-data-from-the-web-and-how-can-site-owners-block-the-crawler),
[Perplexity](https://docs.perplexity.ai/docs/resources/perplexity-crawlers),
[Meta](https://developers.facebook.com/docs/sharing/webmasters/web-crawlers),
[Mistral AI](https://docs.mistral.ai/robots),
[Ai2](https://allenai.org/crawler),
[Ahrefs](https://ahrefs.com/robot/),
[Semrush](https://www.semrush.com/bot/),
[Majestic](https://mj12bot.com/),
[DataForSEO](https://dataforseo.com/dataforseo-bot),
[Serpstat](https://serpstatbot.com/),
[Babbar](https://babbar.tech/crawler),
[SEOkicks](https://www.seokicks.de/robot.html),
[Uptime.com](https://uptime.com/uptime-bot) and the
[recorded Internet Archive user agent](https://udger.com/resources/ua-list/bot-detail?bot=archive.org_bot).
The Screaming Frog SEO Spider names its purpose in its user agent.
[Amazon](https://developer.amazon.com/amazonbot), [Apple](https://support.apple.com/en-us/119829) and
[Common Crawl](https://www.commoncrawl.org/ccbot) document the purposes of Amazonbot, Applebot and CCBot.

### Detecting Android WebView and Electron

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

### Classifying devices

`Parse`, `ParseSpan` and `ParseUtf8` results offer `GetDeviceCategory()`. Like `GetHost`, it runs only when called
and leaves `Platform`, `MobileDeviceType` and `IsMobile()` unchanged. The category depends only on the
header and the type, so direct parsing and both cache providers return the same value.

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

The category describes the device the header reports. It cannot verify the device: browsers, apps and
crawlers can send any header.

The rules below are checked in order on the header, with IIS `+` signs decoded. The first match wins.
Markers ignore case. Unless the table says otherwise, a marker must be a complete product name: it
starts a token and ends at a delimiter, `/` or the end of the header, so `MyXbox/1.0` and `XboxApp/1.0`
do not count. Recognized robots always return `Unknown`, because crawlers such as the smartphone
Googlebot report the device they emulate.

| Order | Category | Markers |
| ---: | --- | --- |
| 1 | `GameConsole` | `Xbox`, `PlayStation`, `Nintendo` |
| 2 | `SmartTV` | `SMART-TV` or `SmartTV` anywhere (Samsung, `Linux/SmartTV`), `Web0S` (LG webOS), `HbbTV` |
| 3 | `Tablet` | `iPad`; `Tablet`, except in `Tablet PC` |
| 4 | `Smartphone` | `iPhone`, `iPod`, `Windows Phone`, `IEMobile`; a token that starts with `Mobi`, such as `Mobile Safari`, `Mobile/15E148`, `Mobile;` (Firefox) or `Opera Mobi` |
| 5 | `Tablet` or `Unknown` | `Android`: `Tablet` with a `Chrome/` token, otherwise `Unknown` |
| 6 | `Desktop` | `Windows NT`, a token that starts with `WinNT`, `Windows 98`, `Win98`, `Windows 95`, `Win95`, `Macintosh`, `X11`, `CrOS` |
| 7 | `Unknown` | none of the above |

Consoles and TVs also send desktop or Linux tokens: Xbox sends `Windows NT`, Samsung TVs send `LINUX`.
iPads send `Mobile/`, and Windows Phone sends `Android` and `iPhone`. Device markers therefore come
before mobile markers, and mobile markers before operating systems. Rule 5 applies only to Android
headers without any of the markers above. Chromium reports the form factor with its `Mobile` token
and omits it on tablets, so such a header with a `Chrome/` token (Chrome, WebView, Samsung Internet,
Silk and other Chromium browsers) is a tablet. Other Android clients, such as Dalvik or Opera Mini,
do not report the form factor.

Ambiguous cases:

- A missing mobile marker alone never implies a desktop. `Desktop` requires one of the operating
  system tokens of rule 6. `Linux` without `X11` returns `Unknown`, because TVs and embedded devices
  send it too. HTTP libraries and unrecognized clients also return `Unknown`.
- A tablet that sends a mobile marker returns `Smartphone`, for example Firefox on some Android tablets.
- iPadOS sends the macOS header for desktop-class browsing, Android browsers send `X11; Linux` when
  they request the desktop site, and Samsung DeX sends a desktop header. These return `Desktop`.
- TV boxes, streaming sticks and wearables without one of the markers return the category of their
  remaining tokens, such as `Tablet`, `Smartphone` or `Unknown`.
- The category can differ from the existing fields. An Android tablet has the `MobileDeviceType`
  `"Android"` and `IsMobile()` returns `true`. An iPad with desktop-class browsing has the macOS platform.

To tell phones from tablets in Chromium browsers more reliably, also read the `Sec-CH-UA-Mobile`
client hint: Android phones send `?1`, Android tablets `?0`.

Sources:
[MDN: browser detection using the user agent](https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/Browser_detection_using_the_user_agent),
[MDN: Firefox user agent string](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/User-Agent/Firefox),
[Chromium user-agent reduction](https://www.chromium.org/updates/ua-reduction/),
[Chrome user-agent client hints](https://developer.chrome.com/docs/privacy-security/user-agent-client-hints),
[Safari 13 on iPad](https://webkit.org/blog/9674/new-webkit-features-in-safari-13/),
[Samsung Smart TV](https://developer.samsung.com/smarttv/develop/guides/fundamentals/retrieving-platform-information.html),
[LG webOS TV](https://webostv.developer.lge.com/develop/specifications/web-api-and-web-engine) and
[HbbTV, ETSI TS 102 796, clause 7.3.2.4](https://www.etsi.org/deliver/etsi_ts/102700_102799/102796/01.07.01_60/ts_102796v010701p.pdf).
The console, Windows Phone and legacy Windows markers are taken from user agents these devices send.

### Dependency Injection and Caching

For dependency injection mechanisms, the `IHttpUserAgentParserProvider` interface exists, for which built-in or custom caching mechanisms can be used. The use is always:

```csharp
private IHttpUserAgentParserProvider _parser;
public void MyMethod(string userAgent)
{
    HttpUserAgentInformation info = _parser.Parse(userAgent);
}
```

`AddHttpUserAgentParser()` registers `HttpUserAgentParserDefaultProvider`, which parses every header without caching.

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services.AddHttpUserAgentParser(); // uses HttpUserAgentParserDefaultProvider and does not cache
}
```

Likewise, an in-process cache based on a `ConcurrentDictionary` is provided.

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services.AddHttpUserAgentCachedParser(); // uses HttpUserAgentParserCachedProvider (default limit: 10,000 entries)
    // or with a custom entry limit:
    // services.AddHttpUserAgentCachedParser(maxCacheEntries: 4096);
    // or
    // services.AddHttpUserAgentParser<HttpUserAgentParserCachedProvider>();
}
```

`HttpUserAgentParserCachedProvider` swaps in an empty dictionary on the first miss after reaching `MaxCacheEntries` (default `10_000`). Concurrent writers can temporarily exceed the threshold. Entries have no time-based expiration. Both caches use the exact user agent string as key (ordinal), because the result contains the user agent. For web applications that need sliding/absolute expiration or fine-grained eviction policies, use the `IMemoryCache` implementation. Register one provider per service collection. Repeating the same registration has no effect.

The package [MyCSharp.HttpUserAgentParser.MemoryCache](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.MemoryCache) is required to use the IMemoryCache. This enables the registration of the `IMemoryCache` implementation:


```csharp
public void ConfigureServices(IServiceCollection services)
{
    services.AddHttpUserAgentMemoryCachedParser();

    // or use options

    services.AddHttpUserAgentMemoryCachedParser(options =>
    {
        options.CacheEntryOptions.SlidingExpiration = TimeSpan.FromMinutes(60); // default is 1 day

        // limit the total entries in the MemoryCache
        //   each unique user agent string counts as one entry
        options.CacheOptions.SizeLimit = 1024; // default is 256
    });
}
```

> `AddHttpUserAgentMemoryCachedParser` registers `HttpUserAgentParserMemoryCachedProvider` as singleton which contains an isolated `MemoryCache` object; the container disposes the provider and its cache. Every entry gets all `CacheEntryOptions` (e.g. `AbsoluteExpirationRelativeToNow`, `Priority`, expiration tokens, eviction callbacks) and the size 1, unless `CacheEntryOptions.Size` is set.

### ASP.NET Core

For ASP.NET Core applications, an accessor can be registered additionally. It reads the `User-Agent` header of a request and parses it with the registered `IHttpUserAgentParserProvider`. This requires the package [MyCSharp.HttpUserAgentParser.AspNetCore](https://www.nuget.org/packages/MyCSharp.HttpUserAgentParser.AspNetCore)

There are two options:

| Registration | Service | Usage |
| --- | --- | --- |
| `AddHttpUserAgentParserAccessor()` | `IHttpUserAgentParserAccessor` | `Get(httpContext)`: you pass the `HttpContext` |
| `AddHttpUserAgentParserContextAccessor()` | `IHttpUserAgentParserContextAccessor` | `Get()`: the current request via `IHttpContextAccessor`, plus `Get(httpContext)` |

Passing the `HttpContext` is the recommended option: `IHttpContextAccessor` has a small cost on every request. The context accessor is useful in services that do not have the `HttpContext` at hand.

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services
        .AddHttpUserAgentMemoryCachedParser() // registers Parser, returns HttpUserAgentParserDependencyInjectionOptions
        // or use any other Parser registration like services.AddHttpUserAgentParser<TParser>(); above
        .AddHttpUserAgentParserAccessor(); // registers IHttpUserAgentParserAccessor, uses IHttpUserAgentParserProvider
        // or: .AddHttpUserAgentParserContextAccessor(); // additionally registers IHttpUserAgentParserContextAccessor and IHttpContextAccessor
}
```

Pass the request to the accessor, or use the context accessor in a service.

```csharp
// e.g. in a controller, a minimal API handler or a middleware
public void MyMethod(IHttpUserAgentParserAccessor parserAccessor, HttpContext httpContext)
{
    HttpUserAgentInformation? info = parserAccessor.Get(httpContext); // null if the request has no (or an empty) User-Agent header
}

// in any service, with AddHttpUserAgentParserContextAccessor()
public void MyMethod(IHttpUserAgentParserContextAccessor parserAccessor)
{
    HttpUserAgentInformation? info = parserAccessor.Get(); // null outside of a request or without User-Agent header
}
```

If you only need the raw header value, use `httpContext.GetUserAgentString()`. `HttpUserAgentParserAccessor.Get(httpContext)` caches the parsed result per request in `HttpContext.Items`, so repeated calls on that accessor reuse the result. Use `AddHttpUserAgentParserContextAccessor()` alone when you need both interfaces. The two built-in registrations share one singleton in either order. Custom registrations are preserved and keyed accessors keep independent request caches.

## Detection rules

The ordered [browser and platform definitions](src/HttpUserAgentParser/UserAgent.rules) drive both the parser tables and the public regex mappings. See [editing rules](docs/rule-generation.md) for the format, priority checks and build diagnostics.

`HttpUserAgentParser.Parse` checks, in this order:

1. **Robots**: search engine crawlers (e.g. Googlebot, Bingbot, Applebot, Bravebot, DuckDuckBot, YandexBot), SEO crawlers (e.g. AhrefsSiteAudit, SemrushBot, Screaming Frog) and AI crawlers and AI user agents (e.g. GPTBot, ChatGPT-User, OAI-SearchBot, OAI-AdsBot, ClaudeBot, PerplexityBot, KimiBot, DeepSeekBot, ChatGLM-Spider, Amazonbot, Bytespider, CCBot)
2. **Platform**: Windows, macOS (`Mac OS X` / `Macintosh`), iOS, Android, ChromeOS, Linux and others
3. **Mobile device**: devices and manufacturers before operating systems before mobile browsers before generic tokens (e.g. a Samsung phone reports `Samsung`, an Android phone without manufacturer token `Android`)
4. **Browser and version**: Chrome, Edge, Firefox, Safari, Opera, Samsung Internet, Amazon Silk, Yandex Browser, UC Browser, DuckDuckGo, Whale, QQ Browser, Huawei Browser, Miui Browser, Instagram, Facebook (`FBAV`) and others

In every list the first matching entry wins. Browser and version tokens only count at the start of a token: at the beginning of the user agent or after a space, tab, `+`, `;`, `(`, `)` or `,`, so `Knowledge/1.0` is no Edge and `VendorVersion/1.0` no version token. The version is read from the browser's own product token (`Chrome/131.0.0.0`), which ends at the next of these characters; Opera and Internet Explorer also accept `Opera 9.50` and `MSIE 6.0`; their separate version tokens (`Version/`, `rv:`) only count after the browser token. If a token has no version, later occurrences of the token are checked, then the next rule. `+` stands for a space as in URL-encoded logs (IIS); decode other encodings such as `%20` before parsing, e.g. with `WebUtility.UrlDecode`.

A header with a Vivaldi product token identifies Vivaldi. Brave and Vivaldi can also send a Chrome-only header, which parses as Chrome. Headless Chrome also parses as Chrome. iPadOS sends the macOS user agent by default.

### `HttpUserAgentStatics` and regular expressions

The parser does not execute regular expressions. `HttpUserAgentStatics.Platforms`, `HttpUserAgentStatics.Browsers` and `HttpUserAgentPlatformInformation.Regex` provide regular expressions for your own matching. They are generated at compile time with `[GeneratedRegex]` (no runtime compilation, trimming and Native AOT compatible) and are created on first use: the browser regexes when `HttpUserAgentStatics` is first used (including `HttpUserAgentStatics.Robots`), a platform regex on first access of `HttpUserAgentPlatformInformation.Regex`. The browser patterns capture the version in group 1.

The patterns use `RegexOptions.IgnoreCase` with culture-invariant case mapping, so a match does not depend on the current culture (e.g. `LINUX` matches `linux` under `tr-TR` as well). `RegexOptions.Compiled` is not set, because the source generator already emits the matching code.

### Isolated robot rules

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

For the MemoryCache package, import `MyCSharp.HttpUserAgentParser.MemoryCache.DependencyInjection`
and set `options.RobotSet` during registration.
The provider captures the rule set at construction and honors cache expiration options.

```csharp
var memoryServices = new ServiceCollection();
memoryServices.AddHttpUserAgentMemoryCachedParser(options => options.RobotSet = partnerRules);
```

### Custom robots

`HttpUserAgentStatics.Robots` lists the robots in priority order. The first matching rule wins, ignoring case. Built-in product keys must start a token. `Googlebot-News` matches `Googlebot`, while `NotGooglebot` and `NotGPTBot/1.0` do not match those products. This also applies when the full default list precedes custom rules. URL keys and custom keys match substrings. Spaces in a key also match IIS-encoded plus signs, while a key containing a literal plus sign is matched against the original header. `SetRobots` replaces the list for static calls and existing providers that follow the process-wide rules. Providers with an explicit rule set are unaffected. A parse already in progress can finish with its previous rules. To extend the defaults at startup, pass the default entries followed by your own.

```csharp
HttpUserAgentStatics.SetRobots([.. HttpUserAgentStatics.DefaultRobots, ("MyCrawler", "My Crawler")]);
```

## Native AOT and trimming

All packages are annotated with `IsAotCompatible`. The Native AOT smoke test (`tests/HttpUserAgentParser.NativeAot.Smoke`) is published and run with .NET 8, 9, 10 and 11 in every CI build of `main` and of pull requests:

```shell
dotnet publish tests/HttpUserAgentParser.NativeAot.Smoke -c Release -f net11.0 -r linux-x64
```

The app roots all three library assemblies, so the trimmer and the AOT compiler analyze all of their code, and the publish fails on any trimming or AOT warning. At runtime it checks:

- parsing of browsers, platforms, mobile devices and crawlers
- the source-generated regular expressions of `HttpUserAgentStatics`
- dependency injection with the cached providers and both ASP.NET Core accessors
- measurements of the meters of all three packages, received by a `MeterListener`
- the EventCounters of all three packages, received by an `EventListener`

Meters work out of the box. EventCounters rely on `EventSource`, which is disabled by default in Native AOT apps; enable it with `<EventSourceSupport>true</EventSourceSupport>` in your app's project file if you use `WithTelemetry()`. The smoke test sets this property.

## Telemetry (EventCounters)

Telemetry is **opt-in** and **modular per package**. Telemetry settings are static per package. Enabling or replacing a meter affects all providers of that package, including those in other DI containers.

- Opt-in: no telemetry overhead unless you explicitly enable it.
- Modular: each package has its own `EventSource` name, so you can monitor only what you use.

### Enable telemetry (Fluent API)

Core parser telemetry:

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services
        .AddHttpUserAgentParser()
        .WithTelemetry();
}
```

MemoryCache telemetry (in addition to core, optional):

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services
        .AddHttpUserAgentMemoryCachedParser()
        .WithTelemetry() // core counters (optional)
        .WithMemoryCacheTelemetry();
}
```

ASP.NET Core telemetry (header present/missing):

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services
        .AddHttpUserAgentMemoryCachedParser()
        .AddHttpUserAgentParserAccessor()
        .WithAspNetCoreTelemetry();
}
```

### EventSource names and counters

Core (`MyCSharp.HttpUserAgentParser`)

- `parse-requests`
- `parse-duration` (s)
- `cache-hit` (`HttpUserAgentParserCachedProvider`)
- `cache-miss` (`HttpUserAgentParserCachedProvider`)
- `cache-size` (`HttpUserAgentParserCachedProvider`): the entries of all live providers of the package, including entries cached before telemetry was enabled

MemoryCache (`MyCSharp.HttpUserAgentParser.MemoryCache`)

- `cache-hit`
- `cache-miss`
- `cache-size`: the entries of all live providers of the package, including entries cached before telemetry was enabled

ASP.NET Core (`MyCSharp.HttpUserAgentParser.AspNetCore`)

- `useragent-present`
- `useragent-missing`

### Monitor counters

Using `dotnet-counters`:

```bash
dotnet-counters monitor --process-id <pid> MyCSharp.HttpUserAgentParser
dotnet-counters monitor --process-id <pid> MyCSharp.HttpUserAgentParser.MemoryCache
dotnet-counters monitor --process-id <pid> MyCSharp.HttpUserAgentParser.AspNetCore
```

## Telemetry (Meters)

Native `System.Diagnostics.Metrics` instruments are **opt-in** per package.

### Enable meters (Fluent API)

Core parser meters:

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services
        .AddHttpUserAgentParser()
        .WithMeterTelemetry();
}
```

MemoryCache meters:

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services
        .AddHttpUserAgentMemoryCachedParser()
        .WithMeterTelemetry() // core meters (optional)
        .WithMemoryCacheMeterTelemetry();
}
```

ASP.NET Core meters:

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services
        .AddHttpUserAgentMemoryCachedParser()
        .AddHttpUserAgentParserAccessor()
        .WithAspNetCoreMeterTelemetry();
}
```

Each package records to one meter at a time. Without an argument, the package creates its meter once. Pass your own `Meter` to `WithMeterTelemetry(meter)`, `WithMemoryCacheMeterTelemetry(meter)` or `WithAspNetCoreMeterTelemetry(meter)` to record to it instead. A later registration with another meter (including `WithMeterTelemetryPrefix`) replaces the previous one, which then neither records nor reports values; a meter that is registered again reuses its instruments. The meter the package creates itself (without argument or with a prefix) is reused for the same name and disposed when another meter replaces it; a measurement that runs exactly during that switch may be lost. Registering that disposed meter again with the same package throws an `ObjectDisposedException`. Meters supplied by callers remain the caller’s responsibility to dispose. The core and the MemoryCache package need separate meters, because both create the instruments `cache.hit`, `cache.miss` and `cache.size`, and a meter keeps its instruments until it is disposed: a meter that one of them has used is rejected by the other with an `ArgumentException`, also after a switch. The ASP.NET Core package may share a meter with either.

### Meter names and instruments

Core meter (default: `mycsharp.http_user_agent_parser`)

- `parse.requests` (counter, `{call}`)
- `parse.duration` (histogram, `s`)
- `cache.hit` (counter, `{call}`)
- `cache.miss` (counter, `{call}`)
- `cache.size` (observable gauge, `{entry}`): the entries of all live providers of the package, including entries cached before telemetry was enabled

MemoryCache meter (default: `mycsharp.http_user_agent_parser.memorycache`)

- `cache.hit` (counter, `{call}`)
- `cache.miss` (counter, `{call}`)
- `cache.size` (observable gauge, `{entry}`): the entries of all live providers of the package, including entries cached before telemetry was enabled

ASP.NET Core meter (default: `mycsharp.http_user_agent_parser.aspnetcore`)

- `user_agent.present` (counter, `{call}`)
- `user_agent.missing` (counter, `{call}`)

These counters measure header reads. A value containing only whitespace counts as present even though the accessor returns `null`. Each direct call to `GetUserAgentString()` reads the header again. A cached `Get` result avoids the read.

### Meter prefix configuration

The default prefix is `mycsharp.`. The prefix can be configured via DI:

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services
        .AddHttpUserAgentParser()
        .WithMeterTelemetryPrefix("acme.");
}
```

Rules:

- `""` (empty) is allowed and removes the prefix.
- Otherwise the prefix must be **ASCII letters or digits** followed by **`.`** (e.g. `acme.`).

Example results:

- Prefix `"mycsharp."` -> `mycsharp.http_user_agent_parser`
- Prefix `""` -> `http_user_agent_parser`
- Prefix `"acme."` -> `acme.http_user_agent_parser`

### Export to OpenTelemetry

You can collect these EventCounters via OpenTelemetry metrics.

Packages you typically need:

- `OpenTelemetry`
- `OpenTelemetry.Instrumentation.EventCounters`
- an exporter (e.g. `OpenTelemetry.Exporter.OpenTelemetryProtocol`)

Example (minimal):

```csharp
using OpenTelemetry.Metrics;
using MyCSharp.HttpUserAgentParser.Telemetry;
using MyCSharp.HttpUserAgentParser.MemoryCache.Telemetry;
using MyCSharp.HttpUserAgentParser.AspNetCore.Telemetry;

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics
            .AddEventCountersInstrumentation(options =>
            {
                options.AddEventSources(
                    HttpUserAgentParserEventSource.EventSourceName,
                    HttpUserAgentParserMemoryCacheEventSource.EventSourceName,
                    HttpUserAgentParserAspNetCoreEventSource.EventSourceName);
            })
            .AddOtlpExporter();
    });
```

### Export to Application Insights

Two common approaches:

1) OpenTelemetry → Application Insights (recommended)
   - Collect counters with OpenTelemetry (see above)
   - Export using an Azure Monitor / Application Insights exporter (API varies by package/version)

2) Custom `EventListener` → `TelemetryClient`
   - Attach an `EventListener`
   - Parse the `EventCounters` payload
   - Forward values as custom metrics

### OpenTelemetry listener (recommended)

You can collect EventCounters as OpenTelemetry metrics.

Typical packages:

- `OpenTelemetry`
- `OpenTelemetry.Instrumentation.EventCounters`
- An exporter, e.g. `OpenTelemetry.Exporter.OpenTelemetryProtocol`

Example:

```csharp
using OpenTelemetry.Metrics;

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics
            .AddEventCountersInstrumentation(options =>
            {
                options.AddEventSources(
                    HttpUserAgentParserEventSource.EventSourceName,
                    HttpUserAgentParserMemoryCacheEventSource.EventSourceName,
                    HttpUserAgentParserAspNetCoreEventSource.EventSourceName);
            })
            .AddOtlpExporter();
    });
```

From there you can route metrics to:

- OpenTelemetry Collector
- Prometheus
- Azure Monitor / Application Insights (via an Azure Monitor exporter)

### Application Insights listener (custom)

If you want a direct listener, you can attach an `EventListener` and forward counter values into Application Insights custom metrics.

High-level steps:

1) Enable telemetry via `.WithTelemetry()` / `.WithMemoryCacheTelemetry()` / `.WithAspNetCoreTelemetry()`
2) Register an `EventListener` that enables the corresponding EventSources
3) On `EventCounters` payload, forward values to `TelemetryClient.GetMetric(...).TrackValue(...)`

Notes:

- This is best-effort telemetry.
- Prefer longer polling intervals (e.g. 10s) to reduce noise.

> Notes
>
> - Counters are only emitted when telemetry is enabled and a listener is attached.
> - Values are best-effort and may include cache races.

## Benchmark

### Parser performance on .NET 11

BenchmarkDotNet 0.16.0-preview.2 measures Release builds on Windows 10 x64 with an AMD Ryzen 9 9950X, .NET SDK 11.0.101 and runtime 11.0.1. Each case uses three process launches with four warm-up and eight measurement iterations per launch, targeting 200 ms per iteration.

The table reports time and managed allocation per uncached `Parse(string)` call. Each mixed workload cycles through its inputs in order for 5,280 headers per invocation. The API snapshot contains 60 headers from useragents.me. Googlebot and OAI-AdsBot each use a single repeated header.

| Input | Mean | StdDev | Allocated |
| --- | ---: | ---: | ---: |
| Full catalog (96) | 142.49 ns | 7.041 ns | 17 B |
| Browsers (44) | 193.59 ns | 3.261 ns | 37 B |
| Crawlers (48) | 87.08 ns | 1.100 ns | 0 B |
| Unknown clients (4) | 81.70 ns | 1.207 ns | 0 B |
| API snapshot (60) | 175.93 ns | 9.024 ns | 29 B |
| Googlebot | 14.32 ns | 1.592 ns | 0 B |
| OAI-AdsBot | 133.42 ns | 3.809 ns | 0 B |

The standalone detectors run on the full catalog. `GetBrowser` returns the version as a string. The three-argument `TryGetBrowser` overload returns a slice of the input.

| Detector | Mean | StdDev | Allocated |
| --- | ---: | ---: | ---: |
| `GetPlatform` | 82.56 ns | 3.105 ns | 0 B |
| `GetMobileDevice` | 116.55 ns | 3.199 ns | 0 B |
| `GetBrowser` | 87.18 ns | 3.587 ns | 18 B |
| `TryGetBrowser` with a borrowed version | 82.88 ns | 1.707 ns | 0 B |

### Library Comparison on .NET 11

BenchmarkDotNet ShortRun, three launches with four warm-ups and eight measured iterations each. UAParser 3.1.47 and DeviceDetector.NET 6.5.2.1 use the calls listed below. The crawler header in this comparison is `APIs-Google`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/benchmarks/library-comparison-net11-dark.svg">
  <img src="docs/benchmarks/library-comparison-net11.svg" alt="Mean parse times for Chrome on Windows and APIs-Google by library and operation, as columns on a linear axis. MyCSharp's columns are too short to draw next to UAParser and DeviceDetector.NET. Exact times follow in the table.">
</picture>

| Library | Measured operation | Chrome on Windows | Allocated | APIs-Google | Allocated |
| --- | --- | ---: | ---: | ---: | ---: |
| MyCSharp | Parse | 245.19 ns | 48 B | 93.80 ns | 0 B |
| UAParser | GetDefault + Parse | 11,400,249.48 ns | 11,653,491 B | 10,276,622.73 ns | 12,010,118 B |
| DeviceDetector.NET | New detector + Parse | 974,029.51 ns | 192,704 B | 543,453.63 ns | 315,204 B |
| MyCSharp | Result cache hit | 19.58 ns | 0 B | 14.72 ns | 0 B |
| UAParser | Reused compiled parser | 137,828.53 ns | 37,400 B | 130,776.50 ns | 45,832 B |

MyCSharp `Parse` reads the header on each call. A result cache hit in `HttpUserAgentParserCachedProvider` returns a stored result for the exact string. UAParser parses on every call, either with a shared compiled parser or with `GetDefault()` inside the measurement. The DeviceDetector.NET measurement includes construction, parsing and reading the client, OS, device, brand and model.

The operations return different information and include different setup costs. Use the rows that match how your application calls each library.

### Run the benchmarks

Run these commands from the repository root to reproduce the measurements.

```shell
# Library comparison
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*LibraryComparison*" --launchCount 3 --warmupCount 4 --iterationCount 8 --iterationTime 200

# Parser, standalone detectors and robot rule sets
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*MixedWorkloadBenchmarks.Parse" "*HttpUserAgentParserBenchmarks.Parse*Googlebot*" "*HttpUserAgentParserBenchmarks.Parse*OAI-AdsBot*" "*DetectorWorkloadBenchmarks.*" "*RobotRule*Benchmarks.*" --launchCount 3 --warmupCount 4 --iterationCount 8 --iterationTime 200
```

`RobotRuleSetupBenchmarks` measures creating replacement and extended rule sets.
`RobotRuleBenchmarks` compares providers on the full catalog, including warm dictionary hits.
See the [isolated robot rule measurements](docs/benchmarks/robot-rules.md) for the setup and results.

`Utf8Benchmarks` compares `ParseUtf8` with `Parse(Encoding.UTF8.GetString(bytes))` on the same pre-encoded headers. It covers the catalog, browsers, snapshot, IIS logs, multibyte prefixes and long pooled inputs. Setup checks that both implementations return the same checksum.

`MixedWorkloadBenchmarks` counts robots using the type alone. `FullResultBenchmarks` reads the type, header, name, version, platform name and mobile device type. It compares `Parse` with `ParseSpan` over the same 5,280 headers per invocation. Its IIS workload replaces spaces with plus signs and adds surrounding whitespace before timing starts. Both methods return a checksum so the JIT must retain the field reads. Setup verifies that the checksums agree.

Additional workloads cover full results, UTF-8 input and shared caches.

```shell
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*FullResultBenchmarks*" --warmupCount 3 --iterationCount 9 --iterationTime 200 --launchCount 3
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*Utf8Benchmarks*"
dotnet run --project perf/HttpUserAgentParser.Benchmarks -c Release -f net11.0 -- --filter "*CacheWorkloadBenchmarks*" "*CacheRotationBenchmarks*" --job short
```

`CacheWorkloadBenchmarks` processes 20,000 prebuilt headers per invocation with one or four workers sharing a 1,024-entry cache. `UniquePercent` sets the share of headers used once per invocation (0%, 10% or 100%). The remaining requests reuse a warm set of keys. Rotation also evicts these keys, so the mixed workload can exceed 10% misses. The reported time is elapsed time per header across all workers. `CacheRotationBenchmarks` uses 16,384 distinct headers, an eight-entry cache and one or sixteen workers to measure throughput and allocations during frequent rotations.

## Acknowledgments

[UserAgentService by DannyBoyNg](https://github.com/DannyBoyNg/UserAgentService) inspired this library for [myCSharp.de](https://mycsharp.de).

## Maintained

by [@BenjaminAbt](https://github.com/BenjaminAbt) and [@gfoidl](https://github.com/gfoidl)

## License

MIT License

Copyright (c) 2021-2026 myCSharp.de

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

