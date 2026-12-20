# Exercise the same PowerShell pipeline as CI without contacting a feed.
$ErrorActionPreference = 'Stop'

function Invoke-RestMethod {
    param([string] $Uri)

    $id = $Uri.Split('/')[-2]
    if ($id -eq 'missing') {
        $response = [System.Net.Http.HttpResponseMessage]::new([System.Net.HttpStatusCode]::NotFound)
        throw [Microsoft.PowerShell.Commands.HttpResponseException]::new('Not found', $response)
    }
    return @{ versions = $feeds[$id] }
}

$major = [version]((Get-Content -Raw "$PSScriptRoot/../version.json" | ConvertFrom-Json).version.Split('-')[0])
$prefix = $major.Major
$feeds = @{
    empty = @()
    first = @("$prefix.0.1")
    second = @("$prefix.0.2")
    third = @("$prefix.0.2")
    left = @("$prefix.0.2", "$prefix.0.10", "$prefix.0.11", "$prefix.0.12-preview", "$($prefix+1).0.0")
    right = @("$prefix.0.10", "$prefix.0.2", "$prefix.0.12-preview", "$($prefix+1).0.0")
}

function Assert-Baseline([string[]] $Ids, [string] $Expected = '') {
    $actual = & "$PSScriptRoot/Get-PackageValidationBaseline.ps1" -PackageIds $Ids -FeedUrl 'mock'
    if ("$actual" -ne $Expected) {
        throw "Expected '$Expected' for $Ids, got '$actual'"
    }
}

Assert-Baseline empty,second,third
Assert-Baseline first,second,third
Assert-Baseline first,missing,first
Assert-Baseline second,third "$prefix.0.2"
Assert-Baseline left,right "$prefix.0.10"
