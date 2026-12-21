# Builds the release files into dist\<version>\ (see docs/plan.md, v0.4 and v0.9):
#   dist\<version>\<flavour>\cobra-launcher.exe   (same file name every version, to update by replacing it; v0.8.2 renamed it)
#   dist\<version>\cobra-launcher-<version>-<flavour>.zip   (the exe, known-apps.json, controls.json, devices.json, graphics.json, THIRD-PARTY-NOTICES.md and README.md)
#   dist\<version>\cobra-launcher-<packVersion>-setup.exe   (v0.9: Velopack's installer, from the needs-dotnet10 build)
#   dist\<version>\CobraLauncher-<packVersion>-full.nupkg (+ -delta.nupkg with -Deltas), releases.win.json   (v0.9: what
#       installed copies update from; uploaded to the GitHub release next to Setup)
#   dist\<version>\velopack\   (vpk's own output folder, with its portable zip, which isn't shipped)
# Flavours:
#   standalone:      self-contained single exe, no .NET needed (big)
#   needs-dotnet10:  framework-dependent single exe, needs the .NET 10 Desktop Runtime (small); Setup installs the runtime
# Usage (from anywhere): powershell -ExecutionPolicy Bypass -File build-release.ps1 [-PackVersion 0.9.0-rc1] [-Deltas] [-Rc]
#   -PackVersion: the installer's version (default: the csproj <Version>); release.yml passes the tag's, -rc suffix included.
#   -Rc: a test build for the owner (v0.11): dist\<version>-rc<n>\, n one past the highest already there; the exe shows
#       v<version>-rc<n>, and the zips, Setup and packages carry it too. Earlier rc folders are kept.
#   -Deltas: first download the latest published release from the public repo, so vpk also builds a delta update.
# Windows PowerShell 5.1 compatible. Stops at the first failing step.
param(
    [string]$PackVersion = '',
    [switch]$Deltas,
    [switch]$Rc
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'ed-min-launcher-gui\ed-min-launcher-gui.csproj'
$exe = 'cobra-launcher.exe'
$packId = 'CobraLauncher'
$publicRepo = 'https://github.com/LCTFTW/elite-dangerous-cobra-launcher'

[xml]$csproj = Get-Content -Raw $project
$version = ($csproj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if (-not $version) { throw "No <Version> in $project" }
$folder = $version
$versionArgs = @()
if ($Rc) {
    $taken = Get-ChildItem (Join-Path $root 'dist') -Directory -ErrorAction SilentlyContinue |
        ForEach-Object { if ($_.Name -match ('^' + [regex]::Escape($version) + '-rc(\d+)$')) { [int]$Matches[1] } } |
        Measure-Object -Maximum
    $folder = "$version-rc$(1 + [int]$taken.Maximum)"
    $versionArgs = @("-p:InformationalVersion=$folder")
    if (-not $PackVersion) { $PackVersion = $folder }
}
if (-not $PackVersion) { $PackVersion = $version }

$dist = Join-Path $root "dist\$folder"
if (Test-Path $dist) { Remove-Item -Recurse -Force $dist }
New-Item -ItemType Directory -Force $dist | Out-Null

function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args -join ' ') failed with exit code $LASTEXITCODE" }
}

Write-Host "== Tests"
Invoke-Dotnet test (Join-Path $root 'ed-min-launcher-gui.sln') -c Release

$builds = @(
    @{ Name = 'standalone'; Args = @('--self-contained', '-p:IncludeNativeLibrariesForSelfExtract=true') },
    @{ Name = 'needs-dotnet10'; Args = @('--no-self-contained') }
)

foreach ($build in $builds) {
    $name = $build.Name
    $publish = Join-Path $dist "publish-$name"
    Write-Host "== Publish $name"
    Invoke-Dotnet publish $project -c Release -r win-x64 -p:PublishSingleFile=true -p:DebugType=None -o $publish @($build.Args) @versionArgs

    $out = Join-Path $dist $name
    New-Item -ItemType Directory -Force $out | Out-Null
    Copy-Item (Join-Path $publish $exe) $out
    # v0.9: the known companion apps, read from next to the exe (kept out of the single-file bundle).
    Copy-Item (Join-Path $publish 'known-apps.json') $out
    # v0.12: the control viewer's names, and the notice for the names taken from EDRefCard.
    Copy-Item (Join-Path $publish 'controls.json') $out
    # v0.12.1: controller brands for the viewer's device names.
    Copy-Item (Join-Path $publish 'devices.json') $out
    # v0.13: the graphics viewer's names.
    Copy-Item (Join-Path $publish 'graphics.json') $out
    Copy-Item (Join-Path $publish 'THIRD-PARTY-NOTICES.md') $out
    Copy-Item (Join-Path $root 'README.md') $out
    Compress-Archive -Path (Join-Path $out '*') -DestinationPath (Join-Path $dist "cobra-launcher-$folder-$name.zip")
    Remove-Item (Join-Path $out 'README.md')
    Remove-Item -Recurse -Force $publish
}

# v0.9: the installer and update package, from the needs-dotnet10 folder (the exe and its JSON and notice files). vpk is the local
# tool pinned in dotnet-tools.json, at the Velopack package's version.
Write-Host "== Velopack pack $PackVersion"
Invoke-Dotnet tool restore
$velopack = Join-Path $dist 'velopack'
New-Item -ItemType Directory -Force $velopack | Out-Null
if ($Deltas) {
    # The latest published release's full package, so vpk can build a delta from it. None yet (first release) is fine.
    & dotnet vpk download github --repoUrl $publicRepo --outputDir $velopack
    if ($LASTEXITCODE -ne 0) { Write-Warning "No earlier release downloaded (exit code $LASTEXITCODE): no delta package this time." }
}
Invoke-Dotnet vpk pack --packId $packId --packVersion $PackVersion --packTitle 'Cobra Launcher' --packAuthors LCTFTW `
    --mainExe $exe --framework net10.0-x64-desktop --icon (Join-Path $root 'ed-min-launcher-gui\icon\cobra-launcher.ico') `
    --packDir (Join-Path $dist 'needs-dotnet10') --outputDir $velopack

# What the GitHub release gets: Setup under our naming, this version's packages and the feed. Not the downloaded older
# package, not Velopack's portable zip (the owner keeps our own zips for that).
Copy-Item (Join-Path $velopack "$packId-win-Setup.exe") (Join-Path $dist "cobra-launcher-$PackVersion-setup.exe")
Get-ChildItem $velopack -Filter "$packId-$PackVersion-*.nupkg" | Copy-Item -Destination $dist
Copy-Item (Join-Path $velopack 'releases.win.json') $dist

Write-Host "== Done: $dist"
Get-ChildItem $dist -Recurse -File | ForEach-Object { '{0,-52} {1,8:N1} MB' -f $_.FullName.Substring($dist.Length + 1), ($_.Length / 1MB) }
