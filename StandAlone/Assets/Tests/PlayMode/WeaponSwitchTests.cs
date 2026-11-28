using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WeaponSwitchTests : GameInputFixture
{
    internal static IEnumerator FinishSwitch(PlayerWeapon gun)
    {
        // Keep animation sampling and the gameplay clock on the same reproducible frame step.
        // In a headless editor hundreds of rendered frames can span less than one draw.
        float previousStep = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60f;
            float simulated = 0;
            for (int frame = 0; frame < 180 && gun.IsSwitching; frame++)
            {
                yield return null;
                simulated += Time.deltaTime;
                gun.SendMessage("UpdateWeapon", true);
            }
            Assert.IsFalse(gun.IsSwitching,
                $"Transition still active at {simulated:F3}s, slot {gun.ActiveSlot}, " +
                $"dt {Time.deltaTime:F4}, focused {Application.isFocused}, scale {Time.timeScale}.");
        }
        finally { Time.captureDeltaTime = previousStep; }
    }

    [UnityTest]
    public IEnumerator MovingTheHeldRifleToACrateReleasesItAndEachCopyKeepsItsRounds()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        gun.motor.SetInputEnabled(true);
        var weapons = InventorySession.Weapons;
        var first = weapons.Get(CarrySlot.Primary);
        var primary = first.Owner;
        var second = new GridItem(first.Data);
        var oldSecondary = weapons.Get(CarrySlot.Secondary);
        var secondary = oldSecondary.Owner;
        var crate = new GridInventory(10, 4);
        Assert.IsTrue(crate.TryPack(oldSecondary));
        Assert.IsTrue(secondary.TryPack(second));
        Assert.IsTrue(gun.TryShoot());
        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Secondary));
        yield return FinishSwitch(gun);
        Assert.AreSame(second.Magazine, gun.State);
        Assert.AreEqual(second.Magazine.MagazineCapacity, gun.State.Rounds);
        Assert.AreEqual(first.Magazine.MagazineCapacity - 1, first.Magazine.Rounds);
        Assert.IsTrue(secondary.TryPlace(first, 0, 0, false));
        Assert.AreSame(first.Magazine, gun.State);
        Assert.AreSame(primary, second.Owner);
        Assert.IsTrue(gun.IsSwitching);
        Assert.IsFalse(gun.IsSlotSelectionPending);
        Assert.IsTrue(secondary.TryPlace(second, 0, 0, false));
        Assert.AreSame(second.Magazine, gun.State);
        Assert.IsTrue(secondary.TryPlace(first, 0, 0, false));
        Assert.IsTrue(crate.TryPack(first));
        Assert.AreEqual(CarrySlot.Unarmed, gun.ActiveSlot);
        Assert.IsNull(gun.equipmentView);
        Assert.IsFalse(gun.TryShoot());

        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Primary));
        yield return FinishSwitch(gun);
        // A shot near the end of a long scene schedules a deadline beyond the new scene clock.
        Assert.IsTrue(gun.State.TryFire(600));
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return SceneManager.LoadSceneAsync("ShootingRange");
        yield return null;
        gun = Object.FindFirstObjectByType<PlayerWeapon>();
        gun.motor.SetInputEnabled(true);
        Assert.AreSame(second.Magazine, gun.State);
        Assert.AreEqual(second.Magazine.MagazineCapacity - 1, gun.State.Rounds);
        Assert.IsTrue(gun.TryShoot());
        Assert.IsTrue(crate.TryPack(second));
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        gun = Object.FindFirstObjectByType<PlayerWeapon>();
        Assert.AreEqual(CarrySlot.Unarmed, gun.ActiveSlot);
        Assert.IsNull(gun.equipmentView);
        Assert.IsFalse(gun.GetComponent<CharacterPresentation>().Animator.GetComponent<CharacterGrip>().enabled);
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator KnifeHitsTheRangeBoardWithinReachAndLeavesPlayerUnharmed()
    {
        yield return SceneManager.LoadSceneAsync("ShootingRange");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        motor.SetInputEnabled(true);
        motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
        Assert.IsTrue(gun.TrySelectSlot(CarrySlot.Melee));
        yield return FinishSwitch(gun);

        var board = Object.FindObjectsByType<RangeTarget>(FindObjectsSortMode.None)
            .OrderBy(target => Mathf.Abs(target.transform.position.x)).First();
        var face = board.GetComponent<Collider>();
        var eye = motor.view.transform;
        // Bring the board into the clear lane in front of the stationary player.
        board.transform.position += eye.position + eye.forward * 1.2f - face.bounds.center;
        Physics.SyncTransforms();
        var health = motor.GetComponent<HitPoints>();
        float before = health.Current;
        int hits = 0;
        gun.SurfaceHit += hit => { if (hit == face) hits++; };
        Assert.IsTrue(gun.TryStrike());
        Assert.IsFalse(gun.TryStrike());
        Assert.AreEqual(1, hits);
        Assert.AreEqual(88f, board.Current);
        Assert.AreEqual(before, health.Current);
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    internal static Vector3 BlockPalm(Animator actor, bool right)
    {
        var forearm = actor.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        var wrist = actor.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        var tip = actor.GetBoneTransform(right ? HumanBodyBones.RightMiddleDistal : HumanBodyBones.LeftMiddleDistal);
        return wrist.position + Vector3.Project(tip.position - wrist.position, wrist.position - forearm.position);
    }

    [UnityTest]
    public IEnumerator SavedSceneHandsOffModelsAndRestoresEachMagazine()
    {
        UseBlockSaki();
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
        Assert.IsTrue(gun.IsSlotSelectionPending);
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
        var actor = gun.GetComponent<CharacterPresentation>().Animator;
        var holder = spear.transform.Find("Model grip origin");
        float firingGap = float.PositiveInfinity, supportGap = float.PositiveInfinity;
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        observer.capture = () =>
        {
            firingGap = Vector3.Distance(BlockPalm(actor, true), holder.TransformPoint(new Vector3(.015f, -.035f, -.01f)));
            supportGap = Vector3.Distance(BlockPalm(actor, false), holder.TransformPoint(new Vector3(-.022f, .051f, .33f)));
            WeaponPoseCapture.Shot(Camera.main, "mcx-spear-first-person");
        };
        yield return null;
        Assert.Less(firingGap, .025f, "The rendered block palm meets the model grip.");
        Assert.Less(supportGap, .025f, "The rendered support palm meets the fore-end.");
        observer.capture = null;
        perspective.SetThirdPerson(true);
        observer.capture = () => WeaponPoseCapture.Shot(Camera.main, "mcx-spear-third-person");
        yield return null;
        Assert.IsFalse(spear.transform.IsChildOf(gun.motor.view.transform));
        Assert.IsTrue(spear.gameObject.activeInHierarchy);
        var grip = gun.GetComponent<CharacterPresentation>().Animator.GetComponent<CharacterGrip>();
        Assert.AreSame(gun.weaponRoot, spear.transform.parent);
        Assert.AreSame(gun.weaponRoot, grip.rightWrist.parent);
        Assert.AreSame(gun.weaponRoot, grip.leftWrist.parent);
        Assert.AreEqual(1, gun.weaponRoot.GetComponentsInChildren<CarriedModelView>().Length);
        Assert.Less(Quaternion.Angle(Quaternion.identity, spear.transform.localRotation), .1f,
            "The draw must have settled even when batch focus pauses visual sampling.");
        var mount = spear.transform.Find("Model grip origin");
        var rearPalm = grip.rightWrist.Find("Palm contact");
        var forePalm = grip.leftWrist.Find("Palm contact");
        Assert.Less(Vector3.Distance(mount.TransformPoint(new Vector3(.015f, -.035f, -.01f)), rearPalm.position), .002f);
        Assert.Less(Vector3.Distance(mount.TransformPoint(new Vector3(-.022f, .051f, .33f)), forePalm.position), .002f);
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
