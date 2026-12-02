using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

public class CharacterWearableTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator GuardShowsTheRigAndBackpackFoundOnItsBody()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var guard = GameObject.Find("南仓巡逻守卫").GetComponent<HarborGuard>();
        var view = guard.model.GetComponent<CharacterWearables>();
        var slots = new[] { WearableSlot.ChestRig, WearableSlot.Backpack };
        foreach (var slot in slots)
            Assert.IsNotNull(view.MountFor(slot).GetComponentInChildren<MeshRenderer>(), slot.ToString());

        guard.ApplyHit(1000f, 6);
        yield return null;
        var body = guard.lootBox.GetComponent<LootContainer>().Contents.Humanoid;
        foreach (var slot in slots)
        {
            var worn = body.Worn(slot);
            var prefab = Resources.Load<GameObject>(worn.Data.ModelPath);
            var displayed = view.MountFor(slot).GetComponentInChildren<MeshFilter>(true);
            Assert.AreSame(prefab.GetComponentInChildren<MeshFilter>(true).sharedMesh, displayed.sharedMesh);
        }
    }

    [UnityTest]
    public IEnumerator BothCharactersHideWornEquipmentMountsInFirstPerson()
    {
        for (int i = 0; i < 2; i++)
        {
            if (i == 0) UseDetailedSaki();
            else UseBlockSaki();
            yield return SceneManager.LoadSceneAsync("TestMap");
            yield return null;
            var actor = Object.FindFirstObjectByType<CharacterPresentation>();
            var mounts = actor.Animator.GetComponent<CharacterWearables>();
            var chest = mounts.MountFor(WearableSlot.ChestRig);
            var torso = mounts.MountFor(WearableSlot.Armor);
            var back = mounts.MountFor(WearableSlot.Backpack);
            var head = mounts.MountFor(WearableSlot.Helmet);
            Assert.AreSame(actor.Animator.GetBoneTransform(HumanBodyBones.Head), head.parent);
            var perspective = actor.motor.GetComponent<PlayerPerspective>();
            Assert.AreSame(mounts, CharacterWearables.Ensure(actor.Animator, actor.transform));
            foreach (bool third in new[] { false, true, false, true })
            {
                perspective.SetThirdPerson(third);
                yield return null;
                foreach (var mount in new[] { chest, torso, back, head })
                    Assert.AreEqual(third, mount.gameObject.activeInHierarchy);
                Assert.Greater(torso.InverseTransformPoint(chest.position).z, .08f);
                Assert.Less(torso.InverseTransformPoint(back.position).z, -.07f);
            }
        }
    }

    [UnityTest]
    public IEnumerator BothCharactersWearCatalogModelsWhileRunningAndReloading()
    {
        string[][] kits = {
            new[] { "chest_canvas", "armor_duty", "bag_sling" },
            new[] { "chest_patrol", "armor_patrol", "bag_hiking" },
            new[] { "chest_modular", "armor_heavy", "bag_expedition" }
        };
        var equipmentProperty = typeof(InventorySession).GetProperty(nameof(InventorySession.Equipment));
        var previous = InventorySession.Equipment;
        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var returnGrid = new GridInventory(24, 24);
        float previousDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60f;
            foreach (bool block in new[] { false, true })
            {
                if (block) UseBlockSaki();
                else UseDetailedSaki();
                equipmentProperty.SetValue(null, new WearableLoadout());
                yield return SceneManager.LoadSceneAsync("TestMap");
                yield return null;
                var gun = Object.FindFirstObjectByType<PlayerWeapon>();
                var motor = gun.motor;
                motor.enabled = false;
                motor.SetInputEnabled(true);
                motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
                var actor = motor.GetComponent<CharacterPresentation>().Animator;
                var view = actor.GetComponent<CharacterWearables>();
                var perspective = motor.GetComponent<PlayerPerspective>();
                perspective.SetThirdPerson(true);
                var camera = new GameObject("Wearable inspection").AddComponent<Camera>();
                camera.CopyFrom(motor.view);
                camera.enabled = false;
                camera.fieldOfView = 29f;
                var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
                string character = block ? "block" : "detailed";
                void Inspect(string pose)
                {
                    foreach (int side in new[] { 1, -1 })
                    {
                        var center = view.MountFor(WearableSlot.Armor).position;
                        camera.transform.position = center + motor.transform.TransformDirection(new Vector3(.83f, .20f, side * 1.6f));
                        camera.transform.LookAt(center);
                        BlockFirstPersonTests.Capture(camera, $"wear-{character}-{pose}-{(side == 1 ? "front" : "back")}");
                    }
                }
                // Let the first draw finish before photographing the idle fit.
                for (int i = 0; i < 150; i++) yield return null;
                foreach (var kit in kits)
                {
                    foreach (string id in kit)
                        Assert.IsTrue(InventorySession.Equipment.TryEquip(new GridItem(ItemCatalog.Get(id)), returnGrid));
                    yield return null;
                    yield return null;
                    foreach (string id in kit)
                    {
                        var item = ItemCatalog.Get(id);
                        var mount = view.MountFor(item.Slot.Value);
                        Assert.AreEqual(1, mount.childCount, id);
                        var renderer = mount.GetComponentInChildren<MeshRenderer>();
                        Assert.IsNotNull(renderer, id);
                        Assert.Greater(renderer.bounds.size.magnitude, .2f, id);
                        foreach (var mat in renderer.sharedMaterials) Assert.IsTrue(mat && mat.shader.isSupported, id);
                    }
                    var torso = view.MountFor(WearableSlot.Armor);
                    var armor = ModelBounds(torso, torso);
                    var chest = ModelBounds(view.MountFor(WearableSlot.ChestRig), torso);
                    var pack = ModelBounds(view.MountFor(WearableSlot.Backpack), torso);
                    Assert.Greater(chest.max.z, armor.max.z + .015f, "Pouches must stand proud of the armor face.");
                    Assert.Less(pack.min.z, armor.min.z - .045f, "The bag must clear the back plate.");
                    observer.capture = () => Inspect(kit[0]);
                    yield return null;
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
                InputSystem.Update();
                float deadline = Time.realtimeSinceStartup + 6f;
                while (actor.GetFloat("Speed") < 5.1f && Time.realtimeSinceStartup < deadline)
                {
                    motor.SendMessage("MoveFromInput", Time.deltaTime);
                    yield return null;
                }
                Assert.IsTrue(motor.IsSprinting);
                Assert.Greater(actor.GetFloat("Speed"), 5f);
                observer.capture = () => Inspect("run");
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                for (int i = 0; i < 80; i++)
                {
                    motor.SendMessage("MoveFromInput", Time.deltaTime);
                    yield return null;
                }
                motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
                Physics.SyncTransforms();
                yield return null;
                // Supply a round for each character's independent reload.
                using var supply = new ReloadAmmoFixture();
                Assert.IsTrue(gun.TryShoot());
                for (int i = 0; i < 16; i++) yield return null;
                Assert.IsTrue(gun.TryReload());
                for (int i = 0; i < 42; i++) yield return null;
                observer.capture = () => Inspect("reload");
                yield return null;
                foreach (bool third in new[] { false, true })
                {
                    perspective.SetThirdPerson(third);
                    yield return null;
                    foreach (var id in kits[2])
                    {
                        var mount = view.MountFor(ItemCatalog.Get(id).Slot.Value);
                        Assert.AreEqual(third, mount.GetChild(0).gameObject.activeInHierarchy, id);
                    }
                }
                Object.Destroy(camera.gameObject);
            }
        }
        finally
        {
            equipmentProperty.SetValue(null, previous);
            Time.captureDeltaTime = previousDelta;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            previousKeyboard?.MakeCurrent();
            previousMouse?.MakeCurrent();
        }
    }

    static Bounds ModelBounds(Transform slot, Transform frame)
    {
        var bounds = new Bounds(frame.InverseTransformPoint(slot.position), Vector3.zero);
        foreach (var filter in slot.GetComponentsInChildren<MeshFilter>())
        {
            var local = filter.sharedMesh.bounds;
            foreach (int x in new[] { -1, 1 })
            foreach (int y in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                var corner = local.center + Vector3.Scale(local.extents, new Vector3(x, y, z));
                bounds.Encapsulate(frame.InverseTransformPoint(filter.transform.TransformPoint(corner)));
            }
        }
        return bounds;
    }

    [UnityTest]
    public IEnumerator SlotReplacementAndRemovalPreserveNeighboringModels()
    {
        UseBlockSaki();
        var profile = Resources.Load<CharacterProfile>("ActiveCharacter");
        var model = Object.Instantiate(profile.prefab);
        var sample = new GameObject("Wearable fixture");
        try
        {
            var view = CharacterWearables.Ensure(model.GetComponentInChildren<Animator>(), model.transform);
            var loadout = new WearableLoadout();
            var storage = new GridInventory(10, 10);
            void Equip(string id) => Assert.IsTrue(loadout.TryEquip(new GridItem(ItemCatalog.Get(id)), storage));
            int loads = 0;
            GameObject Load(string path)
            {
                Assert.That(path, Does.StartWith("Wearables/"));
                loads++;
                return sample;
            }
            Equip("chest_canvas");
            Equip("armor_duty");
            Equip("bag_sling");
            view.Refresh(loadout, false, Load);
            var chest = view.MountFor(WearableSlot.ChestRig).GetChild(0);
            var torso = view.MountFor(WearableSlot.Armor).GetChild(0);
            var bag = view.MountFor(WearableSlot.Backpack);
            var previous = bag.GetChild(0);
            Equip("bag_hiking");
            view.Refresh(loadout, true, Load);
            Assert.IsFalse(chest.gameObject.activeInHierarchy);
            Assert.IsFalse(previous.gameObject.activeSelf);
            yield return null;
            view.Refresh(loadout, false, Load);
            Assert.AreEqual(1, bag.childCount);
            Assert.IsTrue(bag.GetChild(0).gameObject.activeInHierarchy);
            Assert.AreSame(chest, view.MountFor(WearableSlot.ChestRig).GetChild(0));
            Assert.IsTrue(loadout.TryUnequip(WearableSlot.ChestRig, storage));
            view.Refresh(loadout, false, Load);
            yield return null;
            Assert.AreEqual(0, view.MountFor(WearableSlot.ChestRig).childCount);
            Assert.IsTrue(torso.gameObject.activeInHierarchy);
            Assert.AreEqual(4, loads);
            Equip("chest_patrol");
            GameObject Missing(string path)
            {
                Assert.AreEqual("Wearables/chest_patrol", path);
                loads++;
                return null;
            }
            view.Refresh(loadout, false, Missing);
            view.Refresh(loadout, true, Missing);
            Assert.AreEqual(0, view.MountFor(WearableSlot.ChestRig).childCount);
            Assert.AreEqual(5, loads);
        }
        finally
        {
            Object.Destroy(sample);
            Object.Destroy(model);
        }
    }
}
