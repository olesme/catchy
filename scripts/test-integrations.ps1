<#
Runs the test-runner integration suites against an existing Release build.

Each runner has an ambient suite, which must pass, and an XFAIL twin, in which every test must fail: each failing
test there proves that a soft failure is reported to that runner.

xUnit v3 and TUnit run on Microsoft.Testing.Platform (`dotnet test`); xUnit v2, NUnit, MSTest and Reqnroll (on MSTest) run
on VSTest (`dotnet vstest`), because the repository's global.json makes `dotnet test` reject VSTest projects.

Usage: ./scripts/test-integrations.ps1   (after `dotnet build CatchyAssertions.slnx -c Release`)
#>
[CmdletBinding()]
param([string]$Configuration = 'Release')

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

function Get-Counts([string[]]$output, [string]$platform) {
    $text = ($output -join "`n") -replace "`e\[[0-9;]*[A-Za-z]", '' # CI output is coloured
    if ($platform -eq 'mtp') {
        $total = [regex]::Match($text, '(?m)^\s*total:\s*(\d+)')
        $failed = [regex]::Match($text, '(?m)^\s*failed:\s*(\d+)')
        if (-not $total.Success) { return $null }
        return @{ Total = [int]$total.Groups[1].Value; Failed = [int]$failed.Groups[1].Value }
    }
    $m = [regex]::Match($text, 'Failed:\s+(\d+), Passed:\s+(\d+), Skipped:\s+(\d+), Total:\s+(\d+)')
    if (-not $m.Success) { return $null }
    return @{ Total = [int]$m.Groups[4].Value; Failed = [int]$m.Groups[1].Value }
}

function Invoke-Suite([string]$name, [string]$platform, [string]$path, [bool]$expectAllToFail) {
    if ($platform -eq 'mtp') {
        $output = & dotnet test (Join-Path $root $path) -c $Configuration --no-build 2>&1
    } else {
        $output = & dotnet vstest (Join-Path $root $path) 2>&1
    }
    $counts = Get-Counts $output $platform
    if (-not $counts -or $counts.Total -eq 0) {
        $output | Select-Object -Last 30 | Write-Host
        return "${name}: no test results"
    }
    if ($expectAllToFail) {
        if ($counts.Failed -ne $counts.Total) { return "${name}: expected every test to fail, $($counts.Total - $counts.Failed) of $($counts.Total) passed" }
        Write-Host "${name}: all $($counts.Total) tests failed as expected"
    } else {
        if ($counts.Failed -ne 0) {
            $output | Select-Object -Last 60 | Write-Host
            return "${name}: $($counts.Failed) of $($counts.Total) failed"
        }
        Write-Host "${name}: all $($counts.Total) passed"
    }
    return $null
}

$bin = "bin/$Configuration/net8.0"
$suites = @(
    @('xUnit v3',        'mtp',    'tests/Ambient/AmbientXUnitTests/AmbientXUnitTests.csproj',                         $false),
    @('xUnit v3 XFAIL',  'mtp',    'tests/XFAIL_Ambient/XFAIL_AmbientXUnitTests/XFAIL_AmbientXUnitTests.csproj',       $true),
    @('xUnit v2',        'vstest', "tests/Ambient/AmbientXUnit2Tests/$bin/AmbientXUnit2Tests.dll",                     $false),
    @('xUnit v2 XFAIL',  'vstest', "tests/XFAIL_Ambient/XFAIL_AmbientXUnit2Tests/$bin/XFAIL_AmbientXUnit2Tests.dll",   $true),
    @('TUnit',           'mtp',    'tests/Ambient/AmbientTUnitTests/AmbientTUnitTests.csproj',                         $false),
    @('TUnit XFAIL',     'mtp',    'tests/XFAIL_Ambient/XFAIL_AmbientTUnitTests/XFAIL_AmbientTUnitTests.csproj',       $true),
    @('NUnit',           'vstest', "tests/Ambient/AmbientNUnitTests/$bin/AmbientNUnitTests.dll",                       $false),
    @('NUnit XFAIL',     'vstest', "tests/XFAIL_Ambient/XFAIL_AmbientNUnitTests/$bin/XFAIL_AmbientNUnitTests.dll",     $true),
    @('MSTest',          'vstest', "tests/Ambient/AmbientMSTestTests/$bin/AmbientMSTestTests.dll",                     $false),
    @('MSTest XFAIL',    'vstest', "tests/XFAIL_Ambient/XFAIL_AmbientMSTestTests/$bin/XFAIL_AmbientMSTestTests.dll",   $true),
    @('Reqnroll',        'vstest', "tests/Ambient/AmbientReqnrollTests/$bin/AmbientReqnrollTests.dll",                 $false),
    @('Reqnroll XFAIL',  'vstest', "tests/XFAIL_Ambient/XFAIL_AmbientReqnrollTests/$bin/XFAIL_AmbientReqnrollTests.dll", $true)
)

$problems = foreach ($s in $suites) { Invoke-Suite $s[0] $s[1] $s[2] $s[3] }
$problems = @($problems | Where-Object { $_ })
$global:LASTEXITCODE = 0 # the XFAIL twins set it on purpose

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Error $_ -ErrorAction Continue }
    exit 1
}
Write-Host 'All runner integration suites behaved as expected.'
