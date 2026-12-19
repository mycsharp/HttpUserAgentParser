// Copyright © https://myCSharp.de - all rights reserved

using MyCSharp.HttpUserAgentParser.Providers;
using MyCSharp.HttpUserAgentParser.TestHelpers;
using Xunit;
using Category = MyCSharp.HttpUserAgentParser.HttpUserAgentDeviceCategory;

namespace MyCSharp.HttpUserAgentParser.UnitTests;

public class HttpUserAgentDeviceCategoryTests
{
    private const string IPhone = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_7 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/27.2 Mobile/15E148 Safari/604.1";
    private const string IPad = "Mozilla/5.0 (iPad; CPU OS 18_7 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/27.2 Mobile/15E148 Safari/604.1";
    private const string AndroidPhone = "Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Mobile Safari/537.36";
    private const string AndroidTablet = "Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Safari/537.36";
    private const string Windows = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Safari/537.36";
    private const string Macintosh = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/27.2 Safari/605.1.15";
    private const string LinuxDesktop = "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Safari/537.36";
    private const string Xbox = "Mozilla/5.0 (Windows NT 10.0; Win64; x64; Xbox; Xbox One) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/70.0.3538.102 Safari/537.36 Edge/18.19041";
    private const string Tizen = "Mozilla/5.0 (SMART-TV; LINUX; Tizen 7.0) AppleWebKit/537.36 (KHTML, like Gecko) 94.0.4606.31/7.0 TV Safari/537.36";
    private const string WebOS = "Mozilla/5.0 (Web0S; Linux/SmartTV) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/94.0.4606.128 Safari/537.36 WebAppManager";
    private const string Googlebot = "Mozilla/5.0 (Linux; Android 6.0.1; Nexus 5X Build/MMB29P) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.7390.122 Mobile Safari/537.36 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";

    [Theory]
    [InlineData(IPhone)]
    [InlineData(AndroidPhone)]
    [InlineData("Mozilla/5.0 (Android 17; Mobile; rv:160.0) Gecko/160.0 Firefox/160.0")]
    [InlineData("Mozilla/5.0 (iPod touch; CPU iPhone OS 15_8_3 like Mac OS X) AppleWebKit/604.5.6 (KHTML, like Gecko) FxiOS/160.0 Mobile/15E148 Safari/605.1.15")]
    [InlineData("Opera/9.80 (Android 2.3.3; Linux; Opera Mobi/ADR-1111101157; U; es-ES) Presto/2.9.201 Version/11.50")]
    [InlineData("Mozilla/5.0 (compatible; MSIE 9.0; Windows Phone OS 7.5; Trident/5.0; IEMobile/9.0)")]
    [InlineData("Mozilla/5.0 (Mobile; KAIOS/2.5; rv:48.0) Gecko/48.0 Firefox/48.0")]
    [InlineData("MobileSafari/604.1 CFNetwork/1410.0.3 Darwin/22.6.0")]
    public void Smartphones(string header) => AssertCategory(header, Category.Smartphone);

    [Theory]
    [InlineData(IPad)]
    [InlineData(AndroidTablet)]
    [InlineData("Mozilla/5.0 (Android 14; Tablet; rv:160.0) Gecko/160.0 Firefox/160.0")]
    [InlineData("Mozilla/5.0 (Linux; Android 11; KFTUWI) AppleWebKit/537.36 (KHTML, like Gecko) Silk/156.2.22 like Chrome/156.0.8078.96 Safari/537.36")]
    [InlineData("Mozilla/5.0 (Linux; Android 14; SM-X710 Build/UP1A.231005.007; wv) AppleWebKit/537.36 (KHTML, like Gecko) Version/4.0 Chrome/130.0.6723.58 Safari/537.36")]
    public void Tablets(string header) => AssertCategory(header, Category.Tablet);

