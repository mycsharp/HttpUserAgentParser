// Copyright © https://myCSharp.de - all rights reserved

global using BrowserPattern = (int Order, string Pattern, string Name);
global using BrowserRule = (string Token, string Name, string Version, string? Required);
global using PlatformRule = (string Id, string Token, string Name, string Family, int Order, bool Product, int Index, Microsoft.CodeAnalysis.Location Location);

using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace MyCSharp.HttpUserAgentParser.Generator;

internal sealed class RuleCatalog
{
    private static readonly DiagnosticDescriptor s_invalid = Error("HUA001", "Invalid parser rule");
    private static readonly DiagnosticDescriptor s_duplicate = Error("HUA002", "Duplicate rule key");
    private static readonly DiagnosticDescriptor s_shadowed = Error("HUA003", "Unreachable rule");
    // Keep in sync with HttpUserAgentParser.ProductTokenDelimiters.
    private const string Delimiters = " \t;(),+";
    private const string VersionCapture = @".*?([0-9\.]+)";

    internal List<Diagnostic> Diagnostics { get; } = [];
    internal List<PlatformRule> Platforms { get; } = [];
    internal List<BrowserRule> Browsers { get; } = [];
    internal List<BrowserPattern> Patterns { get; } = [];

    private static DiagnosticDescriptor Error(string id, string title)
        => new(id, title, "{0}", "UserAgentRules", DiagnosticSeverity.Error, isEnabledByDefault: true);

    private void Report(DiagnosticDescriptor descriptor, Location location, string message)
        => Diagnostics.Add(Diagnostic.Create(descriptor, location, message));

    internal static RuleCatalog Read(ImmutableArray<AdditionalText> files, CancellationToken cancellation)
    {
        RuleCatalog result = new();
        if (files.Length != 1 || files[0].GetText(cancellation) is not { } text)
        {
            result.Report(s_invalid, Location.None, "Include exactly one readable UserAgent.rules as an AdditionalFile.");
            return result;
        }

        string path = files[0].Path;
        string section = "";
        foreach (TextLine line in text.Lines)
        {
            cancellation.ThrowIfCancellationRequested();
            string value = line.ToString().Trim();
            if (value.Length == 0 || value[0] == '#')
            {
                continue;
            }

            Location location = Location.Create(path, line.Span, text.Lines.GetLinePositionSpan(line.Span));
            if (value is "[Platforms]" or "[Browsers]")
            {
                section = value;
                continue;
            }

            string[] fields = value.Split('|');
            for (int i = 0; i < fields.Length; i++)
            {
                fields[i] = fields[i].Trim();
            }

            switch (section)
            {
                case "[Platforms]": result.AddPlatform(fields, location); break;
                case "[Browsers]": result.AddBrowser(fields, location); break;
                default: result.Report(s_invalid, location, "Start with [Platforms] or [Browsers]."); break;
            }
        }

        if (result.Diagnostics.Count == 0 && (result.Platforms.Count == 0 || result.Browsers.Count == 0))
        {
            result.Report(s_invalid, Location.Create(path, default, default(LinePositionSpan)),
                "Both [Platforms] and [Browsers] must contain rules.");
        }

        return result;
    }

    private static bool Identifier(string text)
        => SyntaxFacts.IsValidIdentifier(text) && SyntaxFacts.GetKeywordKind(text) == SyntaxKind.None;

