using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Nightfall.Editor.Blockbench
{
    [ScriptedImporter(1, "bbmodel")]
    public sealed class BlockbenchModelImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            var document = JObject.Parse(File.ReadAllText(context.assetPath));
            var meta = document["meta"];
            if (!Version.TryParse((string)meta?["format_version"], out var version) || version < new Version(4, 5) || version.Major > 5)
                throw new InvalidDataException("支持 Blockbench 4.5 至 5.x 保存的 .bbmodel 文件。");
            string format = (string)meta["model_format"];
            if (format != "free" && format != "skin" && format != "bedrock" && format != "java_block")
                throw new InvalidDataException("尚未支持此 Blockbench 项目类型：" + format);
            if (document["animations"] is JArray animations && animations.Count != 0)
                context.LogImportWarning("已导入 Blockbench 模型的绑定姿势。项目内的 Blockbench 动画片段不会导入。");

            var root = new GameObject(Path.GetFileNameWithoutExtension(context.assetPath));
            root.AddComponent<BlockCharacterRig>();
            context.AddObjectToAsset("Model", root);
            var textures = new BlockbenchTextures(context, document, format, version);
            var hierarchy = new Hierarchy(document, root.transform, textures, (bool?)meta["box_uv"] ?? format == "skin");
            hierarchy.Read(document["outliner"] as JArray);
            var mesh = hierarchy.geometry.Build(root.name + " Mesh", hierarchy.bones);
            context.AddObjectToAsset("Mesh", mesh);
            var skin = root.AddComponent<SkinnedMeshRenderer>();
            skin.rootBone = root.transform;
            skin.bones = hierarchy.bones.ToArray();
            skin.sharedMesh = mesh;
            skin.sharedMaterials = hierarchy.geometry.MaterialSlots.Select(textures.CreateMaterial).ToArray();
            skin.localBounds = mesh.bounds;
            context.SetMainObject(root);
        }

        // The prepared prefab has its own bone hierarchy. Keep the matching vertex weights,
        // material slots and atlases together when the source project is subsequently edited.
        internal static void SavePreparedAppearance(GameObject model, string folder)
        {
            var skin = model.GetComponent<SkinnedMeshRenderer>();
            var body = Instantiate(skin.sharedMesh);
            body.name = skin.sharedMesh.name;
            string path = folder + "/Appearance.asset";
            AssetDatabase.CreateAsset(body, path);
            var materials = skin.sharedMaterials;
            for (int i = 0; i < materials.Length; ++i)
            {
                var material = new Material(materials[i]) { name = materials[i].name };
                var original = material.GetTexture("_BaseMap");
                if (original)
                {
                    var atlas = Instantiate(original);
                    atlas.name = original.name;
                    AssetDatabase.AddObjectToAsset(atlas, path);
                    material.SetTexture("_BaseMap", atlas);
                }
                AssetDatabase.AddObjectToAsset(material, path);
                materials[i] = material;
            }
            skin.sharedMesh = body;
            skin.sharedMaterials = materials;
        }

        sealed class Hierarchy
        {
            readonly Dictionary<string, JObject> elements, groups;
            readonly HashSet<string> visited = new HashSet<string>();
            readonly Transform root;
            readonly BlockbenchTextures textures;
            readonly bool boxUv;
            internal readonly BlockbenchCubeMesh geometry = new BlockbenchCubeMesh();
            internal readonly List<Transform> bones = new List<Transform>();

            internal Hierarchy(JObject document, Transform root, BlockbenchTextures textures, bool boxUv)
            {
                elements = Index(document["elements"] as JArray);
                groups = Index(document["groups"] as JArray);
                this.root = root;
                this.textures = textures;
                this.boxUv = boxUv;
            }

            static Dictionary<string, JObject> Index(JArray items)
            {
                var index = new Dictionary<string, JObject>();
                if (items == null) return index;
                foreach (JToken item in items)
                {
                    if (!(item is JObject node) || string.IsNullOrEmpty((string)node["uuid"]))
                        throw new InvalidDataException("Blockbench 节点缺少 uuid。");
                    index.Add((string)node["uuid"], node);
                }
                return index;
            }

            internal void Read(JArray tree)
            {
                if (tree == null)
                {
                    if (groups.Count > 0) throw new InvalidDataException("模型缺少 outliner 分组层级。");
                    foreach (var id in elements.Keys) ReadNode(new JValue(id), root, Vector3.zero, true);
                    return;
                }
                foreach (var node in tree) ReadNode(node, root, Vector3.zero, true);
                if (elements.Keys.Concat(groups.Keys).Any(id => !visited.Contains(id)))
                    throw new InvalidDataException("outliner 缺少模型节点，请在 Blockbench 中重新保存文件。");
            }

            void ReadNode(JToken entry, Transform parent, Vector3 parentOrigin, bool exported)
            {
                bool isGroup = entry is JObject;
                string id = isGroup ? (string)entry["uuid"] : (string)entry;
                if (string.IsNullOrEmpty(id) || !visited.Add(id))
                    throw new InvalidDataException("outliner 包含空或重复节点：" + id);
                JObject node;
                if (isGroup)
                {
                    // Version 4 stores the group within the outliner. Version 5 references a separate group definition.
                    if (!groups.TryGetValue(id, out node))
                        node = entry["name"] != null ? (JObject)entry : throw new InvalidDataException("找不到分组：" + id);
                }
                else if (!elements.TryGetValue(id, out node))
                    throw new InvalidDataException("找不到方块：" + id);

                exported &= (bool?)node["export"] != false;
                Vector3 origin = BlockbenchCubeMesh.Vector(node["origin"], Vector3.zero);
                Transform next = parent;
                if (exported)
                {
                    string name = (string)node["name"] ?? (isGroup ? "Group" : "Cube");
                    if (!isGroup && ((string)node["type"] ?? "cube") != "cube")
                        throw new InvalidDataException("当前支持方块模型。请转换或移除非方块元素：" + name + " (" + node["type"] + ")");
                    // Keep group names available for human bone mapping, including when the enclosing cube shares the name.
                    next = new GameObject(isGroup ? name : "Cube " + name).transform;
                    next.SetParent(parent, false);
                    next.localPosition = BlockbenchCubeMesh.Position(origin - parentOrigin);
                    next.localRotation = BlockbenchCubeMesh.Rotation(BlockbenchCubeMesh.Vector(node["rotation"], Vector3.zero));
                    bones.Add(next);
                    if (!isGroup)
                        geometry.AddCube(node, next, bones.Count - 1, origin, (bool?)node["box_uv"] ?? boxUv, textures);
                }
                if (isGroup && entry["children"] is JArray children)
                    foreach (var child in children) ReadNode(child, next, origin, exported);
            }
        }
    }
}
