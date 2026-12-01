using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Nightfall
{
    internal sealed class HideoutStationPanel
    {
        const int PageSize = 5;
        static readonly Color Divider = new Color32(82, 100, 100, 255);
        static readonly Color Brass = new Color32(235, 197, 119, 255);
        static readonly Color Ready = new Color32(157, 220, 187, 255);
        readonly SceneView scene;
        Canvas canvas;
        RectTransform body;
        HideoutFacilityView target;
        WeaponBench bench;
        int selected, page, shownLevel, shownSeconds;
        int lastActionFrame = -1;
        string feedback;

        public HideoutStationPanel(SceneView scene) => this.scene = scene;
        public bool IsOpen => canvas && canvas.gameObject.activeSelf;

        public void Open(HideoutFacilityView facility)
        {
            if (IsOpen || !facility || facility.Station == null || scene.IsPaused || scene.InventoryOpen) return;
            target = facility;
            if (!canvas) canvas = Ui.Canvas("Facility work order", 15);
            canvas.gameObject.SetActive(true);
            selected = page = 0;
            feedback = "";
            bench = new WeaponBench(InventorySession.Backpack, InventorySession.Equipment, InventorySession.Weapons);
            scene.SetInventoryOpen(true);
            Redraw();
        }

        public void Close()
        {
            if (!IsOpen) return;
            canvas.gameObject.SetActive(false);
            scene.SetInventoryOpen(false);
            target = null;
        }

        public void Dispose() { if (canvas) UnityEngine.Object.Destroy(canvas.gameObject); }

        public void RefreshConstruction()
        {
            if (shownLevel != target.Level || shownSeconds != Mathf.CeilToInt(target.InstallationRemaining))
                Redraw();
        }

        void Redraw()
        {
            if (body)
            {
                body.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(body.gameObject);
            }
            var veil = Ui.Panel(canvas.transform, Vector2.zero, Vector2.one, new Color(0, 0, 0, .68f));
            body = veil.rectTransform;
            var surface = Ui.Panel(body, new Vector2(.12f,.116f), new Vector2(.88f,.88f), Ui.Ink).rectTransform;
            shownLevel = target.Level;
            shownSeconds = Mathf.CeilToInt(target.InstallationRemaining);
            Label(surface, target.DisplayName, .045f,.84f,.58f,.975f, 42);
            Label(surface, target.Level == 0 ? "待建造" : target.Level + " 级",
                .53f,.86f,.76f,.95f, 23, Brass, TextAnchor.MiddleRight);
            Button(surface, "关闭", .825f,.86f,.965f,.94f, Close);
            Line(surface, .83f);
            if (target.Level == 0) DrawInstallation(surface);
            else
            {
                switch (target.Station.Use)
                {
                    case StationUse.Assembly:
                    case StationUse.Salvage: DrawRecipes(surface); break;
                    case StationUse.Modification: DrawWeapons(surface); break;
                    default: DrawStorage(surface); break;
                }
            }
            if (!string.IsNullOrEmpty(feedback))
                Label(surface, feedback, .045f,.015f,.97f,.095f, 21, Ready);
        }

        static Text Label(Transform root, string text, float x, float y, float right, float top,
            int font, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
            => Ui.Label(root, text, new Vector2(x,y), new Vector2(right,top), font, color, align);

        static void Line(Transform root, float y)
            => Ui.Panel(root,new Vector2(.04f,y),new Vector2(.96f,y+.003f),Divider);

        static void ItemIcon(Transform root, ItemData item, float x, float y, float right, float top)
        {
            var icon = Ui.Rect(item.Name, root, new Vector2(x,y), new Vector2(right,top))
                .gameObject.AddComponent<Image>();
            icon.sprite = Resources.Load<Sprite>(item.IconPath);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        static Button Button(Transform root, string text, float x, float y, float right, float top,
            Action action, bool primary = false)
        {
            var button = Ui.Button(root, text, new Vector2(x,y), new Vector2(right,top), () => action(), primary);
            button.GetComponentInChildren<Text>().fontSize = 21;
            return button;
        }

        void DrawInstallation(Transform surface)
        {
            var cost = target.Station.InstallationCost;
            Label(surface, "建造物资", .05f,.66f,.55f,.79f, 30);
            DrawBill(surface, cost, .05f,.63f,.72f);
            string text = shownSeconds > 0 ? $"建造中 · 剩余 {shownSeconds} 秒" : "建造设施 · 3 秒";
            bool canBuild = cost.Count > 0 && cost.All(i => FacilityRecipes.CountCarried(i.Item) >= i.Count);
            var button = Button(surface, text, .05f,.18f,.48f,.30f, () => Act(() =>
                target.TryBeginInstallation() ? "已扣除建造物资。" : "建造条件已变化。"), true);
            button.interactable = shownSeconds <= 0 && canBuild;
        }

        static void DrawBill(Transform surface, IReadOnlyList<RecipeIngredient> cost, float x, float top, float right)
        {
            for (int i = 0; i < cost.Count; i++)
            {
                var ingredient = cost[i];
                int owned = FacilityRecipes.CountCarried(ingredient.Item);
                float y = top - i * .079f;
                Label(surface, ingredient.Item.Name, x,y-.074f,right-.15f,y, 22);
                Label(surface, $"{owned} / {ingredient.Count}", right-.16f,y-.074f,right,y, 22,
                    owned < ingredient.Count ? Brass : Ready, TextAnchor.MiddleRight);
            }
        }

        void DrawStorage(Transform surface)
        {
            Label(surface, "设施已就绪", .055f,.54f,.85f,.73f, 31);
            Button(surface, "打开储物空间", .055f,.28f,.53f,.42f, () =>
            {
                var facility = target;
                Close();
                scene.inventory.TryOpenHideoutStorage(facility);
            }, true);
        }

        void DrawRecipes(Transform surface)
        {
            bool dismantle = target.Station.Use == StationUse.Salvage;
            var choices = FacilityRecipes.All.Where(r => r.IsDismantle == dismantle).ToArray();
            DrawChoices(surface, choices.Length, i => dismantle ? choices[i].Inputs[0].Item.Name : choices[i].Output.Name);
            if (choices.Length == 0) return;
            var recipe = choices[selected];
            var output = recipe.Output;
            Label(surface, "产出", .43f,.706f,.63f,.79f, 21, Ui.Muted);
            ItemIcon(surface, output, .43f,.59f,.50f,.70f);
            Label(surface, $"{output.Name}  ×{recipe.OutputCount}", .515f,.588f,.96f,.705f, 31);
            Label(surface, "材料", .43f,.49f,.67f,.55f, 20, Ui.Muted);
            Label(surface, "持有 / 需要", .71f,.49f,.94f,.55f, 19, Ui.Muted, TextAnchor.MiddleRight);
            DrawBill(surface, recipe.Inputs, .43f,.48f,.94f);
            var state = FacilityRecipes.Check(recipe);
            string verb = dismantle ? "分解" : "制造";
            var button = Button(surface, state == RecipeStatus.Ready ? verb :
                state == RecipeStatus.NoSpace ? "收纳空间不足" : "物资不足",
                .43f,.14f,.94f,.255f, () => Act(() => FacilityRecipes.Execute(recipe) == RecipeStatus.Ready
                    ? $"已{verb}，获得{output.Name} ×{recipe.OutputCount}。" : "物资或可用空间已变化。"), true);
            button.interactable = state == RecipeStatus.Ready;
        }

        void DrawChoices(Transform surface, int count, Func<int,string> title)
        {
            if (count == 0) return;
            selected = Mathf.Clamp(selected, 0, count - 1);
            int pages = (count + PageSize - 1) / PageSize;
            page = Mathf.Clamp(page, 0, pages - 1);
            Ui.Panel(surface, new Vector2(.388f,.11f), new Vector2(.390f,.795f), Divider);
            for (int i = page * PageSize; i < Math.Min(count, (page + 1) * PageSize); i++)
            {
                int index = i;
                float y = .69f - .103f * (i % PageSize);
                Button(surface, title(i), .045f,y,.356f,y+.087f, () =>
                {
                    selected = index;
                    feedback = "";
                    Redraw();
                }, selected == i);
            }
            if (pages <= 1) return;
            Button(surface, "上一页", .045f,.12f,.17f,.20f, () => ChangePage(-1)).interactable = page > 0;
            Button(surface, "下一页", .225f,.12f,.356f,.20f, () => ChangePage(1)).interactable = page + 1 < pages;
        }

        void ChangePage(int delta)
        {
            page += delta;
            selected = page * PageSize;
            feedback = "";
            Redraw();
        }

        void DrawWeapons(Transform surface)
        {
            var guns = bench.Weapons.ToArray();
            if (guns.Length == 0)
            {
                Label(surface, "携带一件可改装武器后即可使用。", .05f,.50f,.95f,.75f, 27);
                return;
            }
            DrawChoices(surface, guns.Length, i => guns[i].Data.Name + " · " + Location(guns[i]));
            var gun = guns[selected];
            Label(surface, gun.Data.Name, .435f,.65f,.94f,.79f, 33);
            DrawSlot(surface, gun, WeaponPartSlot.Grip, "握把", .48f);
            DrawSlot(surface, gun, WeaponPartSlot.Charm, "挂牌", .27f);
        }

        static string Location(GridItem item)
        {
            var loadout = InventorySession.Weapons;
            if (item == loadout.Get(CarrySlot.Primary)) return "主槽";
            if (item == loadout.Get(CarrySlot.Secondary)) return "副槽";
            if (item == loadout.Get(CarrySlot.Sidearm)) return "手枪槽";
            if (item == loadout.Reserve) return "备用";
            string location = item.Owner == InventorySession.Backpack ? "口袋" :
                item.Owner == InventorySession.Equipment.Get(WearableSlot.ChestRig)?.Contents ? "胸挂" : "背包";
            return $"{location} {item.X + 1},{item.Y + 1}";
        }

        void DrawSlot(Transform surface, GridItem gun, WeaponPartSlot slot, string label, float y)
        {
            var mounted = gun.Part(slot);
            var loose = bench.Parts.FirstOrDefault(item => WeaponBench.SlotFor(item.Data) == slot);
            bool compatible = WeaponBench.Supports(gun, slot);
            Label(surface, label, .435f,y+.035f,.66f,y+.115f, 23);
            if (mounted != null) ItemIcon(surface, mounted.Data, .435f,y-.043f,.473f,y+.035f);
            Label(surface, mounted != null ? mounted.Data.Name : compatible ? "空槽" : "不兼容",
                mounted != null ? .48f : .435f,y-.043f,.71f,y+.035f, 21, Ui.Muted);
            if (!compatible && mounted == null) return;
            bool enabled = mounted != null ? bench.CanRemove(gun, slot) : bench.CanInstall(gun, loose);
            string action = mounted != null ? enabled ? "卸下" : "空间不足" : loose != null ? "装入" : "缺少配件";
            var button = Button(surface, action, .73f,y-.015f,.94f,y+.088f, () => Act(() =>
            {
                bool success = mounted != null ? bench.TryRemove(gun, slot) : bench.TryInstall(gun, loose);
                return success ? (mounted != null ? "配件已回到收纳格。" : "配件已装入。") : "配件或可用空间已变化。";
            }));
            button.name = label + action;
            button.interactable = enabled;
        }

        void Act(Func<string> operation)
        {
            if (!IsOpen || lastActionFrame == Time.frameCount) return;
            lastActionFrame = Time.frameCount;
            feedback = operation();
            SceneFlow.InventoryChanged();
            Redraw();
        }
    }
}
