// Copyright © https://myCSharp.de - all rights reserved

namespace MyCSharp.HttpUserAgentParser;

/// <summary>Environment embedding a browser, independent of the detected browser name.</summary>
public enum HttpUserAgentHost : byte
{
    /// <summary>No unambiguous host marker, or a recognized robot.</summary>
    Unknown,

    /// <summary>Android WebView, with no indication of the embedding application's name.</summary>
    AndroidWebView,

    /// <summary>An Electron application.</summary>
    Electron,
}
