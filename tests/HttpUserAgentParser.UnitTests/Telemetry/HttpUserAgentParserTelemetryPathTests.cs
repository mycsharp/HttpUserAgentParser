// Copyright © https://myCSharp.de - all rights reserved

using System.Diagnostics.Metrics;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using MyCSharp.HttpUserAgentParser.DependencyInjection;
using MyCSharp.HttpUserAgentParser.Providers;
using MyCSharp.HttpUserAgentParser.Telemetry;
using MyCSharp.HttpUserAgentParser.TestHelpers;
using Xunit;

namespace MyCSharp.HttpUserAgentParser.UnitTests.Telemetry;

/// <summary>
/// Covers every telemetry state of the parser and the cached provider explicitly,
/// instead of relying on the order in which other tests switch telemetry on or off.
/// </summary>
[Collection(TelemetryCollection.Name)]
public sealed class HttpUserAgentParserTelemetryPathTests : IDisposable
{
    private const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Safari/537.36";
    private const string Padding50 = "padding-padding-padding-padding-padding-padding-12";
    private const string LongPadding = Padding50 + Padding50 + Padding50 + Padding50 + Padding50 + Padding50;

    public HttpUserAgentParserTelemetryPathTests() => HttpUserAgentParserTelemetry.ResetForTests();

    public void Dispose() => HttpUserAgentParserTelemetry.ResetForTests();

    [Fact]
    public void Disabled_Telemetry_Parses_Without_Instrumentation()
    {
        Assert.False(HttpUserAgentParserTelemetry.IsEnabled);

        AssertParsesAndCaches();
    }

