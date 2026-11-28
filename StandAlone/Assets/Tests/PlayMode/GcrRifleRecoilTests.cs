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
            var orientation = Quaternion.Inverse(gun.weaponRoot.rotation) * body.rotation;
            var gameplayOrigin = gun.weaponRoot.InverseTransformPoint(view.UnrecoiledPoint(gun.muzzle.position));
            float travel = 0, turn = 0, finalGap = 0, originDrift = 0;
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
                    finalGap = Vector3.Distance(rest, gun.weaponRoot.InverseTransformPoint(body.position));
                    if (frame >= 12 && frame < 60)
                    {
                        travel = Mathf.Max(travel, finalGap);
                        turn = Mathf.Max(turn, Quaternion.Angle(orientation,
                            Quaternion.Inverse(gun.weaponRoot.rotation) * body.rotation));
                    }
                    var origin = gun.weaponRoot.InverseTransformPoint(view.UnrecoiledPoint(gun.muzzle.position));
                    originDrift = Mathf.Max(originDrift, Vector3.Distance(gameplayOrigin, origin));
                    if (record) WeaponPoseCapture.Shot(gun.motor.view, $"{rifle}-{mode}-{frame:D3}");
                };
                yield return null;
            }
            Debug.Log($"RIFLE_RECOIL {rifle} {mode} travel={travel:F4} m rotation={turn:F2} deg returnGap={finalGap:F4} m gameplayDrift={originDrift:F4} m");
            Assert.AreEqual(rounds - 6, gun.State.Rounds);
            Assert.Greater(travel, .003f, "The whole receiver must move relative to its mount.");
            Assert.Greater(turn, .1f, "The whole receiver must rotate on a single shot.");
            Assert.Less(finalGap, .003f);
            Assert.Less(originDrift, .001f, "Visual recoil must not move the gameplay ray origin.");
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
}
