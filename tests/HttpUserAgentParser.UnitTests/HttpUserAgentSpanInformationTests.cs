// Copyright © https://myCSharp.de - all rights reserved

using MyCSharp.HttpUserAgentParser.TestHelpers;
using Xunit;

namespace MyCSharp.HttpUserAgentParser.UnitTests;

public class HttpUserAgentSpanInformationTests
{
    /// <summary>Every catalog and snapshot header, as sent and IIS-encoded with surrounding whitespace.</summary>
    public static TheoryData<string> CatalogUserAgents =>
    [
        .. UserAgentCatalog.All
            .Concat(UserAgentsMeSnapshot.Cases.Select(static sample => sample.UserAgent))
            .SelectMany(static header => new[] { header, " \t" + header.Replace(' ', '+') + "\r\n" })
            .Distinct(StringComparer.Ordinal),
    ];

    [Theory]
    [MemberData(nameof(CatalogUserAgents))]
    public void Catalog_And_Snapshot_Match_Parse(string header)
        => AssertParity(header);

    [Theory]
    [InlineData("")]
    [InlineData("\t \r\n")]
    [InlineData("\u2003MSIE+6.0\u00a0")]
    [InlineData("  Custom/1.0+(Android+14)  ")]
    [InlineData("Chrome/+Firefox/120.1")]
    [InlineData("Googlebot/2.1+Chrome/130")]
    [InlineData("Vendor/é+(iPhone)+Version/17.2+Safari/605.1")]
    public void Missing_Fields_And_Whitespace_Match_Parse(string header)
        => AssertParity(header);

    private static void AssertParity(string header)
    {
        HttpUserAgentInformation expected = HttpUserAgentParser.Parse(header);
        HttpUserAgentSpanInformation actual = HttpUserAgentParser.ParseSpan(header.AsSpan());

        Assert.Equal(expected.UserAgent, actual.UserAgent.ToString());
        Assert.Equal(expected.Type, actual.Type);
        Assert.Equal(expected.Platform, actual.Platform);
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.Version ?? string.Empty, actual.Version.ToString());
        Assert.True(actual.Version.IsEmpty || header.AsSpan().Overlaps(actual.Version), "The version must be a slice of the input.");
        Assert.Equal(expected.MobileDeviceType, actual.MobileDeviceType);
        Assert.Equal(expected.ToString(), actual.ToString());
        Assert.Equal(expected, actual.ToHttpUserAgentInformation());
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Linux; Android 10; HD1913) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/90.0.4430.210 Mobile Safari/537.36 EdgA/46.3.4.5155", HttpUserAgentType.Browser, true)]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/90.0.4430.212 Safari/537.36 Edg/90.0.818.62", HttpUserAgentType.Browser, false)]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 9_1 like Mac OS X) AppleWebKit/601.1.46 (KHTML,like Gecko) Version/9.0 Mobile/13B143 Safari/601.1 (compatible; AdsBot-Google-Mobile; +http://www.google.com/mobile/adsbot.html)", HttpUserAgentType.Robot, false)]
    [InlineData("Invalid user agent", HttpUserAgentType.Unknown, false)]
    public void IsType(string userAgent, HttpUserAgentType expectedType, bool isMobile)
    {
        HttpUserAgentSpanInformation info = HttpUserAgentParser.ParseSpan(userAgent);

        Assert.Equal(expectedType == HttpUserAgentType.Browser, info.IsType(HttpUserAgentType.Browser));
        Assert.Equal(expectedType == HttpUserAgentType.Robot, info.IsType(HttpUserAgentType.Robot));
        Assert.Equal(expectedType == HttpUserAgentType.Unknown, info.IsType(HttpUserAgentType.Unknown));
        Assert.Equal(expectedType == HttpUserAgentType.Browser, info.IsBrowser());
        Assert.Equal(expectedType == HttpUserAgentType.Robot, info.IsRobot());
        Assert.Equal(expectedType == HttpUserAgentType.Unknown, info.IsUnknown());
        Assert.Equal(isMobile, info.IsMobile());
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0 Safari/537.36", "Browser: Chrome 131.0")]
    [InlineData("Googlebot/2.1", "Robot: Googlebot")]
    [InlineData("custom-client/1.0", "Unknown")]
    public void ToString_Formats_Type_Name_And_Version(string header, string expected)
        => Assert.Equal(expected, HttpUserAgentParser.ParseSpan(header).ToString());

    [Theory]
    [InlineData(511)]
    [InlineData(512)]
    [InlineData(513)]
    [InlineData(4096)]
    public void Both_Spans_Reference_The_Input_Across_The_Decoding_Threshold(int length)
    {
        const string suffix = "+Chrome/123.45";
        string header = new string('x', length - suffix.Length) + suffix;
        char[] buffer = ("ignore \t" + header + "  ignore").ToCharArray();
        ReadOnlySpan<char> input = buffer.AsSpan(6, length + 4);
        HttpUserAgentSpanInformation result = HttpUserAgentParser.ParseSpan(input);
        Assert.True(input.Overlaps(result.UserAgent, out int headerOffset));
        Assert.Equal(2, headerOffset);
        Assert.True(input.Overlaps(result.Version, out int versionOffset));
        Assert.Equal(headerOffset + length - 6, versionOffset);
        Assert.True(result.Version.SequenceEqual("123.45"));
        HttpUserAgentInformation copy = result.ToHttpUserAgentInformation();
        Array.Fill(buffer, '!');
        Assert.Equal(header, copy.UserAgent);
        Assert.Equal("123.45", copy.Version);
    }

    [Fact]
    public void Vendor_Prefix_Stops_At_A_Product_Boundary()
    {
        Assert.True(HttpUserAgentParser.ParseSpan("Chrome/beta").Version.IsEmpty);
        Assert.True(HttpUserAgentParser.ParseSpan("Chrome/beta;Client/9").Version.IsEmpty);
        Assert.True(HttpUserAgentParser.ParseSpan("Chrome/beta+Chrome/release42.1a").Version.SequenceEqual("42.1"));
    }

    [Fact]
    public void Stack_Input_And_Default_Span_Are_Supported()
    {
        Span<char> header = stackalloc char[10];
        "Firefox/99".CopyTo(header);
        ReadOnlySpan<char> version = HttpUserAgentParser.ParseSpan(header).Version;
        Assert.True(header.Overlaps(version, out int offset));
        Assert.Equal(8, offset);
        Assert.True(version.SequenceEqual("99"));
        Assert.Equal(HttpUserAgentParser.Parse(string.Empty), HttpUserAgentParser.ParseSpan(default).ToHttpUserAgentInformation());
    }
}
