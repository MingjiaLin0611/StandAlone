using System;
using Nightfall;
using NUnit.Framework;

internal sealed class ReloadAmmoFixture : IDisposable
{
    readonly GridItem stack = new GridItem(ItemCatalog.Get("ammo_556_1"), true, 1);

    internal ReloadAmmoFixture()
    {
        Assert.IsTrue(InventorySession.Backpack.TryPack(stack), "Provide one round for the reload animation.");
    }

    public void Dispose()
    {
        if (stack.Owner != null) new GridInventory(1, 1).TryPack(stack);
    }
}
