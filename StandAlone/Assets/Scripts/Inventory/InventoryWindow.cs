using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nightfall
{
    public sealed partial class InventoryWindow
    {
        static readonly WearableSlot[] slots = { WearableSlot.ChestRig, WearableSlot.Armor, WearableSlot.Backpack, WearableSlot.Helmet };
        static readonly string[] slotNames = { "胸挂", "护甲", "背包", "头盔" };
        static readonly Color panelColor = new Color32(28, 31, 32, 255);
        static readonly Color insetColor = new Color32(36, 40, 41, 255);
        static readonly CarrySlot[] weaponSlots = { CarrySlot.Primary, CarrySlot.Secondary, CarrySlot.Sidearm, CarrySlot.Melee };
        readonly Text[] weaponNames = new Text[weaponSlots.Length];
        readonly InventoryGridView[] weaponGrids = new InventoryGridView[weaponSlots.Length];
        readonly WeaponLoadout weapons;
        PlayerWeapon activeWeapon;

        readonly GridInventory backpack;
        readonly WearableLoadout equipment;
        readonly Func<WearableSlot,bool> dropWearable;
        readonly Canvas canvas;
        readonly CanvasScaler scaler;
        readonly CanvasGroup page;
        Coroutine reveal;
        readonly RectTransform viewport, scrollContent, targetContent;
        readonly Scrollbar scrollbar;
        readonly List<InventoryGridView> storageGrids = new List<InventoryGridView>();
        readonly Text[] slotLabels = new Text[slots.Length];
        readonly RectTransform[] slotCards = new RectTransform[slots.Length];
        readonly RectTransform[] storageSlots = new RectTransform[slots.Length];
        readonly Text[] durabilityLabels = new Text[slots.Length];
        readonly Image[] slotIcons = new Image[slots.Length];
        readonly Button[] unequip = new Button[slots.Length];
        readonly Text targetHeading, targetName, searchText, status, details;
        readonly InventoryGridView personalGrid;
        readonly Image progress, dragIcon;
        readonly Button equip;
        InventorySelection selection;
        LootContainer container;
        readonly List<ContainerLidView> openLids = new List<ContainerLidView>();
        LootContents targetLoot;
        string storageHint;
        bool dragStarted;
        float scrollDistance;
        const float DragThreshold = 8f;
        Vector2 pressedAt, lastClickPosition;
        GridItem lastClicked;
        double lastClickTime;
        bool secondClick;

        public event Action ItemHandled;
        public bool IsOpen => canvas.gameObject.activeSelf;
        public GridItem Selected => selection?.Item;
        public LootContainer Container => container;

        public static Color QualityColor(ItemQuality q)
        {
            switch(q){case ItemQuality.Green:return new Color(.39f,.88f,.59f);case ItemQuality.Blue:return new Color(.32f,.67f,1);case ItemQuality.Purple:return new Color(.75f,.49f,.98f);case ItemQuality.Gold:return new Color(1,.77f,.28f);case ItemQuality.Red:return new Color(1,.35f,.39f);default:return new Color(.82f,.87f,.89f);}
        }
        public static RectTransform Rect(Transform parent,string name,float left,float top,float width,float height)
        {
            var rect=Ui.Rect(name,parent,new Vector2(0,1),new Vector2(0,1));rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(left,-top);rect.sizeDelta=new Vector2(width,height);return rect;
        }
        public static Image Panel(Transform parent,string name,float x,float y,float w,float h,Color color)
        {var image=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
        public static Text Label(Transform parent,string text,float x,float y,float w,float h,int size=22,Color? color=null)
        {
            var holder=Rect(parent,text,x,y,w,h);return Ui.Label(holder,text,Vector2.zero,Vector2.one,size,color);
        }

        public InventoryWindow(GridInventory backpack, Action close, WearableLoadout equipment = null, Func<WearableSlot,bool> dropWearable = null)
        {
            this.backpack = backpack;
            weapons = InventorySession.Weapons;
            this.equipment = equipment ?? InventorySession.Equipment;
            this.dropWearable = dropWearable;
            canvas = Ui.Canvas("Backpack and container",20);
            scaler = canvas.GetComponent<CanvasScaler>();
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            page = canvas.gameObject.AddComponent<CanvasGroup>();
            Ui.Panel(canvas.transform,Vector2.zero,Vector2.one,Ui.Ink);
            var sheet = Ui.Rect("Inventory layout",canvas.transform,Vector2.one*.5f,Vector2.one*.5f);
            sheet.sizeDelta = new Vector2(1600,900);

            var character = Column(sheet,"人物装备",20,566, out _);
            var storage = Column(sheet,"随身收纳",600,470, out _);
            var target = Column(sheet,"搜刮目标",1084,496, out targetHeading);
            var portraitFrame = Panel(character,"角色立绘",133,78,215,396,insetColor).rectTransform;
            var portrait = Panel(portraitFrame,"人物",0,0,215,396,Color.white);
            portrait.preserveAspect = true;
            portrait.sprite = Resources.Load<Sprite>("InventoryPortrait");
            portrait.enabled = portrait.sprite;

            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot == WearableSlot.Helmet)
                {
                    var head = Panel(character, "头盔槽", 16, 78, 109, 184, insetColor).rectTransform;
                    slotCards[i] = head;
                    Label(head, "头盔", 10, 1, 90, 36, 21);
                    slotIcons[i] = Panel(head, "装备图标", 20, 37, 68, 58, Color.white);
                    slotIcons[i].preserveAspect = true;
                    slotLabels[i] = Label(head, "", 8, 95, 95, 28, 17);
                    durabilityLabels[i] = Label(head, "", 8, 122, 95, 26, 16, Ui.Muted);
                    unequip[i] = ActionButton(head, "卸下", 8, 150, 93, 29, () => Unequip(slot));
                    unequip[i].name = "卸下头盔";
                    continue;
                }
                var card = Panel(character,slotNames[i]+"槽",356,78+i*135,194,126,insetColor).rectTransform;
                slotCards[i] = card;
                Label(card,slotNames[i],12,1,90,38,21);
                durabilityLabels[i] = Label(card,"",89,1,94,38,16,Ui.Muted);
                durabilityLabels[i].alignment = TextAnchor.MiddleRight;
                slotIcons[i] = Panel(card,"装备图标",5,37,76,82,Color.white);
                slotIcons[i].preserveAspect = true;
                slotLabels[i] = Label(card,"",87,38,103,38,20);
                unequip[i] = ActionButton(card,"卸下",87,80,88,34,() => Unequip(slot));
                unequip[i].name = "卸下" + slotNames[i];
            }
            AddWeaponCard(character,0,"主武器",16,490,261);
            AddWeaponCard(character,1,"副武器",16,595,261);
            AddWeaponCard(character,2,"手枪",289,490,261);
            AddWeaponCard(character,3,"近战武器",289,595,261);

            var pocketHeader = Panel(storage,"随身储物",16,78,420,38,insetColor).rectTransform;
            Label(pocketHeader,"随身储物",10,1,290,36,20);
            var pocketSize = Label(pocketHeader,$"{backpack.Width} × {backpack.Height}",309,1,99,36,18,Ui.Muted);
            pocketSize.alignment = TextAnchor.MiddleRight;
            personalGrid = new InventoryGridView(storage,backpack,16,121);
            personalGrid.Root.name = "随身储物格子";
            float storageTop = 121 + personalGrid.Root.rect.height + 16;
            float storageHeight = 689 - storageTop;
            viewport = Rect(storage,"收纳可视区",16,storageTop,420,storageHeight);
            viewport.gameObject.AddComponent<RectMask2D>();
            scrollContent = Rect(viewport,"装备收纳列表",0,0,420,storageHeight);
            var rail = Ui.Panel(Rect(storage,"收纳滚动条",440,storageTop,14,storageHeight),Vector2.zero,Vector2.one,insetColor);
            scrollbar = rail.gameObject.AddComponent<Scrollbar>();
            var thumb = Ui.Panel(rail.transform,Vector2.zero,Vector2.one,Ui.Muted);
            scrollbar.handleRect = thumb.rectTransform;
            scrollbar.targetGraphic = thumb;
            scrollbar.direction = Scrollbar.Direction.TopToBottom;
            scrollbar.onValueChanged.AddListener(value => scrollContent.anchoredPosition = new Vector2(0,value*scrollDistance));

            targetName = Label(target,"",20,80,453,40,26);
            searchText = Label(target,"",20,124,455,32,19,Ui.Muted);
            var track = Panel(target,"搜索进度",20,167,432,3,Ui.Line);
            progress = Ui.Panel(track.transform,Vector2.zero,Vector2.one,Ui.Accent);
            progress.raycastTarget = false;
            targetContent = Rect(target,"目标物品",20,187,455,501);

            Panel(sheet,"操作区",20,741,1560,139,panelColor);
            details = Label(sheet,"",40,748,1120,55,21);
            status = Label(sheet,"",40,808,1120,32,19,Ui.Paper);
            Label(sheet,"双击装备 · 拖至指定槽换装 · 武器可移回收纳或箱子 · R 旋转 · 右键取消 · 滚轮浏览收纳",40,844,1130,25,17,Ui.Muted);
            equip = ActionButton(sheet,"装备所选物品",1200,762,173,50,() => EquipSelected());
            ActionButton(sheet,"关闭 [Tab]",1384,762,173,50,close.Invoke);
            dragIcon = Ui.Panel(sheet,Vector2.one*.5f,Vector2.one*.5f,new Color(1,1,1,.65f));
            dragIcon.name = "拖拽物品图标";
            dragIcon.raycastTarget = false;
            dragIcon.preserveAspect = true;
            dragIcon.enabled = false;
            canvas.gameObject.SetActive(false);
        }

        static RectTransform Column(Transform sheet,string caption,int x,int width,out Text heading)
        {
            var column = Panel(sheet,caption,x,20,width,705,panelColor).rectTransform;
            heading = Label(column,caption,18,9,270,51,31);
            Panel(column,"分隔线",16,65,width-32,2,Ui.Line);
            return column;
        }

        void AddWeaponCard(Transform parent, int index, string title, int x, int y, int width)
        {
            var card = Panel(parent,title+"槽",x,y,width,94,insetColor).rectTransform;
            Label(card,title,9,11,101,33,19);
            weaponNames[index] = Label(card,"",9,45,102,35,17,Ui.Muted);
            var grid = new InventoryGridView(card,weapons.Grid(weaponSlots[index]),113,11,cellSize: 28);
            grid.Root.name = title+"格子";
            var capacity = Label(card,$"{grid.Grid.Width} × {grid.Grid.Height}",113,67,138,27,15,Ui.Muted);
            capacity.alignment = TextAnchor.MiddleCenter;
            weaponGrids[index] = grid;
        }

        static Button ActionButton(Transform parent,string caption,int x,int y,int width,int height,UnityEngine.Events.UnityAction action)
        {
            var button = Ui.Button(Rect(parent,caption+"按钮",x,y,width,height),caption,Vector2.zero,Vector2.one,action);
            var colors = button.colors;
            colors.normalColor = new Color32(63,72,72,255);
            colors.disabledColor = insetColor;
            button.colors = colors;
            var label = button.GetComponentInChildren<Text>();
            label.fontSize = 19;
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        public void Show(LootContainer box = null, PlayerWeapon weapon = null)
        {
            container = box;
            container?.Initialize();
            storageHint = null;
            ShowTarget(box ? box.Contents : null, box ? box.displayName : "未选择搜刮目标", weapon);
            SetContainerModel(box);
        }

        internal void ShowStorage(LootContents contents, HideoutFacilityView facility, string hint, PlayerWeapon weapon)
        {
            container = null;
            storageHint = hint;
            ShowTarget(contents, facility.DisplayName, weapon);
            SetContainerModel(facility);
        }

        void SetContainerModel(Component owner)
        {
            if (reveal != null && scaler) scaler.StopCoroutine(reveal);
            reveal = null;
            if (page) SetPageVisibility(1f);
            foreach (var lid in openLids)
                if (lid) lid.SetOpen(false);
            openLids.Clear();
            if (!owner) return;
            owner.GetComponentsInChildren(false, openLids);
            foreach (var lid in openLids) lid.SetOpen(true);
            if (openLids.Count > 0)
                reveal = scaler.StartCoroutine(RevealOverOpening(openLids[0]));
        }

        IEnumerator RevealOverOpening(ContainerLidView lid)
        {
            // Let the door travel in view before the full-screen inventory covers it.
            while (lid && lid.isActiveAndEnabled && lid.Openness < 1f)
            {
                SetPageVisibility(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.52f, 1f, lid.Openness)));
                yield return null;
            }
            SetPageVisibility(1f);
        }

        void SetPageVisibility(float alpha)
        {
            page.alpha = alpha;
            page.interactable = alpha >= .85f;
        }

        void ShowTarget(LootContents contents, string title, PlayerWeapon weapon)
        {
            targetLoot = contents;
            activeWeapon = weapon;
            selection = new InventorySelection(backpack,contents,equipment,weapons,
                () => activeWeapon && activeWeapon.IsSlotSelectionPending);
            dragStarted = false;
            RebuildTarget();
            targetHeading.text = storageHint == null ? "搜刮目标" : "藏身处寄存";
            targetName.text = title;
            status.text = storageHint != null ? "在随身收纳与寄存格之间拖放，可取出或存入物品。" :
                contents != null && !contents.Search.Complete ? "搜索会逐件揭示物品，已发现的物品可立即取走。" : "选中装备后可穿戴，或将物品移入收纳格。";
            canvas.gameObject.SetActive(true);
            RebuildStorage();
            Render();
            UpdateSearch();
        }

        void RebuildStorage()
        {
            lastClicked = null;
            ClearChildren(scrollContent);
            storageGrids.Clear();
            int top = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != WearableSlot.ChestRig && slots[i] != WearableSlot.Backpack) continue;
                top = AddGroup(i, top);
            }
            top -= 16; // The gap separates groups and does not follow the last row.
            scrollContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,top);
            scrollDistance = Mathf.Max(0,top - viewport.rect.height);
            scrollbar.gameObject.SetActive(scrollDistance > 0);
            scrollbar.size = Mathf.Clamp01(viewport.rect.height / Mathf.Max(1,top));
            scrollbar.SetValueWithoutNotify(0);
            scrollContent.anchoredPosition = Vector2.zero;
        }

        int AddGroup(int index, int top)
        {
            var slot = slots[index];
            var item = equipment.Get(slot);
            var grid = item?.Contents;
            string group = slotNames[index];
            string caption = group + "   /   " + (item?.Data.Name ?? "未穿戴");
            var header = Panel(scrollContent,group,0,top,420,38,insetColor).rectTransform;
            Label(header,caption,10,1,304,36,20,grid == null ? Ui.Muted : Ui.Paper);
            storageSlots[index] = header;
            if (grid == null) return top + 54;
            var capacity = Label(header,grid.Width+" × "+grid.Height,309,1,99,36,18,Ui.Muted);
            capacity.alignment = TextAnchor.MiddleRight;
            var card = Panel(scrollContent,group+"穿戴栏",0,top+43,78,86,insetColor).rectTransform;
            storageSlots[index] = card;
            var icon = Panel(card,group+"穿戴图标",3,3,72,52,Color.white);
            icon.preserveAspect = true;
            icon.sprite = Resources.Load<Sprite>(item.Data.IconPath);
            var remove = ActionButton(card,"卸下",3,55,72,28,() => Unequip(slot));
            remove.name = group+"收纳旁卸下";
            remove.interactable = storageHint != null || dropWearable != null;
            float cell = Mathf.Min(InventoryGridView.Cell, 334f / grid.Width);
            var view = new InventoryGridView(scrollContent,grid,86,top+43,viewport,cell);
            view.Root.name = group+"格子";
            storageGrids.Add(view);
            return top + 43 + Mathf.Max(86,Mathf.CeilToInt(grid.Height*cell)) + 16;
        }

        public bool EquipSelected()
        {
            var item = Selected;
            if (item == null) return false;
            if (!selection.TryEquip())
            {
                if (item.Data.Weapon != CarriedWeapon.None)
                    ShowPlacementFailure(weapons.Grid(WeaponLoadout.PreferredSlot(item.Data.Weapon)));
                return false;
            }
            dragStarted = false;
            ItemHandled?.Invoke();
            status.text = "已装备：" + item.Data.Name;
            if (item.Data.Slot.HasValue) RebuildStorage();
            Render();
            return true;
        }
        public bool Unequip(WearableSlot slot)
        {
            if (!IsOpen || equipment.Get(slot) == null) return false;
            if (storageHint != null)
            {
                if (!equipment.TryUnequip(slot, targetLoot.Grid))
                {
                    status.text = targetLoot.Grid.AcceptsType(equipment.Get(slot).Data)
                        ? "寄存格没有足够的连续空位。" : storageHint;
                    return false;
                }
            }
            else if (dropWearable == null || !dropWearable(slot)) return false;
            selection.Cancel();
            dragStarted = false;
            ItemHandled?.Invoke();
            status.text = storageHint != null ? "已卸下并存入寄存格。" : "已将装备放到地面。";
            RebuildStorage();
            Render();
            return true;
        }
        public void Hide()
        {
            SetContainerModel(null);
            CancelSelection();
            canvas.gameObject.SetActive(false);
            selection = null;
            container = null;
            targetLoot = null;
            storageHint = null;
            activeWeapon = null;
        }
        public bool CancelSelection()
        {
            if (selection == null || !selection.Cancel()) return false;
            lastClicked = null;
            dragStarted = false;
            status.text = "已取消，物品保留在原位置。";
            Render();
            return true;
        }
        public bool SelectAt(GridInventory grid,int x,int y)
        {
            if (selection == null) return false;
            if (!selection.SelectAt(grid, x, y))
            {
                var item = grid?.At(x, y);
                if (item?.Revealed == true && !item.FullySearched)
                    status.text = "包内仍有物资待搜索，可先取走已发现的物资。";
                return false;
            }
            Render();
            return true;
        }
        public void RotateSelection()
        {
            if (Selected == null) return;
            lastClicked = null;
            selection.Rotate();
            status.text = "已旋转，点击浅色预览区域放置。";
            RefreshDetails();
        }
        public bool PlaceAt(GridInventory grid,int x,int y)
        {
            if (selection == null) return false;
            var item = Selected;
            if (!selection.TryPlace(grid, x, y))
            {
                ShowPlacementFailure(grid);
                return false;
            }

            dragStarted = false;
            ItemHandled?.Invoke();
            status.text = "已放置：" + item.Data.Name;
            Render();
            return true;
        }

        void ShowPlacementFailure(GridInventory grid)
        {
            if (storageHint != null && grid == targetLoot.Grid && Selected != null && !grid.AcceptsType(Selected.Data))
                status.text = storageHint;
            else if (selection.PlacementWaitsForSearch(grid))
                status.text = "搜索完成后才能向容器放入或换回物品。";
            else if (selection.IsWeaponSlot(grid) || selection.IsWeaponSlot(Selected?.Owner))
                status.text = activeWeapon && activeWeapon.IsSlotSelectionPending ? "切换武器中，请稍后再试。" :
                    "无法放置：请检查武器类型和换装所需空间。";
            else status.text = "无法放置：检查空位、重叠和边界。";
        }

        InventoryGridView Hover(Vector2 screen,out int x,out int y)
        {
            foreach (var grid in weaponGrids)
                if (grid.CellAt(screen,out x,out y)) return grid;
            if (personalGrid.CellAt(screen,out x,out y)) return personalGrid;
            foreach (var grid in storageGrids)
                if (grid.CellAt(screen,out x,out y)) return grid;
            foreach (var grid in targetGrids)
                if (grid.CellAt(screen,out x,out y)) return grid;
            x = y = 0;
            return null;
        }

        void DropOnSlot(Vector2 screen)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                bool besideStorage = storageSlots[i] && RectTransformUtility.RectangleContainsScreenPoint(viewport,screen)
                    && RectTransformUtility.RectangleContainsScreenPoint(storageSlots[i],screen);
                if (!besideStorage && !RectTransformUtility.RectangleContainsScreenPoint(slotCards[i],screen)) continue;
                if (Selected.Data.Slot == slots[i]) EquipSelected();
                return;
            }
        }

        public void Tick(float seconds)
        {
            if (!IsOpen) return;
            if (container && container.Search.Tick(seconds))
            {
                Render();
                if (container.Search.Complete) status.text = "搜索完成，可以自由整理物品。";
            }
            UpdateSearch();

            if (!page.interactable) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) RotateSelection();
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.rightButton.wasPressedThisFrame) CancelSelection();

            Vector2 cursor = mouse.position.ReadValue();
            if (scrollbar.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(viewport,cursor))
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0)
                    scrollbar.value = Mathf.Clamp01(scrollbar.value - Mathf.Sign(wheel) * InventoryGridView.Cell / scrollDistance);
            }
            var hover = Hover(cursor, out int x, out int y);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                var clicked = hover?.Grid.At(x,y);
                secondClick = lastClicked != null && clicked == lastClicked && clicked == Selected
                    && Time.unscaledTimeAsDouble - lastClickTime <= InputSystem.settings.multiTapDelayTime
                    && Vector2.Distance(cursor,lastClickPosition) <= DragThreshold;
                lastClicked = null;
                pressedAt = cursor;
                dragStarted = false;
                if (hover != null)
                {
                    bool grabbedSameCell = clicked != null && clicked == Selected && (clicked.Data.Slot.HasValue || clicked.Data.Weapon != CarriedWeapon.None) &&
                        x == clicked.X + selection.GrabX && y == clicked.Y + selection.GrabY && selection.Rotated == clicked.Rotated;
                    if (Selected == null || secondClick || grabbedSameCell) dragStarted = SelectAt(hover.Grid, x, y);
                    else PlaceAt(hover.Grid, x - selection.GrabX, y - selection.GrabY);
                }
            }

            int left = x - selection.GrabX;
            int top = y - selection.GrabY;
            bool moved = dragIcon.enabled || Vector2.Distance(cursor,pressedAt) > DragThreshold;
            if (mouse.leftButton.wasReleasedThisFrame && dragStarted)
            {
                dragStarted = false;
                if (Selected != null && moved)
                {
                    if (hover != null) PlaceAt(hover.Grid,left,top);
                    else DropOnSlot(cursor);
                }
                else if (Selected != null && (Selected.Data.Slot.HasValue || Selected.Data.Weapon != CarriedWeapon.None) && hover?.Grid.At(x,y) == Selected)
                {
                    if (secondClick) EquipSelected();
                    else
                    {
                        lastClicked = Selected;
                        lastClickPosition = cursor;
                        lastClickTime = Time.unscaledTimeAsDouble;
                    }
                }
            }

            foreach (var grid in weaponGrids) grid.Preview(null,0,0,false,false);
            personalGrid.Preview(null,0,0,false,false);
            foreach (var grid in storageGrids) grid.Preview(null, 0, 0, false, false);
            foreach (var grid in targetGrids) grid.Preview(null, 0, 0, false, false);
            bool dragging = dragStarted && moved && mouse.leftButton.isPressed && Selected != null;
            if (dragging) UpdateDragIcon(cursor);
            else dragIcon.enabled = false;
            if (!dragging && Selected != null && hover != null)
            {
                bool slot = selection.IsWeaponSlot(hover.Grid);
                hover.Preview(Selected, slot ? 0 : left, slot ? 0 : top, !slot && selection.Rotated,
                    selection.CanPlace(hover.Grid, left, top));
            }
        }

        void UpdateDragIcon(Vector2 cursor)
        {
            var rect = dragIcon.rectTransform;
            var data = Selected.Data;
            if (!dragIcon.enabled)
            {
                dragIcon.sprite = Resources.Load<Sprite>(data.IconPath);
                rect.sizeDelta = new Vector2(data.Width,data.Height) * InventoryGridView.Cell - Vector2.one * 12;
                dragIcon.enabled = dragIcon.sprite != null;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rect.parent,cursor,null,out var point);
            bool rotated = selection.Rotated;
            var grabOffset = new Vector2(data.WidthAt(rotated)*.5f - selection.GrabX - .5f,
                selection.GrabY + .5f - data.HeightAt(rotated)*.5f);
            rect.anchoredPosition = point + grabOffset * InventoryGridView.Cell;
            rect.localRotation = Quaternion.Euler(0,0,rotated ? -90 : 0);
        }

        void Render()
        {
            if (!dragStarted || Selected == null) dragIcon.enabled = false;
            for (int i = 0; i < weaponSlots.Length; i++)
            {
                weaponGrids[i].Render(Selected);
                weaponNames[i].text = weapons.Get(weaponSlots[i])?.Data.Name ?? "空";
            }
            personalGrid.Render(Selected);
            foreach (var grid in storageGrids) grid.Render(Selected);
            RefreshTarget();
            for (int i = 0; i < slots.Length; i++)
            {
                var item = equipment.Get(slots[i]);
                slotLabels[i].text = item?.Data.Name ?? "空";
                durabilityLabels[i].text = item == null ? "" : $"耐久 {item.Durability:0.#}";
                slotIcons[i].sprite = item == null ? null : Resources.Load<Sprite>(item.Data.IconPath);
                slotIcons[i].enabled = slotIcons[i].sprite;
                unequip[i].gameObject.SetActive(item != null);
                unequip[i].interactable = storageHint != null || dropWearable != null;
            }
            equip.interactable = Selected != null && (Selected.Data.Slot.HasValue ||
                Selected.Data.Weapon != CarriedWeapon.None && !selection.IsWeaponSlot(Selected.Owner));
            RefreshDetails();
        }

        void RefreshDetails()
        {
            var item = Selected;
            if (item == null)
            {
                details.text = "选择物品查看详情";
                details.color = Ui.Muted;
                return;
            }
            var data = item.Data;
            details.color = Ui.Paper;
            details.text = $"{data.Name}    {QualityInfo.Name(data.Quality)}    占格 {data.WidthAt(selection.Rotated)} × {data.HeightAt(selection.Rotated)}";
            if (item.Contents != null)
                details.text += $"    内部 {item.Contents.Width} × {item.Contents.Height}";
            if (data.Slot.HasValue) details.text += $"    耐久 {item.Durability:0.#} / {item.MaxDurability}";
            if (data.AmmoTier > 0) details.text += $"    数量 {item.AmmoCount} 发";
            if (data.ArmorLevel > 0) details.text += $"    护甲等级 {data.ArmorLevel}";
            var grip = item.Part(WeaponPartSlot.Grip);
            var charm = item.Part(WeaponPartSlot.Charm);
            if (grip != null) details.text += "    握把：" + grip.Data.Name;
            if (charm != null) details.text += "    挂牌：" + charm.Data.Name;
            details.text += "\n" + data.Description;
        }

        void UpdateSearch()
        {
            progress.transform.parent.gameObject.SetActive(container && container.Search.Total > 0);
            if (storageHint != null)
            {
                var grid = targetLoot.Grid;
                searchText.text = $"{storageHint}   ·   {grid.OccupiedCells} / {grid.Width * grid.Height} 格";
                return;
            }
            if (!container)
            {
                searchText.text = "对准物资容器或阵亡敌军，按 F 搜索。";
                return;
            }
            var queue = container.Search;
            if (queue.Total == 0)
            {
                searchText.text = container.Grid.Items.Count > 0 ? "可直接取回" : "物品已取走";
                targetName.text = container.displayName;
                return;
            }
            searchText.text = queue.Complete ? $"搜索完成   ·   已发现 {queue.Found} 件" :
                $"搜索中   {queue.Found} / {queue.Total}   ·   剩余 {queue.RemainingSeconds:0.0} 秒";
            progress.rectTransform.anchorMax = new Vector2(queue.Progress,1);
        }

        public void Dispose()
        {
            SetContainerModel(null);
            if (canvas) UnityEngine.Object.Destroy(canvas.gameObject);
        }
    }
}
