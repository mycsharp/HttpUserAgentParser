// Copyright © https://myCSharp.de - all rights reserved

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace MyCSharp.HttpUserAgentParser.Generator.UnitTests;

public sealed class RuleGeneratorTests
{
    private const string Valid = """
        [Platforms]
        Nt|nt 1.0|NT|Windows|2
        Linux|linux|Linux|Linux|1
        [Browsers]
        Edg|Edge||2
        Edge|Edge||1
        Opera|Opera|Version/|3:Opera.*?Version|4
        Version/|Safari|Version/|5:Version|requires=Safari/
        """;

    private sealed class Input(string? text, string path = "UserAgent.rules") : AdditionalText
    {
        public override string Path => path;
        public override SourceText? GetText(CancellationToken cancellationToken = default)
            => text is null ? null : SourceText.From(text, Encoding.UTF8);
    }

    private static GeneratorDriver Driver(params AdditionalText[] files)
        => CSharpGeneratorDriver.Create([new RuleGenerator().AsSourceGenerator()], additionalTexts: files,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    private static CSharpCompilation Compilation()
        => CSharpCompilation.Create("Rules", [CSharpSyntaxTree.ParseText("enum HttpUserAgentPlatformType { Windows, Linux }", cancellationToken: TestContext.Current.CancellationToken)]);

    private static GeneratorRunResult Run(string text, string path = "UserAgent.rules")
        => Assert.Single(Driver(new Input(text, path)).RunGenerators(Compilation(), TestContext.Current.CancellationToken).GetRunResult().Results);

    private static string Source(GeneratorRunResult result, string name)
        => result.GeneratedSources.Single(s => string.Equals(s.HintName, name + "Rules.g.cs", StringComparison.Ordinal)).SourceText.ToString();

    [Fact]
    public void Emission_Preserves_Both_Orders_Aliases_And_Explicit_Patterns()
    {
        GeneratorRunResult result = Run(Valid);
        Assert.Empty(result.Diagnostics);
        string platforms = Source(result, "Platform");
        Assert.Contains("Nt = 2", platforms, StringComparison.Ordinal);
        Assert.Contains(@"nt\\ 1\\.0", platforms, StringComparison.Ordinal);
        Assert.True(platforms.IndexOf("Platforms[1]", StringComparison.Ordinal) < platforms.IndexOf("Platforms[0]", StringComparison.Ordinal));
        string browsers = Source(result, "Browser");
        Assert.Contains("(\"Opera\", \"Opera\", \"Version/\")", browsers, StringComparison.Ordinal);
        Assert.Contains("Opera.*?Version.*?([0-9", browsers, StringComparison.Ordinal);
        Assert.Contains("3 => \"Safari/\"", browsers, StringComparison.Ordinal);
        Assert.Contains("{ Browser4(), \"Opera\" }", browsers, StringComparison.Ordinal);
        Assert.True(browsers.IndexOf("(\"Edge\", \"Edg\",", StringComparison.Ordinal) < browsers.IndexOf("(\"Edge\", \"Edge\",", StringComparison.Ordinal));
        Assert.True(browsers.IndexOf("{ Browser1()", StringComparison.Ordinal) < browsers.IndexOf("{ Browser2()", StringComparison.Ordinal));
    }

    [Fact]
    public void Output_Is_Independent_Of_File_Path_Line_Endings_And_Comments()
    {
        GeneratorRunResult first = Run(Valid.ReplaceLineEndings("\r\n"), "one/UserAgent.rules");
        GeneratorRunResult second = Run("# note\n" + Valid.ReplaceLineEndings("\n"), "two/UserAgent.rules");
        Assert.Empty(first.Diagnostics);
        Assert.Empty(second.Diagnostics);
        Assert.Equal(Source(first, "Browser"), Source(second, "Browser"));
        Assert.Equal(Source(first, "Platform"), Source(second, "Platform"));
    }

    [Theory]
    [InlineData("[Platforms]", "incomplete", "HUA001")]
    [InlineData("[Platforms]", "1abc|test|Test|Linux|8", "HUA001")]
    [InlineData("[Platforms]", "None|test|Test|Linux|8", "HUA001")]
    [InlineData("[Platforms]", "value__|test|Test|Linux|8", "HUA001")]
    [InlineData("[Platforms]", "HttpUserAgentPlatformRegexId|test|Test|Linux|8", "HUA001")]
    [InlineData("[Platforms]", "Value||Test|Linux|8", "HUA001")]
    [InlineData("[Platforms]", "Value|test||Linux|8", "HUA001")]
    [InlineData("[Platforms]", "Value|test|Test|1bad|8", "HUA001")]
    [InlineData("[Platforms]", "Value|test|Test|Linux|NaN", "HUA001")]
    [InlineData("[Browsers]", "New|One|", "HUA001")]
    [InlineData("[Browsers]", "New|||8", "HUA001")]
    [InlineData("[Browsers]", "New|One||requires=Token", "HUA001")]
    [InlineData("[Platforms]", "class|test|Test|Linux|8", "HUA001")]
    [InlineData("[Platforms]", "Value|test|Test|Missing|8", "HUA001")]
    [InlineData("[Platforms]", "Value|test|Test|Linux|256", "HUA001")]
    [InlineData("[Platforms]", "Value|test|Test|Linux|8|typo", "HUA001")]
    [InlineData("[Platforms]", "Value|LINUX|Test|Linux|8", "HUA002")]
    [InlineData("[Platforms]", "Linux|other|Test|Linux|8", "HUA002")]
    [InlineData("[Platforms]", "Other|other|Test|Linux|2", "HUA002")]
    [InlineData("[Platforms]", "Other|TinyLinux|Other|Linux|8", "HUA003")]
    [InlineData("[Browsers]", "|One||8", "HUA001")]
    [InlineData("[Browsers]", "New|One||0", "HUA001")]
    [InlineData("[Browsers]", "New|One||8:[", "HUA001")]
    [InlineData("[Browsers]", "New|One||8:(New)", "HUA001")]
    [InlineData("[Browsers]", "New|One||8:(?<1>New)", "HUA001")]
    [InlineData("[Browsers]", "New|One||8:(?n)New", "HUA001")]
    [InlineData("[Browsers]", "New|One||8|requires=", "HUA001")]
    [InlineData("[Browsers]", "EDGE|Alias||8", "HUA002")]
    [InlineData("[Browsers]", "New|One||1", "HUA002")]
    [InlineData("[Browsers]", "New|One||8:Edge", "HUA002")]
    [InlineData("[Browsers]", "New|One||8:edge", "HUA002")]
    [InlineData("[Browsers]", "Other+Edge|Other||8", "HUA003")]
    [InlineData("[Browsers]", "Other;Edge|Other||8", "HUA003")]
    [InlineData("[Browsers]", "Other Edge|Other||8", "HUA003")]
    [InlineData("[Browsers]", "Edge/Vendor|Other||8", "HUA003")]
    public void Diagnostics_Point_At_The_Faulty_Rule(string section, string entry, string id)
    {
        string input = Valid + "\n" + section + "\n" + entry;
        Diagnostic error = Assert.Single(Run(input).Diagnostics);
        Assert.Equal(id, error.Id);
        Assert.Equal(DiagnosticSeverity.Error, error.Severity);
        Assert.Equal("UserAgent.rules", error.Location.GetLineSpan().Path);
        Assert.Equal(entry, input.Substring(error.Location.SourceSpan.Start, error.Location.SourceSpan.Length));
    }

    [Theory]
    [InlineData("nt 1.0", "nt 1.0.2", false)]
    [InlineData("ppc", "ppc mac", true)]
    [InlineData("gnu", "gnu/linux", true)]
    [InlineData("gnu", "debian gnu", true)]
    public void Guaranteed_Boundary_Shadows_Specific_Platform(string first, string second, bool product)
    {
        string flag = product ? "|product" : "";
        string input = $"[Platforms]\nFirst|{first}|A|Linux|1{flag}\nSecond|{second}|B|Linux|2{flag}\n[Browsers]\nEdg|Edge||1";
        Assert.Equal("HUA003", Assert.Single(Run(input).Diagnostics).Id);
    }

    [Fact]
    public void Conditional_Overlaps_And_Distinct_Regex_Escapes_Are_Allowed()
    {
        string input = Valid + """

            [Platforms]
            Other|nt 1.00|Other|Windows|3
            Short|gnu|GNU|Linux|4|product
            Long|gnutella|Gnutella|Linux|5
            Embedded|notgnu|Other|Linux|6|product
            Suffix|test nt 1.0|Other|Windows|7
            [Browsers]
            Edge/Vendor Extra|Other||8
            Digit|Digit||6:\d
            NonDigit|NonDigit||7:\D
            """;
        Assert.Empty(Run(input).Diagnostics);
    }

    [Fact]
    public void Missing_Duplicate_Or_Unreadable_Input_Is_Diagnosed()
    {
        foreach (GeneratorDriver driver in new[] { Driver(), Driver(new Input(null)), Driver(new Input(Valid), new Input(Valid)) })
        {
            Assert.Equal("HUA001", Assert.Single(driver.RunGenerators(Compilation(), TestContext.Current.CancellationToken).GetRunResult().Diagnostics).Id);
        }

        Assert.Equal("HUA001", Assert.Single(Run("# empty").Diagnostics).Id);
        Assert.Equal("HUA001", Assert.Single(Run("outside section\n" + Valid).Diagnostics).Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Table_Comparison_Ignores_Source_Locations_And_Handles_Missing_Inputs(bool platforms)
    {
        RuleGenerator.TableComparer comparer = new(platforms);
        CancellationToken token = TestContext.Current.CancellationToken;
        RuleCatalog first = RuleCatalog.Read([new Input(Valid)], token);
        RuleCatalog second = RuleCatalog.Read([new Input("# comment\n" + Valid)], token);

        Assert.True(comparer.Equals(null, null));
        Assert.False(comparer.Equals(first, null));
        Assert.False(comparer.Equals(null, first));
        Assert.True(comparer.Equals(first, second));
        Assert.Equal(comparer.GetHashCode(first), comparer.GetHashCode(second));
    }

    [Fact]
    public void Incremental_Edits_Invalidate_Only_The_Affected_Output()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        CSharpCompilation compilation = Compilation();
        Input input = new(Valid);
        GeneratorDriver driver = Driver(input).RunGenerators(compilation, token);
        driver = driver.RunGenerators(compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("class Unrelated {}", cancellationToken: token)), token);
        GeneratorRunResult unchanged = Assert.Single(driver.GetRunResult().Results);
        Assert.Equal(IncrementalStepRunReason.Cached, Reason(unchanged, "ReadRules"));

        Input changed = new(Valid + "\nNew|New Browser||6");
        driver = driver.ReplaceAdditionalText(input, changed).RunGenerators(compilation, token);
        GeneratorRunResult edited = Assert.Single(driver.GetRunResult().Results);
        Assert.Empty(edited.Diagnostics);
        Assert.Equal(IncrementalStepRunReason.Modified, Reason(edited, "BrowserRules"));
        Assert.Equal(IncrementalStepRunReason.Cached, Reason(edited, "PlatformRules"));
        Assert.Contains("New Browser", Source(edited, "Browser"), StringComparison.Ordinal);
        Assert.Equal(Source(unchanged, "Platform"), Source(edited, "Platform"));

        Input platformEdit = new(Valid.Replace("nt 1.0", "nt 1.1", StringComparison.Ordinal) + "\nNew|New Browser||6");
        driver = driver.ReplaceAdditionalText(changed, platformEdit).RunGenerators(compilation, token);
        GeneratorRunResult updated = Assert.Single(driver.GetRunResult().Results);
        Assert.Equal(IncrementalStepRunReason.Modified, Reason(updated, "PlatformRules"));
        Assert.Equal(IncrementalStepRunReason.Cached, Reason(updated, "BrowserRules"));

        Input shifted = new("# moved\n" + Valid.Replace("nt 1.0", "nt 1.1", StringComparison.Ordinal) + "\nNew|New Browser||6");
        driver = driver.ReplaceAdditionalText(platformEdit, shifted).RunGenerators(compilation, token);
        GeneratorRunResult moved = Assert.Single(driver.GetRunResult().Results);
        Assert.Equal(IncrementalStepRunReason.Cached, Reason(moved, "PlatformRules"));
        Assert.Equal(IncrementalStepRunReason.Cached, Reason(moved, "BrowserRules"));

        Input broken = new(Valid + "\nEdg|Conflict||6");
        driver = driver.ReplaceAdditionalText(shifted, broken).RunGenerators(compilation, token);
        Assert.Equal("HUA002", Assert.Single(driver.GetRunResult().Diagnostics).Id);
        driver = driver.ReplaceAdditionalText(broken, input).RunGenerators(compilation, token);
        Assert.Empty(driver.GetRunResult().Diagnostics);
        Assert.Equal(Source(unchanged, "Browser"), Source(Assert.Single(driver.GetRunResult().Results), "Browser"));
    }

    private static IncrementalStepRunReason Reason(GeneratorRunResult result, string step)
        => Assert.Single(Assert.Single(result.TrackedSteps[step]).Outputs).Reason;
}
