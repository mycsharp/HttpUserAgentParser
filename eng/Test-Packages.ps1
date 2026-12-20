# Verify the actual packages in an independent consumer, including the C# examples in the guides.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+(-[a-zA-Z0-9.-]+)?$')] [string] $Version,
    [string] $PackageDirectory = "$PSScriptRoot/../artifacts"
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = Resolve-Path "$PSScriptRoot/.."
$feed = Resolve-Path $PackageDirectory
foreach ($suffix in '', '.AspNetCore', '.MemoryCache') {
    $package = Join-Path $feed "MyCSharp.HttpUserAgentParser$suffix.$Version.nupkg"
    if (-not (Test-Path -LiteralPath $package -PathType Leaf)) { throw "Missing $package" }
}

# A fresh packages directory prevents a previously restored version from masking a bad pack.
$work = New-Item -ItemType Directory -Path "$root/artifacts/consumer-$([guid]::NewGuid())"
Push-Location $work
try {
    '<Project />' | Set-Content Directory.Build.props
    '<Project />' | Set-Content Directory.Packages.props
    [xml] $config = Get-Content -Raw "$PSScriptRoot/NuGet.Local.config"
    $config.SelectSingleNode("/configuration/packageSources/add[@key='candidate']").SetAttribute('value', $feed.Path)
    $config.Save((Join-Path $work 'NuGet.Config'))

    Copy-Item "$PSScriptRoot/PackageSmoke/Consumer.csproj", "$PSScriptRoot/PackageSmoke/Program.cs" .
    $pages = @("$root/readme.md", "$root/docs/index.md") + (Get-ChildItem "$root/docs/guides/*.md").FullName
    $count = 0
    foreach ($page in $pages) {
        $markdown = Get-Content -Raw -LiteralPath $page
        $samples = [regex]::Matches($markdown, '(?ms)^```csharp\r?\n(.*?)^```')
        $name = [IO.Path]::GetFileNameWithoutExtension($page)
        if ($samples.Count -eq 0 -and $name -in 'readme', 'index', 'getting-started') {
            throw "No C# examples in $page"
        }
        foreach ($sample in $samples) {
            $count++
            $code = $sample.Groups[1].Value
            $imports = [regex]::Matches($code, '(?m)^using [\w.]+;').Value -join "`n"
            $body = $code -replace '(?m)^using [\w.]+;', ''
            $parts = $body -split '(?m)(?=^\[ApiController\]|^public sealed class )', 2
            $context = if ($body -notmatch 'var builder =') { ', WebApplicationBuilder builder, WebApplication app' }
            @"
#if NET11_0
namespace Example$count;
using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
$imports
static class Example
{
    public static void Run(string[] args, HttpContext httpContext$context)
    {
        $($parts[0])
    }
}
$($parts[1])
#endif
"@ | Set-Content "$name-$count.cs"
            # The README's Usage block is followed by illustrative output and partial declarations.
            if ($page -eq "$root/readme.md") { break }
        }
    }

    Write-Output "Compiling $count examples against $Version"
    dotnet build Consumer.csproj -c Release --configfile NuGet.Config "-p:CandidateVersion=$Version"
    foreach ($framework in 'net8.0', 'net9.0', 'net10.0', 'net11.0') {
        dotnet "bin/Release/$framework/Consumer.dll"
    }
}
finally {
    Pop-Location
}
