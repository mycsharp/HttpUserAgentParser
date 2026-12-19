// Copyright © https://myCSharp.de - all rights reserved

using System.Collections.Frozen;
using Category = MyCSharp.HttpUserAgentParser.HttpUserAgentRobotCategory;

namespace MyCSharp.HttpUserAgentParser;

/// <summary>
/// Detection rules used by <see cref="HttpUserAgentParser"/>.
/// </summary>
/// <remarks>
/// The rules live outside of <see cref="HttpUserAgentStatics"/> so that parsing never triggers the initialization
/// of the public regex-based collections. In every table the order defines the priority: the first matching rule wins.
/// </remarks>
internal static class HttpUserAgentRules
{
    // Separate value types give the JIT a distinct matcher profile for each rule set.
    internal readonly struct RobotDetector;

    internal readonly struct RobotAnchorDetector;

    internal readonly struct MobileDetector;

    internal readonly struct DeviceDetector;

    /// <summary>
    /// Platform rules, sorted by frequency (most common platforms first, specific versions before generic tokens).
    /// </summary>
    internal static (string Token, HttpUserAgentPlatformInformation Platform)[] Platforms { get; } =
    [
        // Compatibility tokens on Windows Phone can identify both desktop Windows and Android.
        ("windows phone", new(HttpUserAgentPlatformRegexId.WindowsPhone, "Windows Phone", HttpUserAgentPlatformType.Windows)),
        ("windows nt 10.0", new(HttpUserAgentPlatformRegexId.WindowsNt100, "Windows 10", HttpUserAgentPlatformType.Windows)),
        ("windows nt 6.1", new(HttpUserAgentPlatformRegexId.WindowsNt61, "Windows 7", HttpUserAgentPlatformType.Windows)),
        ("windows nt 6.3", new(HttpUserAgentPlatformRegexId.WindowsNt63, "Windows 8.1", HttpUserAgentPlatformType.Windows)),
        ("windows nt 6.2", new(HttpUserAgentPlatformRegexId.WindowsNt62, "Windows 8", HttpUserAgentPlatformType.Windows)),
        ("windows nt 6.0", new(HttpUserAgentPlatformRegexId.WindowsNt60, "Windows Vista", HttpUserAgentPlatformType.Windows)),
        ("android", new(HttpUserAgentPlatformRegexId.Android, "Android", HttpUserAgentPlatformType.Android)),
        ("iphone", new(HttpUserAgentPlatformRegexId.IPhone, "iOS", HttpUserAgentPlatformType.IOS)),
        ("ipad", new(HttpUserAgentPlatformRegexId.IPad, "iOS", HttpUserAgentPlatformType.IOS)),
        ("ipod", new(HttpUserAgentPlatformRegexId.IPod, "iOS", HttpUserAgentPlatformType.IOS)),
        ("cros", new(HttpUserAgentPlatformRegexId.CrOS, "ChromeOS", HttpUserAgentPlatformType.ChromeOS)),
        ("os x", new(HttpUserAgentPlatformRegexId.OsX, "Mac OS X", HttpUserAgentPlatformType.MacOS)),
        // A distribution can also identify itself as GNU/Linux.
        ("debian", new(HttpUserAgentPlatformRegexId.Debian, "Debian", HttpUserAgentPlatformType.Linux)),
        ("gnu", new(HttpUserAgentPlatformRegexId.Gnu, "GNU/Linux", HttpUserAgentPlatformType.Linux)),
        ("linux", new(HttpUserAgentPlatformRegexId.Linux, "Linux", HttpUserAgentPlatformType.Linux)),
        // Other Windows versions
        ("windows nt 5.2", new(HttpUserAgentPlatformRegexId.WindowsNt52, "Windows 2003", HttpUserAgentPlatformType.Windows)),
        ("windows nt 5.1", new(HttpUserAgentPlatformRegexId.WindowsNt51, "Windows XP", HttpUserAgentPlatformType.Windows)),
        ("windows nt 5.0", new(HttpUserAgentPlatformRegexId.WindowsNt50, "Windows 2000", HttpUserAgentPlatformType.Windows)),
        ("windows nt 4.0", new(HttpUserAgentPlatformRegexId.WindowsNt40, "Windows NT 4.0", HttpUserAgentPlatformType.Windows)),
        ("winnt4.0", new(HttpUserAgentPlatformRegexId.WinNt40, "Windows NT 4.0", HttpUserAgentPlatformType.Windows)),
        ("winnt 4.0", new(HttpUserAgentPlatformRegexId.WinNtSpace40, "Windows NT", HttpUserAgentPlatformType.Windows)),
        ("winnt", new(HttpUserAgentPlatformRegexId.WinNt, "Windows NT", HttpUserAgentPlatformType.Windows)),
        ("windows 98", new(HttpUserAgentPlatformRegexId.Windows98, "Windows 98", HttpUserAgentPlatformType.Windows)),
        ("win98", new(HttpUserAgentPlatformRegexId.Win98, "Windows 98", HttpUserAgentPlatformType.Windows)),
        ("windows 95", new(HttpUserAgentPlatformRegexId.Windows95, "Windows 95", HttpUserAgentPlatformType.Windows)),
        ("win95", new(HttpUserAgentPlatformRegexId.Win95, "Windows 95", HttpUserAgentPlatformType.Windows)),
        ("windows", new(HttpUserAgentPlatformRegexId.Windows, "Unknown Windows OS", HttpUserAgentPlatformType.Windows)),
        // Less common platforms
        ("blackberry", new(HttpUserAgentPlatformRegexId.BlackBerry, "BlackBerry", HttpUserAgentPlatformType.BlackBerry)),
        ("ppc mac", new(HttpUserAgentPlatformRegexId.PpcMac, "Power PC Mac", HttpUserAgentPlatformType.MacOS)),
        ("freebsd", new(HttpUserAgentPlatformRegexId.FreeBsd, "FreeBSD", HttpUserAgentPlatformType.Unix)),
        ("openbsd", new(HttpUserAgentPlatformRegexId.OpenBsd, "OpenBSD", HttpUserAgentPlatformType.Unix)),
        ("symbian", new(HttpUserAgentPlatformRegexId.Symbian, "Symbian OS", HttpUserAgentPlatformType.Symbian)),
        ("sunos", new(HttpUserAgentPlatformRegexId.SunOs, "Sun Solaris", HttpUserAgentPlatformType.Unix)),
        ("beos", new(HttpUserAgentPlatformRegexId.BeOs, "BeOS", HttpUserAgentPlatformType.Generic)),
        ("apachebench", new(HttpUserAgentPlatformRegexId.ApacheBench, "ApacheBench", HttpUserAgentPlatformType.Generic)),
        ("aix", new(HttpUserAgentPlatformRegexId.Aix, "AIX", HttpUserAgentPlatformType.Unix)),
        ("irix", new(HttpUserAgentPlatformRegexId.Irix, "Irix", HttpUserAgentPlatformType.Unix)),
        ("osf", new(HttpUserAgentPlatformRegexId.Osf, "DEC OSF", HttpUserAgentPlatformType.Unix)),
        ("hp-ux", new(HttpUserAgentPlatformRegexId.HpUx, "HP-UX", HttpUserAgentPlatformType.Unix)),
        ("netbsd", new(HttpUserAgentPlatformRegexId.NetBsd, "NetBSD", HttpUserAgentPlatformType.Unix)),
        ("bsdi", new(HttpUserAgentPlatformRegexId.Bsdi, "BSDi", HttpUserAgentPlatformType.Unix)),
        ("unix", new(HttpUserAgentPlatformRegexId.Unix, "Unknown Unix OS", HttpUserAgentPlatformType.Unix)),
        ("ppc", new(HttpUserAgentPlatformRegexId.Ppc, "Macintosh", HttpUserAgentPlatformType.MacOS)),
        ("macintosh", new(HttpUserAgentPlatformRegexId.Macintosh, "Macintosh", HttpUserAgentPlatformType.MacOS)),
    ];

