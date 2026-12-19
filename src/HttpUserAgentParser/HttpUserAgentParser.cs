// Copyright © https://myCSharp.de - all rights reserved

using System.Buffers;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using MyCSharp.HttpUserAgentParser.Telemetry;

namespace MyCSharp.HttpUserAgentParser;

#pragma warning disable MA0049 // Type name should not match containing namespace

/// <summary>
/// Parser logic for user agents
/// </summary>
public static class HttpUserAgentParser
{
    private static readonly SearchValues<char> s_versionCharacters = SearchValues.Create("0123456789.");
    private static readonly SearchValues<char> s_prereleaseCharacters = SearchValues.Create("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-.");
    private const string ElectronProduct = "Electron/";
    private const string WebViewMarker = "wv";

    /// <summary>
    /// Characters that end a product token ("product/version") or a comment entry of a user agent.
    /// A token starts at the beginning of the user agent or after one of them; <c>+</c> stands for a space in URL-encoded logs.
    /// </summary>
    private const string ProductTokenDelimiters = " \t;(),";
    private static readonly SearchValues<char> s_productTokenDelimiters = SearchValues.Create(ProductTokenDelimiters);
    private static readonly SearchValues<char> s_digitOrDelimiter = SearchValues.Create("0123456789" + ProductTokenDelimiters);

    /// <summary>
    /// Parses given <param name="userAgent">user agent</param>
    /// </summary>
    /// <remarks>
    /// When telemetry is enabled, the parser records requests and measures duration for active listeners.
    /// Uses the process-wide robot rules of <see cref="HttpUserAgentStatics.Robots"/>.
    /// </remarks>
    public static HttpUserAgentInformation Parse(string userAgent)
        => Parse(userAgent, HttpUserAgentRules.RobotSet);

    internal static HttpUserAgentInformation Parse(string userAgent, HttpUserAgentRobotSet robots)
    {
        ArgumentNullException.ThrowIfNull(userAgent);

        if (!HttpUserAgentParserTelemetry.IsEnabled)
        {
            return ParseCore(userAgent, robots);
        }

        long? start = BeginParse();
        HttpUserAgentInformation result = ParseCore(userAgent, robots);
        EndParse(start);
        return result;
    }

    private static HttpUserAgentInformation ParseCore(string userAgent, HttpUserAgentRobotSet robots)
    {
        userAgent = userAgent.Trim();
        return Match(userAgent, robots).ToHttpUserAgentInformation(userAgent);
    }

    /// <summary>Parses a header without materializing the trimmed header or browser version.</summary>
    /// <remarks>
    /// The result borrows <paramref name="userAgent"/>. Keep its storage unchanged until the result is
    /// no longer needed, or use <see cref="HttpUserAgentSpanInformation.ToHttpUserAgentInformation"/> to retain a copy.
    /// Headers longer than 512 trimmed characters containing '+' may rent a temporary decoding buffer.
    /// Uses the process-wide robot rules of <see cref="HttpUserAgentStatics.Robots"/>.
    /// </remarks>
    public static HttpUserAgentSpanInformation ParseSpan(ReadOnlySpan<char> userAgent)
        => ParseSpan(userAgent, HttpUserAgentRules.RobotSet);

    internal static HttpUserAgentSpanInformation ParseSpan(ReadOnlySpan<char> userAgent, HttpUserAgentRobotSet robots)
    {
        if (!HttpUserAgentParserTelemetry.IsEnabled)
        {
            return ParseCore(userAgent, robots);
        }

        long? start = BeginParse();
        HttpUserAgentSpanInformation result = ParseCore(userAgent, robots);
        EndParse(start);
        return result;
    }

    private static HttpUserAgentSpanInformation ParseCore(ReadOnlySpan<char> userAgent, HttpUserAgentRobotSet robots)
    {
        userAgent = userAgent.Trim();
        return new(userAgent, Match(userAgent, robots));
    }

    /// <summary>Parses UTF-8 bytes and borrows the trimmed header and version from the input.</summary>
    /// <remarks>
    /// Empty or whitespace-only input produces an unknown client. Keep the bytes unchanged while using the result.
    /// A single 1 KiB stack buffer holds the decoded header and, for IIS plus signs, its decoded copy.
    /// When space runs out, the parser rents temporary storage, which can allocate on a pool miss.
    /// </remarks>
    /// <exception cref="ArgumentException">The input is malformed or incomplete UTF-8.</exception>
    public static HttpUserAgentUtf8Information ParseUtf8(ReadOnlySpan<byte> userAgent)
        => ParseUtf8(userAgent, HttpUserAgentRules.RobotSet);

