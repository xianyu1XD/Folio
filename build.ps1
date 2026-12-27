[CmdletBinding()]
param(
    [switch]$Test,
    [switch]$Browser,
    [switch]$Office,
    [switch]$Benchmark,
    [switch]$BuildTest
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Push-Location $PSScriptRoot
try {
    $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $csc = Join-Path $fw 'csc.exe'
    if (!(Test-Path -LiteralPath $csc)) { throw 'Windows x64 with .NET Framework 4.8 is required.' }
    $output = Join-Path $PSScriptRoot 'out'
    New-Item -ItemType Directory -Path $output -Force | Out-Null
    $common = @('/nologo','/codepage:65001','/target:winexe','/platform:x64','/optimize+','/warn:4',
        '/r:System.Web.Extensions.dll','/r:System.Security.dll','/r:System.Numerics.dll','/r:System.Xaml.dll',
        '/r:Microsoft.CSharp.dll','/r:System.Windows.Forms.dll','/win32icon:assets\Folio.ico')
    foreach ($dll in 'WindowsBase','PresentationFramework','PresentationCore') {
        $common += "/r:$fw\WPF\$dll.dll"
    }
    foreach ($file in Get-ChildItem 'src/*.xaml','assets/*.png','adapters/*.js','adapters/*.cjs','adapters/*.py' -File | Sort-Object Name) {
        $common += "/resource:$($file.FullName),$($file.Name)"
    }
    $sources = @(Get-ChildItem src -File -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
    & $csc @common '/out:out\Folio.exe' @sources
    if ($LASTEXITCODE) { throw 'Production build failed.' }
    if ($Test -or $Benchmark -or $Browser -or $Office -or $BuildTest) {
        $lab = Join-Path $output ('test-' + [guid]::NewGuid().ToString('N').Substring(0,10))
        New-Item -ItemType Directory -Path $lab | Out-Null
        $runner = Join-Path $lab 'Tests.exe'
        $tests = @(Get-ChildItem tests -File -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
        & $csc @common /define:FOLIO_TESTS "/out:$runner" @sources @tests
        if ($LASTEXITCODE) { throw 'Test compilation failed.' }
        $flags = @('--test')
        if ($Benchmark) { $flags += '--benchmark' }
        if ($Browser) { $flags += '--browser' }
        if ($Office) { $flags += '--office' }
        if ($BuildTest -and !$Office) { $flags += '--localtest' }
        $job = Start-Process -FilePath $runner -WorkingDirectory $lab -ArgumentList $flags -PassThru -WindowStyle Hidden
        if (!$job.WaitForExit(720000)) { $job.Kill(); throw 'Test suite timed out.' }
        if ($job.ExitCode) {
            if (Test-Path "$lab\err.txt") { Get-Content "$lab\err.txt" -Encoding UTF8 }
            throw "Tests failed ($($job.ExitCode))"
        }
        $lines = @(Get-Content "$lab\report.txt" -Encoding UTF8)
        if ($lines.Count -lt 73) { throw 'Incomplete suite.' }
        if ($Benchmark) { Get-Content "$lab\benchmark.csv" -Encoding UTF8 }
        Write-Output "$($lines.Count) checks passed. Report in $lab"
    }
    Get-FileHash -Algorithm SHA256 "$output\Folio.exe"
} finally { Pop-Location }
