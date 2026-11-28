using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class IntegratedWeaponTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator CharacterFollowsTheBoundEquipmentView()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var original = gun.equipmentView;
        Assert.IsNotNull(original, "Existing scenes must restore their serialized equipment reference.");
        var grip = gun.GetComponent<CharacterPresentation>().Animator.GetComponent<CharacterGrip>();
        try
        {
            Assert.Greater(grip.firstPersonCarry, .9f);
            gun.equipmentView = null;
            yield return null;
            Assert.AreEqual(0, grip.firstPersonCarry);
            gun.equipmentView = original;
            yield return null;
            Assert.Greater(grip.firstPersonCarry, .9f);
        }
        finally
        {
            gun.equipmentView = original;
        }
    }

    [UnityTest]
    public IEnumerator SelectedCharacterUsesM4InBothViews()
    {
        using var reloadAmmo = new ReloadAmmoFixture();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var actor = gun.GetComponent<CharacterPresentation>();
        var perspective = gun.GetComponent<PlayerPerspective>();
        Assert.IsTrue(actor.Animator.isHuman);
        Assert.AreSame(gun.weaponRoot, actor.weapon);
        Assert.IsTrue(gun.muzzle.IsChildOf(gun.m4.receiver.transform));
        Assert.IsTrue(gun.m4.receiver.GetComponentInChildren<Renderer>().enabled);
        gun.motor.SetInputEnabled(true);
        Assert.IsTrue(gun.TryShoot());
        Assert.AreEqual("shoot", gun.m4.Motion);
        Assert.IsTrue(gun.TryReload());
        Assert.AreEqual("mag_reload", gun.m4.Motion);
        Assert.IsFalse(gun.TryShoot());
        perspective.SetThirdPerson(true);
        yield return null;
        Assert.IsFalse(gun.weaponRoot.IsChildOf(gun.motor.view.transform));
        Assert.IsTrue(gun.m4.receiver.activeInHierarchy);
        perspective.SetThirdPerson(false);
        yield return null;
        Assert.IsTrue(gun.weaponRoot.IsChildOf(gun.motor.view.transform));
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
