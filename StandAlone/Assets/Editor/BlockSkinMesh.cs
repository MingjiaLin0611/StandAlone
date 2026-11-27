using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Bone = UnityEngine.HumanBodyBones;
using Builder = BlockCharacterBuilder;

// Minecraft player skin coordinates use a top-left origin in a 64 x 64 atlas.
// Build the pieces hanging down in texture space, then rotate the arms into a Humanoid T-pose.
internal sealed class BlockSkinMesh
{
    readonly List<Vector3> vertices = new();
    readonly List<Vector2> uv = new();
    readonly List<int> baseTriangles = new();
    readonly List<int> layerTriangles = new();
    readonly List<BoneWeight> weights = new();
    readonly Dictionary<Bone, int> indices;
    readonly bool builtInSaki;
    readonly int armWidth;

    BlockSkinMesh(Bone[] layout, bool slim, bool builtInSaki)
    {
        indices = layout.Select((bone, i) => (bone, i)).ToDictionary(p => p.bone, p => p.i);
        this.builtInSaki = builtInSaki;
        armWidth = slim ? 3 : 4;
    }

    public static Mesh Build(Dictionary<Bone, Transform> map, Transform root, bool slim, bool builtInSaki,
        out Transform[] bones)
    {
        var layout = map.Keys.OrderBy(k => k).ToArray();
        bones = layout.Select(k => map[k]).ToArray();
        var builder = new BlockSkinMesh(layout, slim, builtInSaki);
        builder.DrawBody();
        var mesh = new Mesh();
        mesh.SetVertices(builder.vertices);
        mesh.SetUVs(0, builder.uv);
        mesh.subMeshCount = builtInSaki ? 1 : 2;
        mesh.SetTriangles(builder.baseTriangles, 0);
        if (!builtInSaki) mesh.SetTriangles(builder.layerTriangles, 1);
        mesh.boneWeights = builder.weights.ToArray();
        mesh.bindposes = bones.Select(t => t.worldToLocalMatrix * root.localToWorldMatrix).ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // One box can be split at named joints. Side faces inherit their exact rows of the original
    // island, keeping cuffs, elbows and knees continuous. End faces close each rigid piece.
    readonly struct Part
    {
        public readonly float x, top, z, width, height, depth;
        public readonly Vector2Int skin, outer;
        public readonly Matrix4x4 pose;

        public Part(float x, float top, float z, float width, float height, float depth,
            Vector2Int skin, Vector2Int outer, Matrix4x4 pose)
        {
            this.x = x; this.top = top; this.z = z;
            this.width = width; this.height = height; this.depth = depth;
            this.skin = skin; this.outer = outer; this.pose = pose;
        }
    }

    void DrawBody()
    {
        var straight = Matrix4x4.identity;
        var head = new Part(0, 32, 0, 8, 8, 8, new(0, 0), new(32, 0), straight);
        Piece(head, Bone.Head, 32, 24);
        var torso = new Part(0, 24, 0, 8, 12, 4, new(16, 16), new(16, 32), straight);
        if (builtInSaki) Piece(torso, Bone.Spine, 24, 12);
        else
        {
            Piece(torso, Bone.UpperChest, 24, 21);
            Piece(torso, Bone.Chest, 21, 19);
            Piece(torso, Bone.Spine, 19, 15);
            Piece(torso, Bone.Hips, 15, 12);
        }

        foreach (bool right in new[] { false, true })
        {
            int sign = right ? 1 : -1;
            float x = sign * Builder.ShoulderX(armWidth);
            var rotate = Matrix4x4.TRS(new(x, Builder.ShoulderY, 0),
                Quaternion.AngleAxis(sign * 90, Vector3.forward), Vector3.one) *
                Matrix4x4.Translate(new(-x, -Builder.ArmPivotRow, 0));
            var arm = new Part(x, 24, 0, armWidth, 12, 4,
                right ? new(40, 16) : new(32, 48), right ? new(40, 32) : new(48, 48), rotate);
            Piece(arm, right ? Bone.RightUpperArm : Bone.LeftUpperArm, 24, Builder.ElbowRow);
            Piece(arm, right ? Bone.RightLowerArm : Bone.LeftLowerArm, Builder.ElbowRow, Builder.WristRow);
            Piece(arm, right ? Bone.RightHand : Bone.LeftHand, Builder.WristRow, 12);

            var leg = new Part(sign * 2, 12, 0, 4, 12, 4,
                right ? new(0, 16) : new(16, 48), right ? new(0, 32) : new(0, 48), straight);
            Piece(leg, right ? Bone.RightUpperLeg : Bone.LeftUpperLeg, 12, 6);
            if (builtInSaki) Piece(leg, right ? Bone.RightLowerLeg : Bone.LeftLowerLeg, 6, 0);
            else
            {
                Piece(leg, right ? Bone.RightLowerLeg : Bone.LeftLowerLeg, 6, 1.7f);
                Piece(leg, right ? Bone.RightFoot : Bone.LeftFoot, 1.7f, 0);
            }
        }
    }

    void Piece(Part part, Bone bone, float high, float low)
    {
        Box(part, bone, high, low, part.skin, 0);
        if (!builtInSaki) Box(part, bone, high, low, part.outer, bone == Bone.Head ? .5f : .25f);
    }

    void Box(Part p, Bone bone, float high, float low, Vector2Int origin, float inflate)
    {
        float w = p.width, d = p.depth;
        float right = p.x + w / 2 + inflate, left = p.x - w / 2 - inflate;
        float front = p.z + d / 2 + inflate, back = p.z - d / 2 - inflate;
        float top = high + (high == p.top ? inflate : 0);
        float bottom = low - (Mathf.Approximately(low, p.top - p.height) ? inflate : 0);
        Vector3 trf = new(right, top, front), tlf = new(left, top, front);
        Vector3 trb = new(right, top, back), tlb = new(left, top, back);
        Vector3 brf = new(right, bottom, front), blf = new(left, bottom, front);
        Vector3 brb = new(right, bottom, back), blb = new(left, bottom, back);
        float row = d + p.top - high, h = high - low;
        var triangles = inflate > 0 ? layerTriangles : baseTriangles;

        Side(trb, trf, brf, brb, 0, d);                     // character right
        Side(trf, tlf, blf, brf, d, w);                     // front, +Z
        Side(tlf, tlb, blb, blf, d + w, d);                 // character left
        Side(tlb, trb, brb, blb, 2 * d + w, w);             // back
        // At an articulated cut the texture continues along the limb. Repeat the adjacent
        // front row straight across the cap so stripes retain their original pixel width.
        if (builtInSaki && high < p.top)
            Face(trb, tlb, tlf, trf, d, Mathf.Floor(row) + .5f, w, 0);
        else
            Face(trb, tlb, tlf, trf, d, 0, w, d);
        if (builtInSaki && low > p.top - p.height)
            Face(brf, blf, blb, brb, d, Mathf.Ceil(d + p.top - low) - .5f, w, 0);
        else
            Face(brf, blf, blb, brb, d + w, d, w, -d);     // sole, atlas V points forward

        void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 e, float u, float width)
        {
            if (!builtInSaki && (bone == Bone.RightLowerArm || bone == Bone.LeftLowerArm))
            {
                // Add a ring at the cuff without inserting internal caps. On an external
                // skin in third person both halves remain the original flat rectangle.
                float t = (high - Builder.WristRow - 1.1f) / h;
                Vector3 atCuff = Vector3.Lerp(a, e, t), btCuff = Vector3.Lerp(b, c, t);
                Face(a, b, btCuff, atCuff, u, row, width, h * t);
                Face(atCuff, btCuff, c, e, u, row + h * t, width, h * (1 - t));
            }
            else Face(a, b, c, e, u, row, width, h);
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 e, float u, float v, float width, float height)
        {
            var region = new Rect(origin.x + u, origin.y + v, width, height);
            Quad(a, b, c, e, region, p.pose, bone, triangles);
        }
    }

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect patch, Matrix4x4 pose, Bone bone,
        List<int> triangles)
    {
        int start = vertices.Count;
        var weight = new BoneWeight { boneIndex0 = indices[bone], weight0 = 1 };
        Push(a, patch.x, patch.y);
        Push(b, patch.x + patch.width, patch.y);
        Push(c, patch.x + patch.width, patch.y + patch.height);
        Push(d, patch.x, patch.y + patch.height);
        triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
        void Push(Vector3 point, float u, float v)
        {
            point = pose.MultiplyPoint3x4(point);
            if (builtInSaki) point = BlockCharacterShape.Saki(bone, point, armWidth);
            vertices.Add(point * Builder.Unit);
            uv.Add(new Vector2(u / 64, 1 - v / 64));
            weights.Add(weight);
        }
    }
}
