# publish-release.ps1
# Publishes locally built artifacts from build/ to a GitHub Release using gh CLI.

[CmdletBinding()]
param(
    [string]$Tag = "",
    [string]$Title = "",
    [switch]$Draft,
    [switch]$Prerelease,
    [switch]$Latest,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

$RepoRoot = $PSScriptRoot
if ((Split-Path $RepoRoot -Leaf) -eq "workflowScripts") {
    $RepoRoot = Split-Path $RepoRoot -Parent
}

function Get-DefaultVersion {
    param([string]$Root)
    $VersionFile = Join-Path $Root "unity\Assets\Resources\version.txt"
    if (-not (Test-Path $VersionFile)) {
        throw "Version file not found: $VersionFile"
    }
    $Lines = Get-Content $VersionFile
    return $Lines[0].Trim()
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    throw "GitHub CLI (gh) is required but was not found on PATH."
}

$Version = if ($env:PACKAGE_VERSION) { $env:PACKAGE_VERSION } else { Get-DefaultVersion -Root $RepoRoot }
if ([string]::IsNullOrWhiteSpace($Tag)) {
    $Tag = $Version
}
if ([string]::IsNullOrWhiteSpace($Title)) {
    $Title = $Tag
}

$BuildDir = Join-Path $RepoRoot "build"
if (-not (Test-Path $BuildDir)) {
    throw "Build directory not found: $BuildDir. Run workflowScripts\build.ps1 first."
}

$CandidateFiles = @(
    "valkyrie-windows-$Version.zip",
    "valkyrie-windows-$Version.7z",
    "valkyrie-windows-$Version.exe",
    "valkyrie-macos-$Version.tar.gz",
    "valkyrie-linux-$Version.tar.gz",
    "Valkyrie-android-$Version.apk"
) | ForEach-Object { Join-Path $BuildDir $_ } | Where-Object { Test-Path $_ }

if (-not $CandidateFiles -or $CandidateFiles.Count -eq 0) {
    throw "No packaged artifacts found in $BuildDir for version '$Version'."
}

Write-Host "Release Tag: $Tag" -ForegroundColor Cyan
Write-Host "Artifacts:" -ForegroundColor Cyan
$CandidateFiles | ForEach-Object { Write-Host "  - $_" }

if ($DryRun) {
    Write-Host "DryRun enabled; no GitHub Release created or updated." -ForegroundColor Yellow
    exit 0
}

$ReleaseExists = $false
$PrevEap = $ErrorActionPreference
$ErrorActionPreference = "Continue"
gh release view $Tag *> $null
if ($LASTEXITCODE -eq 0) {
    $ReleaseExists = $true
}
$ErrorActionPreference = $PrevEap

if ($ReleaseExists) {
    Write-Host "Release '$Tag' already exists; uploading artifacts with --clobber..." -ForegroundColor Yellow
    gh release upload $Tag @CandidateFiles --clobber
    if ($LASTEXITCODE -ne 0) { throw "gh release upload failed with exit code $LASTEXITCODE" }
}
else {
    $Args = @("release", "create", $Tag) + $CandidateFiles + @("--title", $Title, "--generate-notes")
    if ($Draft) { $Args += "--draft" }
    if ($Prerelease) { $Args += "--prerelease" }
    if ($Latest) { $Args += "--latest" }

    Write-Host "Creating GitHub Release '$Tag'..." -ForegroundColor Green
    & gh @Args
    if ($LASTEXITCODE -ne 0) { throw "gh release create failed with exit code $LASTEXITCODE" }
}

Write-Host "Release '$Tag' published." -ForegroundColor Green