    /// <summary>
    /// Browser token rules for detection and version extraction.
    /// Sorted by specificity first, then frequency - more specific tokens must come before generic ones
    /// (e.g., Edge/Opera before Chrome, since Edge/Opera UAs contain "Chrome").
    /// </summary>
    internal static (string Name, string DetectToken, string? VersionToken)[] Browsers { get; } =
    [
        // Most specific browsers first (contain Chrome/Mozilla in their UA)
        ("Opera", "OPR", null),
        ("Opera", "Opera", "Version/"),
        ("Edge", "Edg", null),
        ("Edge", "Edge", null),
        ("Edge", "EdgA", null),
        ("Edge", "EdgiOS", null),
        ("Brave", "Brave Chrome", null),
        ("Vivaldi", "Vivaldi", null),
        ("Flock", "Flock", null),
        // Chromium based browsers with their own token (their UAs contain "Chrome/" as well)
        ("Amazon Silk", "Silk", null),
        ("Samsung Internet", "SamsungBrowser", null),
        ("Yandex Browser", "YaBrowser", null),
        ("UC Browser", "UCBrowser", null),
        ("UC Browser", "UCMobile", null),
        ("DuckDuckGo", "DuckDuckGo", null),
        ("Whale", "Whale", null),
        ("QQ Browser", "QQBrowser", null),
        ("Huawei Browser", "HuaweiBrowser", null),
        ("Miui Browser", "XiaoMi/MiuiBrowser", null),
        ("Miui Browser", "MiuiBrowser", null),
        ("Instagram", "Instagram", "Instagram"),
        ("Facebook", "FBAV", null),
        ("Maxthon", "Maxthon", null),
        // Common browsers
        ("Chrome", "Chrome", null),
        ("Chrome", "CriOS", null),
        ("Netscape", "Netscape", null),
        ("Firefox", "Firefox", null),
        ("Firefox", "FxiOS", null),
        // Internet Explorer (legacy but still in use - MSIE before Trident to avoid false matches)
        ("Internet Explorer", "MSIE", "MSIE"), // "MSIE 6.0"
        ("Internet Explorer", "Trident", "rv:"),
        ("Internet Explorer", "Internet Explorer", null),
        // Less common browsers
        ("Konqueror", "Konqueror", null),
        ("OmniWeb", "OmniWeb", null),
        ("Shiira", "Shiira", null),
        ("Chimera", "Chimera", null),
        ("Camino", "Camino", null),
        ("Firebird", "Firebird", null),
        ("Phoenix", "Phoenix", null),
        ("iCab", "icab", null),
        ("Lynx", "Lynx", null),
        ("ELinks", "ELinks", null),
        ("Links", "Links", null),
        ("HotJava", "hotjava", null),
        ("Amaya", "amaya", null),
        ("IBrowse", "IBrowse", null),
        ("Apple iPod", "ipod touch", null),
        ("Ubuntu Web Browser", "Ubuntu", null),
        ("Chrome", "HeadlessChrome", null),
        ("Safari", "Version/", "Version/"),
    ];

