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
if ($compiler) {
    & $compiler $InstallerScript
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup failed with exit code $LASTEXITCODE"
    }

    Write-Output "Installer build completed with $compiler"
    exit 0
}

$iexpress = Join-Path $env:windir 'System32\iexpress.exe'
if (-not (Test-Path -LiteralPath $iexpress -PathType Leaf)) {
    Write-Warning "Neither Inno Setup nor IExpress was found. The portable ZIP is ready and the installer source remains at $InstallerScript."
    exit 0
}

$payloadPath = Join-Path $ProjectRoot 'release\installer\iexpress-payload'
$outputPath = Join-Path $ProjectRoot 'release\installer\PathPilot-0.2.0-win-x64-setup.exe'
$sedPath = Join-Path $ProjectRoot 'installer\PathPilot.sed'

if (Test-Path -LiteralPath $payloadPath) {
    [IO.Directory]::Delete($payloadPath, $true)
}

New-Item -ItemType Directory -Path $payloadPath -Force | Out-Null
Copy-Item -Path (Join-Path $ProjectRoot 'release\publish\win-x64\*') -Destination $payloadPath -Recurse -Force
Copy-Item -LiteralPath (Join-Path $ProjectRoot 'installer\install.cmd') -Destination (Join-Path $payloadPath 'install.cmd') -Force

$payloadFiles = Get-ChildItem -LiteralPath $payloadPath -File | Sort-Object Name
$stringLines = [System.Collections.Generic.List[string]]::new()
$sourceLines = [System.Collections.Generic.List[string]]::new()
$index = 0
foreach ($file in $payloadFiles) {
    $stringLines.Add("FILE$index=$($file.Name)")
    $sourceLines.Add("%FILE$index%=")
    $index++
}

$sed = @(
    '[Version]',
    'Class=IEXPRESS',
    'SEDVersion=3',
    '[Options]',
    'PackagePurpose=InstallApp',
    'ShowInstallProgramWindow=0',
    'HideExtractAnimation=1',
    'UseLongFileName=1',
    'InsideCompressed=1',
    'CAB_FixedSize=0',
    'CAB_ResvCodeSigning=0',
    'RebootMode=N',
    'InstallPrompt=%InstallPrompt%',
    'DisplayLicense=%DisplayLicense%',
    'FinishMessage=%FinishMessage%',
    "TargetName=$outputPath",
    'FriendlyName=PathPilot 0.2.0',
    'AppLaunched=install.cmd',
    'PostInstallCmd=<None>',
    'AdminQuietInstCmd=install.cmd',
    'UserQuietInstCmd=install.cmd',
    'SourceFiles=SourceFiles',
    '[Strings]',
    'InstallPrompt=',
    'DisplayLicense=',
    'FinishMessage=',
    "TargetName=$outputPath",
    'FriendlyName=PathPilot 0.2.0',
    ($stringLines -join "`n"),
    '[SourceFiles]',
    "SourceFiles0=$payloadPath",
    '[SourceFiles0]',
    ($sourceLines -join "`n")
) -join "`n"

Set-Content -LiteralPath $sedPath -Value $sed -Encoding ascii
& $iexpress /N $sedPath
if (-not (Test-Path -LiteralPath $outputPath -PathType Leaf)) {
    throw "IExpress failed to create installer EXE"
}

if ($LASTEXITCODE -ne 0) {
    Write-Warning "IExpress returned exit code $LASTEXITCODE, but the installer EXE exists and passed the output check."
}

if (Test-Path -LiteralPath $payloadPath) {
    [IO.Directory]::Delete($payloadPath, $true)
}

Write-Output "Installer build completed with IExpress: $outputPath"
