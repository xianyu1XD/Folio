[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Push-Location (Join-Path $PSScriptRoot '..')
try {
    if ((git rev-parse --show-prefix) -or $LASTEXITCODE) { throw 'Run from the Folio repository.' }
    $tree = git write-tree
    if ($LASTEXITCODE) { throw 'Cannot snapshot index.' }
    $entries = @(git ls-tree -r $tree)
    if ($LASTEXITCODE -or !$entries.Count) { throw 'Empty index.' }
    $allowed = @(
        '\.(editorconfig|gitattributes|gitignore)', 'build\.ps1',
        '(README|CONTRIBUTING|SECURITY)\.md', '\.github/workflows/windows\.yml',
        'docs/(Team\.png|Collaboration\.png|Home\.png|Orders\.png|START\.txt|ARCHITECTURE\.md|DEPENDENCIES\.md|RELEASE\.md)',
        'assets/(Folio\.ico|((Luna|Sol)(Land|Sky|Orb)|Astra(Sky|Rings|Orb)|Mist)\.png)',
        'src/([A-Za-z]+\.cs|ui\.xaml|prefs\.xaml)', 'tests/([A-Za-z]+Tests|Tests|Benchmark)\.cs',
        'adapters/(folio-paper\.py|player\.cjs|(motion|studio)-kit\.js)',
        'tools/((audit|package)\.ps1|(MakeIcon|Celestial)\.py)'
    ) -join '|'
    $risk = @(
        '(?i)[a-z]:[\\/]+(users|documents and settings)[\\/]', '/(home|Users)/[a-zA-Z0-9_-]+/',
        '(?i)(sk-[a-z0-9_-]{20,}|gh[pousr]_[a-z0-9]{28,}|github_pat_[a-z0-9_]{24,})',
        '-----BEGIN [A-Z ]*PRIVATE KEY-----', '(?i)Bearer\s+[a-zA-Z0-9_.+/=-]{18,}',
        '(?i)(api[_-]?key|token|secret|password)\s*[:=]\s*["''][^"''\s]{24,}["'']'
    ) -join '|'
    foreach ($entry in $entries) {
        if ($entry -cnotmatch '^100644 blob ([a-f0-9]+)\t(.+)$') { throw 'Unsupported file type.' }
        $blob = $Matches[1]
        $file = $Matches[2]
        if ($file -cnotmatch "^($allowed)$") { throw "Unapproved file in snapshot $file" }
        if ($file -match '\.(png|ico)$') { continue }
        $data = (git cat-file blob $blob) -join "`n"
        if ($LASTEXITCODE -or $data.Contains([char]0) -or $data -match $risk) {
            throw "Review staged content in $file"
        }
    }
    Write-Host "$($entries.Count) staged files passed the release allowlist and pattern scan."
    $tree
} finally { Pop-Location }
