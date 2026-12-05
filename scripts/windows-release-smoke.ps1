# SPDX-License-Identifier: Apache-2.0
param(
    [Parameter(Mandatory)][string]$Version,
    [string]$Baseline = 'v0.9.0',
    [switch]$CaptureMedia
)

$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') {
    throw 'This script is for a disposable GitHub-hosted Windows runner.'
}

$root = Join-Path $env:RUNNER_TEMP 'pawpal-release-smoke'
$baselineDir = Join-Path $root 'baseline'
$portableDir = Join-Path $root 'portable'
$installedDir = Join-Path $root 'installed'
$settings = Join-Path $env:LOCALAPPDATA 'PawPal/preferences.json'
New-Item -ItemType Directory -Path $baselineDir, $portableDir | Out-Null

function Invoke-Setup([string]$Path) {
    $location = '/DIR="' + $installedDir + '"'
    $args = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', $location)
    $process = Start-Process -FilePath $Path -ArgumentList $args -WindowStyle Hidden -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "Setup failed with exit code $($process.ExitCode)." }
}

function Assert-Checksum([string]$Path, [string]$ListPath) {
    $name = [IO.Path]::GetFileName($Path)
    $lines = @(Get-Content -LiteralPath $ListPath | Where-Object { $_.EndsWith("  $name") })
    if ($lines.Count -ne 1 -or $lines[0].Length -lt 66) { throw "No checksum for $name." }
    $expected = $lines[0].Substring(0, 64)
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ine $expected) {
        throw "$name failed checksum verification."
    }
}

$baselineInstaller = Join-Path $baselineDir "PawPal-$Baseline-win-x64-setup.exe"
$baselineChecksums = Join-Path $baselineDir "PawPal-$Baseline-checksums.sha256"
foreach ($path in @($baselineInstaller, $baselineChecksums)) {
    $file = [IO.Path]::GetFileName($path)
    Invoke-WebRequest "https://github.com/alirezabandegi/PawPal/releases/download/$Baseline/$file" -OutFile $path
}
Assert-Checksum $baselineInstaller $baselineChecksums

$checksums = "artifacts/PawPal-v$Version-checksums.sha256"
$installer = "artifacts/PawPal-v$Version-win-x64-setup.exe"
$zip = "artifacts/PawPal-v$Version-win-x64-portable.zip"
Assert-Checksum $installer $checksums
Assert-Checksum $zip $checksums
Expand-Archive -LiteralPath $zip -DestinationPath $portableDir

Invoke-Setup $baselineInstaller
$installedExe = Join-Path $installedDir 'PawPal.exe'
if ((Get-Item -LiteralPath $installedExe).VersionInfo.ProductVersion -notlike "$($Baseline.Substring(1))*") {
    throw 'The baseline installer did not install the requested version.'
}

# Isolate only PawPal and setup. The runner remains online to report results.
$firewallId = [guid]::NewGuid().ToString()
$resolvedInstaller = (Resolve-Path -LiteralPath $installer).Path
$portableExe = Join-Path $portableDir 'PawPal.exe'
$programs = @($resolvedInstaller, $installedExe, $portableExe)
try {
    for ($index = 0; $index -lt $programs.Count; $index++) {
        $rule = @{ DisplayName = "PawPal QA $firewallId $index"; Direction = 'Outbound'
            Action = 'Block'; Program = $programs[$index] }
        New-NetFirewallRule @rule | Out-Null
    }

    $smokeArguments = @($portableExe)
    if ($CaptureMedia) { $smokeArguments += '--hosted-evidence' }
    dotnet run --project tests/PawPal.UITests -c Release --no-restore -- @smokeArguments
    if ($LASTEXITCODE -ne 0) { throw "Windows desktop test exited with $LASTEXITCODE." }
    $before = (Get-FileHash -LiteralPath $settings -Algorithm SHA256).Hash
    Invoke-Setup $resolvedInstaller
    $installed = Get-Item -LiteralPath $installedExe
    if ($installed.VersionInfo.ProductVersion -notlike "$Version*") {
        throw 'Installer upgrade did not replace the app.'
    }
    if ((Get-FileHash -LiteralPath $settings -Algorithm SHA256).Hash -ne $before) {
        throw 'Installer upgrade changed companion data.'
    }

    $process = Start-Process -FilePath $installedExe -PassThru
    try {
        $wait = [Diagnostics.Stopwatch]::StartNew()
        do {
            Start-Sleep -Milliseconds 150
            $process.Refresh()
        } until ($process.HasExited -or $process.MainWindowHandle -ne 0 -or $wait.Elapsed.TotalSeconds -ge 15)
        if ($process.HasExited -or $process.MainWindowHandle -eq 0) {
            throw 'The upgraded app did not open its dashboard with network blocked.'
        }
    }
    finally {
        if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
        $process.WaitForExit(5000) | Out-Null
        $process.Dispose()
    }

    $uninstaller = Get-ChildItem -LiteralPath $installedDir -Filter 'unins*.exe' | Select-Object -First 1
    if (-not $uninstaller) { throw 'The installer did not create an uninstaller.' }
    $args = @('/VERYSILENT', '/NORESTART')
    $uninstall = Start-Process -FilePath $uninstaller.FullName -ArgumentList $args -WindowStyle Hidden -Wait -PassThru
    if ($uninstall.ExitCode -ne 0 -or (Test-Path -LiteralPath $installedExe)) {
        throw 'The uninstaller did not remove the installed app.'
    }
    if ((Get-FileHash -LiteralPath $settings -Algorithm SHA256).Hash -ne $before) {
        throw 'Uninstall changed companion data.'
    }
    Write-Output 'PASS Windows installer upgrade, offline app launch, and uninstall data preservation.'
}
finally {
    Get-NetFirewallRule -DisplayName "PawPal QA $firewallId *" -ErrorAction SilentlyContinue |
        Remove-NetFirewallRule
}
