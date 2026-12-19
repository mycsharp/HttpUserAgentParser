// Copyright © https://myCSharp.de - all rights reserved

using System.Text;
using MyCSharp.HttpUserAgentParser.TestHelpers;
using Xunit;

namespace MyCSharp.HttpUserAgentParser.UnitTests;

public class HttpUserAgentUtf8InformationTests
{
    public static TheoryData<string> Headers =>
    [
        .. UserAgentCatalog.All.Concat(UserAgentsMeSnapshot.Cases.Select(static c => c.UserAgent))
            .Distinct(StringComparer.Ordinal),
    ];

    [Theory]
    [MemberData(nameof(Headers))]
    public void Catalog_And_Snapshot_Match_String_Parser(string header)
    {
        AssertParity(header);
        AssertParity(" \t" + header.Replace(' ', '+') + "\r\n");
        AssertParity(string.Create(header.Length, header, static (target, source) =>
        {
            for (int i = 0; i < source.Length; i++)
            {
                target[i] = i % 2 == 0 ? char.ToUpperInvariant(source[i]) : char.ToLowerInvariant(source[i]);
            }
        }));
        AssertParity("\u2003東京/é 🚀 " + header + "\u00a0");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t\r\n\v\f")]
    [InlineData("\u00a0\u2003")]
    [InlineData("  \u2003  MSIE+6.0  \u00a0\t")]
    [InlineData("Chrome/β42.3a")]
    [InlineData("🤖+Chrome/126.1+Electron/33.0.0-beta.5")]
    [InlineData("Mozilla/5.0 (Android 13; wv) Chrome/125.0")]
    [InlineData("Chrome/1.0 É Chrome/2.0")]
    [InlineData("é\0Android/é")]
    [InlineData("�+Firefox/131.0")]
    public void Edge_Cases_Match_String_Parser(string header) => AssertParity(header);

    private static void AssertParity(string header)
    {
        byte[] buffer = Encoding.UTF8.GetBytes(header);
        HttpUserAgentInformation expected = HttpUserAgentParser.Parse(header);
        HttpUserAgentUtf8Information actual = HttpUserAgentParser.ParseUtf8(buffer);
        Assert.Equal(expected.UserAgent, Encoding.UTF8.GetString(actual.UserAgent));
        Assert.Equal(expected.Type, actual.Type);
        Assert.Equal(expected.Platform, actual.Platform);
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.Version ?? string.Empty, Encoding.UTF8.GetString(actual.Version));
        Assert.Equal(expected.MobileDeviceType, actual.MobileDeviceType);
        Assert.Equal(expected.RobotCategory, actual.RobotCategory);
        Assert.Equal(expected.RobotOperator, actual.RobotOperator);
        Assert.Equal(expected.GetDeviceCategory(), actual.GetDeviceCategory());
        Assert.Equal(expected.GetHost(), actual.GetHost());
        Assert.Equal(expected.GetHost(out ReadOnlySpan<char> hostVersion), actual.GetHost(out ReadOnlySpan<byte> hostBytes));
        Assert.Equal(hostVersion.ToString(), Encoding.UTF8.GetString(hostBytes));
        Assert.Equal(expected.IsRobot(), actual.IsRobot());
        Assert.Equal(expected.IsBrowser(), actual.IsBrowser());
        Assert.Equal(expected.IsUnknown(), actual.IsUnknown());
        Assert.Equal(expected.IsMobile(), actual.IsMobile());
        Assert.Equal(expected.ToString(), actual.ToString());
        Assert.Equal(expected, actual.ToHttpUserAgentInformation());
        Assert.True(actual.UserAgent.IsEmpty || buffer.AsSpan().Overlaps(actual.UserAgent));
        Assert.True(actual.Version.IsEmpty || actual.UserAgent.Overlaps(actual.Version));
        Assert.True(hostBytes.IsEmpty || actual.UserAgent.Overlaps(hostBytes));
    }

    [Theory]
    [InlineData(255)]
    [InlineData(256)]
    [InlineData(257)]
    [InlineData(511)]
    [InlineData(512)]
    [InlineData(513)]
    [InlineData(4096)]
    [InlineData(100000)]
    public void Byte_Offsets_And_Owned_Copy_Survive_Unicode_And_Pooling(int length)
    {
        const string asciiSuffix = "+Chrome/123.45";
        AssertParity(new string('x', length - asciiSuffix.Length) + asciiSuffix);
        const string prefix = "忽略 \t\u2003";
        const string suffix = "é🚀+Chrome/123.45+Electron/33.0.0-beta.5";
        string header = new string('x', length - Encoding.UTF8.GetByteCount(suffix)) + suffix;
        AssertParity(header);
        byte[] buffer = Encoding.UTF8.GetBytes(prefix + header + "\u00a0 end");
        ReadOnlySpan<byte> input = buffer.AsSpan("忽略"u8.Length, buffer.Length - "忽略"u8.Length - "end"u8.Length);
        HttpUserAgentUtf8Information result = HttpUserAgentParser.ParseUtf8(input);
        Assert.True(buffer.AsSpan().Overlaps(result.UserAgent, out int start));
        Assert.Equal(Encoding.UTF8.GetByteCount(prefix), start);
        Assert.Equal(length, result.UserAgent.Length);
        Assert.True(buffer.AsSpan().Overlaps(result.Version, out int browser));
        Assert.Equal(start + length - "123.45+Electron/33.0.0-beta.5"u8.Length, browser);
        Assert.True(result.Version.SequenceEqual("123.45"u8));
        Assert.Equal(HttpUserAgentHost.Electron, result.GetHost(out ReadOnlySpan<byte> electron));
        Assert.True(buffer.AsSpan().Overlaps(electron, out int host));
        Assert.Equal(start + length - "33.0.0-beta.5"u8.Length, host);
        HttpUserAgentInformation copy = result.ToHttpUserAgentInformation();
        Array.Fill(buffer, (byte)'!');
        Assert.Equal(HttpUserAgentParser.Parse(header), copy);
    }