    private readonly record struct RobotRule(string Key, string Name,
        string? Operator = null, HttpUserAgentRobotCategory Category = HttpUserAgentRobotCategory.Unknown);

    // Operators named by more than one rule.
    private static class Operators
    {
        public const string Ahrefs = "Ahrefs";
        public const string Amazon = "Amazon";
        public const string Anthropic = "Anthropic";
        public const string DuckDuckGo = "DuckDuckGo";
        public const string Google = "Google";
        public const string Meta = "Meta";
        public const string Microsoft = "Microsoft";
        public const string Moz = "Moz";
        public const string OpenAI = "OpenAI";
        public const string Perplexity = "Perplexity";
        public const string Semrush = "Semrush";
        public const string Sistrix = "SISTRIX";
        public const string Yahoo = "Yahoo";
        public const string Yandex = "Yandex";
    }

    // Priority order. Keep the claimed operator and purpose with the key that establishes them.
    // Operator: confirmed by the operator's documentation or named by the user agent (product, domain or contact).
    // Category: only where the operator documents a single purpose; otherwise Unknown. Sources: readme.md.
    // At most 255 rules: the one-based rule ID is a byte.
    private static readonly RobotRule[] s_robotRules =
    [
        new("googlebot", "Googlebot", Operators.Google, Category.SearchIndexing),
        new("meta-externalagent", "meta-externalagent", Operators.Meta), // AI training and indexing
        new("openai.com/searchbot", "OAI-SearchBot", Operators.OpenAI, Category.AiSearch),
        new("CCBot", "CCBot", "Common Crawl"), // open crawl data for research and analysis
        new("archive.org/details/archive.org_bot", "archive.org", "Internet Archive", Category.Archiving),
        new("opensiteexplorer.org/dotbot", "DotBot", Operators.Moz),
        new("awario.com/bots.html", "AwarioBot", "Awario"),
        new("Turnitin", "Turnitin", "Turnitin"),
        new("openai.com/gptbot", "GPTBot", Operators.OpenAI, Category.AiTraining),
        new("perplexity.ai/perplexitybot", "PerplexityBot", Operators.Perplexity, Category.AiSearch),
        new("developer.amazon.com/support/amazonbot", "Amazonbot", Operators.Amazon), // products and AI training
        new("trendictionbot", "trendictionbot", "Trendiction"), // search engine and data for clients
        new("Bytespider", "Bytespider", "ByteDance"),
        new("MojeekBot", "MojeekBot", "Mojeek", Category.SearchIndexing),
        new("SeekportBot", "SeekportBot", Operators.Sistrix, Category.SearchIndexing),
        new("googleweblight", "Google Web Light", Operators.Google, Category.UserInitiatedRetrieval),
        new("PetalBot", "PetalBot", "Huawei"),
        new("DuplexWeb-Google", "DuplexWeb-Google", Operators.Google),
        new("Storebot-Google", "Storebot-Google", Operators.Google),
        new("msnbot", "MSNBot", Operators.Microsoft),
        new("baiduspider", "Baiduspider", "Baidu"),
        new("Google Favicon", "Google Favicon", Operators.Google),
        new("Jobboerse", "Jobboerse"),
        new("bingbot", "BingBot", Operators.Microsoft, Category.SearchIndexing),
        new("BingPreview", "Bing Preview", Operators.Microsoft),
        new("slurp", "Slurp", Operators.Yahoo, Category.SearchIndexing),
        new("yahoo", "Yahoo", Operators.Yahoo),
        new("ask jeeves", "Ask Jeeves"),
        new("fastcrawler", "FastCrawler"),
        new("infoseek", "InfoSeek Robot 1.0"),
        new("lycos", "Lycos"),
        new("YandexBot", "YandexBot", Operators.Yandex, Category.SearchIndexing),
        new("YandexImages", "YandexImages", Operators.Yandex, Category.SearchIndexing),
        new("mediapartners-google", "Mediapartners Google", Operators.Google),
        new("apis-google", "APIs Google", Operators.Google),
        new("CRAZYWEBCRAWLER", "Crazy Webcrawler"),
        new("AdsBot-Google-Mobile", "AdsBot Google Mobile", Operators.Google),
        new("adsbot-google", "AdsBot Google", Operators.Google),
        new("feedfetcher-google", "FeedFetcher-Google", Operators.Google, Category.UserInitiatedRetrieval),
        new("google-read-aloud", "Google-Read-Aloud", Operators.Google, Category.UserInitiatedRetrieval),
        new("curious george", "Curious George"),
        new("ia_archiver", "Alexa Crawler"),
        new("MJ12bot", "Majestic", "Majestic", Category.Seo),
        new("Uptimebot", "Uptimebot", "Uptime.com", Category.Monitoring),
        new("CheckMarkNetwork", "CheckMark", "CheckMark Network"),
        new("facebookexternalhit", "Facebook", Operators.Meta, Category.SocialPreview),
        new("adscanner", "AdScanner"),
        new("AhrefsBot", "Ahrefs", Operators.Ahrefs), // marketing data and a search engine
        new("BLEXBot", "BLEXBot", "WebMeUp"),
        new("DotBot", "OpenSite", Operators.Moz),
        new("Mail.RU_Bot", "Mail.ru", "VK"),
        new("MegaIndex", "MegaIndex", "MegaIndex"),
        new("SemrushBot", "SEMRush", Operators.Semrush, Category.Seo),
        new("SEOkicks", "SEOkicks", "SEOkicks", Category.Seo),
        new("seoscanners.net", "SEO Scanners"),
        new("Sistrix", "Sistrix", Operators.Sistrix),
        new("WhatsApp", "WhatsApp", Operators.Meta),
        new("CensysInspect", "CensysInspect", "Censys"),
        new("InternetMeasurement", "InternetMeasurement", "driftnet.io"),
        new("Barkrowler", "Barkrowler", "Babbar", Category.Seo),
        new("BrightEdge", "BrightEdge", "BrightEdge"),
        new("ImagesiftBot", "ImagesiftBot", "ImageSift"),
        new("Cotoyogi", "Cotoyogi", "ROIS-DS"),
        new("Applebot", "Applebot", "Apple"), // search features and AI training
        new("360Spider", "360Spider", "Qihoo 360", Category.SearchIndexing),
        new("GeedoProductSearch", "GeedoProductSearch", "Geedo"),
        // Search engine crawlers
        new("Google-InspectionTool", "Google-InspectionTool", Operators.Google),
        new("GoogleOther", "GoogleOther", Operators.Google),
        new("Google-CloudVertexBot", "Google-CloudVertexBot", Operators.Google),
        new("Bravebot/", "Bravebot", "Brave", Category.SearchIndexing),
        new("DuckDuckBot", "DuckDuckBot", Operators.DuckDuckGo, Category.SearchIndexing),
        new("SeznamBot", "SeznamBot", "Seznam.cz", Category.SearchIndexing),
        // "Sogou" alone would match the Sogou browser
        new("Sogou web spider", "Sogou", "Sogou", Category.SearchIndexing),
        new("Yeti/", "Naver Yeti", "Naver"),
        new("Qwantbot", "Qwantbot", "Qwant"),
        // SEO crawlers
        new("AhrefsSiteAudit", "Ahrefs Site Audit", Operators.Ahrefs, Category.Seo),
        new("SiteAuditBot", "SiteAuditBot", Operators.Semrush, Category.Seo),
        new("rogerbot", "rogerbot", Operators.Moz),
        new("Screaming Frog SEO Spider", "Screaming Frog SEO Spider", "Screaming Frog", Category.Seo),
        new("DataForSeoBot", "DataForSeoBot", "DataForSEO", Category.Seo),
        new("serpstatbot", "serpstatbot", "Serpstat", Category.Seo),
        // AI crawlers and AI user agents (Claude-SearchBot and Claude-User contain "claudebot@anthropic.com")
        new("ChatGPT-User", "ChatGPT-User", Operators.OpenAI, Category.UserInitiatedRetrieval),
        new("GPTBot/", "GPTBot", Operators.OpenAI, Category.AiTraining),
        new("OAI-SearchBot/", "OAI-SearchBot", Operators.OpenAI, Category.AiSearch),
        new("PerplexityBot/", "PerplexityBot", Operators.Perplexity, Category.AiSearch),
        new("KimiBot/", "KimiBot", "Moonshot AI"),
        new("DeepSeekBot/", "DeepSeekBot", "DeepSeek"),
        new("ChatGLM-Spider/", "ChatGLM-Spider", "Zhipu AI"),
        new("OAI-AdsBot/", "OAI-AdsBot", Operators.OpenAI), // reviews pages submitted as ads
        new("Claude-SearchBot", "Claude-SearchBot", Operators.Anthropic, Category.AiSearch),
        new("Claude-User", "Claude-User", Operators.Anthropic, Category.UserInitiatedRetrieval),
        new("ClaudeBot", "ClaudeBot", Operators.Anthropic, Category.AiTraining),
        new("Perplexity-User", "Perplexity-User", Operators.Perplexity, Category.UserInitiatedRetrieval),
        new("Amazonbot", "Amazonbot", Operators.Amazon), // products and AI training
        new("meta-externalfetcher", "meta-externalfetcher", Operators.Meta, Category.UserInitiatedRetrieval),
        new("cohere-ai", "cohere-ai", "Cohere"),
        new("Diffbot", "Diffbot", "Diffbot"),
        new("MistralAI-User", "MistralAI-User", "Mistral AI", Category.UserInitiatedRetrieval),
        new("DuckAssistBot", "DuckAssistBot", Operators.DuckDuckGo, Category.AiSearch),
        new("AI2Bot", "AI2Bot", "Ai2", Category.AiTraining),
        new("ShowyouBot", "ShowyouBot"), // before YouBot, whose key it contains
        new("YouBot/", "YouBot", "You.com", Category.SearchIndexing),
    ];

