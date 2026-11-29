using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    public sealed partial class InventoryWindow
    {
        readonly List<InventoryGridView> targetGrids = new List<InventoryGridView>();
        readonly GridItem[] displayedWearables = new GridItem[slots.Length];

        void RebuildTarget()
        {
            ClearChildren(targetContent);
            targetGrids.Clear();
            if (!container) return;
            var body = container.Contents.Humanoid;
            if (body == null)
            {
                targetGrids.Add(new InventoryGridView(targetContent, container.Grid, 0, 0));
                return;
            }

            var pockets = Panel(targetContent, "目标口袋", 0, 0, 452, 46, insetColor).rectTransform;
            Label(pockets, "口袋", 10, 4, 85, 37, 20);
            AddTargetGrid(pockets, "口袋", body.Pockets, 108, 5, 36);
            float top = 52;
            top = AddTargetWearable(body, WearableSlot.ChestRig, "胸挂", top);
            top = AddTargetWearable(body, WearableSlot.Backpack, "背包", top);

            var armorRow = Panel(targetContent, "目标护具", 0, top, 452, 71, insetColor).rectTransform;
            Label(armorRow, "护甲", 10, 3, 80, 33, 19);
            AddTargetGrid(armorRow, "护甲", body.Wearable(WearableSlot.Armor), 109, 6, 20);
            Label(armorRow, "头盔", 246, 3, 90, 33, 19);
            AddTargetGrid(armorRow, "头盔", body.Wearable(WearableSlot.Helmet), 349, 6, 20);
            top += 77;

            string[] captions = { "主武器", "副武器", "手枪", "近战武器" };
            for (int i = 0; i < weaponSlots.Length; i++)
            {
                var row = Panel(targetContent, "目标" + captions[i], (i % 2) * 229, top + i / 2 * 60, 223, 55, insetColor).rectTransform;
                Label(row, captions[i], 9, 4, 78, 44, 18);
                AddTargetGrid(row, captions[i], body.Weapon(weaponSlots[i]), 91, 5, 23);
            }
            for (int i = 0; i < slots.Length; i++)
                displayedWearables[i] = RevealedWearable(body, slots[i]);
        }

        static GridItem RevealedWearable(HumanoidLoot body, WearableSlot slot)
        {
            var item = body.Worn(slot);
            return item?.Revealed == true ? item : null;
        }

        void RefreshTarget()
        {
            var body = container ? container.Contents.Humanoid : null;
            if (body != null)
                for (int i = 0; i < slots.Length; i++)
                    if (displayedWearables[i] != RevealedWearable(body, slots[i]))
                    {
                        RebuildTarget();
                        break;
                    }
            foreach (var grid in targetGrids) grid.Render(Selected);
        }

        float AddTargetWearable(HumanoidLoot body, WearableSlot slot, string caption, float top)
        {
            var gear = body.Wearable(slot);
            var item = RevealedWearable(body, slot);
            const float gearCell = 20, storageCell = 24;
            float height = Mathf.Max(gear.Height * gearCell, (item?.Contents?.Height ?? 0) * storageCell) + 10;
            var row = Panel(targetContent, "目标" + caption, 0, top, 452, height, insetColor).rectTransform;
            Label(row, caption, 10, 3, 90, 32, 19);
            Label(row, item?.Data.Name ?? "", 10, 34, 94, 27, 15, Ui.Muted);
            AddTargetGrid(row, caption + "装备", gear, 109, 5, gearCell);
            if (item?.Contents != null)
                AddTargetGrid(row, caption + "收纳", item.Contents, 200, 5, storageCell);
            else Label(row, "无可用收纳", 200, 4, 220, 39, 17, Ui.Muted);
            return top + height + 6;
        }

        void AddTargetGrid(Transform parent, string name, GridInventory grid, float x, float y, float cellSize)
        {
            var view = new InventoryGridView(parent, grid, x, y, cellSize: cellSize);
            view.Root.name = "目标" + name + "格子";
            targetGrids.Add(view);
        }
    }
}
