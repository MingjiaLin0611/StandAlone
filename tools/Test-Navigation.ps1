param([string]$Source = "$PSScriptRoot/../StandAlone/Assets/Scripts/Flow/NavigationState.cs")
$ErrorActionPreference = 'Stop'
Add-Type -Path @($Source, (Join-Path (Split-Path $Source) 'SceneCatalog.cs'))
$state = [Nightfall.NavigationState]::new()
if ($state.TryBegin('Unknown')) { throw 'FAIL: unknown scene must not start a load' }
if (-not $state.TryBegin('TestMap')) { throw 'FAIL: first map load should be accepted' }
if ($state.TryBegin('Hideout')) { throw 'FAIL: duplicate transition accepted' }
if (-not $state.IsLoading) { throw 'FAIL: loading state not recorded' }
$state.Complete()
if ($state.IsLoading) { throw 'FAIL: transition did not release loading state' }
if (-not $state.TryBegin('MainMenu')) { throw 'FAIL: return to menu rejected' }
$state.Complete()
if (-not $state.TryBegin('Hideout')) { throw 'FAIL: second scene cycle rejected' }
'PASS: unknown scene, duplicate transition, completion and repeat cycle'
