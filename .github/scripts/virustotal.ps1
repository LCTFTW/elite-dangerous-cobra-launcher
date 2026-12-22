# Uploads a release's files to VirusTotal and writes the report links as Markdown for the release notes (v0.14).
# Called by release.yml. The key comes from the VT_API_KEY environment variable; without it, nothing happens.
# Doesn't wait for the scans: a report's address follows from the file's SHA-256. A file that can't be uploaded gets a
# warning and no link. The free API allows 4 requests a minute, hence the pause. Uploaded files are shared with
# VirusTotal's community and the antivirus companies.
param(
    [Parameter(Mandatory)] [string]$Folder,
    [Parameter(Mandatory)] [string]$NotesFile,
    [string]$ApiBase = 'https://www.virustotal.com/api/v3',
    [int]$PauseSeconds = 16,
    [int]$RetrySeconds = 60
)
$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($env:VT_API_KEY)) {
    Write-Host '::warning::VT_API_KEY is not set, so the files are not sent to VirusTotal.'
    exit 0
}
$key = $env:VT_API_KEY.Trim()
$api = [Uri]$ApiBase
$script:first = $true

function Invoke-VirusTotal([string]$Url, [string[]]$Arguments) {
    if (-not $script:first) { Start-Sleep -Seconds $PauseSeconds }
    $script:first = $false
    $body = (& curl.exe --silent --show-error --fail-with-body --max-time 300 -H "x-apikey: $key" @Arguments $Url) -join "`n"
    if ($LASTEXITCODE) { throw "curl exit code $LASTEXITCODE. $body" }
    return ($body | ConvertFrom-Json).data
}

function Send-File([IO.FileInfo]$File) {
    $url = "$ApiBase/files"
    if ($File.Length -gt 32MB) {
        # Bigger files go to an address of their own, good for one upload. Its documentation shows it with http: never
        # send the key like that, or to another site.
        $upload = [UriBuilder][string](Invoke-VirusTotal "$ApiBase/files/upload_url" @())
        if ($upload.Host -ne $api.Host -and -not $upload.Host.EndsWith('.virustotal.com')) { throw "Unexpected upload address: $($upload.Host)" }
        if ($upload.Scheme -ne $api.Scheme) {
            $upload.Scheme = $api.Scheme
            $upload.Port = -1
        }
        $url = $upload.Uri.AbsoluteUri
    }
    $data = Invoke-VirusTotal $url @('-F', "file=@$($File.Name)")
    if (-not $data.id) { throw 'No analysis id in the answer.' }
}

$notes = @('## VirusTotal reports', 'A new report can take a few minutes to fill in.', '')
Push-Location $Folder
try {
    foreach ($file in Get-ChildItem -File | Where-Object { $_.Extension -in '.exe', '.zip', '.nupkg' } | Sort-Object Name) {
        foreach ($attempt in 1, 2) {
            try {
                Send-File $file
                $hash = (Get-FileHash $file.Name -Algorithm SHA256).Hash.ToLower()
                $notes += "- [$($file.Name)](https://www.virustotal.com/gui/file/$hash)"
                # After every file, so a later problem doesn't lose the links so far.
                [IO.File]::WriteAllText($NotesFile, (($notes -join "`n") + "`n"))
                Write-Host "Sent $($file.Name)"
                break
            }
            catch {
                if ($attempt -eq 2) { Write-Host "::warning::$($file.Name) was not sent to VirusTotal: $(($_.Exception.Message -replace '\s+', ' '))" }
                else { Start-Sleep -Seconds $RetrySeconds }
            }
        }
    }
}
finally { Pop-Location }
exit 0