    [Theory]
    [InlineData(227, "東", "+Chrome/1", true)]
    [InlineData(228, "東", "+Chrome/1", false)]
    [InlineData(113, "🚀", "+Chrome/12", true)]
    [InlineData(114, "🚀", "+Chrome/12", false)]
    [InlineData(492, "東", "", false)]
    public void Multibyte_Headers_Use_The_Stack_When_They_Fit(int count, string token, string suffix, bool fitsBoth)
    {
        string header = new string('界', 20) + string.Concat(Enumerable.Repeat(token, count)) + suffix;
        byte[] bytes = Encoding.UTF8.GetBytes(header);
        Assert.True(bytes.Length > Utf8Header.StackSize);
        Span<char> scratch = stackalloc char[Utf8Header.StackSize];
        using Utf8Header decoded = new(bytes, scratch);
        Assert.True(decoded.Text.Overlaps(scratch));
        Assert.True(decoded.Text.SequenceEqual(header));
        Assert.Equal(fitsBoth, decoded.Spare.Length >= decoded.Text.Length);
        AssertParity(header);
    }

    [Fact]
    public void Version_Offsets_Identify_The_Winning_Product_Even_When_Digits_Repeat()
    {
        ReadOnlySpan<byte> header = " \u2003東京+Ignored/12.3+Chrome/12.3+Edg/12.3+Electron/12.3\u00a0 "u8;
        HttpUserAgentUtf8Information parsed = HttpUserAgentParser.ParseUtf8(header);
        Assert.Equal("Edge", parsed.Name);
        Assert.True(header.Overlaps(parsed.Version, out int browser));
        Assert.Equal(header.IndexOf("Edg/"u8) + "Edg/"u8.Length, browser);
        Assert.Equal(HttpUserAgentHost.Electron, parsed.GetHost(out ReadOnlySpan<byte> version));
        Assert.True(header.Overlaps(version, out int host));
        Assert.Equal(header.IndexOf("Electron/"u8) + "Electron/"u8.Length, host);
    }

    [Fact]
    public void Iis_Buffer_Size_Respects_The_Array_Length_Limit()
    {
        int limit = Array.MaxLength / 2;
        Assert.Equal(limit * 2, Utf8Header.GetIisBufferSize(limit));
        Assert.Equal(limit + 1, Utf8Header.GetIisBufferSize(limit + 1));
        Assert.Equal(Array.MaxLength, Utf8Header.GetIisBufferSize(Array.MaxLength));
    }

    [Fact]
    public void Strict_Decoding_Rejects_Malformed_Bytes_Even_When_The_Character_Count_Fits()
    {
        byte[] bytes = [.. Encoding.UTF8.GetBytes(new string('東', 200)), 0xF0, 0x9F];
        Assert.Throws<ArgumentException>("userAgent", () => { HttpUserAgentParser.ParseUtf8(bytes); });
    }

    [Theory]
    [InlineData("80")]
    [InlineData("C0AF")]
    [InlineData("EDA080")]
    [InlineData("F4908080")]
    [InlineData("F09F92")]
    [InlineData("E228A1")]
    public void Rejects_Malformed_Sequences_Even_After_A_Known_Robot(string hex)
    {
        byte[] invalid = Convert.FromHexString(hex);
        foreach (int padding in new[] { 0, 1000 })
        {
            byte[] bytes = [.. "Googlebot/2.1"u8, .. new byte[padding], .. invalid];
            Assert.Throws<ArgumentException>("userAgent", () => { HttpUserAgentParser.ParseUtf8(bytes); });
        }
    }

    [Fact]
    public void Stack_And_Default_Input_Are_Supported()
    {
        Span<byte> header = stackalloc byte[10];
        "Firefox/99"u8.CopyTo(header);
        ReadOnlySpan<byte> version = HttpUserAgentParser.ParseUtf8(header).Version;
        Assert.True(header.Overlaps(version, out int offset));
        Assert.Equal(8, offset);
        Assert.Equal(HttpUserAgentParser.Parse(string.Empty), HttpUserAgentParser.ParseUtf8(default).ToHttpUserAgentInformation());
    }
}
