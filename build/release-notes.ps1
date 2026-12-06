<#
.SYNOPSIS
  Extracts one version's section from CHANGELOG.md (used as GitHub release notes).
.EXAMPLE
  pwsh ./build/release-notes.ps1 -Version 0.1.0 -OutFile artifacts/release-notes.md
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string]$OutFile
)

$ErrorActionPreference = 'Stop'
$changelog = Get-Content (Join-Path $PSScriptRoot '..\CHANGELOG.md')
$start = ($changelog | Select-String -Pattern "^## \[$([regex]::Escape($Version))\]").LineNumber
if (-not $start) { throw "CHANGELOG.md has no section for $Version" }

$section = $changelog | Select-Object -Skip $start | ForEach-Object -Begin { $done = $false } -Process {
    if ($_ -match '^## \[' -or $_ -match '^\[[^\]]+\]: ') { $done = $true }
    if (-not $done) { $_ }
}

$notes = @($section) + @(
    '',
    '### Downloads',
    '',
    "- **PadNav-$Version-setup.exe** - installer (Start menu shortcut, optional start-with-Windows, uninstaller).",
    "- **PadNav-$Version-win-x64-portable.zip** - no install: unzip anywhere and run PadNav.exe.",
    '- **SHA256SUMS.txt** - checksums. Build provenance: `gh attestation verify <file> --repo aaditya420/PadNav`.',
    '',
    'Both downloads include .NET, so nothing else needs to be installed. Windows 10 (2004) or later, x64.'
)

New-Item -ItemType Directory -Force (Split-Path $OutFile) | Out-Null
Set-Content -Path $OutFile -Value (($notes -join "`n").Trim()) -Encoding utf8