    internal static HttpUserAgentUtf8Information ParseUtf8(ReadOnlySpan<byte> userAgent, HttpUserAgentRobotSet robots)
    {
        if (!HttpUserAgentParserTelemetry.IsEnabled)
        {
            return ParseUtf8Core(userAgent, robots);
        }

        long? start = BeginParse();
        try
        {
            return ParseUtf8Core(userAgent, robots);
        }
        finally
        {
            EndParse(start);
        }
    }

    private static HttpUserAgentUtf8Information ParseUtf8Core(ReadOnlySpan<byte> userAgent, HttpUserAgentRobotSet robots)
    {
        userAgent = userAgent[Ascii.Trim(userAgent)];
        // The only stack buffer on this path: the UTF-16 header first, the IIS-decoded copy behind it.
        Span<char> scratch = stackalloc char[Utf8Header.StackSize];
        if (userAgent.Length <= scratch.Length && Ascii.ToUtf16(userAgent, scratch, out int written) == OperationStatus.Done)
        {
            UserAgentMatch ascii = Match(scratch[..written], robots, scratch[written..]);
            return new(userAgent, ascii, ascii.Version);
        }

        using Utf8Header decoded = new(userAgent, scratch);
        ReadOnlySpan<byte> bytes = userAgent[decoded.Trim(userAgent.Length, out ReadOnlySpan<char> text)];
        UserAgentMatch match = Match(text, robots, decoded.Spare);
        return new(bytes, match, Utf8Header.VersionRange(text, bytes.Length, match.Version));
    }

    private static long? BeginParse()
    {
        long? start = HttpUserAgentParserTelemetry.ShouldMeasureParseDuration ? Stopwatch.GetTimestamp() : null;
        HttpUserAgentParserTelemetry.ParseRequest();
        return start;
    }

    private static void EndParse(long? start)
    {
        if (start is long timestamp)
        {
            HttpUserAgentParserTelemetry.ParseDuration(Stopwatch.GetElapsedTime(timestamp));
        }
    }

    private static UserAgentMatch Match(ReadOnlySpan<char> userAgent, HttpUserAgentRobotSet robots)
    {
        if (robots.MatchFirst(userAgent) is { } first)
        {
            return new UserAgentMatch(HttpUserAgentType.Robot, first, robotId: robots.GetRobotId(0));
        }

        // Plain headers need neither the decoder's stack frame nor an indirect call.
        return userAgent.Contains('+')
            ? DetectDecoded(userAgent, robots, AnalyzeUserAgent)
            : AnalyzeUserAgent(userAgent, userAgent, robots);
    }

    /// <summary>Like <see cref="Match(ReadOnlySpan{char}, HttpUserAgentRobotSet)"/>, but decodes into <paramref name="spare"/> instead of the stack.</summary>
    private static UserAgentMatch Match(ReadOnlySpan<char> userAgent, HttpUserAgentRobotSet robots, Span<char> spare)
    {
        if (robots.MatchFirst(userAgent) is { } first)
        {
            return new UserAgentMatch(HttpUserAgentType.Robot, first, robotId: robots.GetRobotId(0));
        }

        return userAgent.Contains('+')
            ? DetectDecoded(userAgent, spare, robots, AnalyzeUserAgent)
            : AnalyzeUserAgent(userAgent, userAgent, robots);
    }

    private static UserAgentMatch AnalyzeUserAgent(ReadOnlySpan<char> original, ReadOnlySpan<char> ua, HttpUserAgentRobotSet robots)
    {
        UserAgentRuleIndex.RuleMasks candidates = UserAgentRuleIndex.BuiltIn.Find(ua);
        int robot = robots.FindAfterFirst(original, ua, candidates.Robots);
        if (robot >= 0)
        {
            return new UserAgentMatch(HttpUserAgentType.Robot, robots.GetName(robot), robotId: robots.GetRobotId(robot));
        }

        int? platform = FindPlatformIndex(ua, candidates.Platforms);
        string? mobileDeviceType = FindMobileDevice(ua, candidates.Devices);

        if (FindBrowserRange(ua, candidates.Browsers) is { } browser)
        {
            return new UserAgentMatch(HttpUserAgentType.Browser, browser.Name, platform, mobileDeviceType, browser.Version);
        }

        return new UserAgentMatch(HttpUserAgentType.Unknown, null, platform, mobileDeviceType);
    }

