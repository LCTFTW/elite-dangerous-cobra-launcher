# PreToolUse guard for the Bash and PowerShell tools.
# Reads the hook payload (JSON) on stdin. Exits 2 with a reason on stderr to block the call.
# Windows PowerShell 5.1 compatible: no ?? / ?. / && operators.

$ErrorActionPreference = 'Stop'
[Console]::InputEncoding = [System.Text.Encoding]::UTF8

try {
    $payload = [Console]::In.ReadToEnd() | ConvertFrom-Json
} catch {
    exit 0  # unreadable payload: don't block
}

$cmd = [string]$payload.tool_input.command
if ([string]::IsNullOrWhiteSpace($cmd)) { exit 0 }

function Block([string]$reason) {
    [Console]::Error.WriteLine("Blocked by .claude/hooks/guard-git.ps1: $reason")
    exit 2
}

# 0. Frontier credentials (min-ed-launcher's .frontier-<alias>.cred files). Never touch them.
# A guardrail, not a sandbox: it catches direct names, wildcards and recursive reads in that folder.
if ($cmd -match '(?i)\.cred\b|\.frontier-') { Block 'command mentions a Frontier credential file.' }
$mledFolder = '(?i)(appdata[\\/]+local|localappdata%?)[\\/]+min-ed-launcher'
if ($cmd -match $mledFolder) {
    if ($cmd -match '[*?]') { Block 'wildcard in the min-ed-launcher folder (would match .cred files). Name the gui_*.json file explicitly.' }
    if ($cmd -match '(?i)(\s-[a-z]*r[a-z]*\b|-Recurse\b|\bfind\b|\bxargs\b)') { Block 'recursive access to the min-ed-launcher folder.' }
    if ($cmd -match '(?i)\|\s*(cat|type|gc|Get-Content|ForEach-Object|%|foreach)\b') { Block 'piping the min-ed-launcher folder into a reader.' }
}

if ($cmd -notmatch '\bgit\b') { exit 0 }

$cwd = [string]$payload.cwd
if ([string]::IsNullOrWhiteSpace($cwd)) { $cwd = (Get-Location).Path }

# Paths that must never be staged: build output, IDE state, NuGet packages, signing keys, credentials.
$forbidden = '(^|[\\/\s"''])(bin|obj|\.vs|packages)([\\/]|$)|\.pfx\b|\.cred\b|\.csproj\.user\b|settings\.local\.json'

# 1. History rewrites
if ($cmd -match '\bgit\b[^|;&]*\bcommit\b[^|;&]*--amend') { Block 'no --amend; make a new commit instead.' }
if ($cmd -match '\bgit\b[^|;&]*\brebase\b') { Block 'no rebase; ask the owner first.' }
if ($cmd -match '\bgit\b[^|;&]*\bpush\b[^|;&]*(\s-f\b|--force|\s\+\S)') { Block 'no force push.' }
if ($cmd -match '\bgit\b[^|;&]*\breset\b[^|;&]*--hard') { Block 'no reset --hard; ask the owner first.' }

# 2. Staging forbidden files
if ($cmd -match '\bgit\b[^|;&]*\badd\b([^|;&]*)') {
    $addArgs = $Matches[1]
    if ($addArgs -match '(\s-f\b|--force)') { Block 'git add --force bypasses .gitignore.' }
    if ($addArgs -match $forbidden) { Block "staging generated or secret files ($addArgs)." }
}

# 3 + 4. Commit checks
if ($cmd -match '\bgit\b[^|;&]*\bcommit\b') {
    Push-Location $cwd
    try {
        $branch = (git rev-parse --abbrev-ref HEAD 2>$null)
        if ($branch -eq 'main' -or $branch -eq 'master') {
            Block "committing on '$branch'; create a version branch first (see the version skill)."
        }
        # Deletions are allowed (that's how generated files get untracked).
        $staged = @(git diff --cached --name-only --diff-filter=ACMRT 2>$null)
        $bad = @($staged | Where-Object { $_ -match $forbidden })
        if ($bad.Count -gt 0) {
            Block ("forbidden files staged: " + (($bad | Select-Object -First 5) -join ', '))
        }
    } finally {
        Pop-Location
    }
}

exit 0
