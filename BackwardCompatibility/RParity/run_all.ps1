<#
.SYNOPSIS
    Regenerates the R ddrp_v3 golden outputs used by RParityTests.
.DESCRIPTION
    Runs the level-1 harness (run_point.R) for every supported species and
    degree-day method, writing to DDRP.UnitTests/Reference/RParity/<species>/<calctype>/.
    With -Upstream, runs the original ddrp_v3 species files (spp_params/ddrp_v3, the ones that have a CTIFL
    database counterpart) with their own degree-day method, into DDRP.UnitTests/Reference/RParityUpstream/.
.PARAMETER Upstream
    Run the original ddrp_v3 parameter files instead of the CTIFL exports.
.PARAMETER DdrpV3Dir
    Local clone of https://github.com/bbarker505/ddrp_v3 (default: $env:DDRP_V3_DIR or D:\repos\ddrp_v3).
.PARAMETER Rscript
    Rscript executable (default: R 4.6.0).
#>
param(
    [switch]$Upstream,
    [string]$DdrpV3Dir = $(if ($env:DDRP_V3_DIR) { $env:DDRP_V3_DIR } else { 'D:\repos\ddrp_v3' }),
    [string]$Rscript = 'C:\Program Files\R\R-4.6.0\bin\Rscript.exe',
    [string[]]$Species = @('BrownMarmoratedStinkBug', 'CarrotRustFly_1', 'CarrotRustFly_2',
        'EuropeanEarwig_1', 'EuropeanEarwig_2', 'GreenCitrusAphid', 'PlumFruitMoth', 'PlumSawfly', 'RhodesianTobaccoCapsid', 'RosyAppleAphid', 'WhitePeachScale'),
    [string[]]$CalcTypes = @('average', 'triangle', 'singleSine'),
    [int]$ThrottleLimit = [Math]::Max(1, [Environment]::ProcessorCount - 2)
)
$ErrorActionPreference = 'Stop'
$harness = $PSScriptRoot
$repo = Resolve-Path (Join-Path $harness '..\..')
$weather = Join-Path $harness 'weather\synthetic_2023.csv'
$paramsDir = Join-Path $repo 'BackwardCompatibility\SppParams'
$target = Join-Path $repo 'DDRP.UnitTests\Reference\RParity'
if ($Upstream) {
    # Original ddrp_v3 files with a CTIFL database counterpart (see spp_params/ddrp_v3/README.md);
    # EAB_old (extra "F" stage), JPB and JPB2 have none. Each runs with its own calctype.
    $paramsDir = Join-Path $paramsDir 'ddrp_v3'
    $target = Join-Path $repo 'DDRP.UnitTests\Reference\RParityUpstream'
    if (-not $PSBoundParameters.ContainsKey('Species')) {
        $Species = @('ALB', 'ASRB', 'CGN', 'EAB', 'ECW', 'FCM', 'FCM2', 'JPSB', 'LBAM', 'OAB', 'OWBW2',
            'PTLM', 'SLF', 'SLI', 'SLYM', 'STB', 'SUNP', 'TABS')
    }
    if (-not $PSBoundParameters.ContainsKey('CalcTypes')) { $CalcTypes = @('own') }
}

if (-not (Test-Path $weather)) { & $Rscript (Join-Path $harness 'make_weather.R') $weather }
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item $weather (Join-Path $target 'weather.csv') -Force

$jobs = foreach ($sp in $Species) {
    $params = Join-Path $paramsDir "$sp.params"
    Copy-Item $params (Join-Path $target "$sp.params") -Force
    foreach ($ct in $CalcTypes) {
        # "own": the method declared in the file (calctype <- "...").
        if ($ct -eq 'own') {
            $ct = (Select-String -Path $params -Pattern '^\s*calctype\s*<-\s*"([^"]+)"').Matches[0].Groups[1].Value
        }
        [pscustomobject]@{ Species = $sp; CalcType = $ct; Params = $params }
    }
}

# Each run takes a few minutes (terra stacks one layer per day): run them in parallel.
$failures = $jobs | ForEach-Object -ThrottleLimit $ThrottleLimit -Parallel {
    $out = Join-Path $using:target "$($_.Species)\$($_.CalcType)"
    $log = & $using:Rscript (Join-Path $using:harness 'run_point.R') --params $_.Params --weather $using:weather `
        --out $out --calctype $_.CalcType --ncohort 7 --ddrp_v3 $using:DdrpV3Dir 2>&1
    if ($LASTEXITCODE -ne 0) { "$($_.Species)/$($_.CalcType): $($log -join ' ')" }
    else { Write-Host "OK $($_.Species)/$($_.CalcType)" }
}
if ($failures) { throw "R harness failed:`n$($failures -join "`n")" }
