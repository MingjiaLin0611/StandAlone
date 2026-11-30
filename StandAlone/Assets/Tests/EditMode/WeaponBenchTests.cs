using System.Linq;
using Nightfall;
using NUnit.Framework;

public class WeaponBenchTests
{
    GridInventory pockets;
    WearableLoadout equipment;
    WeaponLoadout weapons;
    WeaponBench bench;
    GridItem primary, sidearm;

    [SetUp]
    public void SetUp()
    {
        pockets = new GridInventory(2, 1);
        equipment = new WearableLoadout();
        weapons = new WeaponLoadout();
        bench = new WeaponBench(pockets, equipment, weapons);
        primary = weapons.Get(CarrySlot.Primary);
        sidearm = weapons.Get(CarrySlot.Sidearm);
    }

    static GridItem AddPart(GridInventory grid, string id, bool revealed = true)
    {
        var data = new ItemData(id, id, id, ItemQuality.Green, 1, 1, "");
        var part = new GridItem(data, revealed);
        Assert.IsTrue(grid.TryPack(part));
        return part;
    }

    [Test]
    public void EachSlotOwnsTheExactPartAndRepeatedOperationsCannotCopyIt()
    {
        var grip = AddPart(pockets, "weapon_grip");
        var charm = AddPart(pockets, "weapon_charm");
        Assert.IsTrue(bench.TryInstall(primary, grip));
        Assert.IsTrue(bench.TryInstall(primary, charm));
        Assert.AreSame(grip, primary.Part(WeaponPartSlot.Grip));
        Assert.AreSame(charm, primary.Part(WeaponPartSlot.Charm));
        Assert.AreSame(primary, grip.MountedOn);
        Assert.AreSame(primary, charm.MountedOn);
        Assert.IsEmpty(pockets.Items);
        Assert.IsFalse(bench.TryInstall(sidearm, charm));
        Assert.IsFalse(pockets.TryPack(grip), "A mounted instance cannot be claimed by a grid.");
        var spare = AddPart(pockets, "weapon_grip");
        Assert.IsFalse(bench.TryInstall(primary, spare));
        Assert.AreSame(pockets, spare.Owner);
        Assert.IsTrue(bench.TryRemove(primary, WeaponPartSlot.Grip));
        Assert.IsFalse(bench.TryRemove(primary, WeaponPartSlot.Grip));
        Assert.AreSame(pockets, grip.Owner);
        Assert.IsNull(grip.MountedOn);
        Assert.IsNull(primary.Part(WeaponPartSlot.Grip));
        Assert.AreSame(charm, primary.Part(WeaponPartSlot.Charm));
    }

    [Test]
    public void FullPocketsKeepMountedPartUntilAnotherWornGridCanReceiveIt()
    {
        var grip = AddPart(pockets, "weapon_grip");
        Assert.IsTrue(bench.TryInstall(primary, grip));
        Assert.IsTrue(pockets.TryPack(new GridItem(ItemCatalog.Get("battery"))));
        Assert.IsTrue(pockets.TryPack(new GridItem(ItemCatalog.Get("battery"))));
        Assert.IsFalse(bench.CanRemove(primary, WeaponPartSlot.Grip));
        Assert.IsFalse(bench.TryRemove(primary, WeaponPartSlot.Grip));
        Assert.AreSame(primary, grip.MountedOn);
        Assert.IsNull(grip.Owner);

        var rig = new GridItem(ItemCatalog.Get("chest_canvas"));
        Assert.IsTrue(equipment.TryEquip(rig));
        Assert.IsTrue(bench.CanRemove(primary, WeaponPartSlot.Grip));
        Assert.IsTrue(bench.TryRemove(primary, WeaponPartSlot.Grip));
        Assert.AreSame(rig.Contents, grip.Owner);
        Assert.AreSame(grip, bench.Parts.Single());
        Assert.IsTrue(bench.TryInstall(primary, grip));
        Assert.IsEmpty(rig.Contents.Items);
    }

    [Test]
    public void OnlyRevealedCarriedItemsAndCompatibleSlotsAreEligible()
    {
        var grip = AddPart(pockets, "weapon_grip");
        var charm = AddPart(pockets, "weapon_charm");
        var external = new GridInventory(5, 2);
        var foreign = new GridItem(sidearm.Data);
        Assert.IsTrue(external.TryPack(foreign));
        Assert.IsFalse(bench.TryInstall(foreign, charm));
        Assert.IsFalse(bench.TryInstall(sidearm, grip));
        Assert.IsFalse(bench.TryInstall(weapons.Get(CarrySlot.Melee), charm));
        Assert.IsTrue(bench.TryInstall(sidearm, charm));

        var loose = AddPart(new GridInventory(1, 1), "weapon_grip");
        Assert.IsFalse(bench.TryInstall(primary, loose));
        var hidden = AddPart(pockets, "weapon_charm", false);
        Assert.IsFalse(bench.TryInstall(primary, hidden));
        CollectionAssert.AreEquivalent(new[] { grip }, bench.Parts);
        Assert.IsFalse(bench.TryRemove(sidearm, (WeaponPartSlot)999));
    }

    [Test]
    public void TwoIdenticalGunsKeepTheirOwnPartsAcrossStorageReserveAndBenchReopening()
    {
        var pack = new GridItem(ItemCatalog.Get("bag_expedition"));
        Assert.IsTrue(equipment.TryEquip(pack));
        var second = new GridItem(primary.Data);
        Assert.IsTrue(pack.Contents.TryPack(second));
        var grip = AddPart(pockets, "weapon_grip");
        Assert.IsTrue(bench.TryInstall(primary, grip));
        Assert.IsTrue(weapons.Grid(CarrySlot.Primary).TryPlace(second, 0, 0, false));
        Assert.AreSame(pack.Contents, primary.Owner);
        Assert.IsNull(second.Part(WeaponPartSlot.Grip));
        var reopened = new WeaponBench(pockets, equipment, weapons);
        Assert.Contains(primary, reopened.Weapons.ToList());
        Assert.AreSame(primary, grip.MountedOn);
        Assert.IsTrue(weapons.Grid(CarrySlot.Secondary).TryPlace(primary, 0, 0, false));
        Assert.IsTrue(weapons.SwapSecondaryReserve());
        Assert.AreSame(weapons.Reserve, grip.MountedOn);
        Assert.IsTrue(reopened.TryRemove(primary, WeaponPartSlot.Grip));
        Assert.AreSame(pockets, grip.Owner);
    }
}
