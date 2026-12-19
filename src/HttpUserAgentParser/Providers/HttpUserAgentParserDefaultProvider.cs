// Copyright © https://myCSharp.de - all rights reserved

namespace MyCSharp.HttpUserAgentParser.Providers;

/// <summary>
/// Simple parse provider
/// </summary>
public class HttpUserAgentParserDefaultProvider : IHttpUserAgentParserProvider
{
    private readonly HttpUserAgentRobotSet? _robots;

    /// <summary>Uses the current process-wide robot rules on each parse.</summary>
    public HttpUserAgentParserDefaultProvider() { }

    /// <summary>Uses the supplied immutable rules for this provider's lifetime.</summary>
    /// <remarks>Protected so dependency injection never selects it implicitly. Use <see cref="Create"/>.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="robots"/> is null.</exception>
    protected HttpUserAgentParserDefaultProvider(HttpUserAgentRobotSet robots)
        => _robots = robots ?? throw new ArgumentNullException(nameof(robots));

    /// <summary>Creates a provider that uses the supplied immutable rules for its lifetime.</summary>
    /// <remarks>The provider ignores later <see cref="HttpUserAgentStatics.SetRobots"/> calls.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="robots"/> is null.</exception>
    public static HttpUserAgentParserDefaultProvider Create(HttpUserAgentRobotSet robots) => new(robots);

    /// <inheritdoc/>
    public HttpUserAgentInformation Parse(string userAgent)
        => HttpUserAgentParser.Parse(userAgent, _robots ?? HttpUserAgentRules.RobotSet);

    /// <summary>Parses a header with this provider's rules, without materializing the trimmed header or browser version.</summary>
    /// <remarks>
    /// The result borrows <paramref name="userAgent"/>. Keep its storage unchanged until the result is
    /// no longer needed, or use <see cref="HttpUserAgentSpanInformation.ToHttpUserAgentInformation"/> to retain a copy.
    /// Headers longer than 512 trimmed characters containing '+' may rent a temporary decoding buffer.
    /// </remarks>
    public HttpUserAgentSpanInformation ParseSpan(ReadOnlySpan<char> userAgent)
        => HttpUserAgentParser.ParseSpan(userAgent, _robots ?? HttpUserAgentRules.RobotSet);

    /// <summary>Parses UTF-8 bytes with this provider's robot rules. The result borrows the input.</summary>
    /// <inheritdoc cref="HttpUserAgentParser.ParseUtf8(ReadOnlySpan{byte})"/>
    public HttpUserAgentUtf8Information ParseUtf8(ReadOnlySpan<byte> userAgent)
        => HttpUserAgentParser.ParseUtf8(userAgent, _robots ?? HttpUserAgentRules.RobotSet);
}
