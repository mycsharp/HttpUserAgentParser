// Copyright © https://myCSharp.de - all rights reserved

using System.Runtime.CompilerServices;

namespace MyCSharp.HttpUserAgentParser;

/// <summary>Full parse result borrowing its header and version from the caller.</summary>
/// <remarks>
/// Keep the input alive and unchanged while using this result. Call <see cref="ToHttpUserAgentInformation"/>
/// before reusing the input buffer, returning it to a pool or crossing an await boundary.
/// </remarks>
public readonly ref struct HttpUserAgentSpanInformation
{
    private readonly UserAgentMatch _match;

    internal HttpUserAgentSpanInformation(ReadOnlySpan<char> userAgent, UserAgentMatch match)
    {
        UserAgent = userAgent;
        _match = match;
    }

    /// <summary>The trimmed input, preserving literal plus signs.</summary>
    public ReadOnlySpan<char> UserAgent { get; }

    /// <summary>The classification, or <see cref="HttpUserAgentType.Unknown"/> if unrecognized.</summary>
    public HttpUserAgentType Type => _match.Type;

    /// <summary>The detected platform, or null.</summary>
    public HttpUserAgentPlatformInformation? Platform => _match.Platform;

    /// <summary>The browser or robot name from the matching rule, or null.</summary>
    public string? Name => _match.Name;

    /// <summary>The browser version sliced from the input, or an empty span.</summary>
    public ReadOnlySpan<char> Version => UserAgent[_match.Version];

    /// <summary>The mobile device name from the matching rule, or null.</summary>
    public string? MobileDeviceType => _match.MobileDeviceType;

    /// <summary>Claimed robot purpose, or Unknown for ambiguous purposes, unmapped rules and non-robots.</summary>
    public HttpUserAgentRobotCategory RobotCategory => HttpUserAgentRules.GetRobotCategory(_match.RobotId);

    /// <summary>Claimed robot operator, or null when unmapped. This does not authenticate the caller.</summary>
    public string? RobotOperator => HttpUserAgentRules.GetRobotOperator(_match.RobotId);

    /// <summary>Detects the browser host on demand.</summary>
    public HttpUserAgentHost GetHost()
        => HttpUserAgentParser.GetHost(UserAgent, Type, out _);

    /// <summary>Detects the browser host on demand. The Electron version borrows the header and is empty for other hosts.</summary>
    public HttpUserAgentHost GetHost(out ReadOnlySpan<char> version)
        => HttpUserAgentParser.GetHost(UserAgent, Type, out version);

    /// <summary>Detects the reported device category on demand. Robots return <see cref="HttpUserAgentDeviceCategory.Unknown"/>.</summary>
    public HttpUserAgentDeviceCategory GetDeviceCategory()
        => HttpUserAgentParser.GetDeviceCategory(UserAgent, Type);

    /// <summary>Copies the header and any version into strings without running the parser again.</summary>
    public HttpUserAgentInformation ToHttpUserAgentInformation() => _match.ToHttpUserAgentInformation(UserAgent.ToString());

    /// <summary>Tests if the user agent is of <paramref name="type"/>.</summary>
    public bool IsType(HttpUserAgentType type) => Type == type;

    /// <summary>Tests if the user agent is of type <see cref="HttpUserAgentType.Robot"/>.</summary>
    public bool IsRobot() => IsType(HttpUserAgentType.Robot);

    /// <summary>Tests if the user agent is of type <see cref="HttpUserAgentType.Browser"/>.</summary>
    public bool IsBrowser() => IsType(HttpUserAgentType.Browser);

    /// <summary>Tests if the user agent is of type <see cref="HttpUserAgentType.Unknown"/>.</summary>
    public bool IsUnknown() => IsType(HttpUserAgentType.Unknown);

    /// <summary>Returns <see langword="true"/> if a mobile device was detected.</summary>
    /// <remarks>Checks if <see cref="MobileDeviceType"/> is not null.</remarks>
    public bool IsMobile() => MobileDeviceType is not null;

    /// <summary>Formats the type, name and version like <see cref="HttpUserAgentInformation.ToString"/>.</summary>
    public override string ToString()
        => Name is null ? Type.ToString()
            : Version.IsEmpty ? $"{Type}: {Name}"
            : $"{Type}: {Name} {Version}";
}

// Only rule data and offsets can escape the decoder. Replacing '+' with a space preserves offsets.
internal readonly struct UserAgentMatch(HttpUserAgentType type, string? name,
    int? platformIndex = null, string? mobileDeviceType = null, Range version = default, byte robotId = 0)
{
    public HttpUserAgentType Type { get; } = type;
    public byte RobotId { get; } = robotId;
    public string? Name { get; } = name;
    public HttpUserAgentPlatformInformation? Platform => platformIndex is int index ? HttpUserAgentRules.Platforms[index].Platform : null;
    public string? MobileDeviceType { get; } = mobileDeviceType;
    public Range Version { get; } = version;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public HttpUserAgentInformation ToHttpUserAgentInformation(string userAgent) => Type switch
    {
        HttpUserAgentType.Robot => HttpUserAgentInformation.CreateForRobot(userAgent, Name!, RobotId),
        HttpUserAgentType.Browser => HttpUserAgentInformation.CreateForBrowser(userAgent, Platform, Name, userAgent[Version], MobileDeviceType),
        _ => HttpUserAgentInformation.CreateForUnknown(userAgent, Platform, MobileDeviceType),
    };
}
