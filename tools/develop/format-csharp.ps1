#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory, Position = 0, ValueFromRemainingArguments)]
    [ValidateNotNullOrEmpty()]
    [string[]]$Path
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '../..')).FullName
$solution = Join-Path $repositoryRoot 'game-framework.sln'
if (-not (Test-Path -LiteralPath $solution -PathType Leaf)) {
    throw 'Generate game-framework.sln and the C# project files from Unity first.'
}

$relativePaths = foreach ($candidate in $Path) {
    $file = Get-Item -LiteralPath $candidate
    if ($file -isnot [IO.FileInfo] -or $file.Extension -ine '.cs') {
        throw "Expected a C# file: $candidate"
    }

    $relativePath = [IO.Path]::GetRelativePath($repositoryRoot, $file.FullName).Replace('\', '/')
    if ([IO.Path]::IsPathRooted($relativePath) -or $relativePath.StartsWith('../') -or $relativePath -match '[;*?\[\]\r\n]') {
        throw "Expected a repository file path without CleanupCode mask characters: $candidate"
    }

    for ($entry = $file; $entry.FullName -ne $repositoryRoot; $entry = Get-Item -LiteralPath (Split-Path -Parent $entry.FullName)) {
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Linked paths are not supported: $candidate"
        }
    }

    $relativePath
}

$jb = Get-Command jb -CommandType Application -ErrorAction SilentlyContinue
if (-not $jb) {
    throw 'Install the JetBrains ReSharper GlobalTools and add jb to PATH.'
}

$targets = @($relativePaths | Select-Object -Unique)
$include = $targets -join ';'
$cleanupArguments = @(
    'cleanupcode'
    $solution
    "--include=$include"
    '--profile=Built-in: Reformat Code'
    "--settings=$solution.DotSettings"
    '--disable-settings-layers=GlobalAll;GlobalPerProduct;SolutionPersonal;ProjectPersonal'
    '--no-build'
    '--no-updates'
    '--verbosity=ERROR'
)

Push-Location -LiteralPath $repositoryRoot
try {
    & $jb.Source @cleanupArguments
    if ($LASTEXITCODE -ne 0) {
        throw "CleanupCode failed (exit code $LASTEXITCODE)."
    }
}
finally {
    Pop-Location
}

Write-Output "CleanupCode completed for $($targets.Count) requested file(s)."
