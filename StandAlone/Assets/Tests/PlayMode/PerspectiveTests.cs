using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PerspectiveTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator OverviewButtonReleasesEnterOnEnteringRoom()
    {
        yield return SceneManager.LoadSceneAsync("Hideout"); yield return null;
        var room = Object.FindFirstObjectByType<HideoutCamera>();
        var button = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
            .First(b => b.name.Contains("[V]"));
        var events = UnityEngine.EventSystems.EventSystem.current;
        events.SetSelectedGameObject(button.gameObject);
        button.onClick.Invoke();
        Assert.IsTrue(room.player.InputEnabled);
        Assert.IsNull(events.currentSelectedGameObject);
    }

    [UnityTest]
    public IEnumerator EnterAndRightClickRespectTapHoldAndCameraCollision()
    {
        yield return SceneManager.LoadSceneAsync("TestMap"); yield return null;
        var motor = Object.FindFirstObjectByType<FirstPersonMotor>();
        var perspective = motor.GetComponent("PlayerPerspective") as MonoBehaviour;
        Assert.IsNotNull(perspective, "Player needs a perspective switch");
        var beforeKeys = Keyboard.current; var beforeMouse = Mouse.current;
        var keys = InputSystem.AddDevice<Keyboard>(); var mouse = InputSystem.AddDevice<Mouse>();
        var presentation = motor.GetComponent<CharacterPresentation>();
        var animate = typeof(CharacterPresentation).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var skin = presentation.Animator.GetComponentsInChildren<CharacterArmSkin>().First();
        var renderer = skin.GetComponent<SkinnedMeshRenderer>();
        try
        {
            void InputFrame(bool enter, bool aim, double time = -1)
            {
                InputSystem.QueueStateEvent(keys, enter ? new KeyboardState(Key.Enter) : new KeyboardState());
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right, aim), time);
                InputSystem.Update();
                perspective.SendMessage("ReadGameplayInput");
                animate.Invoke(presentation,null);
                perspective.SendMessage("UpdateGameplayCamera");
            }
            Assert.AreSame(motor.view, Camera.main);
            Assert.AreSame(skin.arms, renderer.sharedMesh);
            InputFrame(true, false);
            var chase = Camera.main;
            Assert.AreNotSame(motor.view, chase);
            Assert.Less(motor.transform.InverseTransformPoint(chase.transform.position).z, -.8f);
            Assert.AreNotSame(skin.arms, renderer.sharedMesh);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a=>a.isActiveAndEnabled));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var eye = motor.view.transform.position;
            wall.transform.position = Vector3.Lerp(eye, chase.transform.position, .5f);
            wall.transform.localScale = new Vector3(4,4,.12f);
            Physics.SyncTransforms();
            perspective.SendMessage("UpdateGameplayCamera");
            Assert.Less(Vector3.Distance(eye,chase.transform.position),Vector3.Distance(eye,wall.transform.position));
            Object.Destroy(wall);
            InputFrame(false,false); InputFrame(true,false);
            Assert.AreSame(motor.view,Camera.main);
            InputFrame(false,false); InputFrame(true,false);
            Assert.AreSame(chase,Camera.main);
            motor.SetInputEnabled(false);
            InputFrame(false,true);
            motor.SetInputEnabled(true);
            InputFrame(false,false);
            Assert.AreSame(chase, Camera.main, "A UI release must not open sights");
            InputFrame(false,true);
            Assert.AreSame(chase, Camera.main, "Wait for tap or hold before changing perspective");
            InputFrame(false,false);
            Assert.AreSame(motor.view, Camera.main);
            Assert.AreSame(skin.arms,renderer.sharedMesh);
            Assert.IsTrue(motor.GetComponent<PlayerWeapon>().IsAiming);
            InputFrame(false,true); InputFrame(false,false);
            Assert.AreSame(chase,Camera.main, "Closing sights restores third person");
            Assert.IsFalse(motor.GetComponent<PlayerWeapon>().IsAiming);

            // Queue an aged press on a fresh device, then process it while still down.
            var heldMouse = InputSystem.AddDevice<Mouse>();
            try
            {
                float wide = chase.fieldOfView;
                var weaponMount = presentation.weapon.parent;
                var hipPosition = weaponMount.localPosition;
                InputSystem.QueueStateEvent(heldMouse,new MouseState().WithButton(MouseButton.Right,true),InputState.currentTime - .35);
                InputSystem.Update();
                for(int i=0;i<300;i++)
                {
                    perspective.SendMessage("ReadGameplayInput");
                    animate.Invoke(presentation,null);
                    perspective.SendMessage("UpdateGameplayCamera");
                }
                Assert.AreSame(chase,Camera.main);
                Assert.Less(chase.fieldOfView,wide-4f,"Holding zooms the shoulder camera");
                Assert.Greater(weaponMount.localPosition.y,hipPosition.y+.02f,"The stock is raised");
                InputSystem.QueueStateEvent(heldMouse,new MouseState());
                InputSystem.Update();
                for(int i=0;i<300;i++){perspective.SendMessage("ReadGameplayInput");perspective.SendMessage("UpdateGameplayCamera");}
                Assert.AreSame(chase,Camera.main,"Releasing shoulder aim must not open sights");
                Assert.AreEqual(wide,chase.fieldOfView,1f);
            }
            finally { InputSystem.RemoveDevice(heldMouse); }

        }
        finally
        {
            InputSystem.RemoveDevice(keys); InputSystem.RemoveDevice(mouse);
            if(beforeKeys!=null)beforeKeys.MakeCurrent();if(beforeMouse!=null)beforeMouse.MakeCurrent();
        }
    }
}
