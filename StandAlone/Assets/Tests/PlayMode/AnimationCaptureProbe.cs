using System.Collections;
using System.IO;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public class AnimationCaptureProbe : GameInputFixture
{
    const string Output = "../staging/pose-frames";

    static void Frame(string name, Camera camera, bool menu = false)
    {
        int width = menu ? 1280 : 960;
        int height = menu ? 720 : 540;
        var target = RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,4);
        var previous = RenderTexture.active;
        camera.targetTexture = target;
        var overlays = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        if (menu)
            foreach (var canvas in overlays)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = .10f + .0001f * (1-canvas.sortingOrder);
            }
        Canvas.ForceUpdateCanvases();
        var request = new RenderPipeline.StandardRequest { destination = target };
        RenderPipeline.SubmitRenderRequest(camera, request);
        RenderTexture.active = target;
        var pixels = new Texture2D(width,height,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,width,height),0,0);
        pixels.Apply();
        File.WriteAllBytes(Path.Combine(Output, name + ".png"), pixels.EncodeToPNG());
        Object.Destroy(pixels);
        if (menu)
            foreach (var canvas in overlays) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        camera.targetTexture = null;
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);
    }

    [UnityTest]
    public IEnumerator CaptureSelectedMenuAndRunCycle()
    {
        Directory.CreateDirectory(Output);
        yield return SceneManager.LoadSceneAsync("MainMenu");
        for (int i=0;i<6;i++) yield return null;
        var presenter = Object.FindFirstObjectByType<CharacterPresentation>();
        var actor = presenter.Animator;
        Frame("menu",Camera.main,true);
        Frame("idle",Camera.main);
        Vector3 Local(HumanBodyBones bone) => presenter.transform.InverseTransformPoint(actor.GetBoneTransform(bone).position);
        var right = Local(HumanBodyBones.RightHand);
        var left = Local(HumanBodyBones.LeftHand);
        Debug.Log($"MENU POSE wrists R {right:F3} L {left:F3}, right elbow {Local(HumanBodyBones.RightLowerArm):F3} feet {Local(HumanBodyBones.LeftFoot):F3} {Local(HumanBodyBones.RightFoot):F3}");
        Assert.That(right.y - left.y, Is.GreaterThan(.06f));
        Assert.IsNull(presenter.weapon);

        // Render the game's retargeted forward run on the selected full body.
        actor.GetComponent<MenuIdlePose>().enabled = false;
        presenter.enabled = false;
        presenter.transform.rotation = Quaternion.Euler(0,-112,0);
        var camera = Camera.main;
        camera.transform.position = new Vector3(0,.99f,-3.65f);
        camera.transform.LookAt(new Vector3(0,.94f,0));
        actor.SetFloat("Speed",6);
        actor.SetFloat("MoveX",0);
        actor.SetFloat("MoveZ",1);
        for (int i=0; i<24; i++)
        {
            actor.Play("Base Layer.Walk",0,i/24f);
            actor.Update(0);
            Frame("run-" + i.ToString("D2"),camera);
        }

    }

    [UnityTest]
    public IEnumerator CheckDetailedSakiGripAndSprintFraming()
    {
        UseDetailedSaki();
        Directory.CreateDirectory(Output);
        yield return SceneManager.LoadSceneAsync("TestMap");
        for (int i=0;i<8;i++) yield return null;
        var view = Object.FindFirstObjectByType<Nightfall.SceneView>();
        var motor = view.player;
        var presenter = motor.GetComponent<CharacterPresentation>();
        var actor = presenter.Animator;
        Frame("fps", motor.view);
        var observer = new GameObject("Visual QA camera").AddComponent<Camera>();
        observer.CopyFrom(motor.view);
        var prop = presenter.weapon;
        var idleMount = motor.view.transform.InverseTransformPoint(prop.position);
        observer.transform.position = prop.TransformPoint(new Vector3(.48f,.24f,-.36f));
        observer.transform.LookAt(prop.TransformPoint(new Vector3(0,.035f,.12f)));
        observer.fieldOfView = 47;
        Frame("hands",observer);
        var reverse = prop.TransformPoint(new Vector3(-.46f,.15f,.21f));
        observer.transform.position = reverse;
        observer.transform.LookAt(prop.TransformPoint(new Vector3(0,.03f,.14f)));
        Frame("hands-other",observer);

        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            motor.enabled = false;
            // Start on the same open stretch as CharacterRunTests, then sync the controller before moving it.
            motor.transform.SetPositionAndRotation(new Vector3(4,.06f,-35),Quaternion.identity);
            Physics.SyncTransforms();
            motor.SetInputEnabled(true);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W, Key.LeftShift));
            InputSystem.Update();
            var limit = Time.realtimeSinceStartup + 5;
            do
            {
                motor.SendMessage("MoveFromInput", Mathf.Max(Time.deltaTime,.001f));
                yield return null;
            }
            while (actor.GetFloat("Speed") < 5.85f && Time.realtimeSinceStartup < limit);
            float sway = Vector3.Distance(idleMount, motor.view.transform.InverseTransformPoint(prop.position));
            Debug.Log($"CAPTURE RUN speed {actor.GetFloat("Speed"):F2} sway {sway:F4} m");
            Assert.Greater(actor.GetFloat("Speed"),5f);
            Assert.That(sway, Is.InRange(.0001f, .009f), "Visible sprint sway stays below one centimetre");
            Frame("fps-run",motor.view);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            previousKeyboard?.MakeCurrent();
            previousMouse?.MakeCurrent();
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
