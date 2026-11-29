using UnityEngine;
using UnityEngine.Rendering;

namespace Nightfall
{
    public sealed class GroundEquipmentDrop : MonoBehaviour
    {
        static readonly Vector3 Size = new Vector3(.42f, .28f, .36f);
        // Prefer the space in front of the player, then either side.
        static readonly int[] Directions = { 0, 35, -35, 70, -70, 105, -105, 145, -145, 180 };
        LootContainer box;
        LootInteraction interaction;

        public GridItem Item => box.Grid.Items.Count > 0 ? box.Grid.Items[0] : null;

        public static bool TryDrop(LootInteraction interaction, WearableSlot slot)
        {
            var player = interaction.view.player;
            if (!player || InventorySession.Equipment.Get(slot) == null) return false;
            Physics.SyncTransforms();
            if (!FindSpace(player, out Vector3 center)) return false;
            var parcel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            parcel.SetActive(false);
            parcel.name = "地面装备方盒";
            parcel.transform.position = center;
            parcel.transform.localScale = Size;
            var renderer = parcel.GetComponent<MeshRenderer>();
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline && pipeline.defaultMaterial) renderer.sharedMaterial = pipeline.defaultMaterial;
            var tint = new MaterialPropertyBlock();
            var cardboard = new Color32(164, 135, 96, 255);
            tint.SetColor("_BaseColor", cardboard);
            tint.SetColor("_Color", cardboard);
            renderer.SetPropertyBlock(tint);
            var drop = parcel.AddComponent<GroundEquipmentDrop>();
            drop.interaction = interaction;
            drop.box = parcel.AddComponent<LootContainer>();
            if (!LootContents.TryCreateGroundDrop(InventorySession.Equipment, slot, out var contents))
            {
                Destroy(parcel);
                return false;
            }
            drop.box.SetContents("地面装备", contents);
            parcel.SetActive(true);
            Physics.SyncTransforms();
            return true;
        }

        static bool FindSpace(FirstPersonMotor player, out Vector3 center)
        {
            var foot = player.transform.position;
            var origin = foot + Vector3.up * .65f;
            foreach (int angle in Directions)
            {
                var direction = Quaternion.AngleAxis(angle, Vector3.up) * player.transform.forward;
                var candidate = origin + direction * 1.15f;
                if (Physics.Raycast(origin, direction, 1.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                if (!Physics.Raycast(candidate, Vector3.down, out var floor, 2.2f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (floor.normal.y < .85f || floor.collider.GetComponentInParent<LootContainer>()) continue;
                center = floor.point + Vector3.up * (Size.y * .5f + .005f);
                if (!Physics.CheckBox(center, Size * .48f, Quaternion.identity,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            }
            center = default;
            return false;
        }

        void LateUpdate()
        {
            if (Item != null) return;
            if (interaction && interaction.IsOpen && interaction.Window.Container == box) interaction.Close();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
