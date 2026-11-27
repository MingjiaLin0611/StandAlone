using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
using Nightfall.Editor.Mmd.PMX;
using Nightfall.Editor.Mmd.PMD;

namespace Nightfall.Editor.Mmd
{
    [ScriptedImporter(1, new[] { "pmx", "pmd" })]
    public sealed class MmdModelImporter : ScriptedImporter
    {
        [Tooltip("Unity metres per MMD unit.")]
        [Min(0.0001f)] public float metresPerUnit = 0.08f;

        struct Surface
        {
            public string name, texture;
            public Color diffuse;
            public int indexCount;
            public bool doubleSided;
        }

        sealed class Model
        {
            public Vector3[] vertices, normals, bonePositions;
            public Vector2[] uvs;
            public BoneWeight[] weights;
            public int[] indices, parents;
            public string[] names;
            public Surface[] surfaces;
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var model = Path.GetExtension(ctx.assetPath).Equals(".pmx", StringComparison.OrdinalIgnoreCase)
                ? FromPmx(PMXLoaderScript.Import(ctx.assetPath))
                : FromPmd(PMDLoaderScript.Import(ctx.assetPath));
            if (model.names.Length == 0 || model.vertices.Length == 0)
                throw new InvalidDataException("MMD character requires a skeleton and vertices.");
            if (model.surfaces.Any(s => s.indexCount < 0 || s.indexCount % 3 != 0) ||
                model.surfaces.Sum(s => (long)s.indexCount) != model.indices.Length ||
                model.indices.Any(i => i < 0 || i >= model.vertices.Length))
                throw new InvalidDataException("MMD triangle or material index range is invalid.");

            var root = new GameObject(Path.GetFileNameWithoutExtension(ctx.assetPath));
            ctx.AddObjectToAsset("Model", root);
            ctx.SetMainObject(root);
            var bones = model.names.Select(n => new GameObject(n).transform).ToArray();
            for (int i = 0; i < bones.Length; ++i)
            {
                bones[i].SetParent(root.transform, false);
                bones[i].position = ToUnity(model.bonePositions[i]) * metresPerUnit;
            }
            for (int i = 0; i < bones.Length; ++i)
            {
                int parent = model.parents[i];
                if (parent == -1) continue;
                if ((uint)parent >= bones.Length || bones[parent].IsChildOf(bones[i]))
                    throw new InvalidDataException($"Invalid parent of MMD bone {model.names[i]}.");
                bones[i].SetParent(bones[parent], true);
            }

            var mesh = new Mesh { name = root.name + " Mesh" };
            ctx.AddObjectToAsset("Mesh", mesh);
            if (model.vertices.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = model.vertices.Select(v => ToUnity(v) * metresPerUnit).ToArray();
            mesh.normals = model.normals.Select(ToUnity).ToArray();
            mesh.uv = model.uvs.Select(v => new Vector2(v.x, 1f - v.y)).ToArray();
            mesh.bindposes = bones.Select(t => t.worldToLocalMatrix).ToArray();
            mesh.boneWeights = model.weights;
            mesh.subMeshCount = model.surfaces.Length;
            var materials = new Material[mesh.subMeshCount];
            int start = 0;
            for (int i = 0; i < materials.Length; ++i)
            {
                Surface surface = model.surfaces[i];
                mesh.SetTriangles(model.indices, start, surface.indexCount, i, false);
                start += surface.indexCount;
                materials[i] = CreateMaterial(ctx, surface);
                ctx.AddObjectToAsset("Material-" + i, materials[i]);
            }
            mesh.RecalculateBounds();
            var renderer = root.AddComponent<SkinnedMeshRenderer>();
            renderer.bones = bones;
            renderer.rootBone = root.transform;
            renderer.sharedMesh = mesh;
            renderer.sharedMaterials = materials;
            renderer.localBounds = mesh.bounds;
        }

        // MMD characters look toward -Z. Rotate the whole bind pose to face Unity +Z.
        static Vector3 ToUnity(Vector3 v) => new Vector3(-v.x, v.y, -v.z);