    internal static HttpUserAgentHost GetHost(ReadOnlySpan<char> userAgent, HttpUserAgentType type, out ReadOnlySpan<char> version)
    {
        version = default;
        if (type == HttpUserAgentType.Robot)
        {
            return HttpUserAgentHost.Unknown;
        }

        (HttpUserAgentHost host, Range range) = userAgent.Contains('+')
            ? FindEncodedHost(userAgent)
            : FindHost(userAgent);
        version = userAgent[range];
        return host;
    }

    /// <summary>Host detection for any type. Decodes into <paramref name="spare"/>, or a rented array if it is too small.</summary>
    internal static (HttpUserAgentHost Host, Range Version) GetHostRange(ReadOnlySpan<char> userAgent, Span<char> spare)
    {
        if (!userAgent.Contains('+'))
        {
            return FindHost(userAgent);
        }

        return MayContainHost(userAgent)
            ? DetectDecoded(userAgent, spare, 0, static (_, decoded, _) => FindHost(decoded))
            : default;
    }

    /// <summary>Device detection for any type. Decodes into <paramref name="spare"/>, or a rented array if it is too small.</summary>
    internal static HttpUserAgentDeviceCategory GetDeviceCategory(ReadOnlySpan<char> userAgent, Span<char> spare)
        => userAgent.Contains('+')
            ? DetectDecoded(userAgent, spare, 0, static (_, decoded, _) => FindDeviceCategory(decoded))
            : FindDeviceCategory(userAgent);

    internal static HttpUserAgentDeviceCategory GetDeviceCategory(ReadOnlySpan<char> userAgent, HttpUserAgentType type)
    {
        // A crawler can claim the device it emulates, e.g. the smartphone Googlebot.
        if (type == HttpUserAgentType.Robot)
        {
            return HttpUserAgentDeviceCategory.Unknown;
        }

        return userAgent.Contains('+')
            ? DetectDecoded(userAgent, 0, static (_, decoded, _) => FindDeviceCategory(decoded))
            : FindDeviceCategory(userAgent);
    }

    private static HttpUserAgentDeviceCategory FindDeviceCategory(ReadOnlySpan<char> ua)
    {
        HttpUserAgentRules.DeviceRule[] rules = HttpUserAgentRules.DeviceRules;
        PriorityTokenMatcher<HttpUserAgentRules.DeviceDetector> matcher = HttpUserAgentRules.DeviceMatcher;
        for (int i = matcher.Find(ua, 0); i >= 0; i = matcher.Find(ua, i + 1))
        {
            HttpUserAgentRules.DeviceRule rule = rules[i];
            if (MatchesDeviceRule(ua, rule))
            {
                return rule.RequiredToken is null || IndexOfTokenStart(ua, rule.RequiredToken, 0) >= 0
                    ? rule.Category
                    : HttpUserAgentDeviceCategory.Unknown;
            }
        }

        return HttpUserAgentDeviceCategory.Unknown;
    }

    private static bool MatchesDeviceRule(ReadOnlySpan<char> ua, HttpUserAgentRules.DeviceRule rule)
    {
        // The matcher has already found the key somewhere in the header.
        if (rule.Match == HttpUserAgentRules.DeviceTokenMatch.Substring)
        {
            return true;
        }

        string key = rule.Key;
        for (int index = IndexOfTokenStart(ua, key, 0); index >= 0; index = IndexOfTokenStart(ua, key, index + key.Length))
        {
            int end = index + key.Length;
            if (rule.Match == HttpUserAgentRules.DeviceTokenMatch.TokenStart
                || (IsProductNameEnd(ua, end)
                    && (rule.ExcludedSuffix is null || !ua[end..].StartsWith(rule.ExcludedSuffix, StringComparison.OrdinalIgnoreCase))))
            {
                return true;
            }
        }

        return false;
    }

    private static (HttpUserAgentHost Host, Range Version) FindEncodedHost(ReadOnlySpan<char> ua)
        => MayContainHost(ua) ? DetectDecoded(ua, 0, static (_, decoded, _) => FindHost(decoded)) : default;

    // Neither marker contains spaces. Skip decoding (and renting a buffer for long logs)
    // when neither can occur in the decoded header.
    private static bool MayContainHost(ReadOnlySpan<char> ua)
        => ua.Contains(WebViewMarker, StringComparison.OrdinalIgnoreCase)
            || ua.Contains(ElectronProduct, StringComparison.OrdinalIgnoreCase);

