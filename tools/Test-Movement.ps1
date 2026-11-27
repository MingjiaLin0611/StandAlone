$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/../StandAlone/Assets/Scripts/Player/MovementSpeed.cs"
foreach($case in @(@($false,$false,3.5),@($true,$false,6),@($false,$true,1.5),@($true,$true,1.5))) {
    $actual=[Nightfall.MovementSpeed]::Resolve($case[0],$case[1])
    if([Math]::Abs($actual-$case[2]) -gt 0.001) { throw "Unexpected upright speed $actual" }
}
foreach ($quiet in @($false,$true)) {
    $expected=if ($quiet) {0.75} else {1.8}
    $actual=[Nightfall.MovementSpeed]::Resolve($true,$quiet,$true)
    if ([Math]::Abs($actual-$expected) -gt 0.001) { throw "Unexpected crouch speed $actual" }
}
'PASS: upright and crouching speeds, quiet and crouch take precedence over sprint'
