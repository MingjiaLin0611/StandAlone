using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WeaponSwitchTests : GameInputFixture
{
    static IEnumerator FinishSwitch(PlayerWeapon gun)
    {
        // Batch runs may lack mouse focus. Advance the same active-gameplay path as Update.
        for (int i = 0; i < 600 && gun.IsSwitching; i++)
        {
            gun.SendMessage("UpdateWeapon", true);
            yield return null;
        }
        Assert.IsFalse(gun.IsSwitching, "The transition should return control to the equipped slot.");
    }

    [UnityTest]
    public IEnumerator SavedSceneHandsOffModelsAndRestoresEachMagazine()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var perspective = gun.GetComponent<PlayerPerspective>();
        gun.motor.SetInputEnabled(true);
        var primary = gun.equipmentView as GcrView;
        Assert.IsNotNull(primary);
        Assert.AreEqual(CarrySlot.Primary, gun.ActiveSlot);
        Assert.IsTrue(gun.TryShoot());
        var primaryMagazine = gun.State;
        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Secondary));
        Assert.AreEqual("holster", primary.Motion);
        Assert.AreSame(primary, gun.equipmentView);
        Assert.IsFalse(gun.TryShoot());
        Assert.IsFalse(gun.TryReload());
        Assert.IsFalse(gun.TrySelectSlot(CarrySlot.Sidearm));
        yield return FinishSwitch(gun);
        Assert.AreEqual(CarriedWeapon.Akmn, gun.GetCarriedWeapon(gun.ActiveSlot));
        Assert.IsFalse(primary.receiver.activeSelf);
        var secondaryMagazine = gun.State;
        Assert.IsTrue(gun.TryShoot());

        Assert.IsTrue(gun.TrySwapSecondary());
        yield return FinishSwitch(gun);
        Assert.AreEqual(CarriedWeapon.McxSpear, gun.GetCarriedWeapon(gun.ActiveSlot));
        Assert.AreNotSame(secondaryMagazine, gun.State);
        Assert.IsTrue(gun.muzzle.IsChildOf(gun.equipmentView.transform));
        var spear = gun.equipmentView;
        yield return null;
        WeaponPoseCapture.Shot(Camera.main, "mcx-spear-first-person");
        perspective.SetThirdPerson(true);
        yield return null;
        Assert.IsFalse(spear.transform.IsChildOf(gun.motor.view.transform));
        Assert.IsTrue(spear.gameObject.activeInHierarchy);
        WeaponPoseCapture.Shot(Camera.main, "mcx-spear-third-person");
        perspective.SetThirdPerson(false);
        yield return null;
        Assert.IsTrue(spear.transform.IsChildOf(gun.motor.view.transform));

        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Sidearm));
        yield return FinishSwitch(gun);
        Assert.IsFalse(spear.gameObject.activeSelf);
        Assert.IsTrue(gun.TryShoot());
        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Melee));
        yield return FinishSwitch(gun);
        Assert.IsFalse(gun.CanAim);
        Assert.IsTrue(gun.TryStrike());
        Assert.IsFalse(gun.TryShoot());
        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Unarmed));
        yield return FinishSwitch(gun);
        Assert.IsNull(gun.equipmentView);
        Assert.IsFalse(gun.TryStrike());
        Assert.IsTrue(gun.TrySwapSecondary());
        yield return FinishSwitch(gun);
        Assert.AreSame(secondaryMagazine, gun.State);
        Assert.AreEqual(29, gun.State.Rounds);
        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Primary));
        yield return FinishSwitch(gun);
        Assert.AreSame(primary, gun.equipmentView);
        Assert.IsTrue(primary.receiver.activeSelf);
        Assert.AreSame(primaryMagazine, gun.State);
        Assert.AreEqual(29, gun.State.Rounds);
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
