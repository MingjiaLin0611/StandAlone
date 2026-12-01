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
            var parcel = new GameObject("地面装备方盒");
            parcel.SetActive(false);
            parcel.transform.position = center;
            parcel.AddComponent<BoxCollider>().size = Size;
            var drop = parcel.AddComponent<GroundEquipmentDrop>();
            drop.interaction = interaction;
            drop.box = parcel.AddComponent<LootContainer>();
            if (!LootContents.TryCreateGroundDrop(InventorySession.Equipment, slot, out var contents))
            {
                Destroy(parcel);
                return false;
            }
            BuildCarton(parcel.transform);
            drop.box.SetContents("地面装备", contents);
            parcel.SetActive(true);
            Physics.SyncTransforms();
            return true;
        }

        static void BuildCarton(Transform root)
        {
            const float thickness = .008f;
            Vector3 half = Size * .5f;
            var pipeline = GraphicsSettings.currentRenderPipeline;
            var material = pipeline ? pipeline.defaultMaterial : null;
            var tint = new MaterialPropertyBlock();
            var cardboard = new Color32(164, 135, 96, 255);
            tint.SetColor("_BaseColor", cardboard);
            tint.SetColor("_Color", cardboard);
            Panel(root, "Bottom", Vector3.down * (half.y - thickness / 2),
                new Vector3(Size.x, thickness, Size.z));
            for (int side = -1; side <= 1; side += 2)
            {
                Panel(root, "End", Vector3.forward * (side * (half.z - thickness / 2)),
                    new Vector3(Size.x - 2 * thickness, Size.y - thickness, thickness));
                Panel(root, "Side", Vector3.right * (side * (half.x - thickness / 2)),
                    new Vector3(thickness, Size.y - thickness, Size.z));
                var hinge = new GameObject(side < 0 ? "Left flap" : "Right flap").transform;
                hinge.SetParent(root, false);
                hinge.localPosition = new Vector3(side * half.x, half.y - thickness / 2, 0);
                Panel(hinge, "Flap", Vector3.left * (side * half.x / 2),
                    new Vector3(half.x - .002f, thickness, Size.z));
                hinge.gameObject.AddComponent<ContainerLidView>().Configure(Vector3.back * (side * 112f));
            }

            void Panel(Transform parent, string name, Vector3 position, Vector3 size)
            {
                var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = name;
                panel.transform.SetParent(parent, false);
                panel.transform.localPosition = position;
                panel.transform.localScale = size;
                var collider = panel.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                var renderer = panel.GetComponent<MeshRenderer>();
                if (material) renderer.sharedMaterial = material;
                renderer.SetPropertyBlock(tint);
            }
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
