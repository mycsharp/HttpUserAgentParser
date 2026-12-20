---
title: Robots, Devices & Hosts
description: Classify recognized crawlers by purpose and operator, categorize device form factors (Desktop, Smartphone, Tablet, SmartTV, GameConsole), and detect Android WebView and Electron hosts.
---

# Robots, Devices & Hosts

Beyond basic browser and platform extraction, `MyCSharp.HttpUserAgentParser` provides three structured classification capabilities that work identically on [`HttpUserAgentInformation`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentInformation) (`Parse`), [`HttpUserAgentSpanInformation`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentSpanInformation) (`ParseSpan`) and [`HttpUserAgentUtf8Information`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentUtf8Information) (`ParseUtf8`), as well as through all caching providers:

1. **Robot purpose & operator** (`RobotCategory`, `RobotOperator`)
2. **Device form factor** (`GetDeviceCategory()`)
3. **Embedded browser host** (`GetHost()` with an optional Electron version)

> [!WARNING]
> HTTP `User-Agent` headers are self-reported by the caller. Classifications describe what the header **claims** and cannot authenticate a crawler's identity or verify a physical device. For security-critical decisions (e.g. allowlisting Googlebot), combine User-Agent checks with reverse DNS or IP range verification.

---

## Classifying Robots

Built-in product names begin at a token boundary. `Googlebot-Image` matches `Googlebot`, while `NotGooglebot` leaves the browser eligible for detection. Built-in URL fragments and custom keys can match inside a longer string.

Every recognized robot exposes [`RobotCategory`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentRobotCategory) and `RobotOperator`:

```csharp
using MyCSharp.HttpUserAgentParser;

var bot = HttpUserAgentParser.ParseSpan("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko); compatible; GPTBot/1.0; +https://openai.com/gptbot");

if (bot.IsRobot())
{
    Console.WriteLine(bot.Name);          // GPTBot
    Console.WriteLine(bot.RobotOperator); // OpenAI
    Console.WriteLine(bot.RobotCategory); // AiTraining

    bool blockTraining = bot.RobotCategory == HttpUserAgentRobotCategory.AiTraining;
}
```

### How Metadata Is Assigned

- **`RobotOperator`** names the company or organization the robot claims to come from when documented by the operator or named by product, domain, or contact address in the header.
- **`RobotCategory`** is assigned **only when the operator documents a single clear purpose**. Robots with multiple documented purposes (such as `AhrefsBot`, which feeds both marketing tools and a search engine) report `RobotCategory = Unknown` while still populating `RobotOperator = "Ahrefs"`.
- Non-robots, unrecognized bots, custom rules added via [`SetRobots`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentStatics.SetRobots(System.Collections.Generic.IEnumerable{System.ValueTuple{System.String,System.String}})), and legacy bots without a documented operator (such as Lycos or Ask Jeeves) return `Unknown` and `null`.
- Use `IsRobot()` to distinguish a recognized-but-unclassified robot from a non-robot.
- `HttpUserAgentInformation.Equals` includes `RobotCategory` and `RobotOperator`.

### Robot Categories Reference

