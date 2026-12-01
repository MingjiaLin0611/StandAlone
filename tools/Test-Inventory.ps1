$ErrorActionPreference='Stop'
$scripts = "$PSScriptRoot/../StandAlone/Assets/Scripts"
Add-Type -Path @(
    "$scripts/Combat/WeaponCarry.cs",
    "$scripts/Combat/WeaponState.cs",
    "$scripts/Inventory/ItemCatalog.cs",
    "$scripts/Inventory/GridInventory.cs",
    "$scripts/Inventory/WearableLoadout.cs",
    "$scripts/Inventory/WeaponLoadout.cs",
    "$scripts/Inventory/HideoutStorage.cs",
    "$scripts/Inventory/InventorySession.cs",
    "$scripts/Inventory/SearchQueue.cs",
    "$scripts/Inventory/HumanoidLoot.cs",
    "$scripts/Inventory/LootContents.cs"
)
$bag=[Nightfall.GridInventory]::new(5,10)
$box=[Nightfall.GridInventory]::new(8,8)
$phone=[Nightfall.GridItem]::new([Nightfall.ItemCatalog]::Get('phone'),$true)
if(-not $box.TryPlace($phone,0,0,$false)) { throw 'Initial placement failed' }
if($bag.TryPlace($phone,4,9,$false)) { throw 'Overflow accepted' }
if($phone.Owner -ne $box) { throw 'Failed move lost source' }
if(-not $bag.TryPlace($phone,3,9,$true)) { throw 'Rotated placement failed' }
if($phone.Width -ne 2 -or $phone.Height -ne 1 -or $box.Items.Count -ne 0) { throw 'Rotation/transfer mismatch' }
$hidden=[Nightfall.GridItem]::new([Nightfall.ItemCatalog]::Get('battery'),$false)
$queue=[Nightfall.SearchQueue]::new([Nightfall.GridItem[]]@($hidden))
$queue.Tick(0.49)
if($hidden.Revealed) { throw 'Search revealed early' }
$queue.Tick(0.011)
if(-not $hidden.Revealed) { throw 'Search did not reveal' }
if ([Nightfall.ItemCatalog]::All.Count -lt 63) { throw 'Catalog count' }
for ($group = 0; $group -lt 6; $group++) {
    $contents = [Nightfall.LootContents]::Create($group)
    if ($contents.Search.Total -ne 5) { throw 'Legacy loot count' }
    for ($index = 0; $index -lt 5; $index++) {
        if ($contents.Grid.Items[$index].Data -ne [Nightfall.ItemCatalog]::All[$group + 6 * $index]) {
            throw 'Legacy loot order'
        }
    }
}
$loadout = [Nightfall.WearableLoadout]::new()
$slot = [Nightfall.WearableSlot]::Backpack
$old = [Nightfall.GridItem]::new([Nightfall.ItemCatalog]::Get('bag_sling'))
$next = [Nightfall.GridItem]::new([Nightfall.ItemCatalog]::Get('bag_sling'))
$small = [Nightfall.GridInventory]::new(2,2)
$old.Durability = 42
if (-not $old.Contents.TryPack($phone) -or -not $loadout.TryEquip($old,$null)) { throw 'Wearable setup' }
if (-not $small.TryPack($next)) { throw 'Swap source setup' }
if ($loadout.TryEquip($next,$old.Contents) -or $loadout.Get($slot) -ne $old -or $next.Owner -ne $small) {
    throw 'Failed replacement changed ownership'
}
if (-not $loadout.TryEquip($next,$small) -or $loadout.Get($slot) -ne $next -or $old.Owner -ne $small) {
    throw 'Swap using released cells'
}
if ($old.Durability -ne 42 -or $phone.Owner -ne $old.Contents) { throw 'Lost wearable state' }
if ($bag.TryPack($next) -or $next.Contents.TryPack($next) -or $loadout.TryUnequip($slot,$small)) {
    throw 'Invalid equipped item move'
}
if (-not $next.Contents.TryPack($old) -or $loadout.TryUnequip($slot,$old.Contents)) { throw 'Nested cycle' }
if (-not $loadout.TryUnequip($slot,$bag) -or $loadout.Get($slot) -or $next.Owner -ne $bag) { throw 'Unequip' }
$chestSlot = [Nightfall.WearableSlot]::ChestRig
$chest = [Nightfall.GridItem]::new([Nightfall.ItemCatalog]::Get('chest_canvas'))
$vest = [Nightfall.GridItem]::new([Nightfall.ItemCatalog]::Get('chest_modular'))
if (-not $loadout.TryEquip($chest)) { throw 'Chest setup' }
$drop = $null
if (-not [Nightfall.LootContents]::TryCreateGroundDrop($loadout,$chestSlot,[ref]$drop)) { throw 'Ground drop' }
if ($drop.Grid.Items.Count -ne 1 -or $drop.Grid.Items[0] -ne $chest -or -not $drop.Search.Complete) {
    throw 'Ground contents or search state'
}
if (-not $loadout.TryEquip($vest) -or -not $loadout.TryEquip($chest) -or $drop.Grid.Items[0] -ne $vest) {
    throw 'Exchange for larger ground item'
}
$searchBox = [Nightfall.LootContents]::Create(0,[string[]]@('chest_patrol','phone','battery'))
$incoming = $searchBox.Grid.Items[0]
$last = $searchBox.Grid.Items[2]
if ($loadout.TryEquip($incoming)) { throw 'Hidden item equipped' }
[void]$searchBox.Search.Tick(1.125)
if (-not $loadout.TryEquip($incoming) -or $chest.Owner -ne $searchBox.Grid) { throw 'Search swap source' }
if ($searchBox.Search.Found -ne 1 -or $searchBox.Search.Elapsed -ne .125) { throw 'Search progress changed' }
[void]$searchBox.Search.Tick(1.375)
if ($searchBox.Search.Found -ne 2 -or $last.Revealed) { throw 'Search sequence' }
'PASS: grid transfers, search timing and order during source swaps, legacy loot, ground drops and exchanges, durability, nested containers'