    [Theory]
    [InlineData(Windows)]
    [InlineData(Macintosh)]
    [InlineData(LinuxDesktop)]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64; rv:160.0) Gecko/20100101 Firefox/160.0")]
    [InlineData("Mozilla/5.0 (X11; CrOS x86_64 16181.61.0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Safari/537.36")]
    [InlineData("Mozilla/4.0 (compatible; MSIE 6.0; Windows NT 5.1; SV1)")]
    [InlineData("Mozilla/4.0 (compatible; MSIE 5.5; Windows 98; Win 9x 4.90)")]
    [InlineData("Mozilla/4.0 (compatible; MSIE 5.0; Windows 95)")]
    [InlineData("Mozilla/3.0 (Win95; I)")]
    [InlineData("Opera/6.05 (Win98; U) [en]")]
    [InlineData("Opera/7.0 (WinNT4.0; U) [en]")]
    public void Desktops(string header) => AssertCategory(header, Category.Desktop);

    [Theory]
    [InlineData(Xbox)]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64; Xbox; Xbox Series X) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/48.0.2564.82 Safari/537.36 Edge/20.02")]
    [InlineData("Mozilla/5.0 (PlayStation; PlayStation 5/2.26) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/13.0 Safari/605.1.15")]
    [InlineData("Mozilla/5.0 (PlayStation 4 3.11) AppleWebKit/537.73 (KHTML, like Gecko)")]
    [InlineData("Mozilla/5.0 (PlayStation Vita 3.74) AppleWebKit/536.26 (KHTML, like Gecko) Silk/3.2")]
    [InlineData("Mozilla/5.0 (Nintendo Switch; WifiWebAuthApplet) AppleWebKit/606.4 (KHTML, like Gecko) NF/6.0.1.15.4 NintendoBrowser/5.1.0.20393")]
    [InlineData("Mozilla/5.0 (Nintendo 3DS; U; ; en) Version/1.7412.EU")]
    public void Game_Consoles(string header) => AssertCategory(header, Category.GameConsole);

    [Theory]
    [InlineData(Tizen)]
    [InlineData(WebOS)]
    [InlineData("Mozilla/5.0 (SmartHub; SMART-TV; U; Linux/SmartTV+2013; Maple2012) AppleWebKit/535.20+ (KHTML, like Gecko) SmartTV Safari/535.20+")]
    [InlineData("Opera/9.80 (Linux mips; U; HbbTV/1.1.1 (; Philips; ; ; ; ) CE-HTML/1.0 NETTV/3.2.1; en) Presto/2.6.33 Version/10.70")]
    [InlineData("HbbTV/1.7.1 (+PVR+DL; Sonic; 40VX700WDR; 1.32.455; 2.002; com.example.2016VX700; )")]
    public void Smart_TVs(string header) => AssertCategory(header, Category.SmartTV);

    [Theory]
    // Consoles and TVs send desktop or Linux tokens.
    [InlineData(Xbox, Category.GameConsole)]
    [InlineData(Tizen, Category.SmartTV)]
    [InlineData(WebOS, Category.SmartTV)]
    // iPads send "Mobile/".
    [InlineData(IPad, Category.Tablet)]
    // Windows Phone sends Android and iPhone tokens.
    [InlineData("Mozilla/5.0 (Mobile; Windows Phone 8.1; Android 4.0; ARM; Trident/7.0; Touch; rv:11.0; IEMobile/11.0; NOKIA; Lumia 635) like iPhone OS 7_0_3 Mac OS X AppleWebKit/537 (KHTML, like Gecko) Mobile Safari/537", Category.Smartphone)]
    [InlineData("Mozilla/5.0 (Windows Phone 10.0; Android 6.0.1; Microsoft; Lumia 950) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/52.0.2743.116 Edge/15.15063", Category.Smartphone)]
    // A mobile marker wins over the Android tablet rule.
    [InlineData(AndroidPhone, Category.Smartphone)]
    // "Tablet PC" is a Windows feature, not a form factor.
    [InlineData("Mozilla/4.0 (compatible; MSIE 8.0; Windows NT 6.1; WOW64; Trident/4.0; SLCC2; Media Center PC 6.0; Tablet PC 2.0)", Category.Desktop)]
    // Windows touch devices without a mobile marker.
    [InlineData("Mozilla/5.0 (Windows NT 6.3; Win64; x64; Trident/7.0; Touch; rv:11.0) like Gecko", Category.Desktop)]
    public void Explicit_Markers_Take_Precedence(string header, Category expected) => AssertCategory(header, expected);

    [Theory]
    // Android without a Chromium token: phone or tablet cannot be told apart.
    [InlineData("Dalvik/2.1.0 (Linux; U; Android 14; 100146663 Build/UP1A.231005.007)", Category.Unknown)]
    [InlineData("Opera/9.80 (Android; Opera Mini/36.2.2254/119.132; U; id) Presto/2.12.423 Version/12.16", Category.Unknown)]
    [InlineData("okhttp/4.12.0 (Linux; Android 14)", Category.Unknown)]
    // Linux without X11 is also sent by TVs and embedded devices.
    [InlineData("Mozilla/5.0 (Linux x86_64; rv:153.0) Gecko/20100101 Firefox/153.0", Category.Unknown)]
    // Desktop-class browsing on iPadOS and "desktop site" on Android send desktop headers.
    [InlineData(Macintosh, Category.Desktop)]
    [InlineData(LinuxDesktop, Category.Desktop)]
    // Robots report Unknown, even when they emulate a device.
    [InlineData(Googlebot, Category.Unknown)]
    [InlineData("Mozilla/5.0 (compatible; bingbot/2.0; +http://www.bing.com/bingbot.htm)", Category.Unknown)]
    // Headers without device evidence.
    [InlineData("", Category.Unknown)]
    [InlineData("Mozilla/5.0", Category.Unknown)]
    [InlineData("curl/8.23.0", Category.Unknown)]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Safari/537.36", Category.Unknown)]
    public void Ambiguous_Headers_Fall_Back_Conservatively(string header, Category expected) => AssertCategory(header, expected);

    [Theory]
    [InlineData("MyXbox/1.0", Category.Unknown)]
    [InlineData("XboxApp/1.0", Category.Unknown)]
    [InlineData("SuperMacintosh/1.0", Category.Unknown)]
    [InlineData("iPadOS/18.7", Category.Unknown)]
    [InlineData("T-Mobile/1.0", Category.Unknown)]
    [InlineData("TabletPC/1.0", Category.Unknown)]
    [InlineData("Tablet PC 2.0", Category.Unknown)]
    [InlineData("X11Forward/1.0", Category.Unknown)]
    [InlineData("AndroidX/1.0 Chrome/158.0", Category.Unknown)]
    [InlineData("(Linux; Android 14) HeadlessChrome/158.0", Category.Unknown)]
    [InlineData("App/1.0 (Linux; Android 14) Chrome/158.0", Category.Tablet)]
    [InlineData("App/1.0 Xbox/1.0", Category.GameConsole)]
    [InlineData("App/1.0 (iPad)", Category.Tablet)]
    [InlineData("App/1.0,Tablet", Category.Tablet)]
    [InlineData("Opera Mobi/1.0", Category.Smartphone)]
    [InlineData("App/1.0 Linux/SmartTV", Category.SmartTV)]
    public void Markers_Require_Token_Boundaries(string header, Category expected) => AssertCategory(header, expected);

    [Theory]
    [InlineData("MOZILLA/5.0 (XBOX; XBOX ONE)", Category.GameConsole)]
    [InlineData("mozilla/5.0 (smart-tv; linux)", Category.SmartTV)]
    [InlineData("mozilla/5.0 (ipad; cpu os 18_7 like mac os x)", Category.Tablet)]
    [InlineData("mozilla/5.0 (linux; android 10; k) chrome/158.0 mobile safari/537.36", Category.Smartphone)]
    [InlineData("mozilla/5.0 (linux; android 10; k) chrome/158.0 safari/537.36", Category.Tablet)]
    [InlineData("mozilla/5.0 (windows nt 10.0; win64; x64)", Category.Desktop)]
    public void Markers_Ignore_Case(string header, Category expected) => AssertCategory(header, expected);

    [Theory]
    [InlineData(IPhone, Category.Smartphone)]
    [InlineData(AndroidTablet, Category.Tablet)]
    [InlineData(Xbox, Category.GameConsole)]
    [InlineData("Mozilla/4.0 (compatible; MSIE 8.0; Windows NT 6.1; Tablet PC 2.0)", Category.Desktop)]
    [InlineData(Googlebot, Category.Unknown)]
    public void IIS_Headers_Are_Decoded_Even_Beyond_The_Stack_Buffer(string header, Category expected)
    {
        string encoded = "  " + new string('x', 600) + "+" + header.Replace(' ', '+') + "  ";
        Assert.Equal(expected, HttpUserAgentParser.Parse(encoded).GetDeviceCategory());
        Assert.Equal(expected, HttpUserAgentParser.ParseSpan(encoded).GetDeviceCategory());
    }

    [Fact]
    public void Device_Category_Leaves_The_Existing_Fields_Unchanged()
    {
        // Android tablets and consoles keep their mobile device type; the category is an additional view.
        HttpUserAgentInformation tablet = HttpUserAgentParser.Parse(AndroidTablet);
        Assert.Equal(Category.Tablet, tablet.GetDeviceCategory());
        Assert.Equal("Android", tablet.MobileDeviceType);
        Assert.True(tablet.IsMobile());

        HttpUserAgentInformation iPad = HttpUserAgentParser.Parse(IPad);
        Assert.Equal(Category.Tablet, iPad.GetDeviceCategory());
        Assert.Equal("Apple iPad", iPad.MobileDeviceType);
        Assert.Equal(HttpUserAgentPlatformType.IOS, iPad.Platform?.PlatformType);
    }

    public static TheoryData<string> BrowserLabels => [.. UserAgentCatalog.Browsers.Select(static ua => ua.Label)];

    [Theory]
    [MemberData(nameof(BrowserLabels))]
    public void Catalog_Browser(string label)
    {
        BrowserUserAgent browser = UserAgentCatalog.Browsers.Single(ua => string.Equals(ua.Label, label, StringComparison.Ordinal));

        // The catalog holds phones, iPads and desktops (Samsung DeX reports a desktop header).
        Category expected = browser.PlatformType switch
        {
            HttpUserAgentPlatformType.IOS when label.Contains("iPad", StringComparison.Ordinal) => Category.Tablet,
            HttpUserAgentPlatformType.IOS or HttpUserAgentPlatformType.Android => Category.Smartphone,
            _ => Category.Desktop,
        };

        AssertCategory(browser.UserAgent, expected);
    }

    [Fact]
    public void Catalog_Robots_And_Unknown_Clients_Report_Unknown()
    {
        foreach (string header in UserAgentCatalog.Robots.Select(static ua => ua.UserAgent).Concat(UserAgentCatalog.Unknown))
        {
            Assert.Equal(Category.Unknown, HttpUserAgentParser.Parse(header).GetDeviceCategory());
        }
    }

    private static readonly string[] s_observedDesktops =
    [
        "Chrome 152 Windows", "Chrome 131 macOS", "Safari 17 macOS", "Chrome 39 WOW64", "Opera 9 Windows XP", "Firefox 34 Windows 7",
        "Edge 157 Windows", "WebKit only Windows", "Edge 158 Windows", "Vivaldi WOW64", "Opera WOW64", "Safari 27 macOS", "Yandex macOS",
        "Firefox 160 Linux i686", "QQDownload MSIE",
    ];

    private static readonly string[] s_observedSmartphones =
    [
        "Safari 13 iPhone", "Safari 26 iPhone", "Reduced Chrome Android", "Edge Galaxy Core Max", "Chrome Galaxy J7", "Chrome iPod",
        "Edge iPhone", "Firefox iPod touch", "Safari iPod touch", "Yandex iPhone", "Edge Pixel 3 XL", "Firefox LG", "Opera Android",
        "Yandex Android ARM64",
        // Tablets that send a mobile marker.
        "Chrome Android tablet 3G", "Firefox ESR tablet",
    ];

    private static readonly string[] s_observedTablets =
    [
        "Firefox Android tablet", "Reduced Chrome tablet", "Silk Fire tablet", "Chrome Galaxy Tab", "Safari 7 iPad", "Safari 9 iPad",
        "Safari comma version", "Chrome 76 iPad", "Chrome iPad", "Firefox iPad", "Yandex iPad", "Versionless iPad",
        // The misspelled "Moblie" is no mobile marker, so the Chromium rule for Android without "Mobile" applies.
        "Misspelled WebView",
    ];

    public static TheoryData<string, Category> ObservedCategories
    {
        get
        {
            TheoryData<string, Category> data = [];
            foreach (ObservedUserAgent sample in UserAgentsMeSnapshot.Cases)
            {
                Category category = s_observedDesktops.Contains(sample.Label, StringComparer.Ordinal) ? Category.Desktop
                    : s_observedSmartphones.Contains(sample.Label, StringComparer.Ordinal) ? Category.Smartphone
                    : s_observedTablets.Contains(sample.Label, StringComparer.Ordinal) ? Category.Tablet
                    : Category.Unknown;
                data.Add(sample.Label, category);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(ObservedCategories))]
    public void Observed_User_Agent(string label, Category expected)
    {
        ObservedUserAgent sample = UserAgentsMeSnapshot.Cases.Single(s => string.Equals(s.Label, label, StringComparison.Ordinal));
        AssertCategory(sample.UserAgent, expected);
    }

    [Fact]
    public void Observed_Expectations_Name_Existing_Samples()
    {
        HashSet<string> labels = new(UserAgentsMeSnapshot.Cases.Select(static sample => sample.Label), StringComparer.Ordinal);
        Assert.All(s_observedDesktops.Concat(s_observedSmartphones).Concat(s_observedTablets), label => Assert.Contains(label, labels));
    }

    public static TheoryData<string> AllHeaders =>
    [
        .. UserAgentCatalog.All
            .Concat(UserAgentsMeSnapshot.Cases.Select(static sample => sample.UserAgent))
            .Concat([IPhone, IPad, AndroidPhone, AndroidTablet, Windows, Macintosh, LinuxDesktop, Xbox, Tizen, WebOS, Googlebot, ""])
            .Distinct(StringComparer.Ordinal),
    ];

    [Theory]
    [MemberData(nameof(AllHeaders))]
    public void Parse_Paths_And_Cache_Agree(string header)
    {
        Category expected = HttpUserAgentParser.ParseSpan(header).GetDeviceCategory();
        HttpUserAgentParserCachedProvider cached = new();

        Assert.Equal(expected, HttpUserAgentParser.Parse(header).GetDeviceCategory());
        Assert.Equal(expected, HttpUserAgentParser.ParseSpan(header).ToHttpUserAgentInformation().GetDeviceCategory());
        Assert.Equal(expected, new HttpUserAgentParserDefaultProvider().Parse(header).GetDeviceCategory());
        Assert.Equal(expected, cached.Parse(header).GetDeviceCategory());
        Assert.Equal(expected, cached.Parse(header).GetDeviceCategory());
    }

    [Fact]
    public void Device_Rules_Have_Unique_Keys_And_A_Category()
    {
        HttpUserAgentRules.DeviceRule[] rules = HttpUserAgentRules.DeviceRules;
        Assert.Equal(rules.Length, rules.Select(static rule => rule.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.DoesNotContain(rules, static rule => rule.Category == Category.Unknown);
        Assert.Equal(rules.Length, HttpUserAgentRules.DeviceMatcher.Count);
    }

    private static void AssertCategory(string header, Category expected)
    {
        Assert.Equal(expected, HttpUserAgentParser.Parse(header).GetDeviceCategory());
        Assert.Equal(expected, HttpUserAgentParser.ParseSpan(header).GetDeviceCategory());

        // IIS encodes spaces as '+'.
        string encoded = header.Replace(' ', '+');
        Assert.Equal(expected, HttpUserAgentParser.Parse(encoded).GetDeviceCategory());
        Assert.Equal(expected, HttpUserAgentParser.ParseSpan(encoded).GetDeviceCategory());
    }
}