    private static (HttpUserAgentHost Host, Range Version) FindHost(ReadOnlySpan<char> ua)
    {
        bool webView = HasAndroidWebViewMarker(ua);
        int index = IndexOfTokenStart(ua, ElectronProduct, 0);
        if (index < 0)
        {
            return (webView ? HttpUserAgentHost.AndroidWebView : HttpUserAgentHost.Unknown, default);
        }

        int start = index + ElectronProduct.Length;
        int length = ua[start..].IndexOfAny(s_productTokenDelimiters);
        int end = length < 0 ? ua.Length : start + length;
        if (webView || !IsElectronVersion(ua[start..end]) || IndexOfTokenStart(ua, ElectronProduct, end) >= 0)
        {
            return default;
        }

        return (HttpUserAgentHost.Electron, start..end);
    }

    /// <summary>Accepts <c>33.0.0</c> and prereleases such as <c>33.0.0-beta.5</c>, but not <c>1.2fake</c> or <c>1..2</c>.</summary>
    private static bool IsElectronVersion(ReadOnlySpan<char> version)
    {
        int dash = version.IndexOf('-');
        return dash < 0
            ? IsDotSeparated(version, s_versionCharacters)
            : IsDotSeparated(version[..dash], s_versionCharacters) && IsDotSeparated(version[(dash + 1)..], s_prereleaseCharacters);
    }

    /// <summary>Non-empty identifiers of <paramref name="allowed"/> characters, separated by single dots.</summary>
    private static bool IsDotSeparated(ReadOnlySpan<char> value, SearchValues<char> allowed)
        => !value.IsEmpty && value[0] != '.' && value[^1] != '.'
            && !value.ContainsAnyExcept(allowed) && !value.Contains("..", StringComparison.Ordinal);

    /// <summary>
    /// Finds a standalone <c>wv</c> field (<c>; wv)</c> or <c>; wv;</c>) in a comment that also contains an Android token.
    /// </summary>
    /// <remarks>
    /// Linear in the header length: once a field is checked, the search resumes behind its comment, or at the next
    /// comment if the field is outside of one. So every comment and every gap between comments is scanned a constant
    /// number of times, independent of the number of markers.
    /// </remarks>
    private static bool HasAndroidWebViewMarker(ReadOnlySpan<char> ua)
    {
        int marker = IndexOfTokenStart(ua, WebViewMarker, 0);
        while (marker >= 0)
        {
            int next = marker + WebViewMarker.Length;
            if (IsWebViewField(ua, marker))
            {
                int open = ua[..marker].LastIndexOfAny('(', ')');
                if (open < 0 || ua[open] == ')')
                {
                    // Outside a comment: no later marker before the next comment can be inside one.
                    int nextComment = ua[next..].IndexOf('(');
                    if (nextComment < 0)
                    {
                        return false;
                    }

                    next += nextComment + 1;
                }
                else
                {
                    // Without a closing parenthesis no later comment is complete either.
                    int close = ua[next..].IndexOf(')');
                    if (close < 0)
                    {
                        return false;
                    }

                    close += next;
                    if (ContainsAndroidToken(ua[(open + 1)..close]))
                    {
                        return true;
                    }

                    next = close + 1;
                }
            }

            marker = IndexOfTokenStart(ua, WebViewMarker, next);
        }

        return false;
    }

    private static bool IsWebViewField(ReadOnlySpan<char> ua, int marker)
    {
        ReadOnlySpan<char> before = ua[..marker].TrimEnd();
        ReadOnlySpan<char> after = ua[(marker + WebViewMarker.Length)..].TrimStart();
        return !before.IsEmpty && before[^1] == ';' && !after.IsEmpty && after[0] is ')' or ';';
    }

    /// <summary>Whether the comment contains <c>Android</c> as a complete product name, e.g. not only <c>AndroidX</c>.</summary>
    private static bool ContainsAndroidToken(ReadOnlySpan<char> comment)
    {
        const string Android = "Android";
        for (int index = IndexOfTokenStart(comment, Android, 0); index >= 0; index = IndexOfTokenStart(comment, Android, index + Android.Length))
        {
            if (IsProductNameEnd(comment, index + Android.Length))
            {
                return true;
            }
        }

        return false;
    }

    private delegate T Detector<TState, T>(ReadOnlySpan<char> original, ReadOnlySpan<char> decoded, TState state);
    private delegate T ProductDetector<T>(ReadOnlySpan<char> products);

    private static T DetectProduct<T>(ReadOnlySpan<char> userAgent, ProductDetector<T> detector)
        => Detect(userAgent, detector, static (_, ua, detect) => detect(ua));

