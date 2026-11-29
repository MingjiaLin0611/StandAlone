param(
    [string]$Editor = "C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Unity.exe",
    [string]$OutputDirectory,
    [string]$TestFilter = "PortToRangeEquipmentTests;WearableWindowTests.SearchEquipSwapAndReopenWornStorageInMenu;InventoryFlowTests.SearchSwitchesBetweenCrateAndFallenPatrol"
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
if (!$OutputDirectory) { $OutputDirectory = Join-Path $root "staging/windows-gameplay" }
$directory = (New-Item -ItemType Directory -Path $OutputDirectory -Force).FullName
# Separate runs keep a stale binary or report from satisfying a later verification.
$run = (New-Item -ItemType Directory -Path (Join-Path $directory ([guid]::NewGuid().ToString("N")))).FullName
$project = Join-Path $root "StandAlone"
$report = Join-Path $run "gameplay.xml"
$previousMute = $env:NIGHTFALL_MUTE_AUDIO
$previousReport = $env:NIGHTFALL_PLAYER_RESULTS

function Invoke-UnityProcess($exe, $arguments, $timeoutSeconds) {
    $proc = Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -PassThru
    try {
        if (!$proc.WaitForExit($timeoutSeconds * 1000)) {
            $proc.Kill()
            throw "Process timed out. Inspect the logs in $run"
        }
        if ($proc.ExitCode -ne 0) { throw "Process exited with $($proc.ExitCode). Inspect $run" }
    } finally { $proc.Dispose() }
}

try {
    $env:NIGHTFALL_MUTE_AUDIO = "1"
    $env:NIGHTFALL_PLAYER_RESULTS = $report
    $buildLog = Join-Path $run "build.log"
    Invoke-UnityProcess $Editor @("-batchmode", "-nosound", "-projectPath", ('"{0}"' -f $project),
        "-runTests", "-testPlatform", "StandaloneWindows64", "-testFilter", ('"{0}"' -f $TestFilter),
        "-nightfallBuildTestPlayer", "-buildPlayerPath", ('"{0}"' -f $run), "-logFile", ('"{0}"' -f $buildLog)) 1200
    $player = Join-Path $run "PlayerWithTests/PlayerWithTests.exe"
    if (!(Test-Path -LiteralPath $player) -or !(Select-String -LiteralPath $buildLog -SimpleMatch "Build Finished, Result: Success" -Quiet)) {
        throw "Windows test player build failed. Inspect $buildLog"
    }
    Invoke-UnityProcess $player @("-batchmode", "-nosound", "-force-d3d11", "-screen-width", "1600", "-screen-height", "900",
        "-logFile", ('"{0}"' -f (Join-Path $run "player.log"))) 300
    $suite = ([xml](Get-Content -Raw -LiteralPath $report -Encoding UTF8)).DocumentElement
    if ($suite.result -ne "Passed" -or [int]$suite.total -lt 1 -or $suite.passed -ne $suite.total) {
        throw "Failed, skipped or empty player run. Inspect $report"
    }
    Write-Output "Windows gameplay tests passed $($suite.passed)/$($suite.total). $report"
} finally {
    $env:NIGHTFALL_MUTE_AUDIO = $previousMute
    $env:NIGHTFALL_PLAYER_RESULTS = $previousReport
}