        static Model FromPmx(PMXFormat source)
        {
            var v = source.vertex_list.vertex;
            var bones = source.bone_list.bone;
            var textures = source.texture_list.texture_file;
            return new Model
            {
                vertices = v.Select(x => x.pos).ToArray(),
                normals = v.Select(x => x.normal_vec).ToArray(),
                uvs = v.Select(x => x.uv).ToArray(),
                weights = v.Select(x => {
                    var w = x.bone_weight;
                    return Weights(bones.Length, w.bone1_ref, w.bone1_weight, w.bone2_ref, w.bone2_weight,
                        w.bone3_ref, w.bone3_weight, w.bone4_ref, w.bone4_weight);
                }).ToArray(),
                indices = Array.ConvertAll(source.face_vertex_list.face_vert_index, i => checked((int)i)),
                names = bones.Select(b => b.bone_name).ToArray(),
                parents = bones.Select(b => unchecked((int)b.parent_bone_index)).ToArray(),
                bonePositions = bones.Select(b => b.bone_position).ToArray(),
                surfaces = source.material_list.material.Select(m => new Surface {
                    name = m.name, diffuse = m.diffuse_color, indexCount = checked((int)m.face_vert_count),
                    doubleSided = (m.flag & PMXFormat.Material.Flag.Reversible) != 0,
                    texture = m.usually_texture_index < textures.Length ? textures[m.usually_texture_index] : null
                }).ToArray()
            };
        }

        static Model FromPmd(PMDFormat source)
        {
            var v = source.vertex_list.vertex;
            var bones = source.bone_list.bone;
            return new Model
            {
                vertices = v.Select(x => x.pos).ToArray(), normals = v.Select(x => x.normal_vec).ToArray(),
                uvs = v.Select(x => x.uv).ToArray(),
                weights = v.Select(x => Weights(bones.Length, x.bone_num[0], x.bone_weight / 100f,
                    x.bone_num[1], 1f - x.bone_weight / 100f)).ToArray(),
                indices = Array.ConvertAll(source.face_vertex_list.face_vert_index, i => (int)i),
                names = bones.Select(b => b.bone_name).ToArray(),
                parents = bones.Select(b => b.parent_bone_index == ushort.MaxValue ? -1 : (int)b.parent_bone_index).ToArray(),
                bonePositions = bones.Select(b => b.bone_head_pos).ToArray(),
                surfaces = source.material_list.material.Select((m, i) => new Surface {
                    name = $"Material {i + 1}", texture = m.texture_file_name, indexCount = checked((int)m.face_vert_count),
                    diffuse = new Color(m.diffuse_color.r, m.diffuse_color.g, m.diffuse_color.b, m.alpha),
                    doubleSided = m.alpha < 1f
                }).ToArray()
            };
        }

        static BoneWeight Weights(int count, uint a, float wa, uint b, float wb, uint c = 0, float wc = 0, uint d = 0, float wd = 0)
        {
            // Sort the four influences by descending weight, as required by Mesh.boneWeights.
            void Swap(ref uint i, ref float wi, ref uint j, ref float wj)
            {
                if (wi >= wj) return;
                (i, j) = (j, i);
                (wi, wj) = (wj, wi);
            }
            Swap(ref a, ref wa, ref b, ref wb);
            Swap(ref c, ref wc, ref d, ref wd);
            Swap(ref a, ref wa, ref c, ref wc);
            Swap(ref b, ref wb, ref d, ref wd);
            Swap(ref b, ref wb, ref c, ref wc);
            int Index(uint i, float w) => w == 0 ? 0 : i < count ? (int)i :
                throw new InvalidDataException("MMD vertex references a missing bone.");
            float sum = wa + wb + wc + wd;
            if (!(sum > 0) || wd < 0 || float.IsInfinity(sum))
                throw new InvalidDataException("Invalid MMD skin weights.");
            return new BoneWeight {
                boneIndex0 = Index(a, wa), weight0 = wa / sum, boneIndex1 = Index(b, wb), weight1 = wb / sum,
                boneIndex2 = Index(c, wc), weight2 = wc / sum, boneIndex3 = Index(d, wd), weight3 = wd / sum
            };
        }

        static Material CreateMaterial(AssetImportContext ctx, Surface surface)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = surface.name };
            mat.SetColor("_BaseColor", surface.diffuse);
            mat.SetFloat("_Smoothness", 0.18f);
            mat.SetFloat("_Cull", (float)(surface.doubleSided ? CullMode.Off : CullMode.Back));
            if (!string.IsNullOrWhiteSpace(surface.texture))
            {
                var absolute = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ctx.assetPath), surface.texture.Replace('\\', '/')));
                var path = FileUtil.GetProjectRelativePath(absolute.Replace('\\', '/'));
                if (!string.IsNullOrEmpty(path))
                {
                    ctx.DependsOnArtifact(path);
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (texture) mat.SetTexture("_BaseMap", texture);
                    else ctx.LogImportWarning($"Missing diffuse texture {surface.texture} ({surface.name}).");
                }
            }
            if (surface.diffuse.a < 1f)
            {
                mat.SetFloat("_Surface", 1);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else if (mat.GetTexture("_BaseMap"))
            {
                mat.SetFloat("_AlphaClip", 1);
                mat.SetFloat("_Cutoff", 0.25f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            return mat;
        }
    }
}