    // IIS logs use '+' for spaces, including spaces inside product names. Keep the original
    // string in the result and share the decoded span across all detectors.
    private static T Detect<TState, T>(ReadOnlySpan<char> ua, TState state, Detector<TState, T> detect)
        => ua.Contains('+') ? DetectDecoded(ua, state, detect) : detect(ua, ua, state);

    private static T DetectDecoded<TState, T>(ReadOnlySpan<char> ua, TState state, Detector<TState, T> detect)
    {
        // 512 chars are 1 KiB of stack. The parser runs at whatever stack depth the caller has already
        // reached (recursion, threads with small stacks), so the buffer must stay small. Real user agents
        // are far shorter; longer headers rent from the ArrayPool.
        // For robustness the stack buffer has a constant size and is sliced to the input: its stack usage
        // cannot grow with the input, even if the length check is changed later.
        const int MaxStackLength = 512;
        if (ua.Length <= MaxStackLength)
        {
            Span<char> decoded = stackalloc char[MaxStackLength];
            decoded = decoded[..ua.Length];
            ua.Replace(decoded, '+', ' ');
            return detect(ua, decoded, state);
        }

        return DetectRented(ua, state, detect);
    }

    // For callers that already hold a stack buffer: decodes into its unused part and adds no stack buffer of its own.
    private static T DetectDecoded<TState, T>(ReadOnlySpan<char> ua, Span<char> spare, TState state, Detector<TState, T> detect)
    {
        if (ua.Length > spare.Length)
        {
            return DetectRented(ua, state, detect);
        }

        Span<char> decoded = spare[..ua.Length];
        ua.Replace(decoded, '+', ' ');
        return detect(ua, decoded, state);
    }

    private static T DetectRented<TState, T>(ReadOnlySpan<char> ua, TState state, Detector<TState, T> detect)
    {
        char[] rented = ArrayPool<char>.Shared.Rent(ua.Length);
        try
        {
            Span<char> rentedSpan = rented.AsSpan(0, ua.Length);
            ua.Replace(rentedSpan, '+', ' ');
            return detect(ua, rentedSpan, state);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(rented);
        }
    }

    /// <summary>
    /// pre-cleanup of <param name="userAgent">user agent</param>
    /// </summary>
    public static string Cleanup(string userAgent)
    {
        ArgumentNullException.ThrowIfNull(userAgent);
        return userAgent.Trim();
    }

    /// <summary>
    /// returns the platform or null
    /// </summary>
    public static HttpUserAgentPlatformInformation? GetPlatform(string userAgent)
    {
        ArgumentNullException.ThrowIfNull(userAgent);
        return GetPlatform(userAgent.AsSpan());
    }

    /// <summary>
    /// returns the platform or null
    /// </summary>
    public static HttpUserAgentPlatformInformation? GetPlatform(ReadOnlySpan<char> userAgent)
        => DetectProduct(userAgent, static ua => FindPlatformIndex(ua, UserAgentRuleIndex.BuiltIn.Find(ua).Platforms))
            is int index ? HttpUserAgentRules.Platforms[index].Platform : null;

    private static int? FindPlatformIndex(ReadOnlySpan<char> ua, UInt128 mask)
    {
        (string Token, HttpUserAgentPlatformInformation Platform)[] rules = HttpUserAgentRules.Platforms;
        UserAgentRuleIndex.Candidates candidates = new(mask, rules.Length);
        for (int i = candidates.Next(); i >= 0; i = candidates.Next())
        {
            (string token, HttpUserAgentPlatformInformation platform) = rules[i];
            Debug.Assert(token.Length > 0);
            int index = ua.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            while (index >= 0)
            {
                int end = index + token.Length;
                bool matches = platform.RegexId switch
                {
                    // Short names can occur inside other words such as "Microsoft" or "Magnum".
                    HttpUserAgentPlatformRegexId.CrOS or HttpUserAgentPlatformRegexId.Gnu or HttpUserAgentPlatformRegexId.OsX
                        or HttpUserAgentPlatformRegexId.Ppc or HttpUserAgentPlatformRegexId.PpcMac
                        => IsTokenStart(ua, index) && IsProductNameEnd(ua, end),
                    // NT 6.1.7601 is Windows 7, while NT 6.10 is a different version.
                    _ when char.IsAsciiDigit(token[^1]) => end == ua.Length || !char.IsAsciiDigit(ua[end]),
                    _ => true,
                };
                if (matches)
                {
                    return i;
                }

                index = IndexOfTokenStart(ua, token, end);
            }
        }

        return null;
    }

