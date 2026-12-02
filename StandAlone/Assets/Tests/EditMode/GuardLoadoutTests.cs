using System.Linq;
using Nightfall;
using NUnit.Framework;

public class GuardLoadoutTests
{
    [TestCase("weapon_m4a1")]
    [TestCase("weapon_akmn")]
    [TestCase("weapon_mcx_spear")]
    [TestCase("weapon_sidearm")]
    public void GuardCarriesItsFiredWeaponAndAMatchingMagazineOfSpareRounds(string weaponId)
    {
        var weapon = new GridItem(ItemCatalog.Get(weaponId));
        var loot = LootContents.RollGuardLoadout(weapon, new System.Random(17));
        Assert.IsTrue(weapon.Magazine.TryFire(0));
        var slot = WeaponLoadout.PreferredSlot(weapon.Data.Weapon);
        Assert.AreSame(weapon, loot.Humanoid.Weapon(slot).Items.Single());
        Assert.AreEqual(weapon.Data.MagazineCapacity - 1, weapon.Magazine.Rounds);
        var bag = loot.Humanoid.Worn(WearableSlot.Backpack);
        Assert.AreEqual("bag_sling", bag.Data.Id);
        Assert.AreEqual("chest_canvas", loot.Humanoid.Worn(WearableSlot.ChestRig).Data.Id);
        var ammo = bag.Contents.Items.Single(item => item.Data.Category == ItemCategory.Ammunition);
        Assert.AreEqual(weapon.Data.MagazineFamily, ammo.Data.Family);
        Assert.AreEqual(1, ammo.Data.AmmoTier);
        Assert.AreEqual(weapon.Data.MagazineCapacity, ammo.AmmoCount);
    }

    [Test]
    public void SearchedItemsCanLeaveWhileTheBagWaitsForItsRemainingContents()
    {
        var loot = LootContents.RollGuardLoadout(new GridItem(ItemCatalog.Get("weapon_m4a1")), new System.Random(23));
        var backpackSlot = loot.Humanoid.Wearable(WearableSlot.Backpack);
        var bag = backpackSlot.Items.Single();
        var carryGrid = new GridInventory(4, 4);
        var equipment = new WearableLoadout();
        var search = new InventorySelection(carryGrid, loot, equipment);
        var ammo = bag.Contents.Items.Single(item => item.Data.AmmoTier == 1);

        loot.Search.Tick(QualityInfo.Seconds(bag.Data.Quality));
        Assert.IsTrue(bag.Revealed);
        Assert.IsFalse(search.SelectAt(backpackSlot, bag.X, bag.Y));
        Assert.IsFalse(search.SelectAt(bag.Contents, ammo.X, ammo.Y));
        Assert.IsFalse(carryGrid.TryPlace(bag, 0, 0, false));
        Assert.IsFalse(equipment.TryEquip(bag));
        Assert.AreSame(bag, backpackSlot.Items.Single());

        while (!loot.Search.Complete && !ammo.Revealed) loot.Search.Tick(loot.Search.RemainingSeconds);
        Assert.IsFalse(loot.Search.Complete);
        Assert.IsTrue(search.SelectAt(bag.Contents, ammo.X, ammo.Y));
        Assert.IsTrue(search.TryPlace(carryGrid, 0, 0));
        Assert.AreSame(ammo, carryGrid.At(0, 0));
        Assert.IsFalse(equipment.TryEquip(bag));

        loot.Search.Tick(60);
        Assert.IsTrue(search.SelectAt(backpackSlot, bag.X, bag.Y));
        Assert.IsTrue(search.TryEquip());
        Assert.AreSame(bag, equipment.Get(WearableSlot.Backpack));
        Assert.IsEmpty(backpackSlot.Items);
        var carried = new InventorySelection(carryGrid, equipment: equipment);
        foreach (var item in bag.Contents.Items)
            Assert.IsTrue(carried.SelectAt(bag.Contents, item.X, item.Y), item.Data.Id);
    }

