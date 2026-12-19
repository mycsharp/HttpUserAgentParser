// Copyright © https://myCSharp.de - all rights reserved

namespace MyCSharp.HttpUserAgentParser;

/// <summary>
/// Analyzed user agent
/// </summary>
public readonly struct HttpUserAgentInformation : IEquatable<HttpUserAgentInformation>
{
    /// <summary>
    /// Full User Agent string
    /// </summary>
    public string UserAgent { get; }

    /// <summary>
    /// Type of user agent, see <see cref="HttpUserAgentType"/>
    /// </summary>
    public HttpUserAgentType Type { get; }

    /// <summary>
    /// Platform of user agent, see <see cref="HttpUserAgentPlatformInformation"/>
    /// </summary>
    public HttpUserAgentPlatformInformation? Platform { get; }

    /// <summary>
    /// Browser or Bot Name of user agent e.g. "Chrome", "Edge"..
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// Version of Browser or Bot Name of user agent e.g. "79.0", "83.0.125.4"
    /// </summary>
    public string? Version { get; }

    /// <summary>
    /// Device Type of user agent, e.g. "Android", "Apple iPhone"
    /// </summary>
    public string? MobileDeviceType { get; }

    private readonly byte _robotId;

    /// <summary>Claimed robot purpose, or Unknown for ambiguous purposes, unmapped rules and non-robots.</summary>
    public HttpUserAgentRobotCategory RobotCategory => HttpUserAgentRules.GetRobotCategory(_robotId);

    /// <summary>Claimed robot operator, or null when unmapped. This does not authenticate the caller.</summary>
    public string? RobotOperator => HttpUserAgentRules.GetRobotOperator(_robotId);

    /// <summary>Detects the browser host on demand.</summary>
    public HttpUserAgentHost GetHost()
        => HttpUserAgentParser.GetHost(UserAgent, Type, out _);

    /// <summary>Detects the browser host on demand. The Electron version borrows the header and is empty for other hosts.</summary>
    public HttpUserAgentHost GetHost(out ReadOnlySpan<char> version)
        => HttpUserAgentParser.GetHost(UserAgent, Type, out version);

    /// <summary>Detects the reported device category on demand. Robots return <see cref="HttpUserAgentDeviceCategory.Unknown"/>.</summary>
    public HttpUserAgentDeviceCategory GetDeviceCategory()
        => HttpUserAgentParser.GetDeviceCategory(UserAgent, Type);

    /// <summary>
    /// Creates a new instance of <see cref="HttpUserAgentInformation"/>
    /// </summary>
    private HttpUserAgentInformation(string userAgent, HttpUserAgentPlatformInformation? platform, HttpUserAgentType type, string? name, string? version, string? deviceName, byte robotId = 0)
    {
        _robotId = robotId;
        UserAgent = userAgent;
        Type = type;
        Name = name;
        Platform = platform;
        Version = version;
        MobileDeviceType = deviceName;
    }

    /// <summary>
    /// Parses given <param name="userAgent">User Agent</param>
    /// </summary>
    /// <remarks>Uses the process-wide robot rules of <see cref="HttpUserAgentStatics.Robots"/>.</remarks>
    public static HttpUserAgentInformation Parse(string userAgent) => HttpUserAgentParser.Parse(userAgent);

    /// <summary>
    /// Creates <see cref="HttpUserAgentInformation"/> for a robot
    /// </summary>
    internal static HttpUserAgentInformation CreateForRobot(string userAgent, string robotName, byte robotId = 0)
        => new(userAgent, platform: null, HttpUserAgentType.Robot, robotName, version: null, deviceName: null, robotId);

    /// <summary>
    /// Creates <see cref="HttpUserAgentInformation"/> for a browser
    /// </summary>
    internal static HttpUserAgentInformation CreateForBrowser(string userAgent, HttpUserAgentPlatformInformation? platform, string? browserName, string? browserVersion, string? deviceName)
        => new(userAgent, platform, HttpUserAgentType.Browser, browserName, browserVersion, deviceName);

    /// <summary>
    /// Creates <see cref="HttpUserAgentInformation"/> for an unknown agent type
    /// </summary>
    internal static HttpUserAgentInformation CreateForUnknown(string userAgent, HttpUserAgentPlatformInformation? platform, string? deviceName)
        => new(userAgent, platform, HttpUserAgentType.Unknown, name: null, version: null, deviceName);

    /// <summary>
    /// Returns <see langword="true"/> if all properties of both instances are equal (ordinal string comparison).
    /// </summary>
    /// <remarks>
    /// This includes <see cref="RobotCategory"/> and <see cref="RobotOperator"/>. Two results for the same header
    /// are unequal when the robot rules they were parsed with assign different metadata
    /// (see <see cref="HttpUserAgentStatics.SetRobots"/>).
    /// </remarks>
    public bool Equals(HttpUserAgentInformation other)
        => Type == other.Type
        && string.Equals(UserAgent, other.UserAgent, StringComparison.Ordinal)
        && string.Equals(Name, other.Name, StringComparison.Ordinal)
        && string.Equals(Version, other.Version, StringComparison.Ordinal)
        && string.Equals(MobileDeviceType, other.MobileDeviceType, StringComparison.Ordinal)
        && (_robotId == other._robotId || (RobotCategory == other.RobotCategory
            && string.Equals(RobotOperator, other.RobotOperator, StringComparison.Ordinal)))
        && Nullable.Equals(Platform, other.Platform);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is HttpUserAgentInformation other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(UserAgent, Type, Name, Version, RobotCategory, RobotOperator);

    /// <summary>
    /// Returns <see langword="true"/> if both instances are equal.
    /// </summary>
    public static bool operator ==(HttpUserAgentInformation left, HttpUserAgentInformation right) => left.Equals(right);

    /// <summary>
    /// Returns <see langword="true"/> if both instances are not equal.
    /// </summary>
    public static bool operator !=(HttpUserAgentInformation left, HttpUserAgentInformation right) => !left.Equals(right);

    /// <inheritdoc/>
    public override string ToString() => (Name, Version) switch
    {
        ({ } name, { } version) => $"{Type}: {name} {version}",
        ({ } name, null) => $"{Type}: {name}",
        _ => Type.ToString(),
    };
}
