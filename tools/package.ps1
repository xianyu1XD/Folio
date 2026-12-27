[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $tree = & .\tools\audit.ps1
    $id = 'Folio-1.0.0-rc.1'
    $dir = Join-Path (Get-Location) ('out\package-' + [guid]::NewGuid().ToString('N').Substring(0,10))
    $dist = Join-Path $dir 'dist'
    $stage = Join-Path $dir 'portable'
    New-Item -ItemType Directory -Path $dist,$stage | Out-Null
    $source = Join-Path $dist "$id-source.zip"
    git archive --format=zip --prefix=Folio/ "--output=$source" $tree
    if ($LASTEXITCODE) { throw 'Archive failed.' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($source,$dir)
    $code = Join-Path $dir 'Folio'
    $prior = @(Get-ChildItem Env: | Where-Object Name -Like 'FOLIO_*')
    try {
        foreach ($item in $prior) { Remove-Item -LiteralPath ("Env:" + $item.Name) }
        & "$code\build.ps1" -Benchmark
    } finally {
        foreach ($item in $prior) { Set-Item -LiteralPath ("Env:" + $item.Name) -Value $item.Value }
    }
    $exe = Join-Path $code 'out\Folio.exe'
    if ((Get-Item $exe).VersionInfo.ProductVersion -ne $id.Substring(6)) { throw 'Version mismatch.' }
    Copy-Item -LiteralPath $exe,"$code\SECURITY.md","$code\docs\DEPENDENCIES.md" -Destination $stage
    $intro = [IO.File]::ReadAllText("$code\docs\START.txt")
    [IO.File]::WriteAllText("$stage\START.txt",$intro,[Text.Encoding]::UTF8)
    $portable = Join-Path $dist "$id-win-x64.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($stage,$portable)
    $sums = foreach ($file in $source,$portable) {
        (Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($file)
    }
    [IO.File]::WriteAllLines("$dist\SHA256SUMS.txt",[string[]]$sums,[Text.Encoding]::ASCII)
    Write-Host "Built from $tree in $dist"
} finally { Pop-Location }