| [`HttpUserAgentRobotCategory`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentRobotCategory) | Purpose | Recognized Robots (Operator) |
| --- | --- | --- |
| `SearchIndexing` | Web search indexing | Googlebot (Google), BingBot (Microsoft), Slurp (Yahoo), YandexBot & YandexImages (Yandex), DuckDuckBot (DuckDuckGo), Bravebot (Brave), SeznamBot (Seznam.cz), Sogou (Sogou), MojeekBot (Mojeek), SeekportBot (SISTRIX), 360Spider (Qihoo 360), YouBot (You.com) |
| `AiTraining` | Collecting data for AI model training | GPTBot (OpenAI), ClaudeBot (Anthropic), AI2Bot (Ai2) |
| `AiSearch` | Powering search in an AI assistant | OAI-SearchBot (OpenAI), Claude-SearchBot (Anthropic), PerplexityBot (Perplexity), DuckAssistBot (DuckDuckGo) |
| `UserInitiatedRetrieval` | Fetching content on a user's behalf | ChatGPT-User (OpenAI), Claude-User (Anthropic), Perplexity-User (Perplexity), meta-externalfetcher (Meta), MistralAI-User (Mistral AI), Google-Read-Aloud, FeedFetcher-Google & Google Web Light (Google) |
| `SocialPreview` | Generating link previews for sharing | Facebook / `facebookexternalhit` (Meta) |
| `Seo` | SEO auditing & backlink analysis | Ahrefs Site Audit (Ahrefs), SEMRush & SiteAuditBot (Semrush), Majestic (Majestic), DataForSeoBot (DataForSEO), serpstatbot (Serpstat), Barkrowler (Babbar), SEOkicks (SEOkicks), Screaming Frog SEO Spider (Screaming Frog) |
| `Monitoring` | Uptime & availability monitoring | Uptimebot (Uptime.com, retired in 2019) |
| `Archiving` | Preserving web content | archive.org (Internet Archive) |
| `Unknown` | Multi-purpose, undocumented, custom, or non-robot | Includes known-operator multi-purpose crawlers such as GoogleOther, Google-InspectionTool, Google-CloudVertexBot, Storebot-Google, AdsBot Google, Mediapartners Google, APIs Google, DuplexWeb-Google, Google Favicon (Google); MSNBot, Bing Preview (Microsoft); Yahoo (Yahoo); meta-externalagent, WhatsApp (Meta); OAI-AdsBot (OpenAI); Amazonbot (Amazon); Applebot (Apple); Ahrefs (Ahrefs); CCBot (Common Crawl); DotBot, OpenSite, rogerbot (Moz); Sistrix (SISTRIX); Baiduspider (Baidu); Naver Yeti (Naver); PetalBot (Huawei); Qwantbot (Qwant); Mail.ru (VK); Bytespider (ByteDance); KimiBot (Moonshot AI); DeepSeekBot (DeepSeek); ChatGLM-Spider (Zhipu AI); cohere-ai (Cohere); Diffbot, Turnitin, trendictionbot, AwarioBot, CheckMark, CensysInspect, InternetMeasurement, BrightEdge, ImagesiftBot, Cotoyogi, GeedoProductSearch, BLEXBot, MegaIndex |

---

## Classifying Device Categories

Call [`GetDeviceCategory()`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentInformation.GetDeviceCategory) on `HttpUserAgentInformation`, `HttpUserAgentSpanInformation` or `HttpUserAgentUtf8Information`. Detection runs **on demand** (zero cost unless called) and leaves `Platform`, `MobileDeviceType` and `IsMobile()` untouched.

```csharp
using MyCSharp.HttpUserAgentParser;

var info = HttpUserAgentParser.Parse(
    "Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 " +
    "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");

HttpUserAgentDeviceCategory device = info.GetDeviceCategory(); // Tablet (Chrome omits "Mobile" on tablets)
bool isMobile = info.IsMobile();                                // true (MobileDeviceType is "Android")

string layout = device switch
{
    HttpUserAgentDeviceCategory.Smartphone => "compact",
    HttpUserAgentDeviceCategory.Tablet or HttpUserAgentDeviceCategory.Desktop => "wide",
    HttpUserAgentDeviceCategory.SmartTV or HttpUserAgentDeviceCategory.GameConsole => "living-room",
    _ => "responsive",
};
```

### Priority Rules

Rules are evaluated in strict order on the header (with IIS `+` signs decoded). The **first match wins** and matching is case-insensitive. Unless noted otherwise, markers must match a complete product name (so `MyXbox/1.0` and `XboxApp/1.0` are ignored). Recognized robots always return `Unknown` so smartphone crawlers like Googlebot Mobile are never counted as phones.

| Order | [`HttpUserAgentDeviceCategory`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentDeviceCategory) | Markers |
| ---: | --- | --- |
| 1 | `GameConsole` | `Xbox`, `PlayStation`, `Nintendo` |
| 2 | `SmartTV` | `SMART-TV` or `SmartTV` anywhere (Samsung, `Linux/SmartTV`), `Web0S` (LG webOS), `HbbTV` |
| 3 | `Tablet` | `iPad`; `Tablet` (excluding `Tablet PC`) |
| 4 | `Smartphone` | `iPhone`, `iPod`, `Windows Phone`, `IEMobile`; any token starting with `Mobi` (`Mobile Safari`, `Mobile/15E148`, `Mobile;`, `Opera Mobi`) |
| 5 | `Tablet` or `Unknown` | `Android` without any marker above: `Tablet` when a `Chrome/` token is present (Chrome, WebView, Samsung Internet, Silk, etc.), otherwise `Unknown` |
| 6 | `Desktop` | `Windows NT`, a token starting with `WinNT`, `Windows 98`, `Win98`, `Windows 95`, `Win95`, `Macintosh`, `X11`, `CrOS` |
| 7 | `Unknown` | None of the above (or recognized robot) |

