// Copyright © https://myCSharp.de - all rights reserved

using Xunit;

namespace MyCSharp.HttpUserAgentParser.UnitTests;

public class HttpUserAgentHostTests
{
    private const string WebView = "Mozilla/5.0 (Linux; Android 14; Pixel 8 Build/AP1A; wv) AppleWebKit/537.36 (KHTML, like Gecko) Version/4.0 Chrome/125.0.6422.1 Mobile Safari/537.36";

    [Theory]
    [InlineData(WebView, "Chrome", "125.0.6422.1")]
    [InlineData(WebView + " Instagram 302.0", "Instagram", "302.0")]
    [InlineData(WebView + " [FBAN/FB4A;FBAV/456.1;]", "Facebook", "456.1")]
    [InlineData("(Linux;+ANDROID+13;+WV)+Chrome/121", "Chrome", "121")]
    [InlineData("(Linux; Android 14; WVPhone; wv) Chrome/121", "Chrome", "121")]
    [InlineData("(Linux; AndroidX; Android 14; wv) Chrome/121", "Chrome", "121")]
    [InlineData("(Linux; wv; Android 14) Chrome/121", "Chrome", "121")]
    [InlineData("(Other; wv) (Linux; Android 14; wv) Chrome/121", "Chrome", "121")]
    [InlineData("App; wv; (Linux; Android 14; wv) Chrome/121", "Chrome", "121")]
    public void WebView_Preserves_Browser_Rules(string header, string name, string version)
    {
        HttpUserAgentInformation result = HttpUserAgentParser.Parse(header);
        Assert.Equal(name, result.Name);
        Assert.Equal(version, result.Version);
        AssertHost(header, HttpUserAgentHost.AndroidWebView);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WebView_Search_Skips_Many_Markers_Outside_The_Android_Comment(bool android)
    {
        string header = string.Concat(Enumerable.Repeat("(Other; wv; wv) App; wv; ", 2000))
            + (android ? "(Linux; Android 14; wv) Chrome/125" : "(Linux; Android 14) Chrome/125");
        AssertHost(header, android ? HttpUserAgentHost.AndroidWebView : HttpUserAgentHost.Unknown);
    }

    [Theory]
    [InlineData("32.2.3")]
    [InlineData("33")]
    [InlineData("33.0.0-beta.5")]
    [InlineData("34.0.0-alpha.1")]
    [InlineData("33.0.0-nightly.20240801")]
    [InlineData("33.0.0-rc-1.2")]
    public void Electron_Versions(string version)
    {
        string header = $"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) MyApp/1.0 Chrome/130.0.0.0 Electron/{version} Safari/537.36";
        Assert.Equal("Chrome", HttpUserAgentParser.Parse(header).Name);
        AssertHost(header, HttpUserAgentHost.Electron, version);
    }

    [Fact]
    public void Encoded_Host_Markers_Are_Case_Insensitive_And_Require_Token_Boundaries()
    {
        AssertHost("Chrome/130+eLeCtRoN/33.0.0-beta.5+Safari/537.36", HttpUserAgentHost.Electron, "33.0.0-beta.5");
        AssertHost("Chrome/130+MyElectron/33.0.0", HttpUserAgentHost.Unknown);
        AssertHost(new string('x', 600) + "+Chrome/130+Safari/537.36", HttpUserAgentHost.Unknown);
    }

    [Fact]
    public void Electron_Without_A_Recognized_Browser()
    {
        Assert.Equal(HttpUserAgentType.Unknown, HttpUserAgentParser.Parse("Electron/32.2.3").Type);
        AssertHost("Electron/32.2.3", HttpUserAgentHost.Electron, "32.2.3");
    }

    [Fact]
    public void Electron_Borrows_Its_Own_Version_Even_After_Pooled_Decoding()
    {
        const string Header = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 MyApp/1.0 Chrome/128.0.1 Electron/32.2.3 Safari/537.36";
        AssertHost(Header, HttpUserAgentHost.Electron, "32.2.3");
        string encoded = "  " + new string('x', 600) + "+" + Header.Replace(' ', '+') + "  ";
        AssertHost(encoded, HttpUserAgentHost.Electron, "32.2.3");
        HttpUserAgentSpanInformation result = HttpUserAgentParser.ParseSpan(encoded);
        Assert.Equal("Chrome", result.Name);
        Assert.True(result.Version.SequenceEqual("128.0.1"));
        Assert.Equal(HttpUserAgentHost.Electron, result.GetHost(out ReadOnlySpan<char> version));
        Assert.True(encoded.AsSpan().Overlaps(version, out int offset));
        Assert.Equal(encoded.IndexOf("32.2.3", StringComparison.Ordinal), offset);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0) Chrome/125.0 Safari/537.36")]
    [InlineData("Mozilla/5.0 (Linux; Android 14) Version/4.0 Chrome/125.0 Mobile Safari/537.36")]
    [InlineData("(Android 14; wview) Chrome/125")]
    [InlineData("(Android 14; mywv) Chrome/125")]
    [InlineData("(Android 14; Model WV 2) Chrome/125")]
    [InlineData("(Androidish; wv) Chrome/125")]
    [InlineData("(Linux; wv) Chrome/125")]
    [InlineData("(Android 14) (Other; wv) Chrome/125")]
    [InlineData("(Linux; Android 14; wv; Chrome/125")]
    [InlineData("Android 14; wv; Chrome/125")]
    [InlineData("Chrome/125 MyElectron/1.2")]
    [InlineData("Chrome/125 Electron")]
    [InlineData("Chrome/125 Electron/ Safari/537.36")]
    [InlineData("Chrome/125 Electron/beta2")]
    [InlineData("Chrome/125 Electron/1..2")]
    [InlineData("Chrome/125 Electron/1.2fake")]
    [InlineData("Chrome/125 Electron/1.2-")]
    [InlineData("Chrome/125 Electron/-beta")]
    [InlineData("Chrome/125 Electron/1.2-.beta")]
    [InlineData("Chrome/125 Electron/1.2-beta.")]
    [InlineData("Chrome/125 Electron/1.2-beta..1")]
    [InlineData("Chrome/125 Electron/1.2-be_ta")]
    [InlineData("Chrome/125 Electron/1.2.-beta")]
    [InlineData("Chrome/125 Electron/1 Electron/2")]
    [InlineData(WebView + " Electron/32.2.3")]
    public void Insufficient_Or_Conflicting_Evidence(string header)
        => AssertHost(header, HttpUserAgentHost.Unknown);

    [Theory]
    [InlineData(WebView + " Googlebot/2.1")]
    [InlineData("Chrome/125 Electron/32.0 Googlebot/2.1")]
    public void Recognized_Robots_Have_No_Host(string header)
    {
        Assert.Equal(HttpUserAgentType.Robot, HttpUserAgentParser.Parse(header).Type);
        AssertHost(header, HttpUserAgentHost.Unknown);
    }

    private static void AssertHost(string header, HttpUserAgentHost expected, string version = "")
    {
        HttpUserAgentInformation result = HttpUserAgentParser.Parse(header);
        HttpUserAgentSpanInformation span = HttpUserAgentParser.ParseSpan(header);
        Assert.Equal(expected, result.GetHost());
        Assert.Equal(expected, span.GetHost());
        Assert.Equal(expected, result.GetHost(out ReadOnlySpan<char> ownedVersion));
        Assert.Equal(expected, span.GetHost(out ReadOnlySpan<char> borrowedVersion));
        Assert.Equal(version, ownedVersion.ToString());
        Assert.Equal(version, borrowedVersion.ToString());
        Assert.Equal(result, span.ToHttpUserAgentInformation());
    }
}
