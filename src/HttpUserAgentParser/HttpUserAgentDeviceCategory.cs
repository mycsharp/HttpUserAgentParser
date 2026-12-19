// Copyright © https://myCSharp.de - all rights reserved

namespace MyCSharp.HttpUserAgentParser;

/// <summary>Device form factor that a user agent reports. The header cannot verify the device.</summary>
public enum HttpUserAgentDeviceCategory : byte
{
    /// <summary>No reliable evidence: robots, unrecognized clients and ambiguous headers, such as Android without a Chromium token.</summary>
    Unknown,
    /// <summary>A desktop or laptop computer running Windows, macOS, ChromeOS or a desktop Linux or Unix system.</summary>
    Desktop,
    /// <summary>A smartphone or a handheld of the same form factor, such as an iPod touch.</summary>
    Smartphone,
    /// <summary>A tablet.</summary>
    Tablet,
    /// <summary>A television or a set-top box.</summary>
    SmartTV,
    /// <summary>A stationary or handheld game console.</summary>
    GameConsole
}
