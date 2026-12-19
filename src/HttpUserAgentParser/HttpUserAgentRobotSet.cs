// Copyright © https://myCSharp.de - all rights reserved

namespace MyCSharp.HttpUserAgentParser;

/// <summary>
/// An immutable list of robots with the matchers the parser needs for it.
/// </summary>
/// <remarks>
/// Build once and share across providers. The first matching key wins, ignoring case. Spaces also match
/// IIS-encoded plus signs. Literal plus signs match the original header. The rules are independent of
/// <see cref="HttpUserAgentStatics.SetRobots"/>.
/// </remarks>
public sealed class HttpUserAgentRobotSet
{
    private readonly (string Key, string Value)[] _entries;
    private readonly (string? Key, string? Value) _first;
    private readonly int _customStart;
    private readonly PriorityTokenMatcher<HttpUserAgentRules.RobotDetector>? _customMatcher;
    private readonly string[] _customKeys = [];
    private readonly int[] _literalPlusRules = [];
    private readonly int _defaultRuleCount;

    /// <summary>The built-in rules, independent of any process-wide replacements.</summary>
    public static HttpUserAgentRobotSet Default => HttpUserAgentRules.DefaultRobotSet;

    /// <summary>Snapshots the supplied rules in priority order. An empty sequence disables robot detection.</summary>
    /// <remarks>A complete built-in prefix retains its product boundaries and metadata. Other rules match substrings.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="robots"/> is null.</exception>
    /// <exception cref="ArgumentException">A key is null or empty, or a name is null.</exception>
    public static HttpUserAgentRobotSet Create(IEnumerable<(string Key, string Value)> robots)
    {
        ArgumentNullException.ThrowIfNull(robots);
        return new([.. robots]);
    }

    /// <summary>Snapshots additional rules after the built-in rules, which have higher priority.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="robots"/> is null.</exception>
    /// <exception cref="ArgumentException">A key is null or empty, or a name is null.</exception>
    public static HttpUserAgentRobotSet ExtendDefaults(IEnumerable<(string Key, string Value)> robots)
    {
        ArgumentNullException.ThrowIfNull(robots);
        (string Key, string Value)[] entries = [.. HttpUserAgentRules.DefaultRobots, .. robots];
        return entries.Length == HttpUserAgentRules.DefaultRobots.Length ? Default : new(entries);
    }

    internal HttpUserAgentRobotSet((string Key, string Value)[] robots)
    {
        foreach ((string key, string value) in robots)
        {
            if (string.IsNullOrEmpty(key) || value is null)
            {
                throw new ArgumentException("A robot needs a key that is not empty and a value.", nameof(robots));
            }
        }

        _entries = robots;
        // A separate read-only copy: ReadOnlyCollection would expose the mutable array through SyncRoot.
        Robots = [.. robots];
        _first = robots.FirstOrDefault();
        if (robots.AsSpan().StartsWith(HttpUserAgentRules.DefaultRobots))
        {
            _defaultRuleCount = HttpUserAgentRules.DefaultRobots.Length;
        }

        // A replacement's first key is tested on the original input. Only a space can introduce
        // another match after decoding. Extensions always start after the entire built-in prefix.
        _customStart = _defaultRuleCount;
        if (_customStart == 0 && robots.Length > 0 && !robots[0].Key.Contains(' '))
        {
            _customStart = 1;
        }

        if (_customStart == robots.Length)
        {
            return;
        }

        string[] keys = new string[robots.Length - _customStart];
        List<int>? literals = null;
        for (int i = 0; i < keys.Length; i++)
        {
            string key = robots[_customStart + i].Key;
            keys[i] = key;
            if (key.Contains('+'))
            {
                (literals ??= []).Add(i);
            }
        }

        _customKeys = keys;
        _literalPlusRules = literals?.ToArray() ?? [];
        _customMatcher = new(keys);
    }

    /// <summary>
    /// The first rule has priority over every decoded or literal match, including when its name is customized.
    /// </summary>
    internal string? MatchFirst(ReadOnlySpan<char> original)
    {
        if (_first.Key is not { } key)
        {
            return null;
        }

        bool matches = _defaultRuleCount == 0
            ? original.Contains(key, StringComparison.OrdinalIgnoreCase)
            : HttpUserAgentParser.IndexOfTokenStart(original, key, 0) >= 0;
        return matches ? _first.Value : null;
    }

    /// <summary>
    /// Matches both IIS-encoded names and literal plus signs in custom keys, in configured priority order.
    /// </summary>
    internal string? MatchAfterFirst(ReadOnlySpan<char> original, ReadOnlySpan<char> decoded)
    {
        int index = FindAfterFirst(original, decoded, UInt128.MaxValue);
        return index >= 0 ? _entries[index].Value : null;
    }

    /// <summary>
    /// Matches both IIS-encoded names and literal plus signs in custom keys, in configured priority order.
    /// </summary>
    internal int FindAfterFirst(ReadOnlySpan<char> original, ReadOnlySpan<char> decoded, UInt128 mask)
    {
        if (_defaultRuleCount != 0)
        {
            int builtIn = FindBuiltIn(decoded, mask);
            if (builtIn >= 0)
            {
                return builtIn;
            }
        }

        return _customMatcher is null ? -1 : FindCustom(original, decoded, _customMatcher);
    }

    private static int FindBuiltIn(ReadOnlySpan<char> decoded, UInt128 mask)
    {
        string[] keys = HttpUserAgentRules.DefaultRobotKeys;
        int index = mask != UInt128.MaxValue
            ? UserAgentRuleIndex.FindKey(decoded, keys, mask)
            : HttpUserAgentRules.DefaultRobotAnchorMatcher.ContainsAny(decoded)
                ? HttpUserAgentRules.DefaultRobotMatcher.Find(decoded, 1) : -1;
        // Domain and URL fragments can follow a scheme or subdomain. Product names
        // must start a token, but may have suffixes such as Googlebot-News.
        while (index >= 0 && !HttpUserAgentRules.IsRobotUrlFragment(index)
            && HttpUserAgentParser.IndexOfTokenStart(decoded, keys[index], 0) < 0)
        {
            index = HttpUserAgentRules.DefaultRobotMatcher.Find(decoded, index + 1);
        }

        return index;
    }

    private int FindCustom(ReadOnlySpan<char> original, ReadOnlySpan<char> decoded,
        PriorityTokenMatcher<HttpUserAgentRules.RobotDetector> matcher)
    {
        int index = matcher.Find(decoded, 0);
        string[] keys = _customKeys;
        foreach (int literal in _literalPlusRules)
        {
            if (index >= 0 && literal >= index)
            {
                break;
            }

            if (original.Contains(keys[literal], StringComparison.OrdinalIgnoreCase))
            {
                return _customStart + literal;
            }
        }

        return index < 0 ? -1 : _customStart + index;
    }

    internal string GetName(int index) => _entries[index].Value;

    // Only the complete built-in prefix has stable metadata across rule replacements.
    internal byte GetRobotId(int index) => (uint)index < (uint)_defaultRuleCount ? checked((byte)(index + 1)) : (byte)0;

    /// <summary>
    /// Opaque identity for cache entries. Expired entries can retain this object without retaining the rules.
    /// </summary>
    internal object CacheGeneration { get; } = new();

    /// <summary>The robots of this set in priority order. The first matching entry wins.</summary>
    public IReadOnlyList<(string Key, string Value)> Robots { get; }
}