    // The public key/name pairs, used by SetRobots and its default-prefix comparison.
    internal static (string Key, string Value)[] DefaultRobots { get; } =
        Array.ConvertAll(s_robotRules, static rule => (rule.Key, rule.Name));

    // One-based IDs fit in the result structs' padding. Zero includes custom rules and non-robots.
    internal static HttpUserAgentRobotCategory GetRobotCategory(byte id)
        => id == 0 ? HttpUserAgentRobotCategory.Unknown : s_robotRules[id - 1].Category;

    internal static string? GetRobotOperator(byte id) => id == 0 ? null : s_robotRules[id - 1].Operator;

    /// <summary>
    /// Short substrings ("anchors") of the default robot keys. Every key contains at least one anchor,
    /// so a user agent without any anchor cannot match a default key. The few anchors need far fewer searches
    /// than all keys, which makes the common case (a browser) cheap.
    /// </summary>
    internal static string[] CuratedRobotAnchors { get; } =
    [
        "bot", "spider", "crawl", "google", "-user", "external", "slurp", "yahoo",
        "jeeves", "infoseek", "lycos", "yandex", "curious", "archiver", "turnitin", "jobboerse",
        "bingpreview", "checkmark", "adscanner", "megaindex", "seo", "sistrix", "whatsapp", "censys",
        "measurement", "barkrowler", "brightedge", "cotoyogi", "geedo", "ahrefs", "cohere", "yeti/",
    ];

