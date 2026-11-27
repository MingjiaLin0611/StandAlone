using UnityEngine;

namespace Nightfall
{
    // Captures the imported visibility and full-body meshes once per character instance.
    public sealed class CharacterMeshView
    {
        readonly Entry[] entries;

        readonly struct Entry
        {
            public readonly Renderer renderer;
            public readonly bool originallyVisible;
            public readonly SkinnedMeshRenderer skin;
            public readonly CharacterArmSkin marker;
            public readonly Mesh body;

            public Entry(Renderer renderer)
            {
                this.renderer = renderer;
                originallyVisible = renderer.enabled;
                skin = renderer as SkinnedMeshRenderer;
                marker = renderer.GetComponent<CharacterArmSkin>();
                body = skin ? skin.sharedMesh : null;
            }
        }

        public CharacterMeshView(GameObject model)
        {
            entries = System.Array.ConvertAll(model.GetComponentsInChildren<Renderer>(true), r => new Entry(r));
        }

        public void SetFirstPerson(bool firstPerson, Camera runtimeEye = null)
        {
            foreach (var entry in entries)
            {
                bool hasArms = entry.skin && entry.marker && entry.marker.arms;
                if (hasArms)
                {
                    entry.skin.sharedMesh = firstPerson ? entry.marker.arms : entry.body;
                    // The editor preview uses its own bounds and camera.
                    if (runtimeEye) entry.marker.SetView(firstPerson ? runtimeEye : null);
                }
                entry.renderer.enabled = entry.originallyVisible && (!firstPerson || hasArms);
            }
        }
    }
}