    private static bool Order(string text, out int order)
        => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out order) && order > 0;

    private void AddPlatform(string[] fields, Location location)
    {
        if (fields.Length is not (5 or 6) || !Identifier(fields[0]) || fields[0] is "None" or "value__" or "HttpUserAgentPlatformRegexId"
            || fields[1].Length == 0 || fields[2].Length == 0 || !Identifier(fields[3])
            || !Order(fields[4], out int order) || order > byte.MaxValue
            || (fields.Length == 6 && !string.Equals(fields[5], "product", StringComparison.Ordinal)))
        {
            Report(s_invalid, location, "Expected ID|token|name|platform type|order (1-255), optionally followed by |product.");
            return;
        }

        string token = fields[1];
        foreach (PlatformRule earlier in Platforms)
        {
            if (earlier.Order == order || Same(earlier.Id, fields[0]) || Same(earlier.Token, token))
            {
                Report(s_duplicate, location, $"Platform ID, token or order duplicates '{earlier.Id}' ({earlier.Token}).");
                return;
            }

            if (ShadowsPlatform(earlier.Token, earlier.Product, token, fields.Length == 6))
            {
                Shadowed(location, earlier.Token, token);
                return;
            }
        }

        Platforms.Add((fields[0], token, fields[2], fields[3], order, fields.Length == 6, Platforms.Count, location));
    }

    private static bool ShadowsPlatform(string earlier, bool earlierProduct, string token, bool product)
    {
        int start = token.IndexOf(earlier, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return false;
        }

        int end = start + earlier.Length;
        if (earlierProduct)
        {
            // Only assume an outer boundary if the later rule also requires it.
            return (start == 0 ? product : Delimiters.IndexOf(token[start - 1]) >= 0)
                && (end == token.Length ? product : token[end] == '/' || Delimiters.IndexOf(token[end]) >= 0);
        }

        return earlier[earlier.Length - 1] is not (>= '0' and <= '9')
            || (end == token.Length ? product : token[end] is not (>= '0' and <= '9'));
    }

    private void AddBrowser(string[] fields, Location location)
    {
        if (fields.Length < 4 || fields[0].Length == 0 || fields[1].Length == 0)
        {
            Report(s_invalid, location, "Expected detection token|name|version token (may be empty)|order[:pattern prefix].");
            return;
        }

        int end = fields.Length;
        const string requires = "requires=";
        string? required = null;
        if (fields[end - 1].StartsWith(requires, StringComparison.Ordinal))
        {
            required = fields[--end].Substring(requires.Length).Trim();
            if (end < 4 || required.Length == 0)
            {
                Report(s_invalid, location, "A required product needs a token after requires= and a preceding compatibility order.");
                return;
            }
        }

        string token = fields[0];
        foreach (BrowserRule earlier in Browsers)
        {
            if (Same(earlier.Token, token))
            {
                Report(s_duplicate, location, $"Browser token '{token}' already belongs to '{earlier.Name}'.");
                return;
            }

            // Both rules read a slash version. Edg vs Edge and Chrome vs HeadlessChrome are not conflicts.
            if (earlier.Required is null && earlier.Version.Length == 0 && fields[2].Length == 0
                && ShadowsBrowser(earlier.Token, token))
            {
                Shadowed(location, earlier.Token, token);
                return;
            }
        }

        Browsers.Add((token, fields[1], fields[2], required));
        for (int i = 3; i < end; i++)
        {
            AddPattern(fields[i], token, fields[1], location);
        }
    }

    private static bool ShadowsBrowser(string earlier, string token)
    {
        int difference = token.Length - earlier.Length;
        if (difference <= 0)
        {
            return false;
        }

        if (Delimiters.IndexOf(token[difference - 1]) >= 0 && token.EndsWith(earlier, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (token[earlier.Length] != '/' || !token.StartsWith(earlier, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        for (int i = earlier.Length + 1; i < token.Length; i++)
        {
            if (Delimiters.IndexOf(token[i]) >= 0)
            {
                return false;
            }
        }

        return true;
    }

    private void AddPattern(string mapping, string token, string name, Location location)
    {
        int colon = mapping.IndexOf(':');
        if (!Order(colon < 0 ? mapping : mapping.Substring(0, colon), out int order) || colon == mapping.Length - 1)
        {
            Report(s_invalid, location, "Use a positive compatibility order and optional :pattern prefix.");
            return;
        }

        string prefix = colon < 0 ? Regex.Escape(token).Replace(@"\ ", " ") : mapping.Substring(colon + 1);
        string pattern = prefix + VersionCapture;
        // Regex syntax is case sensitive even under IgnoreCase (for example \d versus \D).
        StringComparison comparison = prefix.IndexOf('\\') >= 0 || prefix.IndexOf('(') >= 0
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;
        if (Patterns.Any(p => p.Order == order || string.Equals(p.Pattern, pattern, comparison)))
        {
            Report(s_duplicate, location, $"Browser compatibility order or pattern '{mapping}' is already in use.");
            return;
        }

        if (colon >= 0)
        {
            try
            {
                const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
                TimeSpan timeout = TimeSpan.FromSeconds(1);
                // An explicit (?<1>...) can reuse the number assigned to the appended version group.
                if (new Regex(prefix, options, timeout).GetGroupNumbers().Length != 1
                    || new Regex(pattern, options, timeout).GetGroupNumbers().Length != 2)
                {
                    Report(s_invalid, location, "The pattern prefix must not capture groups. Group 1 is reserved for the version.");
                    return;
                }
            }
            catch (ArgumentException)
            {
                Report(s_invalid, location, $"Invalid compatibility pattern prefix '{prefix}'.");
                return;
            }
        }

        Patterns.Add((order, pattern, name));
    }

    internal IEnumerable<Diagnostic> ValidateFamilies(IReadOnlyCollection<string> families)
    {
        foreach (PlatformRule p in Platforms)
        {
            if (!families.Contains(p.Family, StringComparer.Ordinal))
            {
                yield return Diagnostic.Create(s_invalid, p.Location, $"Unknown HttpUserAgentPlatformType '{p.Family}'.");
            }
        }
    }

    private void Shadowed(Location location, string earlier, string token)
        => Report(s_shadowed, location, $"Move '{token}' before '{earlier}', which would match it first.");

    private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
