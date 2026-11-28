using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Nightfall;

public class PortTests : GameInputFixture
{
    [UnityTest] public IEnumerator EquipmentWorksInPortAndPauseBlocksAmmoConsumption()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");yield return null;
        var gun=Object.FindFirstObjectByType<PlayerWeapon>();
        Assert.AreEqual("m4a1_fire", GcrWeaponAudio.Shot(gun.GetCarriedWeapon(CarrySlot.Primary)).name);
        var cues = JsonUtility.FromJson<GcrView.CueList>(gun.m4.timing.text).events;
        Assert.IsNotEmpty(cues);
        Assert.IsTrue(cues.All(cue => gun.m4.sounds.Any(clip => clip.name == cue.sound)));
        Assert.IsNotNull(gun.weaponRoot.GetComponentInChildren<SkinnedMeshRenderer>());
        Assert.IsTrue(gun.TryShoot());Assert.AreEqual(29,gun.State.Rounds);
        Object.FindFirstObjectByType<SceneView>().SetPause(true);
        Assert.IsFalse(gun.TryShoot());Assert.AreEqual(29,gun.State.Rounds);
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        Assert.IsNull(GameObject.Find("Equipment HUD"));
    }
    [UnityTest] public IEnumerator ExpandedPortRetainsCargoAndLootAndRemovesTrainingProps()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var roots = SceneManager.GetActiveScene().GetRootGameObjects();
        var objects = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var ground = objects.Single(t => t.name == "Ground").GetComponent<Collider>().bounds;
        Assert.Greater(ground.size.x, 32f);
        Assert.Greater(ground.size.z, 36f);
        Assert.AreEqual(8, objects.Count(t => t.name == "Cargo container"));
        var crates = objects.Select(t => t.GetComponent<LootContainer>()).Where(crate => crate != null);
        var supply = crates.Single(crate => crate.name == "Wearable supply crate");
        Assert.AreEqual(9, supply.Grid.Items.Count);
        Assert.IsTrue(supply.Grid.Items.All(item => item.Data.Slot.HasValue));
        var provisions = crates.Single(crate => crate.name == "Harbor provisions");
        var archive = crates.Single(crate => crate.name == "Sealed harbor archive");
        Assert.AreEqual(21, provisions.Grid.Items.Count);
        Assert.IsTrue(crates.Where(crate => crate != archive).SelectMany(crate => crate.Grid.Items).All(item => !item.Data.Restricted));
        CollectionAssert.AreEquivalent(ItemCatalog.All.Where(item => item.Restricted),
            archive.Grid.Items.Select(item => item.Data));
        CollectionAssert.AreEquivalent(Enumerable.Range(0, 6),
            crates.Where(crate => crate.name.StartsWith("Loot crate ")).Select(crate => crate.group));
        var names = objects.Select(t => t.name).ToArray();
        foreach (var obsolete in new[] { "Practice target", "Target stand", "Target ring", "Range cover", "Firing line", "Range HUD" })
            CollectionAssert.DoesNotContain(names, obsolete);
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
    [UnityTest] public IEnumerator KeyboardModifiersDriveMotorAndDiagonalIsNormalized()
    {
        var previousKeyboard=Keyboard.current;var previousMouse=Mouse.current;
        var keyboard=InputSystem.AddDevice<Keyboard>();var mouse=InputSystem.AddDevice<Mouse>();
        try
        {
            yield return SceneManager.LoadSceneAsync("TestMap");yield return null;
            var motor=Object.FindFirstObjectByType<FirstPersonMotor>();
            // Tick synchronously: editor test windows may release the cursor between frames.
            // This still exercises the production keyboard reads and CharacterController.Move.
            motor.enabled=false;
            var cases=new[]{new[]{Key.W},new[]{Key.W,Key.LeftShift},new[]{Key.W,Key.LeftCtrl},new[]{Key.W,Key.LeftShift,Key.LeftCtrl},new[]{Key.W,Key.D,Key.LeftShift}};
            var speeds=new[]{3.5f,6f,1.5f,1.5f,6f};
            for(int i=0;i<cases.Length;i++)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(cases[i]));
                InputSystem.Update();motor.SetInputEnabled(true);
                var start=motor.transform.position;const float elapsed=1f/60f;
                motor.SendMessage("MoveFromInput",elapsed);
                var delta=motor.transform.position-start;delta.y=0;
                Assert.AreEqual(speeds[i],motor.CurrentSpeed,.001f);
                Assert.AreEqual(speeds[i],delta.magnitude/elapsed,.3f,"Actual keyboard-driven horizontal speed");
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);
            if(previousKeyboard!=null)previousKeyboard.MakeCurrent();if(previousMouse!=null)previousMouse.MakeCurrent();
        }
    }
}



