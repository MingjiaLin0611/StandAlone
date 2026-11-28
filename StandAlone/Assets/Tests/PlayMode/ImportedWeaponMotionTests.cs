using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ImportedWeaponMotionTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator PistolIronSightsFrameTheFrontBlade()
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        gun.motor.SetInputEnabled(true);
        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Sidearm));
        yield return WeaponSwitchTests.FinishSwitch(gun);
        var perspective = gun.GetComponent<PlayerPerspective>();
        perspective.SetThirdPerson(false);
        perspective.enabled = false;
        float oldStep = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60;
            typeof(PlayerPerspective).GetProperty(nameof(PlayerPerspective.SightsOpen)).SetValue(perspective, true);
            gun.enabled = false;
            for (int i = 0; i < 60; i++)
            {
                gun.SendMessage("UpdateWeapon", true);
                yield return null;
            }
            var model = gun.equipmentView.transform.Find("Model grip origin").GetChild(0);
            var camera = gun.motor.view;
            var tip = camera.WorldToViewportPoint(model.TransformPoint(new Vector3(0, .1055f, .177f)));
            var notch = camera.WorldToViewportPoint(model.TransformPoint(new Vector3(0, .1035f, -.012f)));
            Assert.That(tip.x, Is.EqualTo(.5f).Within(.005f));
            Assert.That(tip.y, Is.EqualTo(.5f).Within(.005f));
            Assert.That(notch.x, Is.EqualTo(tip.x).Within(.005f));
            Assert.That(notch.y, Is.EqualTo(tip.y).Within(.015f));
            var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
            observer.capture = () => WeaponPoseCapture.Shot(camera, "pistol-iron-sight");
            yield return null;
            observer.capture = null;
        }
        finally
        {
            perspective.CancelAim();
            perspective.enabled = gun.enabled = true;
            Time.captureDeltaTime = oldStep;
        }
    }

    [UnityTest]
    public IEnumerator SidearmAndKnifeStayInTheirHoldingPoseWithoutImportedMedia()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        gun.motor.SetInputEnabled(true);
        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Sidearm));
        yield return WeaponSwitchTests.FinishSwitch(gun);
        var view = gun.equipmentView;
        var pose = new Pose(view.transform.localPosition, view.transform.localRotation);
        Assert.IsNull(GcrWeaponAudio.Shot(CarriedWeapon.Sidearm));
        Assert.IsTrue(gun.TryShoot());
        var supply = new GridItem(ItemCatalog.Get("ammo_9_1"), true, 1);
        Assert.IsTrue(InventorySession.Backpack.TryPack(supply));
        try
        {
            Assert.IsTrue(gun.TryReload());
            yield return null;
            Assert.AreEqual(0, view.ReloadViewWeight);
            Assert.AreEqual(pose.position, view.transform.localPosition);
            Assert.Less(Quaternion.Angle(pose.rotation, view.transform.localRotation), .01f);
            Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Melee));
            yield return WeaponSwitchTests.FinishSwitch(gun);
            view = gun.equipmentView;
            pose = new Pose(view.transform.localPosition, view.transform.localRotation);
            Assert.IsTrue(gun.TryStrike());
            yield return null;
            Assert.IsNull(GcrWeaponAudio.Shot(CarriedWeapon.Knife));
            Assert.AreEqual(pose.position, view.transform.localPosition);
            Assert.Less(Quaternion.Angle(pose.rotation, view.transform.localRotation), .01f);
        }
        finally { if (supply.Owner != null) new GridInventory(1, 1).TryPack(supply); }
    }

    [UnityTest]
    public IEnumerator EquippedRiflesMoveTheirMagazinesAndSupportHandsDuringReload()
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        gun.motor.SetInputEnabled(true);
        float step = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 30f;
            yield return null;
            Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Secondary));
            yield return WeaponSwitchTests.FinishSwitch(gun);
            yield return CheckReload(gun, "ammo_762_1", 3.2857f);
            Assert.IsTrue(gun.TrySwapSecondary());
            yield return WeaponSwitchTests.FinishSwitch(gun);
            yield return CheckReload(gun, "ammo_68_1", 3.6044f);
        }
        finally { Time.captureDeltaTime = step; }
    }

    static IEnumerator CheckReload(PlayerWeapon gun, string ammo, float expectedSeconds)
    {
        var view = gun.equipmentView;
        var mag = view.GetComponentsInChildren<Transform>(true).First(t => t.name == "MAG");
        var wrist = gun.weaponRoot.Find("Left wrist");
        Assert.AreEqual(expectedSeconds, view.ReloadDuration(false), .05f);
        var supply = new GridItem(ItemCatalog.Get(ammo), true, 1);
        Assert.IsTrue(InventorySession.Backpack.TryPack(supply));
        try
        {
            Assert.IsTrue(gun.TryShoot());
            Assert.IsTrue(gun.TryReload());
            var start = view.transform.InverseTransformPoint(mag.position);
            var palm = view.transform.InverseTransformPoint(wrist.position);
            float travel = 0, handTravel = 0;
            var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
            for (int frame = 0; frame < 150 && gun.State.IsReloading; frame++)
            {
                gun.SendMessage("UpdateWeapon", true);
                observer.capture = () =>
                {
                    travel = Mathf.Max(travel, Vector3.Distance(start, view.transform.InverseTransformPoint(mag.position)));
                    handTravel = Mathf.Max(handTravel, Vector3.Distance(palm, view.transform.InverseTransformPoint(wrist.position)));
                };
                yield return null;
            }
            Object.Destroy(observer);
            Assert.Greater(travel, .025f, ammo + " magazine movement");
            Assert.Greater(handTravel, .025f, ammo + " support hand movement");
            Assert.IsFalse(gun.State.IsReloading);
            Assert.AreEqual(gun.State.MagazineCapacity, gun.State.Rounds);
        }
        finally { if (supply.Owner != null) new GridInventory(1, 1).TryPack(supply); }
    }
}
