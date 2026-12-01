$ErrorActionPreference='Stop'
$scripts = "$PSScriptRoot/../StandAlone/Assets/Scripts"
Add-Type -Path @(
    "$scripts/Combat/WeaponCarry.cs",
    "$scripts/Combat/WeaponState.cs",
    "$scripts/Inventory/ItemCatalog.cs",
    "$scripts/Inventory/GridInventory.cs",
    "$scripts/Inventory/WearableLoadout.cs",
    "$scripts/Inventory/WeaponLoadout.cs"
)
$ammo = [Nightfall.GridItem]::new([Nightfall.ItemCatalog]::Get('ammo_556_2'))
$pockets = [Nightfall.GridInventory]::new(4, 1)
$holder = [Nightfall.WeaponCarry]::new([Nightfall.WeaponLoadout]::new(), $pockets, [Nightfall.WearableLoadout]::new())
if (-not $pockets.TryPack($ammo)) { throw 'Reserve setup' }
$gun = $holder.HeldItem.Magazine
if(-not $gun.TryFire(0)) { throw 'First shot rejected' }
if($gun.TryFire(0.05)) { throw 'Cadence bypassed' }
for($i=1;$i -lt 30;$i++) { if(-not $gun.TryFire($i * 0.2)) { throw 'Early empty magazine' } }
if($gun.Rounds -ne 0 -or $gun.TryFire(10)) { throw 'Empty weapon fired' }
if(-not $gun.BeginReload($holder, 10)) { throw 'Reload rejected' }
if($gun.BeginReload($holder, 10.5) -or $gun.TryFire(11)) { throw 'Reload gating failed' }
$gun.Tick(11.5)
if($gun.Rounds -ne 0) { throw 'Reload completed early' }
$gun.Tick(13.87)
if($gun.Rounds -ne 30 -or $gun.IsReloading) { throw 'Reload failed' }
if(-not $gun.TryFire(13.87)) { throw 'Reload did not release weapon' }
if ($ammo.Owner -or $ammo.AmmoCount -ne 0 -or $gun.LastFiredRound.AmmoTier -ne 2) { throw 'Ammo conservation or tier' }
'PASS: cadence, magazine capacity, empty fire, reload timer and shooting gate'