    /// <summary>
    /// returns true if platform was found
    /// </summary>
    public static bool TryGetPlatform(string userAgent, [NotNullWhen(true)] out HttpUserAgentPlatformInformation? platform)
    {
        platform = GetPlatform(userAgent);
        return platform is not null;
    }

    /// <summary>
    /// returns true if platform was found
    /// </summary>
    public static bool TryGetPlatform(ReadOnlySpan<char> userAgent, [NotNullWhen(true)] out HttpUserAgentPlatformInformation? platform)
    {
        platform = GetPlatform(userAgent);
        return platform is not null;
    }

    /// <summary>
    /// returns the browser or null
    /// </summary>
    /// <remarks>
    /// Rules are evaluated in priority order (specific browsers before the browsers their user agents contain); the first rule
    /// with a version wins. Browser and version tokens only count at the start of a token, i.e. at the beginning of the user agent
    /// or after a space, tab, <c>+</c>, <c>;</c>, <c>(</c>, <c>)</c> or <c>,</c>.
    /// </remarks>
    public static (string Name, string? Version)? GetBrowser(string userAgent)
    {
        ArgumentNullException.ThrowIfNull(userAgent);
        return GetBrowser(userAgent.AsSpan());
    }

    /// <summary>
    /// returns the browser or null
    /// </summary>
    /// <remarks>
    /// Rules are evaluated in priority order (specific browsers before the browsers their user agents contain); the first rule
    /// with a version wins. Browser and version tokens only count at the start of a token, i.e. at the beginning of the user agent
    /// or after a space, tab, <c>+</c>, <c>;</c>, <c>(</c>, <c>)</c> or <c>,</c>.
    /// </remarks>
    public static (string Name, string? Version)? GetBrowser(ReadOnlySpan<char> userAgent)
        => DetectProduct(userAgent, static ua => FindBrowser(ua, UserAgentRuleIndex.BuiltIn.Find(ua).Browsers));

    private static (string Name, string? Version)? FindBrowser(ReadOnlySpan<char> ua, UInt128 mask)
        => FindBrowserRange(ua, mask) is { } match ? (match.Name, ua[match.Version].ToString()) : null;

    private static (string Name, Range Version)? FindBrowserRange(ReadOnlySpan<char> ua, UInt128 mask)
    {
        (string Name, string DetectToken, string? VersionToken)[] rules = HttpUserAgentRules.Browsers;
        UserAgentRuleIndex.Candidates candidates = new(mask, rules.Length);
        for (int i = candidates.Next(); i >= 0; i = candidates.Next())
        {
            (string name, string detectToken, string? versionToken) = rules[i];
            int detectIndex = IndexOfTokenStart(ua, detectToken, 0);
            if (detectIndex < 0)
            {
                continue;
            }

            if (TryReadBrowserVersion(ua, detectToken, detectIndex, versionToken, out Range version))
            {
                return (name, version);
            }
        }

        return null;
    }

    private static bool TryReadBrowserVersion(ReadOnlySpan<char> ua, string detectToken, int detectIndex, string? versionToken, out Range version)
    {
        if (versionToken is null)
        {
            // "Token/1.2". Without '/' the token is likely a misspelling or another product (e.g. Edgg, Oprea, ChromeHelper).
            return TryReadVersion(ua, detectToken, detectIndex, allowSpace: false, out version);
        }

        // Products such as MSIE and Instagram can separate the name and version with a space.
        if (string.Equals(detectToken, versionToken, StringComparison.Ordinal))
        {
            // Version/ alone is generic. Safari/ confirms the browser but carries a build number.
            if (string.Equals(detectToken, "Version/", StringComparison.Ordinal) && IndexOfTokenStart(ua, "Safari/", 0) < 0)
            {
                version = default;
                return false;
            }

            return TryReadVersion(ua, detectToken, detectIndex, allowSpace: true, out version);
        }

        // A separate version belongs to a complete product name. Skip prefixes such as TridentSpider.
        while (detectIndex >= 0)
        {
            int end = detectIndex + detectToken.Length;
            if (IsProductNameEnd(ua, end))
            {
                int versionIndex = IndexOfTokenStart(ua, versionToken, end);
                if (versionIndex >= 0 && TryReadVersion(ua, versionToken, versionIndex, allowSpace: true, out version))
                {
                    return true;
                }

                return TryReadVersion(ua, detectToken, detectIndex, allowSpace: true, out version);
            }

            detectIndex = IndexOfTokenStart(ua, detectToken, end);
        }

        version = default;
        return false;
    }

