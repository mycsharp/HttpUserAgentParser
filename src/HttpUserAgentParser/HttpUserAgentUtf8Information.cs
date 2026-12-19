// Copyright © https://myCSharp.de - all rights reserved

using System.Text;

namespace MyCSharp.HttpUserAgentParser;

/// <summary>UTF-8 parse result borrowing its header and version from the caller.</summary>
/// <remarks>
/// Keep the input alive and unchanged while using this result. Call <see cref="ToHttpUserAgentInformation"/>
/// before reusing the input buffer, returning it to a pool or crossing an await boundary.
/// </remarks>
public readonly ref struct HttpUserAgentUtf8Information
{
    private readonly UserAgentMatch _match;
    private readonly Range _byteVersion;

    internal HttpUserAgentUtf8Information(ReadOnlySpan<byte> userAgent, UserAgentMatch match, Range byteVersion)
    {
        UserAgent = userAgent;
        _match = match;
        _byteVersion = byteVersion;
    }

    /// <summary>The trimmed input, preserving literal plus signs.</summary>
    public ReadOnlySpan<byte> UserAgent { get; }

    /// <summary>The classification, or <see cref="HttpUserAgentType.Unknown"/> if unrecognized.</summary>
    public HttpUserAgentType Type => _match.Type;

    /// <summary>The detected platform, or null.</summary>
    public HttpUserAgentPlatformInformation? Platform => _match.Platform;

    /// <summary>The browser or robot name from the matching rule, or null.</summary>
    public string? Name => _match.Name;

    /// <summary>The browser version sliced from the input, or an empty span.</summary>
    public ReadOnlySpan<byte> Version => UserAgent[_byteVersion];

    /// <summary>The mobile device name from the matching rule, or null.</summary>
    public string? MobileDeviceType => _match.MobileDeviceType;

    /// <summary>Claimed robot purpose, or Unknown for ambiguous purposes, unmapped rules and non-robots.</summary>
    public HttpUserAgentRobotCategory RobotCategory => HttpUserAgentRules.GetRobotCategory(_match.RobotId);

    /// <summary>Claimed robot operator, or null when unmapped. This does not authenticate the caller.</summary>
    public string? RobotOperator => HttpUserAgentRules.GetRobotOperator(_match.RobotId);

    /// <summary>Detects the browser host on demand.</summary>
    public HttpUserAgentHost GetHost()
        => GetHost(out _);

    /// <summary>Detects the browser host on demand. The Electron version borrows the header and is empty for other hosts.</summary>
    public HttpUserAgentHost GetHost(out ReadOnlySpan<byte> version)
    {
        version = default;
        if (IsRobot())
        {
            return HttpUserAgentHost.Unknown;
        }

        using Utf8Header decoded = new(UserAgent, stackalloc char[Utf8Header.StackSize]);
        (HttpUserAgentHost host, Range range) = HttpUserAgentParser.GetHostRange(decoded.Text, decoded.Spare);
        version = UserAgent[Utf8Header.VersionRange(decoded.Text, UserAgent.Length, range)];
        return host;
    }

    /// <summary>Detects the reported device category on demand. Robots return <see cref="HttpUserAgentDeviceCategory.Unknown"/>.</summary>
    public HttpUserAgentDeviceCategory GetDeviceCategory()
    {
        if (IsRobot())
        {
            return HttpUserAgentDeviceCategory.Unknown;
        }

        using Utf8Header decoded = new(UserAgent, stackalloc char[Utf8Header.StackSize]);
        return HttpUserAgentParser.GetDeviceCategory(decoded.Text, decoded.Spare);
    }

    /// <summary>Copies the header and any version into strings without running the parser again.</summary>
    public HttpUserAgentInformation ToHttpUserAgentInformation() => _match.ToHttpUserAgentInformation(Encoding.UTF8.GetString(UserAgent));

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
            : $"{Type}: {Name} {Encoding.UTF8.GetString(Version)}";
}
