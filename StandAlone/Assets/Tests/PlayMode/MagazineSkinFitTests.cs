using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Nightfall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MagazineSkinFitTests : GameInputFixture
{
    // Intersect an X-directed line with the model at the vertex's Y/Z position.
    struct Face
    {
        public Vector3 a, b, c;

        static float SegmentDistanceSq(Vector3 p, Vector3 u, Vector3 v)
        {
            Vector3 line = v - u;
            float t = Mathf.Clamp01(Vector3.Dot(p - u, line) / Mathf.Max(line.sqrMagnitude, 1e-14f));
            return (p - u - t * line).sqrMagnitude;
        }

        public float DistanceSq(Vector3 p)
        {
            Vector3 ab = b - a, bc = c - b, ca = a - c;
            Vector3 normal = Vector3.Cross(ab, c - a);
            if (normal.sqrMagnitude > 1e-14f &&
                Vector3.Dot(Vector3.Cross(ab, p - a), normal) >= 0 &&
                Vector3.Dot(Vector3.Cross(bc, p - b), normal) >= 0 &&
                Vector3.Dot(Vector3.Cross(ca, p - c), normal) >= 0)
            {
                float d = Vector3.Dot(p - a, normal);
                return d * d / normal.sqrMagnitude;
            }
            return Mathf.Min(SegmentDistanceSq(p, a, b),
                Mathf.Min(SegmentDistanceSq(p, b, c), SegmentDistanceSq(p, c, a)));
        }

        public bool Cross(Vector3 point, out float x)
        {
            x = 0;
            Vector3 u = b - a, v = c - a, d = point - a;
            float determinant = u.y * v.z - u.z * v.y;
            if (Mathf.Abs(determinant) < 1e-7f) return false;
            float s = (d.y * v.z - d.z * v.y) / determinant;
            float t = (u.y * d.z - u.z * d.y) / determinant;
            if (s < 0 || t < 0 || s + t > 1) return false;
            x = a.x + s * u.x + t * v.x;
            return true;
        }
    }

    // Reconstruct rendered positions from bind poses. The arm and magazine were imported
    // at different scales, and both animate under moving, scaled parents.
    sealed class Surface
    {
        readonly Transform[] bones;
        readonly Matrix4x4[] bind, toMagazine;
        readonly Vector3[] rest;
        readonly BoneWeight1[] weights;
        readonly int[] offsets;
        public readonly int[] vertices;

        public Surface(SkinnedMeshRenderer skin, Transform hand = null)
        {
            Mesh mesh = skin.sharedMesh;
            bones = skin.bones;
            bind = mesh.bindposes;
            toMagazine = new Matrix4x4[bind.Length];
            rest = mesh.vertices;
            weights = mesh.GetAllBoneWeights().ToArray();
            var counts = mesh.GetBonesPerVertex();
            offsets = new int[rest.Length + 1];
            for (int i = 0; i < rest.Length; i++) offsets[i + 1] = offsets[i] + counts[i];
            vertices = mesh.triangles.Distinct().Where(i => !hand ||
                bones[weights[offsets[i]].boneIndex].IsChildOf(hand)).ToArray();
        }

        public void UpdateMatrices(Transform magazine)
        {
            var toLocal = magazine.worldToLocalMatrix;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i]) toMagazine[i] = toLocal * bones[i].localToWorldMatrix * bind[i];
        }

        public Transform Bone(int index) => bones[weights[offsets[index]].boneIndex];

        public Vector3 Position(int index)
        {
            var v = Vector3.zero;
            for (int j = offsets[index]; j < offsets[index + 1]; j++)
            {
                var w = weights[j];
                v += w.weight * toMagazine[w.boneIndex].MultiplyPoint3x4(rest[index]);
            }
            return v;
        }
    }

    static Vector2Int Cell(float y, float z) => new Vector2Int(Mathf.FloorToInt(y * 12), Mathf.FloorToInt(z * 12));

    static Dictionary<Vector2Int, List<Face>> ShellFaces(GcrView view)
    {
        var shell = view.magazine.GetComponentInChildren<SkinnedMeshRenderer>();
        var skin = new Surface(shell);
        skin.UpdateMatrices(view.magSocket);
        var cells = new Dictionary<Vector2Int, List<Face>>();
        int[] tr = shell.sharedMesh.triangles;
        for (int i = 0; i < tr.Length; i += 3)
        {
            var a = skin.Position(tr[i]);
            var b = skin.Position(tr[i + 1]);
            var c = skin.Position(tr[i + 2]);
            Vector3 low = Vector3.Min(a, Vector3.Min(b, c)), high = Vector3.Max(a, Vector3.Max(b, c));
            Vector2Int lo = Cell(low.y, low.z), hi = Cell(high.y, high.z);
            for (int j = lo.x; j <= hi.x; j++)
            for (int k = lo.y; k <= hi.y; k++)
            {
                var key = new Vector2Int(j, k);
                if (!cells.TryGetValue(key, out var faces)) cells[key] = faces = new List<Face>();
                faces.Add(new Face { a = a, b = b, c = c });
            }
        }
        return cells;
    }

    [UnityTest]
    public IEnumerator FirstPersonMagazineSkinContact()
    {
        UseDetailedSaki();
        yield return SceneManager.LoadSceneAsync("TestMap");
        yield return null;
        var gun = Object.FindFirstObjectByType<PlayerWeapon>();
        gun.enabled = false;
        var rifle = gun.m4;
        rifle.Paused = false;
        var actor = gun.GetComponent<CharacterPresentation>().Animator;
        var hand = actor.GetBoneTransform(HumanBodyBones.LeftHand);
        var skins = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled)
            .Select(s => new Surface(s, hand)).Where(s => s.vertices.Length > 0).ToArray();
        var shell = ShellFaces(rifle);
        var observer = actor.gameObject.AddComponent<PoseFrameObserver>();
        float oldDelta = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 60;
        try
        {
            foreach (var motion in new[] { "mag_reload", "mag_reload_empty", "mag_reload_charge" })
            {
                rifle.Play(motion);
                float worstDepth = 0, worstGap = 0, depthTime = 0;
                int frames = 0, contacts = 0;
                var tips = new[] {
                    HumanBodyBones.LeftThumbDistal, HumanBodyBones.LeftIndexDistal,
                    HumanBodyBones.LeftMiddleDistal, HumanBodyBones.LeftRingDistal,
                    HumanBodyBones.LeftLittleDistal
                }.Select(actor.GetBoneTransform).ToArray();
                var tipMaxGap = new float[tips.Length];
                while (rifle.Motion == motion)
                {
                    observer.capture = () =>
                    {
                        var tipGap = Enumerable.Repeat(float.PositiveInfinity, tips.Length).ToArray();
                        float closest = float.PositiveInfinity;
                        foreach (var skin in skins)
                        {
                            skin.UpdateMatrices(rifle.magSocket);
                            foreach (int v in skin.vertices)
                            {
                                Vector3 p = skin.Position(v);
                                if (!shell.TryGetValue(Cell(p.y, p.z), out var faces)) continue;
                                float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
                                foreach (var face in faces)
                                    if (face.Cross(p, out var x)) { lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x); }
                                if (hi <= lo) continue;
                                float depth = Mathf.Min(hi - p.x, p.x - lo) * rifle.magSocket.lossyScale.x;
                                if (depth > 0)
                                {
                                    // At the narrow edge a depth measured along X alone is too large.
                                    // Distance to the local triangles also accounts for oblique faces.
                                    float nearest = float.PositiveInfinity;
                                    var cell = Cell(p.y, p.z);
                                    for (int y = -1; y <= 1; y++)
                                    for (int z = -1; z <= 1; z++)
                                        if (shell.TryGetValue(cell + new Vector2Int(y, z), out var near))
                                            foreach (var f in near) nearest = Mathf.Min(nearest, f.DistanceSq(p));
                                    depth = Mathf.Sqrt(nearest) * rifle.magSocket.lossyScale.x;
                                }
                                if (depth > worstDepth) { worstDepth = depth; depthTime = rifle.Elapsed; }
                                int tip = System.Array.IndexOf(tips, skin.Bone(v));
                                if (tip >= 0 && (tip == 0 ? p.x > 0 : p.x < 0))
                                    tipGap[tip] = Mathf.Min(tipGap[tip], Mathf.Abs(depth));
                                closest = Mathf.Min(closest, Mathf.Abs(depth));
                            }
                        }
                        frames++;
                        if (rifle.Elapsed > .38f && rifle.Elapsed < 2.13f)
                        {
                            worstGap = Mathf.Max(worstGap, closest);
                            for (int i = 0; i < tips.Length; i++) tipMaxGap[i] = Mathf.Max(tipMaxGap[i], tipGap[i]);
                            contacts++;
                        }
                    };
                    yield return null;
                }
                Debug.Log("MAG PAD gaps=" + string.Join(", ",tipMaxGap.Select(g=>g.ToString("F5"))));
                Debug.Log($"MAG SHELL {motion} frames={frames} contacts={contacts} penetration={worstDepth:F5}m at {depthTime:F3}s surfaceGap={worstGap:F5}m");
                Assert.Greater(contacts, 95, "Sample the extraction and insertion at 60 Hz");
                Assert.Less(worstDepth, .001f, $"Skin penetrates the magazine during {motion} at {depthTime:F3}s");
                for (int i = 0; i < tips.Length; i++)
                    Assert.Less(tipMaxGap[i], .002f, $"{tips[i].name} loses its side of the magazine during {motion}");
                Assert.Less(worstGap, .004f, $"Hand skin separated from magazine during {motion}");
            }
        }
        finally { Time.captureDeltaTime = oldDelta; }
    }
}