    [Test]
    public void FindingAGoldSupplyInTheBagCostsItsFullSearchTime()
    {
        var weapon = new GridItem(ItemCatalog.Get("weapon_akmn"));
        var loot = LootContents.RollGuardLoadout(weapon, new BonusRoll(15, 0));
        var bag = loot.Humanoid.Worn(WearableSlot.Backpack);
        var rig = loot.Humanoid.Worn(WearableSlot.ChestRig);
        var gold = bag.Contents.Items.Single(item => item.Data.Quality == ItemQuality.Gold);
        var all = new[] { bag, rig, weapon }.Concat(bag.Contents.Items).ToArray();

        Assert.AreEqual(all.Length, loot.Search.Total);
        Assert.IsTrue(all.All(item => !item.Revealed));
        loot.Search.Tick(all.Where(item => item != gold).Sum(item => QualityInfo.Seconds(item.Data.Quality)));
        Assert.AreEqual(all.Length - 1, loot.Search.Found);
        Assert.AreEqual(4f, loot.Search.RemainingSeconds);
        loot.Search.Tick(3.75f);
        Assert.IsFalse(gold.Revealed);
        Assert.IsFalse(new WearableLoadout().TryEquip(bag));
        loot.Search.Tick(.25f);
        Assert.IsTrue(gold.Revealed);
        Assert.IsTrue(loot.Search.Complete);
        Assert.IsTrue(new GridInventory(2, 2).TryPack(bag));
    }

    [TestCase(15, 1, 0, 0)]
    [TestCase(14, 1, 2, 0)]
    [TestCase(15, 0, 0, 1)]
    [TestCase(14, 0, 2, 1)]
    public void OptionalSuppliesRollIndependentlyAndFitAlongsideRations(int commonRoll, int valuableRoll,
        int commonCount, int valuableCount)
    {
        var loot = LootContents.RollGuardLoadout(new GridItem(ItemCatalog.Get("weapon_akmn")),
            new BonusRoll(commonRoll, valuableRoll));
        var items = loot.Humanoid.Worn(WearableSlot.Backpack).Contents.Items;
        Assert.AreEqual(2, items.Count(IsProvision));
        Assert.AreEqual(commonCount, items.Count(item => !IsProvision(item) && item.Data.Category != ItemCategory.Ammunition
            && item.Data.Quality == ItemQuality.White));
        Assert.AreEqual(valuableCount, items.Count(item => item.Data.Quality == ItemQuality.Gold));
        Assert.AreEqual(3 + commonCount + valuableCount, items.Count);
        Assert.IsFalse(items.Any(item => item.Data.Restricted));
    }

    [Test]
    public void GuardsRollOneOrTwoRationsFromBothFoodAndDrink()
    {
        var random = new System.Random(923);
        var counts = new System.Collections.Generic.HashSet<int>();
        var categories = new System.Collections.Generic.HashSet<ItemCategory>();
        for (int i = 0; i < 64; i++)
        {
            var loot = LootContents.RollGuardLoadout(new GridItem(ItemCatalog.Get("weapon_m4a1")), random);
            var rations = loot.Humanoid.Worn(WearableSlot.Backpack).Contents.Items.Where(IsProvision).ToArray();
            counts.Add(rations.Length);
            foreach (var item in rations) categories.Add(item.Data.Category);
        }
        CollectionAssert.AreEquivalent(new[] { 1, 2 }, counts);
        CollectionAssert.AreEquivalent(new[] { ItemCategory.Food, ItemCategory.Drink }, categories);
    }

    static bool IsProvision(GridItem item) =>
        item.Data.Category == ItemCategory.Food || item.Data.Category == ItemCategory.Drink;

    sealed class BonusRoll : System.Random
    {
        readonly int common, valuable;
        bool rolledCommon;

        public BonusRoll(int common, int valuable)
        {
            this.common = common;
            this.valuable = valuable;
        }

        public override int Next(int minValue, int maxValue) => maxValue - 1;
        public override int Next(int maxValue)
        {
            if (maxValue != 100) return maxValue - 1;
            if (rolledCommon) return valuable;
            rolledCommon = true;
            return common;
        }
    }
}
