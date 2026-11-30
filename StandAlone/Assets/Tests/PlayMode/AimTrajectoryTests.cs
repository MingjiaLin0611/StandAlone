using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class AimTrajectoryTests : GameInputFixture
{
    static readonly Vector3 Center = new(.5f, .5f, 0f);
    static readonly FieldInfo WeaponClock = typeof(PlayerWeapon).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic);

    // Keep the real aim-button callbacks active while the batch editor cannot own desktop focus.
    static void TapAim(PlayerPerspective perspective, Mouse mouse)
    {
        var action = (InputAction)typeof(PlayerPerspective).GetField("aimButton",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(perspective);
        action.Enable();
        try
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right, true));
            InputSystem.Update();
            InputSystem.QueueStateEvent(mouse, new MouseState());
            InputSystem.Update();
            perspective.SendMessage("ReadGameplayInput");
        }
        finally { action.Disable(); }
    }

    static BoxCollider Panel(Vector3 position, Vector3 size)
    {
        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Aim trajectory test panel";
        board.transform.SetPositionAndRotation(position, Quaternion.identity);
        board.transform.localScale = size;
        Physics.SyncTransforms();
        return board.GetComponent<BoxCollider>();
    }

    static Vector3 HitOnScreenCenter(Camera camera, Collider expected)
    {
        var ray = camera.ViewportPointToRay(Center);
        Assert.IsTrue(expected.Raycast(ray, out var hit, 100f), "The center ray must intersect the fixture panel.");
        return hit.point;
    }

    static void AssertReticleCentered(Camera camera)
    {
        var reticle = GameObject.Find("Aim reticle")?.GetComponent<RectTransform>();
        Assert.IsNotNull(reticle, "The in-game reticle must be visible.");
        Canvas.ForceUpdateCanvases();
        var screen = RectTransformUtility.WorldToScreenPoint(null, reticle.TransformPoint(reticle.rect.center));
        Assert.Less(Vector2.Distance(camera.pixelRect.center, screen), .6f, "Rendered HUD center in screen pixels.");
    }

    static void ShootAtCenter(PlayerWeapon gun, Camera camera, Collider panel)
    {
        var expected = HitOnScreenCenter(camera, panel);
        Assert.IsTrue(gun.TryShoot(), "A clear center ray should accept the shot.");
        AssertShotLandedAt(gun, expected);
    }

    static void AssertShotLandedAt(PlayerWeapon gun, Vector3 expected)
    {
        Assert.That(Vector3.Distance(expected, gun.LastShotPoint), Is.LessThan(.012f), "True scene surface at screen center.");
        var tracer = gun.GetComponentsInChildren<LineRenderer>().Single(beam => beam.name == "Shot tracer");
        Assert.That(Vector3.Distance(expected, tracer.GetPosition(1)), Is.LessThan(.012f), "Rendered tracer endpoint.");
    }

    [UnityTest]
    public IEnumerator AdsBurstUsesScreenCenterWithHiddenReticleAndSettlesAfterRelease()
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        var eye = motor.view;
        var perspective = motor.GetComponent<PlayerPerspective>();
        var previousMouse = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        var previousStep = Time.captureDeltaTime;
        GameObject panel = null;
        string folder = System.Environment.GetEnvironmentVariable("NIGHTFALL_AIM_FRAMES");
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        RenderTexture target = null;
        Texture2D pixels = null;
        Canvas[] overlays = null;
        int saved = 0;
        void QueueCapture(int tick)
        {
            if (!target || tick % 3 != 0) return;
            string path = Path.Combine(folder, $"{saved++:D3}.png");
            observer.capture = () => SaveHudFrame(eye, overlays, target, pixels, path);
        }
        try
        {
            Time.captureDeltaTime = 1f / 60f;
            motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
            motor.SetInputEnabled(true);
            perspective.SetThirdPerson(false);
            perspective.enabled = false;
            AssertReticleCentered(eye);
            var reticle = GameObject.Find("Aim reticle");
            TapAim(perspective, mouse);
            var board = Panel(eye.transform.position + Vector3.forward * 14f + Vector3.up * .75f, new Vector3(5f, 5f, .15f));
            panel = board.gameObject;
            gun.m4.Play("base");
            for (int tick = 0; tick < 45; tick++) {gun.m4.Paused = false; yield return null;}
            Assert.IsTrue(gun.IsAiming);
            Assert.That(eye.fieldOfView, Is.InRange(47f, 50f));
            Assert.IsFalse(reticle.activeInHierarchy, "Opening sights hides the whole HUD reticle.");
            var idle = eye.transform.rotation;
            var idleHit = HitOnScreenCenter(eye, board);
            float minX = idleHit.x, maxX = idleHit.x, lastShotRise = 0f;
            float firstRise = 0f;
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                target = RenderTexture.GetTemporary(960, 540, 24);
                pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                overlays = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                    .Where(canvas => canvas.isRootCanvas && canvas.isActiveAndEnabled && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    .ToArray();
            }
            if (target)
            {
                QueueCapture(0);
                yield return null;
            }
            const int shotCount = 8;
            int fired = 0;
            for (int tick = 0; tick < 60 && fired < shotCount; tick++)
            {
                // Supply the same 60 Hz timestamps even when the batch editor lacks desktop focus.
                WeaponClock.SetValue(gun, 2f + tick / 60f);
                var expected = HitOnScreenCenter(eye, board);
                if (tick == 0 ? gun.TryShoot() : gun.TryShoot(1f / 60f))
                {
                    fired++;
                    AssertShotLandedAt(gun, expected);
                    var hit = gun.LastShotPoint;
                    if (fired == 2) firstRise = hit.y - idleHit.y;
                    lastShotRise = hit.y - idleHit.y;
                    minX = Mathf.Min(minX, hit.x);
                    maxX = Mathf.Max(maxX, hit.x);
                }
                gun.m4.Paused = false;
                QueueCapture(tick);
                yield return null;
            }
            Assert.AreEqual(WeaponState.Capacity - shotCount, gun.State.Rounds);
            Assert.Greater(lastShotRise, firstRise + .14f, "The end of the burst should land measurably higher on the same panel.");
            Assert.Greater(maxX - minX, .012f, "The actual impacts must reflect lateral variation in the sight picture.");
            Debug.Log($"AIM_BURST shots={shotCount} range={Vector3.Distance(eye.transform.position, idleHit):F1}m lastRise={lastShotRise:F3}m horizontalSpan={maxX-minX:F3}m");

            var paused = eye.transform.rotation;
            motor.SetInputEnabled(false);
            for (int i = 0; i < 12; i++) yield return null;
            Assert.Less(Quaternion.Angle(paused, eye.transform.rotation), .08f, "Pausing freezes the current view recoil.");
            motor.SetInputEnabled(true);
            for (int i = 0; i < 100; i++)
            {
                gun.m4.Paused = false;
                if (i < 42) QueueCapture(i);
                yield return null;
            }
            Assert.That(Quaternion.Angle(idle, eye.transform.rotation), Is.LessThan(.15f), "Released fire settles to the player's original aim.");
            TapAim(perspective, mouse);
            yield return null;
            Assert.IsFalse(perspective.SightsOpen);
            AssertReticleCentered(eye);
        }
        finally
        {
            observer.capture = null;
            if (target) RenderTexture.ReleaseTemporary(target);
            if (pixels) Object.Destroy(pixels);
            Object.Destroy(observer);
            perspective.enabled = true;
            Time.captureDeltaTime = previousStep;
            if (panel) Object.Destroy(panel);
            InputSystem.RemoveDevice(mouse);
            previousMouse?.MakeCurrent();
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    internal static void SaveHudFrame(Camera eye, Canvas[] overlays, RenderTexture target, Texture2D pixels, string path)
    {
        // An overlay canvas normally goes straight to the window. Render the same HUD through
        // the eye camera for this frame so offscreen captures include the actual gameplay HUD.
        var saved = overlays.Select(c => (canvas: c, mode: c.renderMode, camera: c.worldCamera, distance: c.planeDistance)).ToArray();
        var oldTarget = eye.targetTexture;
        try
        {
            eye.targetTexture = target;
            foreach (var canvas in overlays)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = eye;
                canvas.planeDistance = eye.nearClipPlane + .01f;
            }
            Canvas.ForceUpdateCanvases();
            BlockLocomotionCapture.SaveFrame(eye, target, pixels, path);
        }
        finally
        {
            eye.targetTexture = oldTarget;
            foreach (var item in saved)
            {
                item.canvas.planeDistance = item.distance;
                item.canvas.worldCamera = item.camera;
                item.canvas.renderMode = item.mode;
            }
            Canvas.ForceUpdateCanvases();
        }
    }

    [UnityTest]
    public IEnumerator FreeShoulderCameraCanHitASurfaceOutsideTheEyeRay()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
        motor.SetInputEnabled(true);
        var far = Panel(motor.view.transform.position + Vector3.forward * 16f, new Vector3(8f, 8f, .1f));
        var perspective = motor.GetComponent<PlayerPerspective>();
        perspective.SetThirdPerson(true);
        yield return null;
        var chase = Camera.main;
        Assert.AreNotSame(motor.view, chase);
        var ray = chase.ViewportPointToRay(Center);
        var near = Panel(ray.GetPoint(6f), new Vector3(.14f, .15f, .08f));
        try
        {
            yield return null;
            Assert.IsFalse(near.Raycast(motor.view.ViewportPointToRay(Center), out _, 100f), "The inactive eye camera misses this surface.");
            AssertReticleCentered(chase);
            var expected = HitOnScreenCenter(chase, near);
            ShootAtCenter(gun, chase, near);
            Assert.IsFalse(gun.AimBlocked);
            Assert.Less(Vector3.Distance(gun.AimPoint, expected), .012f);
            var mark = GameObject.Find("Shot impact");
            Assert.IsNotNull(mark);
            Assert.Less(Vector3.Distance(mark.transform.position, expected), .003f, "Visible impact lies on the same surface as the center ray.");
        }
        finally { Object.Destroy(near.gameObject); Object.Destroy(far.gameObject); }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    [UnityTest]
    public IEnumerator SideCoverPreventsAShotButVisibleNearCoverReceivesIt()
    {
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var motor = gun.motor;
        var eye = motor.view;
        motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
        motor.SetInputEnabled(true);
        motor.GetComponent<PlayerPerspective>().SetThirdPerson(false);
        var far = Panel(eye.transform.position + Vector3.forward * 14f, new Vector3(6f, 6f, .15f));
        gun.m4.Play("base");
        yield return null;
        var target = HitOnScreenCenter(eye, far);
        var origin = gun.GetComponent<CharacterPresentation>().GameplayPoint(gun.m4.UnrecoiledPoint(gun.muzzle.position));
        var cover = Panel(Vector3.MoveTowards(origin, target, .30f), Vector3.one * .065f);
        try
        {
            yield return null;
            Assert.IsFalse(cover.Raycast(eye.ViewportPointToRay(Center), out _, 100f), "Only the muzzle path is covered.");
            Assert.IsTrue(gun.AimBlocked);
            Assert.IsFalse(gun.TryShoot());
            Assert.AreEqual(WeaponState.Capacity, gun.State.Rounds);
            Assert.AreEqual("base", gun.m4.Motion);
            AssertReticleCentered(eye);
            var dot = GameObject.Find("Aim dot").GetComponent<Image>();
            Color blocked = dot.color;

            cover.transform.position = eye.ViewportPointToRay(Center).GetPoint(2f);
            cover.transform.localScale = new Vector3(1f, 1f, .1f);
            Physics.SyncTransforms();
            yield return null;
            Assert.IsFalse(gun.AimBlocked, "A visible, reachable nearby wall should take the shot.");
            Assert.AreNotEqual(blocked, dot.color, "The obstruction cue clears when the near surface can be reached.");
            ShootAtCenter(gun, eye, cover);
        }
        finally { Object.Destroy(cover.gameObject); Object.Destroy(far.gameObject); }
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }
}
