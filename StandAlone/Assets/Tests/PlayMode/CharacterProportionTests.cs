using System;
using System.Collections;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Compare both actors in the same map, stance and camera, holding the same equipment asset.
public sealed class CharacterProportionTests : GameInputFixture
{
    struct Measurements
    {
        public float height, handWidth, shoulderSpan, armLength, propLength;
        public override string ToString() =>
            $"height={height:F3}, shoulder={shoulderSpan:F3}, arm={armLength:F3}, palm={handWidth:F3}, equipment={propLength:F3}";
    }

    [UnityTest]
    public IEnumerator BlockAndDetailedModelsCarryTheSameEquipmentAtComparableScale()
    {
        var samples = new Measurements[2];
        for (int i = 0; i < samples.Length; i++)
        {
            if (i == 0) UseDetailedSaki();
            else UseBlockSaki();
            yield return SceneManager.LoadSceneAsync("TestMap");
            yield return null;
            var motor = Object.FindFirstObjectByType<FirstPersonMotor>();
            motor.enabled = false;
            motor.transform.SetPositionAndRotation(new Vector3(4f, .06f, -35f), Quaternion.identity);
            var equipment = motor.GetComponent<PlayerWeapon>();
            motor.GetComponent<PlayerPerspective>().SetThirdPerson(true);
            yield return null;
            var actor = motor.GetComponent<CharacterPresentation>().Animator;
            var camera = new GameObject("Proportion reference camera").AddComponent<Camera>();
            camera.CopyFrom(motor.view);
            camera.enabled = false;
            camera.fieldOfView = 33f;
            camera.transform.position = motor.transform.TransformPoint(new Vector3(2.20f, 1.28f, 2.72f));
            camera.transform.LookAt(motor.transform.TransformPoint(new Vector3(0, .89f, .05f)));
            var observer = motor.gameObject.AddComponent<PoseFrameObserver>();
            int index = i;
            string label = i == 0 ? "detailed" : "block";
            observer.capture = () => {
                samples[index] = Measure(actor, equipment);
                BlockFirstPersonTests.Capture(camera, label + "-third");
                if (index == 1) BlockFirstPersonTests.Capture(Camera.main, "third-gameplay");
            };
            yield return null;
            Debug.Log("SAKI_PROPORTIONS " + label + " " + samples[i]);
        }
        var original = samples[0];
        var block = samples[1];
        Assert.That(block.propLength, Is.EqualTo(original.propLength).Within(.01f));
        Assert.That(block.height / original.height, Is.InRange(.86f, 1.12f));
        Assert.That(block.shoulderSpan / original.shoulderSpan, Is.InRange(.78f, 1.23f));
        Assert.That(block.armLength / original.armLength, Is.InRange(.78f, 1.24f));
        Assert.That(block.handWidth / original.handWidth, Is.InRange(.78f, 1.35f),
            "Compare rendered palm widths against the original character with the same prop.");
        yield return SceneManager.LoadSceneAsync("MainMenu");
    }

    static Measurements Measure(Animator actor, PlayerWeapon equipment)
    {
        Transform Bone(HumanBodyBones bone) => actor.GetBoneTransform(bone);
        var wrist = Bone(HumanBodyBones.RightHand);
        var shoulder = Bone(HumanBodyBones.RightUpperArm);
        var elbow = Bone(HumanBodyBones.RightLowerArm);
        Vector3 across = (Bone(HumanBodyBones.RightIndexProximal).position - Bone(HumanBodyBones.RightLittleProximal).position).normalized;
        float low = float.PositiveInfinity, high = float.NegativeInfinity;
        float palmMin = float.PositiveInfinity, palmMax = float.NegativeInfinity;
        var mesh = new Mesh();
        try
        {
            foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled || !skin.sharedMesh) continue;
                skin.BakeMesh(mesh, true);
                var vertices = mesh.vertices;
                var weights = skin.sharedMesh.boneWeights;
                int handIndex = Array.IndexOf(skin.bones, wrist);
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 point = skin.transform.TransformPoint(vertices[i]);
                    low = Mathf.Min(low, point.y);
                    high = Mathf.Max(high, point.y);
                    if (handIndex < 0 || weights[i].boneIndex0 != handIndex) continue;
                    float projection = Vector3.Dot(point - wrist.position, across);
                    palmMin = Mathf.Min(palmMin, projection);
                    palmMax = Mathf.Max(palmMax, projection);
                }
            }
        }
        finally { Object.Destroy(mesh); }
        Assert.Greater(palmMax - palmMin, 0f);
        return new Measurements {
            height = high - low,
            handWidth = palmMax - palmMin,
            shoulderSpan = Vector3.Distance(shoulder.position, Bone(HumanBodyBones.LeftUpperArm).position),
            armLength = Vector3.Distance(shoulder.position, elbow.position) + Vector3.Distance(elbow.position, wrist.position),
            propLength = Vector3.Distance(equipment.muzzle.position, equipment.weaponRoot.TransformPoint(new Vector3(0, .008f, -.377f)))
        };
    }
}
