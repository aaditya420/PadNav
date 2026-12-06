<#
.SYNOPSIS
  Builds the release artifacts into ./artifacts:
    PadNav-<version>-win-x64-portable.zip   self-contained app (no .NET install needed)
    PadNav-<version>-setup.exe              installer (needs Inno Setup 6)
    SHA256SUMS.txt                          checksums

.EXAMPLE
  pwsh ./build/package.ps1 -Version 0.1.0
.EXAMPLE
  pwsh ./build/package.ps1 -SkipInstaller      # zip only
#>
[CmdletBinding()]
param(
    [string]$Version = '0.1.0-dev',
    [string]$Runtime = 'win-x64',
    [switch]$SkipInstaller
)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$artifacts = Join-Path $root 'artifacts'
$publish = Join-Path $artifacts 'publish\PadNav'

if ($Version -notmatch '^(\d+)\.(\d+)\.(\d+)([-+][0-9A-Za-z.-]+)?$') {
    throw "Version '$Version' is not semantic (e.g. 1.2.3 or 1.2.3-beta.1)."
}
$numericVersion = "$($Matches[1]).$($Matches[2]).$($Matches[3]).0"

Write-Host "==> Cleaning $artifacts"
if (Test-Path $artifacts) { Remove-Item $artifacts -Recurse -Force }

Write-Host "==> Publishing PadNav $Version ($Runtime, self-contained)"
dotnet publish (Join-Path $root 'src\PadNav\PadNav.csproj') `
    --configuration Release `
    --runtime $Runtime `
    --self-contained true `
    --output $publish `
    -p:Version=$Version
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

# Licence texts travel with the binaries.
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $publish 'LICENSE.txt')
Copy-Item (Join-Path $root 'THIRD-PARTY-NOTICES.md') $publish

Write-Host '==> Creating portable zip'
$zip = Join-Path $artifacts "PadNav-$Version-$Runtime-portable.zip"
Compress-Archive -Path (Join-Path $publish '*') -DestinationPath $zip -CompressionLevel Optimal

if (-not $SkipInstaller) {
    $iscc = @(
        (Get-Command iscc.exe -ErrorAction SilentlyContinue).Source,
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    ) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
    if (-not $iscc) { throw 'Inno Setup 6 not found. Install it (winget install JRSoftware.InnoSetup) or pass -SkipInstaller.' }

    Write-Host '==> Building installer'
    & $iscc /Q "/DAppVersion=$Version" "/DNumericVersion=$numericVersion" "/DSourceDir=$publish" "/DOutputDir=$artifacts" (Join-Path $root 'installer\PadNav.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed' }
}

Write-Host '==> Writing checksums'
$sums = Get-ChildItem $artifacts -File | Where-Object { $_.Extension -in '.zip', '.exe' } | Sort-Object Name | ForEach-Object {
    '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name
}
Set-Content -Path (Join-Path $artifacts 'SHA256SUMS.txt') -Value $sums -Encoding ascii

Get-ChildItem $artifacts -File | Format-Table Name, @{ n = 'Size (MB)'; e = { [math]::Round($_.Length / 1MB, 1) } } -AutoSize
