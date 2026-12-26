[CmdletBinding()]
param(
    [switch]$Force,
    [switch]$SkipPackage
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$InstallerScript = Join-Path $ProjectRoot 'installer\PathPilot.iss'

if (-not $SkipPackage) {
    $packageScript = Join-Path $PSScriptRoot 'package.ps1'
    $packageArguments = @('-NoProfile', '-File', $packageScript, '-Force')
    & powershell @packageArguments
    if ($LASTEXITCODE -ne 0) {
        throw "package.ps1 failed with exit code $LASTEXITCODE"
    }
}

$compilerCandidates = @(
    (Get-Command iscc.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
) | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) }

$compiler = $compilerCandidates | Select-Object -First 1
if (-not $compiler) {
    Write-Warning "Inno Setup compiler was not found. The portable ZIP is ready and the installer source remains at $InstallerScript."
    exit 0
}

& $compiler $InstallerScript
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE"
}

Write-Output "Installer build completed with $compiler"