    // Share both the indexed keys and the fallback matchers across all extensions of the defaults.
    internal static string[] DefaultRobotKeys { get; } = Array.ConvertAll(DefaultRobots, static r => r.Key);
    internal static PriorityTokenMatcher<RobotDetector> DefaultRobotMatcher { get; } = new(DefaultRobotKeys, 1);
    internal static PriorityTokenMatcher<RobotAnchorDetector> DefaultRobotAnchorMatcher { get; } =
        new(CreateRobotAnchors(DefaultRobotKeys, CuratedRobotAnchors));

    internal static HttpUserAgentRobotSet DefaultRobotSet { get; } = new(DefaultRobots);

    private static HttpUserAgentRobotSet s_robotSet = DefaultRobotSet;

    internal static HttpUserAgentRobotSet RobotSet => Volatile.Read(ref s_robotSet);

    internal static void SetRobotSet(HttpUserAgentRobotSet robotSet) => Volatile.Write(ref s_robotSet, robotSet);

    /// <summary>
    /// Returns <paramref name="curatedAnchors"/> plus every key that contains none of them,
    /// so the anchors always cover all <paramref name="keys"/>.
    /// </summary>
    internal static string[] CreateRobotAnchors(string[] keys, string[] curatedAnchors)
    {
        List<string> anchors = [.. curatedAnchors];
        foreach (string key in keys)
        {
            if (!anchors.Exists(anchor => key.Contains(anchor, StringComparison.OrdinalIgnoreCase)))
            {
                anchors.Add(key);
            }
        }

        return [.. anchors];
    }

