<#
.SYNOPSIS
  Decides whether the commits since the last release warrant a new one, and if so which version,
  from Conventional Commit messages. Writes release notes and sets GitHub Actions outputs.

  Bump rules (semantic versioning; while on 0.x a breaking change bumps the minor version):
    feat!: / BREAKING CHANGE  -> major (minor while < 1.0.0)
    feat:                     -> minor
    fix: / perf:              -> patch
    anything else             -> no release

.EXAMPLE
  pwsh ./build/next-release.ps1 -NotesFile artifacts/release-notes.md
.EXAMPLE
  pwsh ./build/next-release.ps1 -NotesFile notes.md -From v0.0.0-test   # dry run against another base
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$NotesFile,
    [string]$From,
    [string]$Repository = 'aaditya420/PadNav'
)

$ErrorActionPreference = 'Stop'

function Set-Output([string]$Name, [string]$Value) {
    Write-Host "$Name=$Value"
    if ($env:GITHUB_OUTPUT) { "$Name=$Value" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8 }
}

# ---- Find the previous release -------------------------------------------------------------
if (-not $From) {
    $From = git describe --tags --abbrev=0 --match 'v[0-9]*' 2>$null
    if ($LASTEXITCODE -ne 0) { $From = $null }
}
$base = if ($From) { $From.TrimStart('v') } else { '0.0.0' }
if ($base -notmatch '^(\d+)\.(\d+)\.(\d+)') { throw "Previous tag '$From' is not semantic" }
[int]$major = $Matches[1]; [int]$minor = $Matches[2]; [int]$patch = $Matches[3]

# ---- Read and classify commits -------------------------------------------------------------
$range = if ($From) { "$From..HEAD" } else { 'HEAD' }
$raw = git log $range --no-merges --format='%H%x1f%s%x1f%b%x1e'
if ($LASTEXITCODE -ne 0) { throw "git log $range failed" }

$pattern = '^(?<type>[a-z]+)(\((?<scope>[^)]+)\))?(?<bang>!)?: (?<text>.+)$'
$groups = [ordered]@{ breaking = @(); feat = @(); fix = @(); perf = @(); other = @() }
$bump = 0   # 0 none, 1 patch, 2 minor, 3 major

foreach ($entry in (($raw -join "`n") -split [char]0x1e)) {
    $parts = $entry.Trim() -split [char]0x1f
    if ($parts.Count -lt 2 -or -not $parts[1]) { continue }
    $sha = $parts[0].Substring(0, 7); $subject = $parts[1].Trim(); $body = if ($parts.Count -gt 2) { $parts[2] } else { '' }
    if ($subject -notmatch $pattern) { $groups.other += "- $subject ($sha)"; continue }

    $type = $Matches.type; $scope = $Matches.scope; $text = $Matches.text
    $line = if ($scope) { "- **${scope}:** $text ($sha)" } else { "- $text ($sha)" }
    $breaking = $Matches.bang -or $body -match '(?m)^BREAKING[ -]CHANGE:'

    if ($breaking) { $groups.breaking += $line; $bump = [Math]::Max($bump, 3) }
    switch ($type) {
        'feat' { if (-not $breaking) { $groups.feat += $line }; $bump = [Math]::Max($bump, 2) }
        'fix' { if (-not $breaking) { $groups.fix += $line }; $bump = [Math]::Max($bump, 1) }
        'perf' { if (-not $breaking) { $groups.perf += $line }; $bump = [Math]::Max($bump, 1) }
        default { if (-not $breaking) { $groups.other += $line } }
    }
}

if ($bump -eq 0) {
    Write-Host "No feat/fix/perf/breaking commits since $(if ($From) { $From } else { 'the beginning' }); nothing to release."
    Set-Output 'release' 'false'
    return
}

# ---- Next version ---------------------------------------------------------------------------
if ($bump -eq 3 -and $major -eq 0) { $bump = 2 }   # 0.x: breaking changes bump the minor version
switch ($bump) {
    3 { $major++; $minor = 0; $patch = 0 }
    2 { $minor++; $patch = 0 }
    1 { $patch++ }
}
$version = "$major.$minor.$patch"

# ---- Release notes --------------------------------------------------------------------------
$sections = @(
    @{ Title = 'Breaking changes'; Items = $groups.breaking },
    @{ Title = 'Features'; Items = $groups.feat },
    @{ Title = 'Fixes'; Items = $groups.fix },
    @{ Title = 'Performance'; Items = $groups.perf },
    @{ Title = 'Other changes'; Items = $groups.other }
)
$notes = @()
foreach ($section in $sections) {
    if ($section.Items.Count -gt 0) {
        $notes += "### $($section.Title)"
        $notes += ''
        $notes += $section.Items
        $notes += ''
    }
}
if ($From) { $notes += "**Full changelog:** https://github.com/$Repository/compare/$From...v$version", '' }
$notes += @(
    '### Downloads',
    '',
    "- **PadNav-$version-setup.exe** - installer (Start menu shortcut, optional start-with-Windows, uninstaller).",
    "- **PadNav-$version-win-x64-portable.zip** - no install: unzip anywhere and run PadNav.exe.",
    "- **SHA256SUMS.txt** - checksums. Build provenance: ``gh attestation verify <file> --repo $Repository``.",
    '',
    'Both downloads include .NET, so nothing else needs to be installed. Windows 10 (2004) or later, x64.'
)

New-Item -ItemType Directory -Force (Split-Path -Parent ([IO.Path]::GetFullPath($NotesFile))) | Out-Null
Set-Content -Path $NotesFile -Value ($notes -join "`n") -Encoding utf8

Set-Output 'release' 'true'
Set-Output 'version' $version
Set-Output 'tag' "v$version"
