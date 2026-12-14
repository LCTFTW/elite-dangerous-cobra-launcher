# Builds the two release exes and a zip of each into dist\<version>\ (see docs/plan.md, v0.4):
#   dist\<version>\<flavour>\cobra-launcher.exe   (same file name every version, to update by replacing it; v0.8.2 renamed it)
#   dist\<version>\cobra-launcher-<version>-<flavour>.zip   (the exe, known-apps.json and README.md)
# Flavours:
#   standalone:      self-contained single exe, no .NET needed (big)
#   needs-dotnet10:  framework-dependent single exe, needs the .NET 10 Desktop Runtime (small)
# Usage (from anywhere): powershell -ExecutionPolicy Bypass -File build-release.ps1
# Windows PowerShell 5.1 compatible. Stops at the first failing step.

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'ed-min-launcher-gui\ed-min-launcher-gui.csproj'

[xml]$csproj = Get-Content -Raw $project
$version = ($csproj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if (-not $version) { throw "No <Version> in $project" }

$dist = Join-Path $root "dist\$version"
if (Test-Path $dist) { Remove-Item -Recurse -Force $dist }
New-Item -ItemType Directory -Force $dist | Out-Null

function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args -join ' ') failed with exit code $LASTEXITCODE" }
}

Write-Host "== Tests"
Invoke-Dotnet test (Join-Path $root 'ed-min-launcher-gui.sln')

$builds = @(
    @{ Name = 'standalone'; Args = @('--self-contained', '-p:IncludeNativeLibrariesForSelfExtract=true') },
    @{ Name = 'needs-dotnet10'; Args = @('--no-self-contained') }
)

foreach ($build in $builds) {
    $name = $build.Name
    $publish = Join-Path $dist "publish-$name"
    Write-Host "== Publish $name"
    Invoke-Dotnet publish $project -c Release -r win-x64 -p:PublishSingleFile=true -p:DebugType=None -o $publish @($build.Args)

    $out = Join-Path $dist $name
    New-Item -ItemType Directory -Force $out | Out-Null
    Copy-Item (Join-Path $publish 'cobra-launcher.exe') $out
    # v0.9: the known companion apps, read from next to the exe (kept out of the single-file bundle).
    Copy-Item (Join-Path $publish 'known-apps.json') $out
    Copy-Item (Join-Path $root 'README.md') $out
    Compress-Archive -Path (Join-Path $out '*') -DestinationPath (Join-Path $dist "cobra-launcher-$version-$name.zip")
    Remove-Item (Join-Path $out 'README.md')
    Remove-Item -Recurse -Force $publish
}

Write-Host "== Done: $dist"
Get-ChildItem $dist -Recurse -File | ForEach-Object { '{0,-52} {1,8:N1} MB' -f $_.FullName.Substring($dist.Length + 1), ($_.Length / 1MB) }
