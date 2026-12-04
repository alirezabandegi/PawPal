# SPDX-License-Identifier: Apache-2.0
$ErrorActionPreference = 'Stop'
$download = Join-Path $env:RUNNER_TEMP 'pawpal-innosetup-6.4.3.exe'
$url = 'https://github.com/jrsoftware/issrc/releases/download/is-6_4_3/innosetup-6.4.3.exe'
$sha256 = 'f3c42116542c4cc57263c5ba6c4feabfc49fe771f2f98a79d2f7628b8762723b'
Invoke-WebRequest -Uri $url -OutFile $download
if ((Get-FileHash -Algorithm SHA256 $download).Hash -ine $sha256) {
    throw 'The downloaded Inno Setup compiler failed SHA-256 verification.'
}
$destination = Join-Path $env:RUNNER_TEMP 'pawpal-inno'
$setup = Start-Process -FilePath $download -ArgumentList @('/VERYSILENT', '/SUPPRESSMSGBOXES',
    '/NORESTART', '/CURRENTUSER', "/DIR=`"$destination`"") -Wait -PassThru
if ($setup.ExitCode -ne 0 -or -not (Test-Path (Join-Path $destination 'ISCC.exe'))) {
    throw "Inno Setup compiler install failed with exit code $($setup.ExitCode)."
}
Add-Content -Path $env:GITHUB_PATH -Value $destination
