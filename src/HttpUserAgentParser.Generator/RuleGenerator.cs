// Copyright © https://myCSharp.de - all rights reserved

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MyCSharp.HttpUserAgentParser.Generator;

/// <summary>Produces the parser tables and compatibility APIs before the SDK regex generator runs.</summary>
[Generator(LanguageNames.CSharp)]
public sealed class RuleGenerator : IIncrementalGenerator
{
    internal sealed class TableComparer(bool platforms) : IEqualityComparer<RuleCatalog>
    {
        public bool Equals(RuleCatalog? x, RuleCatalog? y)
        {
            if (x is null || y is null)
            {
                return x == y;
            }

            return platforms
                ? x.Platforms.Select(static p => p with { Location = Location.None })
                    .SequenceEqual(y.Platforms.Select(static p => p with { Location = Location.None }))
                : x.Browsers.SequenceEqual(y.Browsers) && x.Patterns.SequenceEqual(y.Patterns);
        }

        public int GetHashCode(RuleCatalog obj) => platforms ? obj.Platforms.Count : obj.Browsers.Count;
    }

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValueProvider<RuleCatalog> catalog = context.AdditionalTextsProvider
            .Where(static file => string.Equals(Path.GetFileName(file.Path), "UserAgent.rules", StringComparison.OrdinalIgnoreCase))
            .Collect()
            .Select(static (files, cancellation) => RuleCatalog.Read(files, cancellation))
            .WithTrackingName("ReadRules");

        // A regular source output is invisible to other generators in the same compilation.
        // Compare each table before rendering it. Diagnostics still receive the latest source locations.
        IncrementalValueProvider<string> platforms = catalog.Select(static (rules, _) => rules).WithComparer(new TableComparer(platforms: true))
            .Select(static (rules, _) => RuleEmitter.Platforms(rules)).WithTrackingName("PlatformRules");
        IncrementalValueProvider<string> browsers = catalog.Select(static (rules, _) => rules).WithComparer(new TableComparer(platforms: false))
            .Select(static (rules, _) => RuleEmitter.Browsers(rules)).WithTrackingName("BrowserRules");
#pragma warning disable RSEXPERIMENTAL007 // Pinned SDK 11. Pre-compilation makes GeneratedRegex visible to the SDK generator.
        context.RegisterPreCompilationSourceOutput(platforms, static (output, source) => output.AddSource("PlatformRules.g.cs", source));
        context.RegisterPreCompilationSourceOutput(browsers, static (output, source) => output.AddSource("BrowserRules.g.cs", source));
#pragma warning restore RSEXPERIMENTAL007

        // Read the existing public enum for diagnostics only. The pre-compilation steps cannot depend on C# syntax.
        IncrementalValuesProvider<string[]> families = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is EnumDeclarationSyntax { Identifier.ValueText: "HttpUserAgentPlatformType" },
            static (syntax, _) => ((EnumDeclarationSyntax)syntax.Node).Members.Select(static m => m.Identifier.ValueText).ToArray());
        context.RegisterSourceOutput(families.Combine(catalog), static (output, pair) =>
        {
            foreach (Diagnostic diagnostic in pair.Right.ValidateFamilies(pair.Left))
            {
                output.ReportDiagnostic(diagnostic);
            }
        });

        context.RegisterSourceOutput(catalog, static (output, rules) =>
        {
            foreach (Diagnostic diagnostic in rules.Diagnostics)
            {
                output.ReportDiagnostic(diagnostic);
            }
        });
    }
}
