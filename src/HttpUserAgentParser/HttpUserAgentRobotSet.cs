// Copyright © https://myCSharp.de - all rights reserved

namespace MyCSharp.HttpUserAgentParser;

/// <summary>
/// An immutable list of robots with the matchers the parser needs for it.
/// </summary>
/// <remarks>
/// <see cref="HttpUserAgentStatics.SetRobots"/> creates a new set and replaces the current one atomically; a parse reads the
/// current set once, so it never sees a partially replaced list.
/// </remarks>
internal sealed class HttpUserAgentRobotSet
{
    private readonly (string? Key, string? Value) _first;
    private readonly int _decodedStart;
    private readonly int[] _literalPlusRules;
    private readonly int _defaultRuleCount;

    public HttpUserAgentRobotSet((string Key, string Value)[] robots)
    {
        ReadOnlyEntries = [.. robots];
        Keys = Array.ConvertAll(robots, static robot => robot.Key);
        // SetRobots can restore the defaults or append custom substring rules to them.
        if (robots.AsSpan().StartsWith(HttpUserAgentRules.DefaultRobots))
        {
            _defaultRuleCount = HttpUserAgentRules.DefaultRobots.Length;
        }

        _first = robots.FirstOrDefault();
        // Decoding can create a new match for the first key only if that key contains a space.
        _decodedStart = _first.Key?.Contains(' ') == true ? 0 : 1;
        _literalPlusRules = [.. Enumerable.Range(0, robots.Length).Skip(1).Where(i => robots[i].Key.Contains('+'))];

        // The first robot is checked on its own (Googlebot in the default list, by far the most common robot): own group.
        Matcher = new PriorityTokenMatcher<HttpUserAgentRules.RobotDetector>(Keys, 1);
        AnchorMatcher = new PriorityTokenMatcher<HttpUserAgentRules.RobotAnchorDetector>(
            HttpUserAgentRules.CreateRobotAnchors(Keys, HttpUserAgentRules.CuratedRobotAnchors));
    }

    /// <summary>
    /// The first rule has priority over every decoded or literal match, including when its name is customized.
    /// </summary>
    public string? MatchFirst(ReadOnlySpan<char> original)
        => _first.Key is { } key && original.Contains(key, StringComparison.OrdinalIgnoreCase) ? _first.Value : null;

    /// <summary>
    /// Matches both IIS-encoded names and literal plus signs in custom keys, in configured priority order.
    /// </summary>
    public string? MatchAfterFirst(ReadOnlySpan<char> original, ReadOnlySpan<char> decoded)
    {
        int index = FindAfterFirst(original, decoded, UInt128.MaxValue);
        return index >= 0 ? ReadOnlyEntries[index].Value : null;
    }

    /// <summary>
    /// Matches both IIS-encoded names and literal plus signs in custom keys, in configured priority order.
    /// </summary>
    public int FindAfterFirst(ReadOnlySpan<char> original, ReadOnlySpan<char> decoded, UInt128 mask)
    {
        int index = mask != UInt128.MaxValue
            ? UserAgentRuleIndex.FindKey(decoded, Keys, mask)
            : FindAfterFirst(decoded);
        // Reject embedded product names, then continue in priority order (including custom rules).
        while ((uint)index < (uint)_defaultRuleCount
            && Keys[index] is "GPTBot/" or "OAI-SearchBot/" or "PerplexityBot/"
            && HttpUserAgentParser.IndexOfTokenStart(decoded, Keys[index], 0) < 0)
        {
            index = Matcher.Find(decoded, index + 1);
        }

        foreach (int literal in _literalPlusRules)
        {
            if (index >= 0 && literal >= index)
            {
                break;
            }

            if (original.Contains(Keys[literal], StringComparison.OrdinalIgnoreCase))
            {
                return literal;
            }
        }

        return index;
    }

    // Only the complete built-in prefix has stable metadata across rule replacements.
    public byte GetRobotId(int index) => (uint)index < (uint)_defaultRuleCount ? checked((byte)(index + 1)) : (byte)0;

    private int FindAfterFirst(ReadOnlySpan<char> decoded)
        => Keys.Length > _decodedStart && AnchorMatcher.ContainsAny(decoded) ? Matcher.Find(decoded, _decodedStart) : -1;

    /// <summary>
    /// Opaque identity for cache entries. Expired entries can retain this object without retaining the rules.
    /// </summary>
    public object CacheGeneration { get; } = new();

    public IReadOnlyList<(string Key, string Value)> ReadOnlyEntries { get; }

    public string[] Keys { get; }

    public PriorityTokenMatcher<HttpUserAgentRules.RobotDetector> Matcher { get; }

    /// <summary>
    /// Gets the matcher over the anchors: every key contains one, so a user agent without any anchor matches no key.
    /// </summary>
    public PriorityTokenMatcher<HttpUserAgentRules.RobotAnchorDetector> AnchorMatcher { get; }
}
