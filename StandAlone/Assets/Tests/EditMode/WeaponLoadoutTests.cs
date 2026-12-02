using System.Linq;
using Nightfall;
using NUnit.Framework;

public class WeaponLoadoutTests
{
    [Test]
    public void PatrolLoadoutsCanDrawEachFirearmWithItsMatchingLoadedMagazine()
    {
        var random = new System.Random(572);
        var weapons = Enumerable.Range(0, 64)
            .Select(_ => new GridItem(ItemCatalog.RollFirearm(random))).ToArray();
        CollectionAssert.AreEquivalent(new[] { CarriedWeapon.M4A1, CarriedWeapon.Akmn,
            CarriedWeapon.McxSpear, CarriedWeapon.Sidearm }, weapons.Select(gun => gun.Data.Weapon).Distinct());
        foreach (var gun in weapons)
        {
            Assert.AreEqual(gun.Data.MagazineCapacity, gun.Magazine.Rounds);
            Assert.AreEqual(gun.Data.MagazineFamily, gun.Magazine.Family);
        }
    }

    [Test]
    public void AllFiveModelsUseTenCellsAndFourSlotsStartWithOneItemEach()
    {
        var loadout = new WeaponLoadout();
        var models = ItemCatalog.All.Where(i => i.Weapon != CarriedWeapon.None).ToArray();
        Assert.AreEqual(5, models.Length);
        foreach (var model in models)
        {
            Assert.AreEqual(5, model.Width);
            Assert.AreEqual(2, model.Height);
            var slot = loadout.Grid(WeaponLoadout.PreferredSlot(model.Weapon));
            Assert.AreEqual(5, slot.Width);
            Assert.AreEqual(2, slot.Height);
            Assert.AreEqual(10, slot.OccupiedCells);
            Assert.AreEqual(1, slot.Items.Count);
        }
    }

    [Test]
    public void ExchangeReturnsTheOldGunToTheVacatedRotatedFootprintWithItsOwnRounds()
    {
        var loadout = new WeaponLoadout();
        var slot = loadout.Grid(CarrySlot.Primary);
        var old = loadout.Get(CarrySlot.Primary);
        var extra = new GridItem(old.Data);
        var crate = new GridInventory(2, 5);
        Assert.IsTrue(crate.TryPack(extra));
        Assert.IsTrue(extra.Rotated);
        Assert.IsTrue(old.Magazine.TryFire(0));
        int events = 0;
        loadout.Changed += () =>
        {
            events++;
            Assert.AreSame(extra, loadout.Get(CarrySlot.Primary));
            Assert.AreSame(old, crate.At(0, 0));
        };
        Assert.IsTrue(slot.TryPlace(extra, 0, 0, false));
        Assert.AreEqual(1, events);
        Assert.AreEqual(29, old.Magazine.Rounds);
        Assert.AreEqual(30, extra.Magazine.Rounds);
        Assert.IsTrue(old.Rotated);
    }

    [Test]
    public void EmptySlotRejectsWrongWeaponsHiddenItemsAndInvalidOrientation()
    {
        var loadout = new WeaponLoadout();
        var slot = loadout.Grid(CarrySlot.Sidearm);
        var storage = new GridInventory(5, 2);
        var pistol = loadout.Get(CarrySlot.Sidearm);
        Assert.IsFalse(new GridInventory(4, 1).TryPack(pistol));
        Assert.IsTrue(storage.TryPack(pistol));
        Assert.IsFalse(slot.TryPack(loadout.Get(CarrySlot.Melee)));
        Assert.IsFalse(slot.TryPlace(pistol, 0, 0, true));
        Assert.IsFalse(slot.TryPack(new GridItem(pistol.Data, false)));
        Assert.IsFalse(slot.TryPack(new GridItem(ItemCatalog.Get("ammo_9_1"))));
        Assert.IsNull(loadout.Get(CarrySlot.Sidearm));
        Assert.IsTrue(slot.TryPack(pistol));
        Assert.AreSame(pistol, loadout.Get(CarrySlot.Sidearm));
    }

    [Test]
    public void BothLongSlotsAcceptRiflesAndReserveSwapConservesTheTwoInstances()
    {
        var loadout = new WeaponLoadout();
        var primary = loadout.Get(CarrySlot.Primary);
        var secondary = loadout.Get(CarrySlot.Secondary);
        var reserve = loadout.Reserve;
        Assert.IsTrue(loadout.Grid(CarrySlot.Secondary).TryPlace(primary, 0, 0, false));
        Assert.AreSame(secondary, loadout.Get(CarrySlot.Primary));
        Assert.IsTrue(loadout.SwapSecondaryReserve());
        Assert.AreSame(primary, loadout.Reserve);
        Assert.AreSame(reserve, loadout.Get(CarrySlot.Secondary));
        Assert.IsTrue(loadout.SwapSecondaryReserve());
        Assert.AreSame(reserve, loadout.Reserve);
    }
}
