using System.Linq;
using NUnit.Framework;
using Nightfall;

public class InventoryTests
{
    [Test]
    public void AllQualityTicketsAreWeightedBeforeChoosingAnItem()
    {
        string[] pool = { "battery", "tissue", "matches", "soap", "phone", "gpu", "watch", "chip" };
        int[] counts = new int[6];
        for (int ticket = 0; ticket < 63; ticket++)
        {
            var loot = LootContents.Roll(pool, false, new TicketRoll(ticket));
            counts[(int)loot.Grid.Items[0].Data.Quality]++;
            Assert.IsTrue(loot.Grid.Items.All(item => !item.Revealed && pool.Contains(item.Data.Id)));
            Assert.AreEqual(loot.Grid.Items.Count, loot.Search.Total);
        }
        CollectionAssert.AreEqual(new[] { 32, 16, 8, 4, 2, 1 }, counts);
    }

    sealed class TicketRoll : System.Random
    {
        readonly int ticket;
        public TicketRoll(int ticket) => this.ticket = ticket;
        public override int Next(int minValue, int maxValue) => minValue;
        public override int Next(int maxValue) => maxValue == 63 ? ticket : maxValue - 1;
    }

    [Test]
    public void SpecialPoolDrawsOnlyItsOwnItemsAndValidatesEvenUnselectedEntries()
    {
        var random = new System.Random(2501);
        string[] ids = { "medal", "sealed_chip", "archive_seal" };
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int run = 0; run < 128; run++)
        {
            var loot = LootContents.Roll(ids, true, random);
            Assert.That(loot.Grid.Items.Count, Is.InRange(2, 4));
            foreach (var item in loot.Grid.Items) seen.Add(item.Data.Id);
        }
        CollectionAssert.AreEquivalent(ids, seen);
        Assert.Throws<System.InvalidOperationException>(() => LootContents.Roll(ids, false, random));
        Assert.Throws<System.InvalidOperationException>(() => LootContents.Roll(new[] { "battery", "missing-item" }, false, random));
    }

    [Test]
    public void EmptyHelmetSlotsAcceptOnlyHeadgearAndPreserveItAcrossExchange()
    {
        var loot = LootContents.CreateHumanoid(new[] { "dog_tag" });
        var head = loot.Humanoid.Wearable(WearableSlot.Helmet);
        Assert.IsEmpty(head.Items);
        Assert.IsFalse(head.TryPack(new GridItem(ItemCatalog.Get("armor_duty"))));
        loot.Search.Tick(10);
        var data = new ItemData("helmet_test", "头盔", "盔", ItemQuality.White, 2, 2, "", WearableSlot.Helmet);
        var found = new GridItem(data) { Durability = 37 };
        var original = new GridItem(data);
        var equipment = new WearableLoadout();
        Assert.IsTrue(equipment.TryEquip(original));
        Assert.IsTrue(head.TryPack(found));
        var selection = new InventorySelection(new GridInventory(4, 1), loot, equipment);
        Assert.IsTrue(selection.SelectAt(head, 0, 0));
        Assert.IsTrue(selection.TryEquip());
        Assert.AreSame(found, equipment.Get(WearableSlot.Helmet));
        Assert.AreSame(original, head.Items.Single());
        Assert.IsTrue(LootContents.TryCreateGroundDrop(equipment, WearableSlot.Helmet, out var drop));
        Assert.AreSame(found, drop.Grid.Items.Single());
        Assert.AreEqual(37, found.Durability);
        Assert.IsNull(equipment.Get(WearableSlot.Helmet));
        Assert.IsTrue(ItemCatalog.All.All(definition => definition.Slot != WearableSlot.Helmet));
    }

    [Test]
    public void HumanoidGearAndItsStorageTransferTogetherWithoutSharingAnotherTargetsSearch()
    {
        string[] ids = { "dog_tag", "bag_sling", "weapon_m4a1" };
        var loot = LootContents.CreateHumanoid(ids);
        var other = LootContents.CreateHumanoid(ids);
        var body = loot.Humanoid;
        var bagSlot = body.Wearable(WearableSlot.Backpack);
        var bag = body.Worn(WearableSlot.Backpack);
        var tag = body.Pockets.Items.Single();
        var pocket = new GridInventory(4, 1);
        var equipment = new WearableLoadout();
        var selection = new InventorySelection(pocket, loot, equipment);

        Assert.IsFalse(selection.SelectAt(bagSlot, 0, 0));
        Assert.IsEmpty(body.Wearable(WearableSlot.Armor).Items);
        loot.Search.Tick(QualityInfo.Seconds(tag.Data.Quality));
        Assert.IsTrue(selection.SelectAt(body.Pockets, 0, 0));
        Assert.IsFalse(selection.TryPlace(bag.Contents, 0, 0));
        Assert.IsFalse(selection.TryPlace(pocket, 4, 0));
        Assert.IsFalse(other.Grid.Items[0].Revealed);
        Assert.AreEqual(0, other.Search.Found);
        loot.Search.Tick(30);
        Assert.IsFalse(selection.TryPlace(bagSlot, 0, 0));
        Assert.IsFalse(selection.TryPlace(body.Weapon(CarrySlot.Sidearm), 0, 0));
        Assert.IsTrue(selection.TryPlace(bag.Contents, 0, 0));

        Assert.IsTrue(selection.SelectAt(bagSlot, 0, 0));
        Assert.IsTrue(selection.TryEquip());
        Assert.AreSame(bag, equipment.Get(WearableSlot.Backpack));
        Assert.IsNull(body.Worn(WearableSlot.Backpack));
        Assert.AreSame(tag, bag.Contents.At(0, 0));
        Assert.IsTrue(selection.SelectAt(bag.Contents, 0, 0));
        Assert.IsFalse(selection.TryPlace(other.Humanoid.Pockets, 0, 0));
        Assert.IsTrue(selection.TryPlace(pocket, 0, 0));
    }

    [Test]
    public void ContainerGroupsKeepTheirExistingContentsAndSearchOrder()
    {
        for (int group = 0; group < LootContents.GroupCount; group++)
        {
            var contents = LootContents.Create(group);
            var expected = ItemCatalog.All.Take(30).Where((_, index) => index % 6 == group);
            CollectionAssert.AreEqual(expected, contents.Grid.Items.Select(item => item.Data));
            Assert.IsTrue(contents.Grid.Items.All(item => !item.Revealed));
            Assert.AreEqual(5, contents.Search.Total);
        }
    }

    [Test]
    public void ConfiguredContainerSeedsDistinctItemsInSpecifiedOrder()
    {
        var contents = LootContents.Create(0, new[] { "phone", "battery", "phone" });
        var items = contents.Grid.Items;
        CollectionAssert.AreEqual(new[] { "phone", "battery", "phone" }, items.Select(item => item.Data.Id));
        Assert.AreNotSame(items[0], items[2]);
        contents.Search.Tick(QualityInfo.Seconds(ItemQuality.Blue));
        Assert.IsTrue(items[0].Revealed);
        Assert.IsFalse(items[1].Revealed);
    }

    [Test]
    public void InvalidContainerConfigurationIdentifiesTheProblemItem()
    {
        var unknown = Assert.Throws<System.InvalidOperationException>(
            () => LootContents.Create(0, new[] { "battery", "missing-item" }));
        StringAssert.Contains("missing-item", unknown.Message);
        var overflow = Assert.Throws<System.InvalidOperationException>(
            () => LootContents.Create(0, Enumerable.Repeat("server", 9).ToArray()));
        StringAssert.Contains("server", overflow.Message);
    }

    [Test]
    public void SecondRotationRestoresTheGrabbedCellAndLeavesTheItemInPlace()
    {
        var bag = new GridInventory(5, 10);
        var item = new GridItem(ItemCatalog.Get("gpu"));
        Assert.IsTrue(bag.TryPlace(item, 1, 2, false));
        var selection = new InventorySelection(bag);
        Assert.IsTrue(selection.SelectAt(bag, 1, 4));
        selection.Rotate();
        Assert.AreEqual(0, selection.GrabX);
        Assert.AreEqual(0, selection.GrabY);
        selection.Rotate();
        Assert.AreEqual(0, selection.GrabX);
        Assert.AreEqual(2, selection.GrabY);
        Assert.AreSame(item, bag.At(1, 4));
        Assert.IsFalse(item.Rotated);
    }

    [Test]
    public void PlacementPreviewAndCommitRespectTheCurrentSearchState()
    {
        var contents = LootContents.Create(0, new[] { "battery", "phone" });
        var bag = new GridInventory(5, 10);
        var selection = new InventorySelection(bag, contents);
        Assert.IsFalse(selection.SelectAt(contents.Grid, 0, 0));
        contents.Search.Tick(.5f);
        Assert.IsTrue(selection.SelectAt(contents.Grid, 0, 0));
        Assert.IsTrue(selection.TryPlace(bag, 0, 0));
        Assert.IsTrue(selection.SelectAt(bag, 0, 0));
        Assert.IsFalse(selection.CanPlace(contents.Grid, 0, 0));
        Assert.IsFalse(selection.TryPlace(contents.Grid, 0, 0));
        Assert.AreSame(bag, selection.Item.Owner);
        Assert.IsFalse(selection.CanPlace(new GridInventory(5, 10), 0, 0));
        contents.Search.Tick(1.5f);
        Assert.IsTrue(selection.CanPlace(contents.Grid, 0, 0));
        Assert.IsTrue(selection.TryPlace(contents.Grid, 0, 0));
        Assert.IsNull(selection.Item);
    }

    [Test]
    public void WeaponCratePrefabPacksFiveWeaponsAndABoxOfEachCaliber()
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Art/WeaponCrate.prefab");
        var crate = prefab.GetComponent<LootContainer>();
        crate.Initialize();
        var items = crate.Grid.Items;
        CollectionAssert.AreEqual(new[] {
            "weapon_m4a1", "weapon_akmn", "weapon_mcx_spear", "weapon_sidearm", "weapon_knife",
            "ammo_556_1", "ammo_762_1", "ammo_68_1", "ammo_9_1"
        }, items.Select(item => item.Data.Id));
        Assert.IsTrue(items.Take(5).All(item => item.Width * item.Height == 10));
        Assert.IsTrue(items.Skip(5).All(item => item.AmmoCount == 30));
        Assert.AreEqual(54, crate.Grid.OccupiedCells);
        foreach (var item in items)
            for (int y = item.Y; y < item.Y + item.Height; y++)
                for (int x = item.X; x < item.X + item.Width; x++)
                    Assert.AreSame(item, crate.Grid.At(x, y));
    }

    [Test] public void EveryLootItemHasALoadableIcon()
    {
        foreach (var item in ItemCatalog.All)
            Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.Sprite>(item.IconPath), item.Id);
    }

    [Test] public void CatalogHasUniqueIdsAndAtLeastTwoItemsPerSupplyCategory()
    {
        Assert.AreEqual(9, ItemCatalog.All.Count(i => i.Slot.HasValue));
        foreach (ItemCategory category in System.Enum.GetValues(typeof(ItemCategory)))
        {
            if (category == ItemCategory.Loot || category == ItemCategory.Equipment) continue;
            Assert.GreaterOrEqual(ItemCatalog.All.Count(i => i.Category == category), 2, category.ToString());
        }
        Assert.AreEqual(ItemCatalog.All.Count,ItemCatalog.All.Select(i=>i.Id).Distinct().Count());
        Assert.AreEqual(6,ItemCatalog.All.Select(i=>i.Quality).Distinct().Count());
    }
    [Test] public void RestrictedItemsOfAnyCategoryRequireDesignatedSource()
    {
        foreach (var item in ItemCatalog.All.Where(i => i.Restricted))
        {
            Assert.Throws<System.InvalidOperationException>(() => LootContents.Create(0, new[] { item.Id }));
            Assert.AreSame(item, LootContents.Create(0, new[] { item.Id }, true).Grid.Items.Single().Data);
        }
        Assert.IsTrue(ItemCatalog.Get("medal").Restricted);
        Assert.AreEqual(ItemCategory.Collectible, ItemCatalog.Get("medal").Category);
    }

    [Test] public void RotationChangesFootprintAndRejectsOverflow()
    {
        var bag=new GridInventory(5,10);var phone=new GridItem(ItemCatalog.Get("phone"));
        Assert.IsTrue(bag.TryPlace(phone,4,8,false));
        Assert.IsFalse(bag.TryPlace(phone,4,8,true));
        Assert.IsFalse(phone.Rotated);Assert.AreEqual(4,phone.X);
        Assert.IsTrue(bag.TryPlace(phone,3,9,true));Assert.AreEqual(2,phone.Width);Assert.AreEqual(1,phone.Height);
        Assert.AreSame(phone,bag.At(4,9));Assert.IsNull(bag.At(4,8));
    }
    [Test] public void FailedTransferRetainsSourceAndSuccessfulMoveHasOneOwner()
    {
        var bag=new GridInventory(5,10);var box=new GridInventory(8,8);
        var card=new GridItem(ItemCatalog.Get("gpu"));var block=new GridItem(ItemCatalog.Get("battery"));
        Assert.IsTrue(box.TryPlace(card,0,0,false));Assert.IsTrue(bag.TryPlace(block,1,1,false));
        Assert.IsFalse(bag.TryPlace(card,0,0,false));Assert.AreSame(box,card.Owner);Assert.AreEqual(1,box.Items.Count);
        Assert.IsTrue(bag.TryPlace(card,2,0,false));Assert.AreSame(bag,card.Owner);Assert.AreEqual(0,box.Items.Count);Assert.AreEqual(2,bag.Items.Count);
        Assert.IsTrue(bag.TryPlace(card,2,1,false));Assert.AreEqual(2,bag.Items.Count);
        Assert.IsFalse(bag.TryPlace(card,-1,0,false));Assert.AreEqual(2,card.X);
    }
    [Test]
    public void ExtremeCoordinatesCannotRemoveAnItemFromItsSource()
    {
        var source = new GridInventory(2, 2);
        var target = new GridInventory(2, 2);
        var phone = new GridItem(ItemCatalog.Get("phone"));
        Assert.IsTrue(source.TryPack(phone));
        Assert.IsFalse(target.CanPlace(phone, int.MaxValue, 0, true));
        Assert.IsFalse(target.TryPlace(phone, 0, int.MaxValue, false));
        Assert.AreSame(phone, source.At(0, 0));
        Assert.IsEmpty(target.Items);
    }
    [Test] public void HiddenItemsCannotBeTransferred()
    {
        var box=new GridInventory(8,8);var bag=new GridInventory(5,10);var item=new GridItem(ItemCatalog.Get("battery"),false);
        Assert.IsTrue(box.TryPlace(item,0,0,false));Assert.IsFalse(bag.TryPlace(item,0,0,false));Assert.AreSame(box,item.Owner);
    }
    [Test] public void SearchRevealsSequentiallyAtExactQualityDurations()
    {
        foreach(var quality in new[]{ItemQuality.White,ItemQuality.Green,ItemQuality.Blue,ItemQuality.Purple,ItemQuality.Gold,ItemQuality.Red})
        {
            var item=new GridItem(ItemCatalog.All.First(i=>i.Quality==quality),false);var queue=new SearchQueue(new[]{item});
            float duration=QualityInfo.Seconds(quality);queue.Tick(duration-.01f);Assert.IsFalse(item.Revealed);
            queue.Tick(0);Assert.IsFalse(item.Revealed);queue.Tick(.011f);Assert.IsTrue(item.Revealed);Assert.IsTrue(queue.Complete);
        }
        var a=new GridItem(ItemCatalog.Get("battery"),false);var b=new GridItem(ItemCatalog.Get("phone"),false);
        var sequential=new SearchQueue(new[]{a,b});sequential.Tick(.7f);
        Assert.IsTrue(a.Revealed);Assert.IsFalse(b.Revealed);Assert.AreEqual(.2f,sequential.Elapsed,.001f);
        sequential.Tick(1.31f);Assert.IsTrue(b.Revealed);
    }

    [TestCase("chest_canvas", 6, WearableSlot.ChestRig, ItemQuality.White, 0)]
    [TestCase("chest_patrol", 10, WearableSlot.ChestRig, ItemQuality.Green, 0)]
    [TestCase("chest_modular", 14, WearableSlot.ChestRig, ItemQuality.Blue, 0)]
    [TestCase("bag_sling", 12, WearableSlot.Backpack, ItemQuality.White, 0)]
    [TestCase("bag_hiking", 20, WearableSlot.Backpack, ItemQuality.Green, 0)]
    [TestCase("bag_expedition", 30, WearableSlot.Backpack, ItemQuality.Blue, 0)]
    [TestCase("armor_duty", 0, WearableSlot.Armor, ItemQuality.White, 1)]
    [TestCase("armor_patrol", 0, WearableSlot.Armor, ItemQuality.Green, 3)]
    [TestCase("armor_heavy", 0, WearableSlot.Armor, ItemQuality.Blue, 5)]
    public void EachWearableOwnsAnIndependentGridAndDurability(string id, int capacity,
        WearableSlot slot, ItemQuality quality, int armorLevel)
    {
        var data = ItemCatalog.Get(id);
        Assert.AreEqual(slot, data.Slot);
        Assert.AreEqual(quality, data.Quality);
        Assert.AreEqual(armorLevel, data.ArmorLevel);
        var first = new GridItem(data);
        var second = new GridItem(data);
        first.Durability = 42;
        Assert.AreEqual(100, second.Durability);
        if (slot == WearableSlot.Armor)
        {
            Assert.IsNull(first.Contents);
            Assert.AreEqual(0, data.StorageWidth);
            Assert.AreEqual(0, data.StorageHeight);
            return;
        }
        Assert.AreEqual(capacity, first.Contents.Width * first.Contents.Height);
        Assert.IsTrue(first.Contents.TryPack(new GridItem(ItemCatalog.Get("battery"))));
        Assert.IsEmpty(second.Contents.Items);
    }

    [Test]
    public void SwapUsesSpaceFreedByIncomingItemAndKeepsContentsAndWear()
    {
        var equipment = new WearableLoadout();
        var destination = new GridInventory(2, 2);
        var previous = new GridItem(ItemCatalog.Get("bag_sling")) { Durability = 37 };
        var battery = new GridItem(ItemCatalog.Get("battery"));
        var replacement = new GridItem(previous.Data);
        Assert.IsTrue(previous.Contents.TryPack(battery));
        Assert.IsTrue(equipment.TryEquip(previous, null));
        Assert.IsTrue(destination.TryPack(replacement));
        Assert.IsFalse(destination.TryPlace(previous, 0, 0, false));
        Assert.IsFalse(new WearableLoadout().TryEquip(previous, null));
        Assert.IsTrue(equipment.TryEquip(replacement, destination));
        Assert.AreSame(replacement, equipment.Get(WearableSlot.Backpack));
        Assert.IsNull(replacement.Owner);
        Assert.AreSame(previous, destination.At(0, 0));
        Assert.AreSame(battery, previous.Contents.At(0, 0));
        Assert.AreEqual(37, previous.Durability);
        Assert.IsFalse(equipment.TryUnequip(WearableSlot.Backpack, destination));
        Assert.AreSame(equipment, replacement.EquippedBy);
    }

    [Test]
    public void FailedSwapKeepsIncomingPlacementAndAllThreeSlots()
    {
        var loadout = new WearableLoadout();
        var chest = new GridItem(ItemCatalog.Get("chest_patrol"));
        var armor = new GridItem(ItemCatalog.Get("armor_patrol"));
        var pack = new GridItem(ItemCatalog.Get("bag_expedition"));
        var incoming = new GridItem(ItemCatalog.Get("bag_sling"));
        var storage = new GridInventory(3, 2);
        Assert.IsTrue(storage.TryPlace(incoming, 1, 0, true));
        foreach (var item in new[] { chest, armor, pack }) Assert.IsTrue(loadout.TryEquip(item, null));
        Assert.IsFalse(loadout.TryEquip(incoming, storage));
        Assert.AreSame(chest, loadout.Get(WearableSlot.ChestRig));
        Assert.AreSame(armor, loadout.Get(WearableSlot.Armor));
        Assert.AreSame(pack, loadout.Get(WearableSlot.Backpack));
        Assert.AreSame(incoming, storage.At(1, 0));
        Assert.AreEqual(1, incoming.X);
        Assert.IsTrue(incoming.Rotated);
        var large = new GridInventory(5, 10);
        Assert.IsTrue(loadout.TryUnequip(WearableSlot.Backpack, large));
        Assert.IsNull(loadout.Get(WearableSlot.Backpack));
        Assert.AreSame(large, pack.Owner);
    }

    [Test]
    public void PlacementAndUnequipRejectSelfAndAncestorCycles()
    {
        var outer = new GridItem(ItemCatalog.Get("bag_sling"));
        var inner = new GridItem(ItemCatalog.Get("bag_hiking"));
        var other = new GridItem(ItemCatalog.Get("bag_sling"));
        var loadout = new WearableLoadout();
        Assert.IsTrue(outer.Contents.TryPack(inner));
        Assert.IsFalse(inner.Contents.CanPlace(outer, 0, 0, false));
        Assert.IsFalse(inner.Contents.TryPack(outer));
        Assert.IsFalse(outer.Contents.TryPack(outer));
        Assert.IsTrue(loadout.TryEquip(outer, null));
        Assert.IsFalse(loadout.TryUnequip(WearableSlot.Backpack, inner.Contents));
        Assert.IsFalse(loadout.TryEquip(other, outer.Contents));
        Assert.AreSame(outer, loadout.Get(WearableSlot.Backpack));
        Assert.AreSame(outer.Contents, inner.Owner);
    }

    [Test]
    public void HiddenWearablesAndOrdinaryLootCannotBeEquipped()
    {
        var loadout = new WearableLoadout();
        var loot = LootContents.Create(0, new[] { "bag_sling", "battery" });
        var item = loot.Grid.Items[0];
        Assert.IsFalse(loadout.TryEquip(item, null));
        Assert.AreSame(loot.Grid, item.Owner);
        loot.Search.Tick(1);
        Assert.IsFalse(loadout.TryEquip(loot.Grid.Items[1], null));
        Assert.IsTrue(loadout.TryEquip(item, null));
    }

    [Test]
    public void DefaultPersonalStorageIsFourColumnsOneRow()
    {
        Assert.AreEqual(4, InventorySession.Backpack.Width);
        Assert.AreEqual(1, InventorySession.Backpack.Height);
    }

    [Test]
    public void ReplacementFromPartlySearchedContainerKeepsTheQueueAndUsesOnlyItsSource()
    {
        var box = LootContents.Create(0, new[] { "bag_sling", "phone", "battery" });
        var incoming = box.Grid.Items[0];
        var phone = box.Grid.Items[1];
        var battery = box.Grid.Items[2];
        var previous = new GridItem(ItemCatalog.Get("bag_expedition")) { Durability = 33 };
        var loadout = new WearableLoadout();

        Assert.IsTrue(loadout.TryEquip(previous));
        Assert.IsFalse(loadout.TryEquip(incoming));
        box.Search.Tick(.75f);
        Assert.IsFalse(loadout.TryEquip(incoming, new GridInventory(8, 8)));
        Assert.IsTrue(loadout.TryEquip(incoming));
        Assert.AreSame(previous.Owner, box.Grid);
        Assert.AreEqual(33, previous.Durability);
        Assert.AreSame(incoming, loadout.Get(WearableSlot.Backpack));
        Assert.AreEqual(1, box.Search.Found);
        Assert.AreEqual(.25f, box.Search.Elapsed, .0001f);
        box.Search.Tick(1.25f);
        Assert.IsTrue(phone.Revealed);
        Assert.IsFalse(battery.Revealed);
        box.Search.Tick(.5f);
        Assert.IsTrue(battery.Revealed);
        Assert.IsTrue(box.Search.Complete);
    }

    [TestCase(WearableSlot.ChestRig, "chest_canvas", "chest_modular")]
    [TestCase(WearableSlot.Armor, "armor_duty", "armor_heavy")]
    [TestCase(WearableSlot.Backpack, "bag_sling", "bag_expedition")]
    public void GroundDropIsOneRevealedInstanceAndAcceptsLargestReplacement(
        WearableSlot slot, string smallId, string largeId)
    {
        var loadout = new WearableLoadout();
        Assert.IsFalse(LootContents.TryCreateGroundDrop(loadout, slot, out var ground));
        Assert.IsNull(ground);
        var small = new GridItem(ItemCatalog.Get(smallId)) { Durability = 42 };
        var large = new GridItem(ItemCatalog.Get(largeId)) { Durability = 75 };
        var carried = new GridItem(ItemCatalog.Get("battery"));
        if (small.Contents != null) Assert.IsTrue(small.Contents.TryPack(carried));
        Assert.IsTrue(loadout.TryEquip(small));
        Assert.IsTrue(LootContents.TryCreateGroundDrop(loadout, slot, out ground));
        Assert.IsNull(loadout.Get(slot));
        CollectionAssert.AreEqual(new[] { small }, ground.Grid.Items);
        Assert.AreEqual(0, ground.Search.Total);
        Assert.IsTrue(ground.Search.Complete);
        Assert.IsTrue(small.Revealed);
        Assert.IsFalse(ground.Grid.TryPack(new GridItem(ItemCatalog.Get("battery"))));
        Assert.IsTrue(loadout.TryEquip(large));
        Assert.IsTrue(loadout.TryEquip(small));
        CollectionAssert.AreEqual(new[] { large }, ground.Grid.Items);
        Assert.AreSame(small, loadout.Get(slot));
        Assert.AreEqual(42, small.Durability);
        Assert.AreEqual(75, large.Durability);
        if (small.Contents != null) Assert.AreSame(carried, small.Contents.At(0, 0));
    }
}