    /// <summary>
    /// Mobile device rules in priority order: the most specific match wins.
    /// </summary>
    /// <remarks>
    /// Keep specific tokens ahead of their substrings, such as "nintendo dsi" before "nintendo ds".
    /// Frozen dictionary enumeration does not preserve this priority.
    /// </remarks>
    internal static (string Key, string Value)[] Mobiles { get; } =
    [
        // Legacy
        ("mobileexplorer", "Mobile Explorer"),
        ("palmsource", "Palm"),
        ("palmscape", "Palmscape"),
        // Phones and manufacturers
        ("motorola", "Motorola"),
        ("nokia", "Nokia"),
        ("palm", "Palm"),
        ("ipad", "Apple iPad"),
        ("ipod", "Apple iPod"),
        ("iphone", "Apple iPhone"),
        ("sony", "Sony Ericsson"),
        ("ericsson", "Sony Ericsson"),
        ("blackberry", "BlackBerry"),
        ("cocoon", "O2 Cocoon"),
        ("blazer", "Treo"),
        ("lg", "LG"),
        ("amoi", "Amoi"),
        ("xda", "XDA"),
        ("mda", "MDA"),
        ("vario", "Vario"),
        ("htc", "HTC"),
        ("samsung", "Samsung"),
        ("sharp", "Sharp"),
        ("sie-", "Siemens"),
        ("alcatel", "Alcatel"),
        ("benq", "BenQ"),
        ("ipaq", "HP iPaq"),
        ("mot-", "Motorola"),
        ("playstation portable", "PlayStation Portable"),
        ("playstation 3", "PlayStation 3"),
        ("playstation vita", "PlayStation Vita"),
        ("hiptop", "Danger Hiptop"),
        ("nec-", "NEC"),
        ("panasonic", "Panasonic"),
        ("philips", "Philips"),
        ("sagem", "Sagem"),
        ("sanyo", "Sanyo"),
        ("spv", "SPV"),
        ("zte", "ZTE"),
        ("sendo", "Sendo"),
        ("nintendo dsi", "Nintendo DSi"),
        ("nintendo ds", "Nintendo DS"),
        ("nintendo 3ds", "Nintendo 3DS"),
        ("wii", "Nintendo Wii"),
        ("open web", "Open Web"),
        ("openweb", "OpenWeb"),
        // Operating systems
        ("android", "Android"),
        ("SymbianOS", "SymbianOS"),
        ("symbian", "Symbian"),
        ("elaine", "Palm"),
        ("series60", "Symbian S60"),
        ("windows ce", "Windows CE"),
        // Browsers
        ("obigo", "Obigo"),
        ("netfront", "Netfront Browser"),
        ("openwave", "Openwave Browser"),
        ("mobilexplorer", "Mobile Explorer"),
        ("operamini", "Opera Mini"),
        ("opera mini", "Opera Mini"),
        ("opera mobi", "Opera Mobile"),
        ("fennec", "Firefox Mobile"),
        // Other
        ("digital paths", "Digital Paths"),
        ("avantgo", "AvantGo"),
        ("xiino", "Xiino"),
        ("novarra", "Novarra Transcoder"),
        ("vodafone", "Vodafone"),
        ("docomo", "NTT DoCoMo"),
        ("o2", "O2"),
        // Fallback
        ("mobile", "Generic Mobile"),
        ("wireless", "Generic Mobile"),
        ("j2me", "Generic Mobile"),
        ("midp", "Generic Mobile"),
        ("cldc", "Generic Mobile"),
        ("up.link", "Generic Mobile"),
        ("up.browser", "Generic Mobile"),
        ("smartphone", "Generic Mobile"),
        ("cellphone", "Generic Mobile"),
    ];

