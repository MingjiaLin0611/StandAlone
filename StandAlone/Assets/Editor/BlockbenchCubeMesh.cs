using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nightfall.Editor.Blockbench
{
    // Vertices within each face run clockwise from its top left as viewed in the texture.
    internal sealed class BlockbenchCubeMesh
    {
        static readonly string[] Faces = { "north", "south", "west", "east", "up", "down" };
        // Corner bits select the maximum X, Y and Z coordinates respectively.
        static readonly int[,] Corners = {
            {3, 2, 0, 1}, {6, 7, 5, 4}, {2, 6, 4, 0},
            {7, 3, 1, 5}, {2, 3, 7, 6}, {4, 5, 1, 0}
        };
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        readonly SortedDictionary<int, List<int>> triangles = new SortedDictionary<int, List<int>>();
        internal IEnumerable<int> MaterialSlots => triangles.Keys;

        internal static Vector3 Vector(JToken data, Vector3 fallback)
        {
            if (data == null) return fallback;
            if (!(data is JArray values) || values.Count != 3)
                throw new InvalidDataException("Blockbench 三维坐标格式错误：" + data.Path);
            return new Vector3((float)values[0], (float)values[1], (float)values[2]);
        }

        // 16 Blockbench pixels per metre. A model looking north (-Z) faces forward in Unity.
        internal static Vector3 Position(Vector3 p) => new Vector3(p.x, p.y, -p.z) / 16f;
        internal static Quaternion Rotation(Vector3 euler) =>
            Quaternion.AngleAxis(euler.z, Vector3.forward) * Quaternion.AngleAxis(-euler.y, Vector3.up)
            * Quaternion.AngleAxis(-euler.x, Vector3.right);

        internal void AddCube(JObject cube, Transform bone, int boneIndex, Vector3 origin, bool boxUv, BlockbenchTextures textures)
        {
            if (cube["from"] == null || cube["to"] == null)
                throw new InvalidDataException("方块缺少 from 或 to：" + cube["name"]);
            Vector3 from = Vector(cube["from"], default), to = Vector(cube["to"], default);
            Vector3 size = to - from;
            Vector3 center = (to + from) * .5f;
            Vector3 half = Vector3.Scale(size * .5f + Vector3.one * ((float?)cube["inflate"] ?? 0), Vector(cube["stretch"], Vector3.one));
            if (half.x < 0 || half.y < 0 || half.z < 0)
                throw new InvalidDataException("方块尺寸为负：" + cube["name"]);
            from = center - half;
            to = center + half;
            if ((bool?)cube["rescale"] == true)
                throw new InvalidDataException("请在 Blockbench 中应用方块的 Rescale，再导入：" + cube["name"]);

            JObject faces = cube["faces"] as JObject;
            for (int side = 0; side < Faces.Length; ++side)
            {
                var face = faces?[Faces[side]] as JObject;
                if (face == null || face["texture"]?.Type == JTokenType.Null || (bool?)face["enabled"] == false) continue;
                int slot = textures.FaceSlot(face["texture"]);
                Vector4 rect;
                if (boxUv)
                {
                    JToken offset = cube["uv_offset"];
                    var start = offset == null ? Vector2.zero : new Vector2((float)offset[0], (float)offset[1]);
                    rect = BoxRectangle(side, Vector3Int.FloorToInt(size + Vector3.one * .000001f), start, (bool?)cube["mirror_uv"] == true);
                }
                else
                {
                    if (!(face["uv"] is JArray uv) || uv.Count != 4)
                        throw new InvalidDataException("方块面缺少四个 UV 坐标：" + face.Path);
                    rect = new Vector4((float)uv[0], (float)uv[1], (float)uv[2], (float)uv[3]);
                }
                int degrees = (int?)face["rotation"] ?? 0;
                if (degrees % 90 != 0) throw new InvalidDataException("方块面的 UV 旋转需要为 90 度的倍数：" + face.Path);
                Vector2 resolution = textures.Resolution(slot);
                int first = vertices.Count;
                for (int corner = 0; corner < 4; ++corner)
                {
                    int bits = Corners[side, corner];
                    var p = new Vector3((bits & 1) == 0 ? from.x : to.x, (bits & 2) == 0 ? from.y : to.y, (bits & 4) == 0 ? from.z : to.z);
                    vertices.Add(bone.TransformPoint(Position(p - origin)));
                    weights.Add(new BoneWeight { boneIndex0 = boneIndex, weight0 = 1 });
                    int uvCorner = (corner - degrees / 90) & 3;
                    float u = uvCorner == 0 || uvCorner == 3 ? rect.x : rect.z;
                    float v = uvCorner < 2 ? rect.y : rect.w;
                    uvs.Add(new Vector2(u / resolution.x, 1f - v / resolution.y));
                }
                if (!triangles.TryGetValue(slot, out var indices)) triangles.Add(slot, indices = new List<int>());
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
                indices.Add(first); indices.Add(first + 2); indices.Add(first + 3);
            }
        }

        static Vector4 BoxRectangle(int side, Vector3Int size, Vector2 offset, bool mirror)
        {
            int w = size.x, h = size.y, d = size.z;
            if (mirror && (side == 2 || side == 3)) side = 5 - side;
            Vector4 rect;
            switch (side)
            {
                case 0: rect = new Vector4(d, d, d+w, d+h); break;
                case 1: rect = new Vector4(2*d+w, d, 2*d+2*w, d+h); break;
                case 2: rect = new Vector4(d+w, d, 2*d+w, d+h); break;
                case 3: rect = new Vector4(0, d, d, d+h); break;
                case 4: rect = new Vector4(d+w, d, d, 0); break;
                default: rect = new Vector4(d+2*w, 0, d+w, d); break;
            }
            if (mirror) (rect.x, rect.z) = (rect.z, rect.x);
            return rect + new Vector4(offset.x, offset.y, offset.x, offset.y);
        }

        internal Mesh Build(string name, List<Transform> bones)
        {
            if (vertices.Count == 0) throw new InvalidDataException("模型中没有可显示的方块面。");
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.bindposes = bones.Select(bone => bone.worldToLocalMatrix).ToArray();
            mesh.boneWeights = weights.ToArray();
            mesh.subMeshCount = triangles.Count;
            int submesh = 0;
            foreach (var indices in triangles.Values) mesh.SetTriangles(indices, submesh++, false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