    /// <summary>
    /// Reads the version after the occurrence of <paramref name="token"/> at <paramref name="index"/> or,
    /// if that one has none, after a later occurrence that starts a token.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The version follows the token as <c>Token/1.2</c> (the first digits of the product token, which ends at the next
    /// delimiter), directly after a token that ends with its separator (<c>Version/1.2</c>, <c>rv:11.0</c>) or, if
    /// <paramref name="allowSpace"/> is set, as <c>Token 1.2</c> (<c>MSIE 6.0</c>, <c>Opera 9.50</c>, also with <c>+</c>).
    /// </para>
    /// <para>
    /// The search continues behind the characters examined before, where no token can start; so every character is
    /// examined a constant number of times, independent of the number of occurrences.
    /// </para>
    /// </remarks>
    private static bool TryReadVersion(ReadOnlySpan<char> ua, string token, int index, bool allowSpace, out Range version)
    {
        Debug.Assert(token.Length > 0);
        bool separatorIncluded = token[^1] is '/' or ':';
        do
        {
            int end = index + token.Length;
            int start;
            if (separatorIncluded || (end < ua.Length && ua[end] == '/'))
            {
                start = separatorIncluded ? end : end + 1;
                // Skip a vendor prefix only within this product. A missing version must
                // never consume digits from a later product (e.g. SamsungBrowser/ Chrome/131).
                if (start < ua.Length && !char.IsAsciiDigit(ua[start]))
                {
                    int offset = ua[start..].IndexOfAny(s_digitOrDelimiter);
                    if (offset < 0)
                    {
                        break;
                    }

                    start += offset;
                }
            }
            else if (allowSpace && end < ua.Length && IsSpace(ua[end]))
            {
                start = end + 1;
                while (start < ua.Length && IsSpace(ua[start]))
                {
                    start++;
                }
            }
            else
            {
                index = IndexOfTokenStart(ua, token, index + 1);
                continue;
            }

            if (start < ua.Length && char.IsAsciiDigit(ua[start]))
            {
                int length = ua[start..].IndexOfAnyExcept(s_versionCharacters);
                version = new Range(start, length < 0 ? ua.Length : start + length);
                return true;
            }

            index = IndexOfTokenStart(ua, token, start);
        }
        while (index >= 0);

        version = default;
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsTokenStart(ReadOnlySpan<char> ua, int index)
        => index == 0 || s_productTokenDelimiters.Contains(ua[index - 1]);

    private static bool IsProductNameEnd(ReadOnlySpan<char> ua, int end)
        => end == ua.Length || ua[end] == '/' || s_productTokenDelimiters.Contains(ua[end]);

    private static bool IsSpace(char c) => c is ' ' or '\t';

    /// <summary>
    /// Returns the index of the first occurrence of <paramref name="token"/> at or after <paramref name="start"/>
    /// that starts a token (at the beginning or after a delimiter), or -1.
    /// </summary>
    internal static int IndexOfTokenStart(ReadOnlySpan<char> ua, string token, int start)
    {
        while (true)
        {
            int offset = ua[start..].IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (offset < 0)
            {
                return -1;
            }

            int index = start + offset;
            if (IsTokenStart(ua, index))
            {
                return index;
            }

            start = index + 1;
        }
    }

    /// <summary>
    /// returns true if browser was found
    /// </summary>
    public static bool TryGetBrowser(string userAgent, [NotNullWhen(true)] out (string Name, string? Version)? browser)
    {
        browser = GetBrowser(userAgent);
        return browser is not null;
    }

    /// <summary>
    /// returns true if browser was found
    /// </summary>
    public static bool TryGetBrowser(ReadOnlySpan<char> userAgent, [NotNullWhen(true)] out (string Name, string? Version)? browser)
    {
        browser = GetBrowser(userAgent);
        return browser is not null;
    }

    /// <summary>
    /// returns true if browser was found, slicing <paramref name="version"/> directly from <paramref name="userAgent"/> without allocating a version string
    /// </summary>
    public static bool TryGetBrowser(ReadOnlySpan<char> userAgent, [NotNullWhen(true)] out string? name, out ReadOnlySpan<char> version)
    {
        if (DetectProduct(userAgent, static ua => FindBrowserRange(ua, UserAgentRuleIndex.BuiltIn.Find(ua).Browsers)) is { } match)
        {
            name = match.Name;
            version = userAgent[match.Version];
            return true;
        }

        name = null;
        version = default;
        return false;
    }

    /// <summary>
    /// returns the robot or null
    /// </summary>
    /// <remarks>
    /// Uses the process-wide rules of <see cref="HttpUserAgentStatics.Robots"/>. For isolated rules, parse with a
    /// provider created from an <see cref="HttpUserAgentRobotSet"/>.
    /// </remarks>
    public static string? GetRobot(string userAgent)
    {
        ArgumentNullException.ThrowIfNull(userAgent);
        return GetRobot(userAgent.AsSpan());
    }

    /// <summary>
    /// returns the robot or null
    /// </summary>
    /// <remarks>
    /// Uses the process-wide rules of <see cref="HttpUserAgentStatics.Robots"/>. For isolated rules, parse with a
    /// provider created from an <see cref="HttpUserAgentRobotSet"/>.
    /// </remarks>
    public static string? GetRobot(ReadOnlySpan<char> userAgent)
    {
        HttpUserAgentRobotSet robots = HttpUserAgentRules.RobotSet;
        return robots.MatchFirst(userAgent)
            ?? Detect(userAgent, robots, static (original, decoded, rules) => rules.MatchAfterFirst(original, decoded));
    }

    /// <summary>
    /// returns true if robot was found
    /// </summary>
    /// <remarks>
    /// Uses the process-wide rules of <see cref="HttpUserAgentStatics.Robots"/>. For isolated rules, parse with a
    /// provider created from an <see cref="HttpUserAgentRobotSet"/>.
    /// </remarks>
    public static bool TryGetRobot(string userAgent, [NotNullWhen(true)] out string? robotName)
    {
        robotName = GetRobot(userAgent);
        return robotName is not null;
    }

    /// <summary>
    /// returns true if robot was found
    /// </summary>
    /// <remarks>
    /// Uses the process-wide rules of <see cref="HttpUserAgentStatics.Robots"/>. For isolated rules, parse with a
    /// provider created from an <see cref="HttpUserAgentRobotSet"/>.
    /// </remarks>
    public static bool TryGetRobot(ReadOnlySpan<char> userAgent, [NotNullWhen(true)] out string? robotName)
    {
        robotName = GetRobot(userAgent);
        return robotName is not null;
    }

    /// <summary>
    /// returns the device or null
    /// </summary>
    public static string? GetMobileDevice(string userAgent)
    {
        ArgumentNullException.ThrowIfNull(userAgent);
        return GetMobileDevice(userAgent.AsSpan());
    }

    /// <summary>
    /// returns the device or null
    /// </summary>
    public static string? GetMobileDevice(ReadOnlySpan<char> userAgent)
#if NET9_0_OR_GREATER
        // On .NET 9+, MobileMatcher uses vectorized SearchValues<string>, which is faster for a standalone
        // device lookup than indexing all four tables in UserAgentRuleIndex.
        => DetectProduct(userAgent, static ua => FindMobileDevice(ua, UInt128.MaxValue));
#else
        => DetectProduct(userAgent, static ua => FindMobileDevice(ua, UserAgentRuleIndex.BuiltIn.Find(ua).Devices));
#endif

    private static string? FindMobileDevice(ReadOnlySpan<char> ua, UInt128 mask)
    {
        int index = mask != UInt128.MaxValue
            ? UserAgentRuleIndex.FindKey(ua, HttpUserAgentRules.MobileKeys, mask)
            : HttpUserAgentRules.MobileMatcher.Find(ua, 0);
        // SHARP can prefix a model number, but "MyCSharp" is not a device. Keep looking
        // for a lower-priority device if no occurrence starts a product.
        if (index >= 0 && string.Equals(HttpUserAgentRules.MobileKeys[index], "sharp", StringComparison.Ordinal)
            && IndexOfTokenStart(ua, "sharp", 0) < 0)
        {
            index = HttpUserAgentRules.MobileMatcher.Find(ua, index + 1);
        }

        return index >= 0 ? HttpUserAgentRules.Mobiles[index].Value : null;
    }

    /// <summary>
    /// returns true if device was found
    /// </summary>
    public static bool TryGetMobileDevice(string userAgent, [NotNullWhen(true)] out string? device)
    {
        device = GetMobileDevice(userAgent);
        return device is not null;
    }

    /// <summary>
    /// returns true if device was found
    /// </summary>
    public static bool TryGetMobileDevice(ReadOnlySpan<char> userAgent, [NotNullWhen(true)] out string? device)
    {
        device = GetMobileDevice(userAgent);
        return device is not null;
    }
}
