[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [string]$OutputDirectory = 'release/publish/win-x64',
    [switch]$SelfContained,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

$ProjectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$ProjectFile = Join-Path $ProjectRoot 'src\PathPilot\PathPilot.csproj'
$OutputPath = if ([IO.Path]::IsPathRooted($OutputDirectory)) {
    [IO.Path]::GetFullPath($OutputDirectory)
} else {
    [IO.Path]::GetFullPath((Join-Path $ProjectRoot $OutputDirectory))
}

function Assert-InProject {
    param([Parameter(Mandatory)][string]$Path)

    $fullPath = [IO.Path]::GetFullPath($Path)
    $projectPrefix = $ProjectRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar

    if (-not $fullPath.StartsWith($projectPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is outside the project directory: $fullPath"
    }
}

if (-not (Test-Path -LiteralPath $ProjectFile -PathType Leaf)) {
    throw "Project file was not found: $ProjectFile"
}

Assert-InProject -Path $OutputPath

if (Test-Path -LiteralPath $OutputPath) {
    if (-not $Force) {
        throw "Output already exists. Re-run with -Force to replace it: $OutputPath"
    }

    Remove-Item -LiteralPath $OutputPath -Recurse -Force
}

New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null

$selfContainedValue = if ($SelfContained.IsPresent) { 'true' } else { 'false' }
$publishArguments = @(
    'publish',
    $ProjectFile,
    '--configuration', $Configuration,
    '--runtime', $Runtime,
    '--self-contained', $selfContainedValue,
    '--output', $OutputPath,
    '/p:Version=0.2.0',
    '/p:AssemblyVersion=0.2.0.0',
    '/p:FileVersion=0.2.0.0'
)

& dotnet @publishArguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

foreach ($metadataFile in @('README.md', 'LICENSE', 'PRIVACY.md')) {
    $source = Join-Path $ProjectRoot $metadataFile
    if (Test-Path -LiteralPath $source -PathType Leaf) {
        Copy-Item -LiteralPath $source -Destination (Join-Path $OutputPath $metadataFile) -Force
    }
}

Write-Output "Published PathPilot 0.2.0 to $OutputPath"

