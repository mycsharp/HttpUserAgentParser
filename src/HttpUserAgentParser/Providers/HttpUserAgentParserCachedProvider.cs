// Copyright © https://myCSharp.de - all rights reserved

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using MyCSharp.HttpUserAgentParser.Telemetry;

namespace MyCSharp.HttpUserAgentParser.Providers;

/// <summary>
/// In process cache provider for <see cref="IHttpUserAgentParserProvider"/>
/// </summary>
public class HttpUserAgentParserCachedProvider : IHttpUserAgentParserProvider
{
    /// <summary>
    /// Default maximum number of cached user agent entries before the cache is rotated.
    /// </summary>
    public const int DefaultMaxCacheEntries = 10_000;

    private const int InitialCapacity = 31;

    internal sealed class Cache(HttpUserAgentRobotSet robots, int capacity)
    {
        private int _count;

        public HttpUserAgentRobotSet Robots { get; } = robots;

        // Leave room for unevenly distributed keys before a stripe triggers a resize.
        public ConcurrentDictionary<string, HttpUserAgentInformation> Entries { get; } =
            new(Math.Clamp(capacity / 2, 1, Environment.ProcessorCount), Math.Max(capacity, InitialCapacity), StringComparer.Ordinal);
        public int Count => Volatile.Read(ref _count);

        public HttpUserAgentInformation ParseAndAdd(string userAgent)
        {
            HttpUserAgentInformation information = HttpUserAgentParser.Parse(userAgent, Robots);
            if (Entries.TryAdd(userAgent, information))
            {
                Interlocked.Increment(ref _count);
                return information;
            }

            // A concurrent miss won. Entries are never removed from an individual generation.
            return Entries[userAgent];
        }
    }

#if NET9_0_OR_GREATER
    private readonly Lock _rotationLock = new();
#else
    private readonly object _rotationLock = new();
#endif
    private readonly HttpUserAgentRobotSet? _robots;
    private Cache _cache;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Cache GetCurrentCache()
    {
        Cache cache = Volatile.Read(ref _cache);
        // Fixed rules never change, so only providers following SetRobots read the process-wide rules.
        return _robots is not null || ReferenceEquals(cache.Robots, HttpUserAgentRules.RobotSet) ? cache : Rotate(cache);
    }

    // Only generation changes take this lock. Parsing and telemetry run outside it.
    internal Cache Rotate(Cache observed)
    {
        lock (_rotationLock)
        {
            HttpUserAgentRobotSet robots = _robots ?? HttpUserAgentRules.RobotSet;
            Cache current = _cache;
            if (ReferenceEquals(current, observed) || !ReferenceEquals(current.Robots, robots))
            {
                // A full generation has demonstrated demand. Bound preallocation for large user limits.
                int capacity = Math.Min(MaxCacheEntries, current.Count >= MaxCacheEntries ? DefaultMaxCacheEntries : InitialCapacity);
                current = new Cache(robots, capacity);
                Volatile.Write(ref _cache, current);
            }

            return current;
        }
    }

    /// <summary>
    /// Creates a provider with an empty cache limited to <see cref="DefaultMaxCacheEntries"/> entries.
    /// </summary>
    public HttpUserAgentParserCachedProvider()
        : this(DefaultMaxCacheEntries)
    {
    }

    /// <summary>
    /// Creates a provider with an empty cache limited to <paramref name="maxCacheEntries"/> entries.
    /// </summary>
    /// <param name="maxCacheEntries">Maximum number of entries retained before the cache is rotated.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxCacheEntries"/> is less than or equal to zero.</exception>
    public HttpUserAgentParserCachedProvider(int maxCacheEntries)
        : this(maxCacheEntries, null) { }

    /// <summary>Creates an isolated cache that retains the supplied rules across cache rotations.</summary>
    /// <remarks>Protected so dependency injection never selects it implicitly. Use <see cref="Create"/>.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="robots"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxCacheEntries"/> is less than or equal to zero.</exception>
    protected HttpUserAgentParserCachedProvider(HttpUserAgentRobotSet robots, int maxCacheEntries = DefaultMaxCacheEntries)
        : this(maxCacheEntries, robots ?? throw new ArgumentNullException(nameof(robots))) { }

    /// <summary>Creates an isolated cache that retains the supplied rules across cache rotations.</summary>
    /// <remarks>The provider ignores later <see cref="HttpUserAgentStatics.SetRobots"/> calls.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="robots"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxCacheEntries"/> is less than or equal to zero.</exception>
    public static HttpUserAgentParserCachedProvider Create(HttpUserAgentRobotSet robots, int maxCacheEntries = DefaultMaxCacheEntries)
        => new(robots, maxCacheEntries);

    private HttpUserAgentParserCachedProvider(int maxCacheEntries, HttpUserAgentRobotSet? robots)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCacheEntries);

        MaxCacheEntries = maxCacheEntries;
        _robots = robots;
        _cache = new Cache(robots ?? HttpUserAgentRules.RobotSet, Math.Min(maxCacheEntries, InitialCapacity));
        HttpUserAgentParserTelemetryState.Register(this);
    }

    /// <summary>
    /// Maximum number of entries retained in the cache before it is rotated.
    /// </summary>
    public int MaxCacheEntries { get; }

    /// <inheritdoc/>
    /// <remarks>
    /// Cache keys use ordinal comparison because each result retains the original header.
    /// </remarks>
    public HttpUserAgentInformation Parse(string userAgent)
    {
        Cache cache = GetCurrentCache();
        if (cache.Entries.TryGetValue(userAgent, out HttpUserAgentInformation cached))
        {
            if (HttpUserAgentParserTelemetry.IsEnabled)
            {
                HttpUserAgentParserTelemetry.ConcurrentCacheHit();
            }

            return cached;
        }

        return ParseMiss(cache, userAgent);
    }

    // Keep insertion and rotation out of the generated code for hits.
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal HttpUserAgentInformation ParseMiss(Cache cache, string userAgent)
    {
        // Avoid taking every dictionary lock on each miss. Concurrent writers can cross
        // the rotation threshold together, so only the winner publishes a new generation.
        if (cache.Count >= MaxCacheEntries)
        {
            Cache current = GetCurrentCache();
            cache = ReferenceEquals(current, cache) ? Rotate(cache) : current;
        }

        // Report the observed miss after insertion so a synchronous listener can read the entry.
        HttpUserAgentInformation information = cache.ParseAndAdd(userAgent);
        if (HttpUserAgentParserTelemetry.IsEnabled)
        {
            HttpUserAgentParserTelemetry.ConcurrentCacheMiss();
        }

        return information;
    }

    /// <summary>
    /// Total count of entries in cache
    /// </summary>
    public int CacheEntryCount => GetCurrentCache().Count;

    /// <summary>
    /// returns true if given user agent is in cache
    /// </summary>
    public bool HasCacheEntry(string userAgent) => GetCurrentCache().Entries.ContainsKey(userAgent);
}
