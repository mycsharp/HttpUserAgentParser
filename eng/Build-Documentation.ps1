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

    # Keep cleanup restricted to the two generated directories, even if docfx.json changes.
    if ($config.metadata[0].output -cne 'obj/api' -or $config.build.output -cne '../artifacts/site') {
        throw 'Unexpected DocFX output paths. Check the cleanup targets before building.'
    }

    dotnet tool restore
    foreach ($directory in 'obj', '../artifacts', 'obj/api', '../artifacts/site') {
        if ((Test-Path -LiteralPath $directory) -and (Get-Item -LiteralPath $directory -Force).LinkType) {
            throw "Refusing to clean a linked directory: $directory"
        }
    }
    foreach ($generated in 'obj/api', '../artifacts/site') {
        if (Test-Path -LiteralPath $generated) {
            Remove-Item -LiteralPath $generated -Recurse -Force
        }
    }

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