    internal static string[] MobileKeys { get; } = Array.ConvertAll(Mobiles, static rule => rule.Key);

    internal static PriorityTokenMatcher<MobileDetector> MobileMatcher { get; } = new(MobileKeys);

    internal enum DeviceTokenMatch : byte
    {
        /// <summary>A complete product name: at the start of a token and followed by a delimiter, '/' or the end.</summary>
        Product,

        /// <summary>At the start of a token, e.g. "Mobi" in "Mobile Safari" and "Opera Mobi".</summary>
        TokenStart,

        /// <summary>Anywhere, e.g. "SmartTV" in "Linux/SmartTV".</summary>
        Substring,
    }

    /// <summary>A device marker and the category it reports.</summary>
    /// <param name="Key">The marker, matched ignoring case.</param>
    /// <param name="Category">The category the marker reports.</param>
    /// <param name="Match">Where the marker must occur.</param>
    /// <param name="ExcludedSuffix">Text that must not directly follow the marker.</param>
    /// <param name="RequiredToken">
    /// A token that must also start somewhere in the header. Without it the header is ambiguous: the category is
    /// <see cref="HttpUserAgentDeviceCategory.Unknown"/>, and lower rules are not checked.
    /// </param>
    internal readonly record struct DeviceRule(string Key, HttpUserAgentDeviceCategory Category,
        DeviceTokenMatch Match = DeviceTokenMatch.Product, string? ExcludedSuffix = null, string? RequiredToken = null);

