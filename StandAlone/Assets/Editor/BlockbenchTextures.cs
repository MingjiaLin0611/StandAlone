using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nightfall.Editor.Blockbench
{
    internal sealed class BlockbenchTextures
    {
        readonly AssetImportContext context;
        readonly JArray textures;
        readonly Vector2 defaultResolution;
        readonly bool perTextureSize, singleTexture;
        readonly Version version;

        internal BlockbenchTextures(AssetImportContext context, JObject document, string format, Version version)
        {
            this.context = context;
            this.version = version;
            textures = document["textures"] as JArray ?? new JArray();
            var resolution = document["resolution"];
            defaultResolution = new Vector2((float?)resolution?["width"] ?? 16, (float?)resolution?["height"] ?? 16);
            perTextureSize = format == "free" || (format == "bedrock" && (bool?)document["multi_file_ruleset"] == true);
            singleTexture = format == "skin" || format == "bedrock";
        }

        internal int FaceSlot(JToken reference)
        {
            if (reference == null || reference.Type == JTokenType.Boolean && !(bool)reference)
                return singleTexture && textures.Count > 0 ? 0 : -1;
            if (reference.Type == JTokenType.Integer && (uint)(int)reference < textures.Count) return (int)reference;
            if (reference.Type == JTokenType.String)
                for (int i = 0; i < textures.Count; ++i)
                    if ((string)textures[i]["uuid"] == (string)reference) return i;
            throw new InvalidDataException("方块面引用了不存在的纹理：" + reference);
        }

        internal Vector2 Resolution(int slot)
        {
            Vector2 size = defaultResolution;
            if (perTextureSize && slot >= 0)
                size = new Vector2((float?)textures[slot]["uv_width"] ?? size.x, (float?)textures[slot]["uv_height"] ?? size.y);
            if (!(size.x > 0 && size.y > 0)) throw new InvalidDataException("纹理 UV 分辨率必须大于零。");
            return size;
        }

        internal Material CreateMaterial(int slot)
        {
            Texture2D image = slot < 0 ? null : LoadPng(textures[slot], slot);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = image ? image.name : "Untextured" };
            context.AddObjectToAsset("Material-" + slot, material);
            material.SetFloat("_Smoothness", 0);
            if (image)
            {
                material.SetTexture("_BaseMap", image);
                material.SetFloat("_AlphaClip", 1);
                material.SetFloat("_Cutoff", .5f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            return material;
        }

        Texture2D LoadPng(JToken texture, int slot)
        {
            const string prefix = "data:image/png;base64,";
            string source = (string)texture["source"];
            byte[] bytes;
            if (source != null && source.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                bytes = Convert.FromBase64String(source.Substring(prefix.Length));
            else
            {
                string path = FindProjectTexture(texture);
                if (path == null)
                    throw new InvalidDataException("找不到纹理 " + texture["name"] + "。请在 Blockbench 保存时嵌入 PNG，或将 PNG 与模型按相对路径放入 Assets。");
                bytes = File.ReadAllBytes(path);
            }
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = (string)texture["name"] ?? "Texture " + slot,
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat
            };
            context.AddObjectToAsset("Texture-" + slot, image);
            if (!image.LoadImage(bytes, false)) throw new InvalidDataException("无法读取模型纹理：" + image.name);
            return image;
        }

        string FindProjectTexture(JToken texture)
        {
            string folder = Path.GetDirectoryName(context.assetPath);
            string relative = (string)texture["relative_path"];
            var candidates = new List<string>();
            if (!string.IsNullOrEmpty(relative) && !Path.IsPathRooted(relative))
            {
                if (version < new Version(4, 10)) candidates.Add(Path.Combine(context.assetPath, relative));
                candidates.Add(Path.Combine(folder, relative));
            }
            string name = (string)texture["name"];
            if (!string.IsNullOrWhiteSpace(name)) candidates.Add(Path.Combine(folder, Path.GetFileName(name)));
            foreach (string candidate in candidates)
            {
                string absolute = Path.GetFullPath(candidate).Replace('\\', '/');
                string path = FileUtil.GetProjectRelativePath(absolute);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal) ||
                    !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                context.DependsOnSourceAsset(path);
                if (File.Exists(path)) return path;
            }
            return null;
        }
    }
}
