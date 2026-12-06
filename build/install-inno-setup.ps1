<#
.SYNOPSIS
  Makes sure Inno Setup 6 (ISCC.exe) is available. Used by CI; locally you can run
  `winget install JRSoftware.InnoSetup` instead.
#>
$ErrorActionPreference = 'Stop'
$known = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
)
if ((Get-Command iscc.exe -ErrorAction SilentlyContinue) -or ($known | Where-Object { Test-Path $_ })) {
    Write-Host 'Inno Setup is already installed.'
    return
}

Write-Host 'Installing Inno Setup with Chocolatey...'
choco install innosetup --no-progress --yes
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup installation failed' }