    /// <summary>
    /// Device rules in precedence order: the first rule that matches decides.
    /// </summary>
    /// <remarks>
    /// Consoles and TVs also send desktop or Linux tokens (Xbox sends "Windows NT", Samsung TVs "LINUX"), and iPads send
    /// "Mobile/". So explicit device markers come first, then mobile markers, then desktop operating systems.
    /// Sources and limitations: readme.md.
    /// </remarks>
    internal static DeviceRule[] DeviceRules { get; } =
    [
        new("Xbox", HttpUserAgentDeviceCategory.GameConsole),
        new("PlayStation", HttpUserAgentDeviceCategory.GameConsole),
        new("Nintendo", HttpUserAgentDeviceCategory.GameConsole),
        // Samsung: "SMART-TV", older models also "Linux/SmartTV". LG webOS TV: "Web0S; Linux/SmartTV" (with a zero).
        new("SMART-TV", HttpUserAgentDeviceCategory.SmartTV, DeviceTokenMatch.Substring),
        new("SmartTV", HttpUserAgentDeviceCategory.SmartTV, DeviceTokenMatch.Substring),
        new("Web0S", HttpUserAgentDeviceCategory.SmartTV),
        new("HbbTV", HttpUserAgentDeviceCategory.SmartTV),
        new("iPad", HttpUserAgentDeviceCategory.Tablet),
        // Firefox reports "Tablet" in the comment. "Tablet PC" is a Windows feature, not a form factor.
        new("Tablet", HttpUserAgentDeviceCategory.Tablet, ExcludedSuffix: " PC"),
        new("iPhone", HttpUserAgentDeviceCategory.Smartphone),
        new("iPod", HttpUserAgentDeviceCategory.Smartphone),
        new("Windows Phone", HttpUserAgentDeviceCategory.Smartphone),
        new("IEMobile", HttpUserAgentDeviceCategory.Smartphone),
        // "Mobile Safari" (WebKit, Blink), "Mobile" in the Firefox comment, "Mobile/" (Edge on Windows 10 Mobile), "Opera Mobi".
        new("Mobi", HttpUserAgentDeviceCategory.Smartphone, DeviceTokenMatch.TokenStart),
        // Chromium reports the form factor as "Mobile" on phones and omits it on tablets.
        new("Android", HttpUserAgentDeviceCategory.Tablet, RequiredToken: "Chrome/"),
        new("Windows NT", HttpUserAgentDeviceCategory.Desktop),
        new("WinNT", HttpUserAgentDeviceCategory.Desktop, DeviceTokenMatch.TokenStart),
        new("Windows 98", HttpUserAgentDeviceCategory.Desktop),
        new("Win98", HttpUserAgentDeviceCategory.Desktop),
        new("Windows 95", HttpUserAgentDeviceCategory.Desktop),
        new("Win95", HttpUserAgentDeviceCategory.Desktop),
        new("Macintosh", HttpUserAgentDeviceCategory.Desktop),
        new("X11", HttpUserAgentDeviceCategory.Desktop),
        new("CrOS", HttpUserAgentDeviceCategory.Desktop),
    ];

    internal static PriorityTokenMatcher<DeviceDetector> DeviceMatcher { get; } = new(Array.ConvertAll(DeviceRules, static rule => rule.Key));

    /// <summary>
    /// Creates the public, case-insensitive lookup of <see cref="Mobiles"/>.
    /// </summary>
    internal static FrozenDictionary<string, string> CreateMobileDictionary()
        => Mobiles.ToFrozenDictionary(static rule => rule.Key, static rule => rule.Value, StringComparer.OrdinalIgnoreCase);
}
