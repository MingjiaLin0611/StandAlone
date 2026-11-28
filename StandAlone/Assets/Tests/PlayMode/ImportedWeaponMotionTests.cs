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