### Ambiguous Cases to Keep in Mind

- **Missing mobile marker ≠ Desktop**: `Desktop` requires an explicit desktop OS token (rule 6). Bare `Linux` without `X11` returns `Unknown` because TVs and embedded devices also send `Linux`. HTTP clients (`curl`, `HttpClient`) return `Unknown`.
- **Tablets sending `Mobile`**: A tablet whose browser sends a `Mobi*` token (e.g. Firefox on some Android tablets) returns `Smartphone`.
- **Desktop-class browsing**: iPadOS desktop mode sends a macOS header, Android desktop mode sends `X11; Linux`, and Samsung DeX sends a desktop header — all return `Desktop`.
- **Device names** — `LG-H870` starts with the LG manufacturer prefix. The letters inside `Elgato` do not identify a phone.
- **Differences from `IsMobile()`**: An Android tablet has `MobileDeviceType == "Android"` (`IsMobile() == true`) while `GetDeviceCategory()` returns `Tablet`.

> [!TIP]
> For higher accuracy distinguishing Chromium phones from tablets, combine `GetDeviceCategory()` with the `Sec-CH-UA-Mobile` client hint header: Android phones send `?1` and Android tablets send `?0`.

---

## Detecting Embedded Hosts (Android WebView & Electron)

Call [`GetHost`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentInformation.GetHost) on any parse result to identify the embedded host. The browser name and version stay available independently.

```csharp
using MyCSharp.HttpUserAgentParser;

// Electron desktop app: browser stays "Chrome 128.0.1", host is Electron with version span "32.2.3"
var desktop = HttpUserAgentParser.Parse(
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
    "(KHTML, like Gecko) MyApp/2.0 Chrome/128.0.1 Electron/32.2.3 Safari/537.36");

HttpUserAgentHost host = desktop.GetHost(out ReadOnlySpan<char> electronVersion);
if (host == HttpUserAgentHost.Electron)
{
    Console.WriteLine($"{desktop.Name} {desktop.Version} inside Electron {electronVersion}");
    // Chrome 128.0.1 inside Electron 32.2.3
}

// Android WebView: requires a standalone "wv" field inside an Android platform comment
var mobile = HttpUserAgentParser.ParseSpan(
    "Mozilla/5.0 (Linux; Android 14; Pixel 8; wv) AppleWebKit/537.36 " +
    "(KHTML, like Gecko) Version/4.0 Chrome/125.0.6422.165 Mobile Safari/537.36");

bool isWebView = mobile.GetHost() == HttpUserAgentHost.AndroidWebView; // true
```

### Host Detection Details

- **Electron version.** `Parse` and `ParseSpan` results expose the version through `GetHost(out ReadOnlySpan<char> version)`. For `ParseUtf8`, use `GetHost(out ReadOnlySpan<byte> version)`. The slice contains digits separated by single dots and an optional prerelease suffix, as in `33.0.0-beta.5`. Other hosts return an empty span.
- **`async`-friendly overload**: Use parameterless `GetHost()` when you do not need the Electron version or when calling inside an `async` method targeting C# 12 or earlier.
- **Browser preservation**: `Electron/` reports [`HttpUserAgentHost.Electron`](xref:MyCSharp.HttpUserAgentParser.HttpUserAgentHost) even if no browser is recognized. Facebook (`FBAV`) and Instagram keep their browser results and also report `AndroidWebView` when the `; wv)` / `; wv;` Android marker is present.
- **Conservative fallback**: Recognized robots, conflicting markers (both `wv` and `Electron/`), multiple `Electron/` tokens, or headers without explicit markers return `HttpUserAgentHost.Unknown`.