    [Fact]
    public void Span_Parsing_Reports_One_Request_And_Duration_Even_When_Copied()
    {
        using Meter meter = new("test.span");
        using MeterTestListener listener = new("test.span");
        HttpUserAgentParserTelemetry.EnableMeters(meter);
        Assert.Equal("Chrome", HttpUserAgentParser.ParseSpan(UserAgent).ToHttpUserAgentInformation().Name);
        Assert.Single(listener.InstrumentNames, static name => string.Equals(name, "parse.requests", StringComparison.Ordinal));
        Assert.Single(listener.InstrumentNames, static name => string.Equals(name, "parse.duration", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(UserAgent)]
    [InlineData("  Mozilla/5.0+Chrome/130.0  ")]
    [InlineData("Googlebot/2.1")]
    [InlineData("GPTBot/1.0")]
    [InlineData("custom-client/1.0")]
    public void Warm_Span_Parsing_Allocates_No_Managed_Memory(string header)
    {
        Assert.False(HttpUserAgentParserTelemetry.IsEnabled);
        HttpUserAgentSpanInformation expected = HttpUserAgentParser.ParseSpan(header);
        int matches = 0;
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 256; i++)
        {
            HttpUserAgentSpanInformation result = HttpUserAgentParser.ParseSpan(header);
            if (result.Type == expected.Type && result.RobotCategory == expected.RobotCategory
                && ReferenceEquals(result.RobotOperator, expected.RobotOperator))
            {
                matches++;
            }
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(256, matches);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Utf8_Copies_And_On_Demand_Queries_Do_Not_Report_Another_Parse()
    {
        using Meter meter = new("test.utf8");
        using MeterTestListener listener = new("test.utf8");
        HttpUserAgentParserTelemetry.EnableMeters(meter);
        HttpUserAgentUtf8Information result = HttpUserAgentParser.ParseUtf8("Chrome/123 Electron/33.0.0"u8);
        Assert.Equal(HttpUserAgentHost.Electron, result.GetHost());
        Assert.Equal("Chrome", result.ToHttpUserAgentInformation().Name);
        Assert.Single(listener.InstrumentNames, static name => string.Equals(name, "parse.requests", StringComparison.Ordinal));
        Assert.Single(listener.InstrumentNames, static name => string.Equals(name, "parse.duration", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(UserAgent)]
    [InlineData("  東京+Chrome/130.0  ")]
    [InlineData("GPTBot/1.0")]
    [InlineData("custom-client/1.0")]
    // Both copies of a long IIS header do not fit into the stack buffer and use a pooled array.
    [InlineData("Mozilla/5.0+(Linux;+Android+14;+Pixel+8;+wv)+" + LongPadding + "+Chrome/125.0+Mobile+Safari/537.36")]
    [InlineData("東京+Chrome/128.0+" + LongPadding + "+Electron/32.2.3")]
    public void Warm_Utf8_Parsing_Allocates_No_Managed_Memory(string header)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(header);
        HttpUserAgentUtf8Information expected = HttpUserAgentParser.ParseUtf8(bytes);
        HttpUserAgentHost host = expected.GetHost();
        HttpUserAgentDeviceCategory device = expected.GetDeviceCategory();
        int matches = 0;
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 256; i++)
        {
            HttpUserAgentUtf8Information result = HttpUserAgentParser.ParseUtf8(bytes);
            if (result.Type == expected.Type && result.Version.SequenceEqual(expected.Version)
                && result.GetHost() == host && result.GetDeviceCategory() == device)
            {
                matches++;
            }
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(256, matches);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Counters_Without_Listener_Do_Not_Measure_Duration()
    {
        new HttpUserAgentParserDependencyInjectionOptions(new ServiceCollection()).WithTelemetry();

        Assert.True(HttpUserAgentParserTelemetry.IsEnabled);
        Assert.False(HttpUserAgentParserTelemetry.ShouldMeasureParseDuration);

        AssertParsesAndCaches();
    }

    [Fact]
    public void Meters_Without_Duration_Listener_Do_Not_Measure_Duration()
    {
        new HttpUserAgentParserDependencyInjectionOptions(new ServiceCollection()).WithMeterTelemetry();

        Assert.True(HttpUserAgentParserTelemetry.IsEnabled);
        Assert.False(HttpUserAgentParserTelemetry.ShouldMeasureParseDuration);

        AssertParsesAndCaches();
    }

    [Theory]
    [InlineData("cache.miss", 1)] // The listener sees the inserted entry.
    [InlineData("parse.requests", 2)] // The nested parse wins the insertion before the outer one returns.
    public void Reentrant_Parse_Only_Adds_One_Cache_Entry(string instrumentName, int expectedEvents)
    {
        using Meter meter = new("test.cache.miss");
        HttpUserAgentParserCachedProvider provider = new();
        using MeterListener listener = new()
        {
            InstrumentPublished = (instrument, target) =>
            {
                if (instrument.Meter == meter && string.Equals(instrument.Name, instrumentName, StringComparison.Ordinal))
                {
                    target.EnableMeasurementEvents(instrument);
                }
            },
        };
        int events = 0;
        listener.SetMeasurementEventCallback<long>((_, _, _, _) =>
        {
            if (++events == 1)
            {
                Assert.Equal("Chrome", provider.Parse(UserAgent).Name);
            }
        });
        listener.Start();
        HttpUserAgentParserTelemetry.EnableMeters(meter);
        Assert.Equal("Chrome", provider.Parse(UserAgent).Name);
        Assert.Equal(expectedEvents, events);
        Assert.Equal(1, provider.CacheEntryCount);
    }

    [Fact]
    public void Cache_Size_Includes_Entries_Cached_Before_Telemetry_Was_Enabled()
    {
        HttpUserAgentParserCachedProvider provider = new();
        _ = provider.Parse("Chrome/17");
        _ = provider.Parse("Firefox/12");

        using Meter meter = new("test.size.late");
        long? size = null;
        using MeterListener listener = new()
        {
            InstrumentPublished = (instrument, target) =>
            {
                if (instrument.Meter == meter && string.Equals(instrument.Name, "cache.size", StringComparison.Ordinal))
                {
                    target.EnableMeasurementEvents(instrument);
                }
            },
        };
        listener.SetMeasurementEventCallback<long>((_, value, _, _) => size = value);
        listener.Start();

        new HttpUserAgentParserDependencyInjectionOptions(new ServiceCollection()).WithMeterTelemetry(meter);
        _ = provider.Parse("Chrome/17"); // hit
        listener.RecordObservableInstruments();

        // Providers of tests running in parallel may add to the size.
        Assert.True(size >= 2, $"cache.size: {size}");
        GC.KeepAlive(provider);
    }

    [Fact]
    public void Meters_Use_The_Last_Registered_Meter()
    {
        HttpUserAgentParserDependencyInjectionOptions options = new(new ServiceCollection());

        using Meter first = new("test.first");
        using Meter second = new("test.second");
        using MeterTestListener firstListener = new("test.first");
        using MeterTestListener secondListener = new("test.second");

        options.WithMeterTelemetry(first);
        _ = HttpUserAgentParser.Parse(UserAgent);
        options.WithMeterTelemetry(second);
        _ = HttpUserAgentParser.Parse(UserAgent);

        Assert.Single(firstListener.InstrumentNames, static name => string.Equals(name, "parse.requests", StringComparison.Ordinal));
        Assert.Single(secondListener.InstrumentNames, static name => string.Equals(name, "parse.requests", StringComparison.Ordinal));
    }

    [Fact]
    public void Only_The_Meter_In_Use_Reports_The_Cache_Size()
    {
        using Meter first = new("test.size.first");
        using Meter second = new("test.size.second");
        using MeterTestListener firstListener = new("test.size.first");
        using MeterTestListener secondListener = new("test.size.second");

        HttpUserAgentParserTelemetry.EnableMeters(first);
        HttpUserAgentParserTelemetry.EnableMeters(second);
        firstListener.RecordObservableInstruments();
        secondListener.RecordObservableInstruments();

        Assert.Empty(firstListener.InstrumentNames);
        Assert.Equal(new[] { "cache.size" }, secondListener.InstrumentNames, StringComparer.Ordinal);

        HttpUserAgentParserTelemetry.EnableMeters(first); // reuses the instruments of the first meter
        firstListener.RecordObservableInstruments();
        secondListener.RecordObservableInstruments();

        Assert.Equal(new[] { "cache.size" }, firstListener.InstrumentNames, StringComparer.Ordinal);
        Assert.Equal(new[] { "cache.size" }, secondListener.InstrumentNames, StringComparer.Ordinal);
    }

    [Fact]
    public void Registering_The_Same_Meter_Again_Keeps_The_Instruments()
    {
        using Meter meter = new("test.same");
        int published = 0;
        int publishedOnDefaultMeter = 0;
        using MeterListener listener = new()
        {
            InstrumentPublished = (instrument, _) =>
            {
                published += instrument.Meter == meter ? 1 : 0;
                publishedOnDefaultMeter += string.Equals(instrument.Meter.Name, HttpUserAgentParserMeters.MeterName, StringComparison.Ordinal) ? 1 : 0;
            },
        };
        listener.Start();
        publishedOnDefaultMeter = 0; // ignore instruments of earlier tests

        HttpUserAgentParserTelemetry.EnableMeters(meter);
        HttpUserAgentParserTelemetry.EnableMeters(meter);
        Assert.Equal(5, published);

        HttpUserAgentParserTelemetry.EnableMeters();
        HttpUserAgentParserTelemetry.EnableMeters();
        Assert.Equal(5, publishedOnDefaultMeter);
    }

    [Fact]
    public async Task Concurrent_Registration_Returns_After_All_Instruments_Exist()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using Meter earlier = new("test.earlier");
        ExecutionContext? captured = null;
        using Meter meter = new("test.race");
        using ManualResetEventSlim creating = new();
        using ManualResetEventSlim release = new();
        using MeterListener listener = new()
        {
            InstrumentPublished = (instrument, target) =>
            {
                if (instrument.Meter == earlier)
                {
                    captured = ExecutionContext.Capture();
                }

                if (instrument.Meter != meter)
                {
                    return;
                }

                if (string.Equals(instrument.Name, "parse.requests", StringComparison.Ordinal))
                {
                    // The first registration stops while it creates its instruments.
                    creating.Set();
                    release.Wait(TimeSpan.FromSeconds(10), cancellationToken);
                }

                target.EnableMeasurementEvents(instrument);
            },
        };
        listener.Start();

        HttpUserAgentParserTelemetry.EnableMeters(earlier);
        Assert.NotNull(captured);
        Task first = Task.Run(() => HttpUserAgentParserTelemetry.EnableMeters(meter), cancellationToken);
        Assert.True(creating.Wait(TimeSpan.FromSeconds(10), cancellationToken));
        Task second = Task.Run(() => ExecutionContext.Run(captured, _ => HttpUserAgentParserTelemetry.EnableMeters(meter), state: null), cancellationToken);

        // The second registration must not return while the instruments of the first one are incomplete.
        Assert.NotSame(second, await Task.WhenAny(second, Task.Delay(200, cancellationToken)));

        release.Set();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

        Assert.True(HttpUserAgentParserTelemetry.ShouldMeasureParseDuration);
    }

    private static void AssertParsesAndCaches()
    {
        Assert.Equal("Chrome", HttpUserAgentParser.Parse(UserAgent).Name);
        Assert.Equal("Chrome", HttpUserAgentParser.ParseSpan(UserAgent).Name);

        HttpUserAgentParserCachedProvider provider = new();
        Assert.Equal("Chrome", provider.Parse(UserAgent).Name); // miss
        Assert.Equal("Chrome", provider.Parse(UserAgent).Name); // hit
        Assert.Equal(1, provider.CacheEntryCount);
    }
}
