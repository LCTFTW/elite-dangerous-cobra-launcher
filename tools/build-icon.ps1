# Builds ed-min-launcher-gui\icon\cobra-launcher.ico from the two SVGs next to it (v0.8.2):
#   cobra-launcher-small.svg  -> 16, 20, 24 px (simplified, readable at taskbar and title bar sizes)
#   cobra-launcher.svg        -> 32, 40, 48, 64, 256 px
# The SVGs are rendered by headless Microsoft Edge (a canvas per size; no package needed). Sizes below 256 are stored
# as 32-bit BMP entries, 256 as PNG, which every Windows and System.Drawing.Icon read.
# Usage (from anywhere): powershell -ExecutionPolicy Bypass -File tools\build-icon.ps1
# Then copy the .ico's base64 into the three $this.Icon entries of the .resx files (the script prints how).
# Windows PowerShell 5.1 compatible.

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$iconDir = Join-Path $root 'ed-min-launcher-gui\icon'
$out = Join-Path $iconDir 'cobra-launcher.ico'
$plan = @(
    @{ Svg = 'cobra-launcher-small.svg'; Sizes = @(16, 20, 24) },
    @{ Svg = 'cobra-launcher.svg'; Sizes = @(32, 40, 48, 64, 256) }
)

$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge not found' }

$jobs = foreach ($p in $plan) {
    $svg = Get-Content -Raw (Join-Path $iconDir $p.Svg)
    $b64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($svg))
    foreach ($s in $p.Sizes) { "['data:image/svg+xml;base64,$b64',$s]" }
}

# Each size: raw RGBA (for BMP entries) or a PNG data URL (256), written into the page for --dump-dom.
$html = @"
<html><body><pre id=out></pre><script>
const jobs = [$($jobs -join ',')];
const lines = []; let left = jobs.length;
jobs.forEach(([src, s], i) => { const img = new Image(); img.onload = () => {
  const c = document.createElement('canvas'); c.width = s; c.height = s;
  const g = c.getContext('2d'); g.drawImage(img, 0, 0, s, s);
  let data;
  if (s >= 256) { data = 'png:' + c.toDataURL('image/png').split(',')[1]; }
  else { const px = g.getImageData(0, 0, s, s).data; let bin = ''; for (let k = 0; k < px.length; k++) bin += String.fromCharCode(px[k]); data = 'rgba:' + btoa(bin); }
  lines[i] = s + ' ' + data;
  if (--left == 0) document.getElementById('out').textContent = '\n' + lines.join('\n');   // first line too starts a line
}; img.src = src; });
</script></body></html>
"@
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('cobra-icon-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $tmp | Out-Null
try {
    $page = Join-Path $tmp 'render.html'
    [IO.File]::WriteAllText($page, $html)
    # Edge writes harmless errors to stderr, which 'Stop' would turn into a failure.
    $ErrorActionPreference = 'Continue'
    $dom = & $edge --headless --disable-gpu --virtual-time-budget=5000 "--user-data-dir=$tmp\profile" --dump-dom ('file:///' + ($page -replace '\\', '/')) 2>$null | Out-String
}
finally {
    $ErrorActionPreference = 'Stop'
    Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
}

$entries = [regex]::Matches($dom, '(?m)^(\d+) (png|rgba):([A-Za-z0-9+/=]+)') | ForEach-Object {
    $size = [int]$_.Groups[1].Value
    $bytes = [Convert]::FromBase64String($_.Groups[3].Value)
    if ($_.Groups[2].Value -eq 'rgba') {
        # BITMAPINFOHEADER, then BGRA rows bottom-up, then an all-zero AND mask (rows padded to 4 bytes).
        $ms = New-Object IO.MemoryStream
        $w = New-Object IO.BinaryWriter($ms)
        $w.Write([int]40); $w.Write([int]$size); $w.Write([int]($size * 2)); $w.Write([int16]1); $w.Write([int16]32)
        $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0)
        for ($y = $size - 1; $y -ge 0; $y--) {
            for ($x = 0; $x -lt $size; $x++) {
                $i = ($y * $size + $x) * 4
                $w.Write([byte]$bytes[$i + 2]); $w.Write([byte]$bytes[$i + 1]); $w.Write([byte]$bytes[$i]); $w.Write([byte]$bytes[$i + 3])
            }
        }
        $maskRow = [int]([Math]::Ceiling($size / 32.0) * 4)
        $w.Write((New-Object byte[] ($maskRow * $size)))
        $w.Flush(); $bytes = $ms.ToArray()
    }
    @{ Size = $size; Bytes = $bytes }
}
if (@($entries).Count -ne 8) { throw "Expected 8 sizes from Edge, got $(@($entries).Count)" }

$ms = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter($ms)
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$entries.Count)
$offset = 6 + 16 * $entries.Count
foreach ($e in $entries) {
    $dim = if ($e.Size -ge 256) { 0 } else { $e.Size }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$e.Bytes.Length); $w.Write([int]$offset)
    $offset += $e.Bytes.Length
}
foreach ($e in $entries) { $w.Write($e.Bytes) }
$w.Flush()
[IO.File]::WriteAllBytes($out, $ms.ToArray())
Write-Host "Wrote $out ($((Get-Item $out).Length) bytes): $(($entries | ForEach-Object { $_.Size }) -join ', ') px"
