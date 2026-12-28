[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [switch]$SelfContained,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

$ProjectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$PublishPath = [IO.Path]::GetFullPath((Join-Path $ProjectRoot "release/publish/$Runtime"))
$StagePath = [IO.Path]::GetFullPath((Join-Path $ProjectRoot "release/staging/PathPilot-0.2.0-$Runtime"))
$ZipPath = [IO.Path]::GetFullPath((Join-Path $ProjectRoot "release/PathPilot-0.2.0-$Runtime.zip"))

function Assert-InProject {
    param([Parameter(Mandatory)][string]$Path)

    $fullPath = [IO.Path]::GetFullPath($Path)
    $projectPrefix = $ProjectRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar

    if (-not $fullPath.StartsWith($projectPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is outside the project directory: $fullPath"
    }
}

Assert-InProject -Path $PublishPath
Assert-InProject -Path $StagePath
Assert-InProject -Path $ZipPath

$publishScript = Join-Path $PSScriptRoot 'publish.ps1'
$publishArguments = @(
    '-NoProfile',
    '-File', $publishScript,
    '-Configuration', $Configuration,
    '-Runtime', $Runtime,
    '-OutputDirectory', $PublishPath,
    '-Force'
)

if ($SelfContained.IsPresent) {
    $publishArguments += '-SelfContained'
}

& powershell @publishArguments
if ($LASTEXITCODE -ne 0) {
    throw "publish.ps1 failed with exit code $LASTEXITCODE"
}

if (Test-Path -LiteralPath $StagePath) {
    if (-not $Force) {
        throw "Staging directory already exists. Re-run with -Force to replace it: $StagePath"
    }

    Remove-Item -LiteralPath $StagePath -Recurse -Force
}

if (Test-Path -LiteralPath $ZipPath) {
    if (-not $Force) {
        throw "ZIP already exists. Re-run with -Force to replace it: $ZipPath"
    }

    Remove-Item -LiteralPath $ZipPath -Force
}

New-Item -ItemType Directory -Path $StagePath -Force | Out-Null
Copy-Item -Path (Join-Path $PublishPath '*') -Destination $StagePath -Recurse -Force

$releaseReadme = Join-Path $ProjectRoot 'release\README.md'
if (Test-Path -LiteralPath $releaseReadme -PathType Leaf) {
    Copy-Item -LiteralPath $releaseReadme -Destination (Join-Path $StagePath 'RELEASE_README.md') -Force
}

Compress-Archive -Path (Join-Path $StagePath '*') -DestinationPath $ZipPath -CompressionLevel Optimal
Write-Output "Created portable package $ZipPath"

