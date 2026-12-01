using System;
using System.IO;
using Nightfall;
using NUnit.Framework;

public class InventorySaveTests
{
    string directory;
    string path;

    [SetUp] public void Open()
    {
        directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        path = Path.Combine(directory, "inventory.json");
    }

    [TearDown] public void Clean()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    [Test]
    public void RestartRestoresNestedItemsCoordinatesAndEmptyWeaponSlot()
    {
        var player = new PlayerInventory();
        var bag = new GridItem(ItemCatalog.Get("bag_hiking")) { Durability = 38 };
        var phone = new GridItem(ItemCatalog.Get("phone"));
        Assert.IsTrue(bag.Contents.TryPlace(phone, 1, 1, true));
        var shelf = player.Storage.GetContents("Shelving", 3).Grid;
        Assert.IsTrue(shelf.TryPlace(bag, 1, 4, false));
        var gun = player.Weapons.Get(CarrySlot.Primary);
        Assert.IsTrue(gun.Magazine.TryFire(0));
        Assert.IsTrue(shelf.TryPlace(gun, 0, 0, false));
        new InventorySaveFile(path).Write(InventorySnapshot.Capture(player));

        var loaded = new InventorySaveFile(path).Read();
        var grid = loaded.Storage.GetContents("Shelving", 1).Grid;
        var restored = grid.At(1, 4);
        Assert.AreEqual(bag.InstanceId, restored.InstanceId);
        Assert.AreEqual(38, restored.Durability);
        var nested = restored.Contents.At(1, 1);
        Assert.AreEqual(phone.InstanceId, nested.InstanceId);
        Assert.IsTrue(nested.Rotated);
        Assert.AreEqual(1, nested.X);
        Assert.AreEqual(1, nested.Y);
        Assert.IsNull(loaded.Weapons.Get(CarrySlot.Primary));
        Assert.AreEqual(29, grid.At(0, 0).Magazine.Rounds);
    }

    [Test]
    public void WeaponPartsAndMixedRoundsBelongToTheSameInstanceAfterRestart()
    {
        var player = new PlayerInventory();
        var gun = player.Weapons.Get(CarrySlot.Primary);
        var grip = new GridItem(ItemCatalog.Get("weapon_grip"));
        Assert.IsTrue(player.Pockets.TryPack(grip));
        var bench = new WeaponBench(player.Pockets, player.Equipment, player.Weapons);
        Assert.IsTrue(bench.TryInstall(gun, grip));
        var reserve = new GridItem(ItemCatalog.Get("ammo_556_4"), true, 7);
        Assert.IsTrue(player.Pockets.TryPack(reserve));
        var snapshot = InventorySnapshot.Capture(player);
        var savedGun = snapshot.Items.Find(row => row.Instance == gun.InstanceId);
        savedGun.Rounds = new[] { "ammo_556_2", "ammo_556_6" };
        new InventorySaveFile(path).Write(snapshot);

        var loaded = new InventorySaveFile(path).Read();
        var restored = loaded.Weapons.Get(CarrySlot.Primary);
        var holder = new WeaponCarry(loaded.Weapons, loaded.Pockets, loaded.Equipment);
        Assert.AreEqual(7, restored.Magazine.AvailableRounds(holder));
        var previousHolder = new WeaponCarry(player.Weapons, player.Pockets, player.Equipment);
        Assert.AreEqual(0, restored.Magazine.AvailableRounds(previousHolder));
        Assert.AreEqual(gun.InstanceId, restored.InstanceId);
        Assert.AreEqual(grip.InstanceId, restored.Part(WeaponPartSlot.Grip).InstanceId);
        Assert.AreSame(restored, restored.Part(WeaponPartSlot.Grip).MountedOn);
        Assert.IsTrue(restored.Magazine.TryFire(0));
        Assert.AreEqual(2, restored.Magazine.LastFiredRound.AmmoTier);
        Assert.IsTrue(restored.Magazine.TryFire(1));
        Assert.AreEqual(6, restored.Magazine.LastFiredRound.AmmoTier);
    }

    [Test]
    public void DuplicateOwnershipFallsBackAndNewerVersionIsPreserved()
    {
        var file = new InventorySaveFile(path);
        var snapshot = InventorySnapshot.Capture(new PlayerInventory());
        file.Write(snapshot);
        snapshot.Items.Add(snapshot.Items[0]);
        file.Write(snapshot);
        Assert.IsNotNull(file.Read().Weapons.Get(CarrySlot.Primary));
        Assert.IsTrue(file.RecoveredBackup);
        File.WriteAllText(path, "{\"Version\":2}");
        Assert.Throws<NotSupportedException>(() => file.Read());
        Assert.AreEqual("{\"Version\":2}", File.ReadAllText(path));
    }

    [Test]
    public void DamagedPrimaryRecoversPreviousCompleteTransfer()
    {
        var player = new PlayerInventory();
        var item = new GridItem(ItemCatalog.Get("battery"));
        Assert.IsTrue(player.Pockets.TryPack(item));
        var file = new InventorySaveFile(path);
        file.Write(InventorySnapshot.Capture(player));
        Assert.IsTrue(player.Storage.GetContents("Shelving", 1).Grid.TryPack(item));
        file.Write(InventorySnapshot.Capture(player));
        File.WriteAllText(path, "{");
        var recovered = new InventorySaveFile(path).Read();
        Assert.AreEqual(item.InstanceId, recovered.Pockets.At(0, 0).InstanceId);
        Assert.AreEqual(0, recovered.Storage.GetContents("Shelving", 1).Grid.Items.Count);
    }
}
