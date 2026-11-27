using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CharacterWearableTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator BothCharactersHideTheThreeBodyMountsInFirstPerson()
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
            var perspective = actor.motor.GetComponent<PlayerPerspective>();
            Assert.AreSame(mounts, CharacterWearables.Ensure(actor.Animator, actor.transform));
            foreach (bool third in new[] { false, true, false, true })
            {
                perspective.SetThirdPerson(third);
                yield return null;
                foreach (var mount in new[] { chest, torso, back })
                    Assert.AreEqual(third, mount.gameObject.activeInHierarchy);
                Assert.Greater(torso.InverseTransformPoint(chest.position).z, .08f);
                Assert.Less(torso.InverseTransformPoint(back.position).z, -.07f);
            }
        }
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
