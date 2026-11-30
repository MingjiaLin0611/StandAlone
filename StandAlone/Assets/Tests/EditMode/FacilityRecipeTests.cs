using System.Linq;
using Nightfall;
using NUnit.Framework;

public class FacilityRecipeTests
{
    GridInventory pockets;
    WearableLoadout equipment;

    [SetUp] public void SetUp()
    {
        pockets = new GridInventory(4, 1);
        equipment = new WearableLoadout();
    }

    static FacilityRecipe Recipe(string id) => FacilityRecipes.All.Single(recipe => recipe.Id == id);

    static GridItem Pack(GridInventory grid, string id, bool revealed = true)
    {
        var item = new GridItem(ItemCatalog.Get(id), revealed);
        Assert.IsTrue(grid.TryPack(item), id);
        return item;
    }

    GridInventory Wear(string id)
    {
        var gear = new GridItem(ItemCatalog.Get(id));
        Assert.IsTrue(equipment.TryEquip(gear));
        return gear.Contents;
    }

    [Test] public void MissingMaterialsAndInsufficientSpaceKeepEveryItemAtItsOriginalPosition()
    {
        var phone = Pack(pockets, "phone");
        var pack = Pack(pockets, "powerbank");
        var initial = pockets.Items.ToArray();
        var phoneRecipe = Recipe("salvage_phone");
        Assert.AreEqual(RecipeStatus.NoSpace, FacilityRecipes.Check(phoneRecipe, pockets, equipment));
        Assert.AreEqual(RecipeStatus.NoSpace, FacilityRecipes.Execute(phoneRecipe, pockets, equipment));
        Assert.AreEqual(RecipeStatus.MissingMaterials, FacilityRecipes.Execute(Recipe("make_board"), pockets, equipment));
        CollectionAssert.AreEqual(initial, pockets.Items);
        Assert.AreSame(phone, pockets.At(0, 0));
        Assert.AreSame(pack, pockets.At(2, 0));
        Assert.IsTrue(phone.Rotated && pack.Rotated);
    }

    [Test] public void PreviewDoesNotChangeOwnersAndCommitCanReuseAndSplitFreedCells()
    {
        var phone = Pack(pockets, "phone");
        var keep = Pack(pockets, "powerbank");
        var rig = Wear("chest_canvas");
        var recipe = Recipe("salvage_phone");
        Assert.AreEqual(RecipeStatus.Ready, FacilityRecipes.Check(recipe, pockets, equipment));
        CollectionAssert.AreEqual(new[] { phone, keep }, pockets.Items);
        Assert.IsEmpty(rig.Items);
        Assert.AreEqual(RecipeStatus.Ready, FacilityRecipes.Execute(recipe, pockets, equipment));
        Assert.IsNull(phone.Owner);
        Assert.AreSame(keep, pockets.At(2, 0));
        Assert.AreEqual(2, pockets.Items.Count(i => i.Data.Id == "electronic_parts"));
        Assert.AreEqual("electronic_parts", rig.Items.Single().Data.Id);
        Assert.AreEqual(RecipeStatus.MissingMaterials, FacilityRecipes.Execute(recipe, pockets, equipment));
    }

    [Test] public void CarriedPartsFromAllThreeGridsBecomeBoardThenHighTierDrive()
    {
        var rig = Wear("chest_canvas");
        var pack = Wear("bag_sling");
        foreach (var grid in new[] { pockets, rig, pack }) Pack(grid, "electronic_parts");
        var usb = Pack(pack, "usb");
        Assert.AreEqual(RecipeStatus.Ready, FacilityRecipes.Execute(Recipe("make_board"), pockets, equipment));
        Assert.AreEqual("circuit_board", pockets.Items.Single().Data.Id);
        Assert.IsEmpty(rig.Items);
        CollectionAssert.AreEqual(new[] { usb }, pack.Items);
        Assert.AreEqual(RecipeStatus.Ready, FacilityRecipes.Execute(Recipe("make_drive"), pockets, equipment));
        Assert.AreEqual(ItemQuality.Gold, pockets.Items.Single().Data.Quality);
        Assert.AreEqual("secure_drive", pockets.Items[0].Data.Id);
        Assert.IsEmpty(pack.Items);
    }

    [TestCase("make_grip", "weapon_grip")]
    [TestCase("make_charm", "weapon_charm")]
    [TestCase("salvage_battery", "electronic_parts")]
    [TestCase("salvage_powerbank", "electronic_parts")]
    public void RecipesConsumeListedInputsAndReturnOwnedOutputs(string id, string outputId)
    {
        var recipe = Recipe(id);
        foreach (var input in recipe.Inputs)
            for (int i = 0; i < input.Count; i++) Pack(pockets, input.Item.Id);
        Assert.AreEqual(RecipeStatus.Ready, FacilityRecipes.Execute(recipe, pockets, equipment));
        Assert.AreEqual(recipe.OutputCount, pockets.Items.Count);
        Assert.IsTrue(pockets.Items.All(item => item.Owner == pockets && item.Data.Id == outputId && item.Revealed));
    }

    [Test] public void BillsIgnoreHiddenAndUnwornItemsAndNeverUseTheSameIngredientTwice()
    {
        var cable = Pack(pockets, "cable");
        var nestedBag = new GridItem(ItemCatalog.Get("bag_sling"));
        Pack(nestedBag.Contents, "bearing");
        var rig = Wear("chest_canvas");
        Assert.IsTrue(rig.TryPack(nestedBag));
        var hidden = Pack(rig, "bearing", false);
        var bill = new[] { new RecipeIngredient("cable", 1), new RecipeIngredient("bearing", 1) };
        Assert.IsFalse(FacilityRecipes.TryConsume(bill, pockets, equipment));
        Assert.AreSame(cable, pockets.At(0, 0));
        Assert.IsFalse(FacilityRecipes.TryConsume(new[] { bill[0], bill[0] }, pockets, equipment));
        var bearing = Pack(pockets, "bearing");
        Assert.IsTrue(FacilityRecipes.TryConsume(bill, pockets, equipment));
        Assert.IsNull(bearing.Owner);
        Assert.IsNull(cable.Owner);
        Assert.AreSame(rig, hidden.Owner);
        Assert.AreEqual(1, nestedBag.Contents.Items.Count);
    }
}
