# Editing browser and platform rules

[UserAgent.rules](../src/HttpUserAgentParser/UserAgent.rules) is the source for the built-in browser
and platform tables. The parser tries rows in file order within each section. The positive numbers
specify the order of the public regex definitions independently of detection priority. For example, Windows Phone
has the first detection slot and public platform ID 17. Keep existing numbers when reordering detection.
`FrozenDictionary` enumeration order is unspecified.

## Format

Use one row per rule. Separate fields with `|`. Surrounding whitespace is trimmed. Empty lines
and lines starting with `#` are ignored. A field cannot contain a literal pipe or newline.

### Platforms

```text
[Platforms]
WindowsPhone|windows phone|Windows Phone|Windows|17
WindowsNt100|windows nt 10.0|Windows 10|Windows|1
CrOS|cros|ChromeOS|ChromeOS|24|product
```

Fields are the C# regex ID, detection token, display name, `HttpUserAgentPlatformType` member,
public order (1–255) and optional `product` flag. Zero is reserved for `None`.
A plain token matches a case-insensitive substring. Tokens ending in a digit reject a following
digit. The `product` flag requires product boundaries on both sides. Public patterns always
use `Regex.Escape(token)`. Platform regexes are resolved lazily by ID.

### Browsers

```text
[Browsers]
Edg|Edge||6
Opera|Opera|Version/|25:Opera.*?Version|26
Trident|Internet Explorer|rv:|29:Trident.* rv
Version/|Safari|Version/|39:Version|requires=Safari/
```

The first three fields are the detection token, display name and version token.
An empty version token uses the product's slash version. Repeating the detection token also
allows space-separated versions. A distinct version token locates a separate version, with a
fallback to the product's own version. An optional final `requires=token` field
requires a second product at a token boundary. For example, `Version/` alone cannot establish Safari.

Each intervening field defines one public mapping. A bare order uses the literal detection token
with regex metacharacters escaped. Use `order:pattern prefix` when the public regex prefix differs from the detection token.
The generator appends `.*?([0-9\.]+)` to each prefix. Leave capture group 1 for the version.
Opera publishes two patterns for a single parser rule. Several rules may share a display name.

## Diagnostics and verification

- **HUA001** identifies missing input, malformed fields, invalid patterns or unknown platform types.
- **HUA002** identifies duplicate detection tokens, platform IDs, public orders or browser patterns.
- **HUA003** identifies a rule shadowed by a higher-priority rule. Put the specific token first.
  For example, put the product rule `ppc mac` before `ppc` because a space ends the shorter product.
  A following digit keeps `nt 1.0` from matching `nt 1.00`, so both orders are valid in that case.
  The check is conservative. For example, `Edg` and `Edge` can coexist because product endings matter.

Add a catalog example for each new behavior. Update the independent compatibility and priority
expectations in [HttpUserAgentStaticsTests](../tests/HttpUserAgentParser.UnitTests/HttpUserAgentStaticsTests.cs)
when intentionally changing a published definition. Run `dotnet build -c Release` followed by
`dotnet test -c Release --no-build`. Generator tests use Roslyn's tracked steps to check reuse,
edits and recovery after diagnostics.

## Build integration

The internal [incremental generator](../src/HttpUserAgentParser.Generator/RuleGenerator.cs) reads
the additional file, emits independent platform and browser sources, and reports diagnostics
against the input lines. A rule file edit revalidates the catalog, including source locations.
Only tables whose data changed are rendered again. Comment edits reuse both outputs.
The generator emits the regex declarations during Roslyn's pre-compilation phase
so the SDK regex generator can see them in the same build. The pinned SDK uses experimental
API `RegisterPreCompilationSourceOutput` (RSEXPERIMENTAL007). Recheck this API and run the
generator and Native AOT tests when upgrading the SDK or Roslyn. The generator targets
.NET Standard 2.0 and the compiler tests run on .NET 11. The runtime packages target .NET 8–11
and ship the compiled tables and regexes without compiler dependencies.

To inspect the generated files, build the core project with
`dotnet build src/HttpUserAgentParser -c Release -f net11.0 --no-incremental -p:EmitCompilerGeneratedFiles=true`
and look under `obj/Release/net11.0/generated`.
