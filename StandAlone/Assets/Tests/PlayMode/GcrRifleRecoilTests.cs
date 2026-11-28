using System.Collections;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GcrRifleRecoilTests : GameInputFixture
{
    [UnityTest]
    public IEnumerator AkmnHipFire() => Measure(CarriedWeapon.Akmn, false);

    [UnityTest]
    public IEnumerator AkmnAimedFire() => Measure(CarriedWeapon.Akmn, true);

    [UnityTest]
    public IEnumerator SpearHipFire() => Measure(CarriedWeapon.McxSpear, false);

    [UnityTest]
    public IEnumerator SpearAimedFire() => Measure(CarriedWeapon.McxSpear, true);

    IEnumerator Measure(CarriedWeapon rifle, bool aiming)
    {
        UseBlockSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        var perspective = gun.GetComponent<PlayerPerspective>();
        perspective.SetThirdPerson(false);
        gun.motor.SetInputEnabled(true);
        Assert.IsTrue(rifle == CarriedWeapon.McxSpear ? gun.TrySwapSecondary() : gun.TrySelectSlot(CarrySlot.Secondary));
        yield return WeaponSwitchTests.FinishSwitch(gun);
        Assert.AreEqual(rifle, gun.GetCarriedWeapon(gun.ActiveSlot));
        var view = gun.equipmentView;
        var body = view.GetComponentsInChildren<Transform>(true).First(t => t.name == "REAR_GRIP");
        var observer = gun.gameObject.AddComponent<PoseFrameObserver>();
        float oldStep = Time.captureDeltaTime;
        bool record = System.Environment.GetEnvironmentVariable("NIGHTFALL_CAPTURE_RIFLE_RECOIL") == "1";
        string mode = aiming ? "ads" : "hip";
        try
        {
            gun.enabled = false;
            view.Paused = false;
            Time.captureDeltaTime = 1f / 60f;
            perspective.enabled = false;
            typeof(PlayerPerspective).GetProperty(nameof(PlayerPerspective.SightsOpen)).SetValue(perspective, aiming);
            for (int warmup = 0; warmup < 45; warmup++)
            {
                gun.SendMessage("UpdateWeapon", true);
                yield return null;
            }
            var rest = gun.weaponRoot.InverseTransformPoint(body.position);
            if (aiming)
            {
                var sight = view.GetComponentsInChildren<Transform>().Single(t => t.name == "SIGHT_POSE" &&
                    (rifle == CarriedWeapon.Akmn || t.parent.name == "eotech_exps3"));
                var point = gun.motor.view.WorldToViewportPoint(sight.position);
                Assert.That(point.z, Is.GreaterThan(0));
                Assert.That(point.x, Is.EqualTo(.5f).Within(.005f));
                Assert.That(point.y, Is.EqualTo(.5f).Within(.008f));
                int clearPixels = 0;
                observer.capture = () =>
                {
                    if (rifle == CarriedWeapon.McxSpear) clearPixels = SampleSpearSightWindow(gun, view);
                    else WeaponPoseCapture.Shot(gun.motor.view, "akmn-iron-sight");
                };
                yield return null;
                observer.capture = null;
                if (rifle == CarriedWeapon.McxSpear)
                    Assert.That(clearPixels, Is.GreaterThanOrEqualTo(73), "The centre must show the scene through the optic.");
            }
            var orientation = Quaternion.Inverse(gun.weaponRoot.rotation) * body.rotation;
            var gameplayOrigin = gun.weaponRoot.InverseTransformPoint(view.UnrecoiledPoint(gun.muzzle.position));
            float backward = 0, turn = 0, finalGap = 0, originDrift = 0;
            int rounds = gun.State.Rounds;
            int burstShots = 0;
            for (int i = 0; i < 150; i++)
            {
                int frame = i;
                gun.SendMessage("UpdateWeapon", true);
                if (i == 12) Assert.IsTrue(gun.TryShoot(), "Single shot");
                if (i >= 60 && i < 90 && burstShots < 5 && gun.TryShoot()) burstShots++;
                observer.capture = () =>
                {
                    var position = gun.weaponRoot.InverseTransformPoint(body.position);
                    finalGap = Vector3.Distance(rest, position);
                    if (frame >= 12 && frame < 60)
                    {
                        backward = Mathf.Max(backward, rest.z - position.z);
                        turn = Mathf.Max(turn, Quaternion.Angle(orientation,
                            Quaternion.Inverse(gun.weaponRoot.rotation) * body.rotation));
                    }
                    var origin = gun.weaponRoot.InverseTransformPoint(view.UnrecoiledPoint(gun.muzzle.position));
                    originDrift = Mathf.Max(originDrift, Vector3.Distance(gameplayOrigin, origin));
                    if (record) WeaponPoseCapture.Shot(gun.motor.view, $"{rifle}-{mode}-{frame:D3}");
                };
                yield return null;
            }
            Debug.Log($"RIFLE_RECOIL {rifle} {mode} setback={backward:F4} m rotation={turn:F2} deg returnGap={finalGap:F4} m gameplayDrift={originDrift:F4} m");
            Assert.AreEqual(rounds - 6, gun.State.Rounds);
            Assert.Greater(backward, .003f, "The receiver must visibly move back toward the player.");
            Assert.Greater(turn, .1f, "The whole receiver must rotate on a single shot.");
            Assert.Less(finalGap, .003f);
            Assert.Less(originDrift, .001f, "Visual recoil must not move the gameplay ray origin.");
            var actor = gun.GetComponent<CharacterPresentation>().Animator;
            var mount = view.transform.Find("Model grip origin");
            var fore = rifle == CarriedWeapon.McxSpear ? new Vector3(-.022f, .051f, .33f) : new Vector3(-.018f, .027f, .30f);
            float maxGap = 0f;
            observer.capture = () =>
            {
                maxGap = Mathf.Max(maxGap, Vector3.Distance(WeaponSwitchTests.BlockPalm(actor, true),
                    mount.TransformPoint(new Vector3(.015f, -.035f, -.01f))));
                maxGap = Mathf.Max(maxGap, Vector3.Distance(WeaponSwitchTests.BlockPalm(actor, false), mount.TransformPoint(fore)));
            };
            yield return null;
            perspective.CancelAim();
            for (int i = 0; i < 45; i++)
            {
                gun.SendMessage("UpdateWeapon", true);
                yield return null;
            }
            Assert.Less(maxGap, .025f, "Both rendered palms must stay on the rifle while returning to hip fire.");
        }
        finally
        {
            observer.capture = null;
            perspective.CancelAim();
            perspective.enabled = true;
            gun.enabled = true;
            Time.captureDeltaTime = oldStep;
        }
    }

    static int SampleSpearSightWindow(PlayerWeapon gun, EquipmentView view)
    {
        var camera = gun.motor.view;
        var withGun = WeaponPoseCapture.Shot(camera, "spear-sight", true);
        var visibleParts = view.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        Color32[] background;
        try
        {
            foreach (var part in visibleParts) part.enabled = false;
            background = WeaponPoseCapture.Shot(camera, "spear-sight-background", true);
        }
        finally
        {
            foreach (var part in visibleParts) part.enabled = true;
        }
        int clear = 0;
        for (int y = 176; y <= 184; y++)
            for (int x = 316; x <= 324; x++)
            {
                int pixel = y * 640 + x;
                var a = withGun[pixel];
                var b = background[pixel];
                // The glass and ambient occlusion can tint the scene behind it slightly.
                if (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) <= 30) clear++;
            }
        return clear;
    }
}
