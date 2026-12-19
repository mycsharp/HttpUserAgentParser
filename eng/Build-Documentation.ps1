# Build the same site locally and in CI. The Release workflow already compiled the three packages.
[CmdletBinding()]
param([switch] $NoBuild)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

Push-Location "$PSScriptRoot/../docs"
try {
    if (-not $NoBuild) {
        dotnet build ../MyCSharp.HttpUserAgentParser.slnx -c Release -f net11.0
    }

    # DocFX can generate an incomplete reference without reporting missing XML comments.
    $config = Get-Content -Raw docfx.json | ConvertFrom-Json
    $source = $config.metadata[0].src[0]
    foreach ($assembly in $source.files) {
        $path = Join-Path $source.src $assembly
        foreach ($file in $path, [IO.Path]::ChangeExtension($path, '.xml')) {
            if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
                throw "Missing documentation input $file. Build the Release assemblies first."
            }
        }
    }

    # Remove stale metadata and generated site files so renamed or deleted pages never linger.
    foreach ($generated in $config.metadata[0].output, $config.build.output) {
        if (Test-Path -LiteralPath $generated) {
            Remove-Item -LiteralPath $generated -Recurse -Force
        }
    }

    dotnet tool restore
    dotnet docfx docfx.json --warningsAsErrors
    if ($LASTEXITCODE) {
        throw 'DocFX failed.'
    }

    foreach ($file in 'index.html', 'index.json', 'api/toc.json', 'guides/toc.json', 'xrefmap.yml') {
        $path = Join-Path $config.build.output $file
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "Missing documentation output $path."
        }
    }
}
finally {
    Pop-Location
}
