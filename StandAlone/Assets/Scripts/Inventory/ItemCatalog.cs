using System;
using System.Collections.Generic;
using System.Linq;

namespace Nightfall
{
    public enum WearableSlot { ChestRig, Armor, Backpack }
    public enum ItemCategory { Loot, Equipment }
    public enum ItemQuality { White,Green,Blue,Purple,Gold,Red }
    public static class QualityInfo
    {
        static readonly float[] durations={.5f,1,1.5f,2.5f,4,6};
        static readonly string[] names={"白 · 普通","绿 · 精良","蓝 · 稀有","紫 · 史诗","金 · 传奇","红 · 至臻"};
        public static float Seconds(ItemQuality quality)=>durations[(int)quality];
        public static string Name(ItemQuality quality)=>names[(int)quality];
    }
    public sealed class ItemData
    {
        public readonly string Id,Name,ShortName,Description;
        public readonly ItemQuality Quality;
        public readonly int Width,Height;
        public readonly WearableSlot? Slot;
        public readonly string ModelPath;
        public readonly int StorageWidth, StorageHeight, ArmorLevel;
        public ItemCategory Category => Slot.HasValue ? ItemCategory.Equipment : ItemCategory.Loot;
        public string IconPath => "LootIcons/" + Id;

        public ItemData(string id,string name,string shortName,ItemQuality quality,int width,int height,string description,
            WearableSlot? slot = null, int storageWidth = 0, int storageHeight = 0, int armorLevel = 0)
        {
            if (width < 1) throw new ArgumentOutOfRangeException(nameof(width));
            if (height < 1) throw new ArgumentOutOfRangeException(nameof(height));
            Id = id;
            Name = name;
            ShortName = shortName;
            Quality = quality;
            Width = width;
            Height = height;
            Description = description;
            if (slot == WearableSlot.Backpack || slot == WearableSlot.ChestRig)
            {
                if (storageWidth < 1 || storageHeight < 1)
                    throw new ArgumentException("Storage equipment requires a grid.");
            }
            else if (storageWidth != 0 || storageHeight != 0)
                throw new ArgumentException("Only backpacks and chest rigs have internal storage.");
            Slot = slot;
            StorageWidth = storageWidth;
            StorageHeight = storageHeight;
            ArmorLevel = armorLevel;
            ModelPath = slot.HasValue ? "Wearables/" + id : null;
        }

        public int WidthAt(bool rotated) => rotated ? Height : Width;
        public int HeightAt(bool rotated) => rotated ? Width : Height;
    }
    public static class ItemCatalog
    {
        static ItemData D(string id,string name,string label,ItemQuality q,int w,int h,string text)=>new ItemData(id,name,label,q,w,h,text);
        static ItemData Wearable(string id, string name, WearableSlot slot, ItemQuality quality,
            int width, int height, int storageWidth, int storageHeight, string description, int armorLevel = 0)
            => new ItemData(id, name, name, quality, width, height, description, slot, storageWidth, storageHeight, armorLevel);

        public static readonly IReadOnlyList<ItemData> All = Array.AsReadOnly(new[]{
            D("battery","碱性电池","电池",ItemQuality.White,1,1,"一对常见的备用电池。"),
            D("tissue","抽纸","抽纸",ItemQuality.White,1,1,"包装略微压扁，但仍然干燥。"),
            D("matches","火柴盒","火柴",ItemQuality.White,1,1,"便宜、轻巧的日常用品。"),
            D("water","瓶装水","饮水",ItemQuality.White,1,2,"尚未开封的饮用水。"),
            D("can","肉罐头","罐头",ItemQuality.White,1,1,"保质期还很长的午餐肉。"),
            D("bandage","医用绷带","绷带",ItemQuality.Green,1,1,"独立包装的基础医疗耗材。"),
            D("driver","螺丝刀","工具",ItemQuality.Green,1,2,"手柄上留着维修留下的划痕。"),
            D("soap","香皂","香皂",ItemQuality.Green,1,1,"藏身处里也需要一点清爽气味。"),
            D("cable","电源线","线材",ItemQuality.Green,2,1,"盘成一圈的通用电源线。"),
            D("biscuits","压缩饼干","饼干",ItemQuality.Green,2,1,"耐储存、方便携带的食品。"),
            D("phone","智能手机","手机",ItemQuality.Blue,1,2,"屏幕完好，电量所剩不多。"),
            D("powerbank","充电宝","电源",ItemQuality.Blue,1,2,"厚实的便携电源。"),
            D("radio","便携收音机","电台",ItemQuality.Blue,2,2,"转动旋钮，或许还能听到消息。"),
            D("meter","数字万用表","仪表",ItemQuality.Blue,2,2,"一套保养良好的检测工具。"),
            D("ssd","固态硬盘","硬盘",ItemQuality.Blue,1,1,"标签上的容量依然清晰。"),
            D("gpu","独立显卡","显卡",ItemQuality.Purple,2,3,"双风扇显卡，金手指没有损伤。"),
            D("camera","数码相机","相机",ItemQuality.Purple,2,2,"镜头盖和机身都还在。"),
            D("explosive","军用炸药","军用物资",ItemQuality.Purple,2,2,"封装的军用物资；本原型仅作为搜刮物品。"),
            D("drill","充电电钻","电钻",ItemQuality.Purple,2,3,"结实的电动工具，附有电池。"),
            D("nightvision","夜视仪","夜视",ItemQuality.Purple,2,2,"精密光学设备，镜片保护完好。"),
            D("cpu","高性能处理器","CPU",ItemQuality.Gold,1,1,"放在保护盒里的旗舰处理器。"),
            D("watch","金色机械表","腕表",ItemQuality.Gold,1,1,"表盘仍在准确走时。"),
            D("lens","专业相机镜头","镜头",ItemQuality.Gold,1,2,"镀膜泛着柔和的光泽。"),
            D("secure_drive","加密存储器","密盘",ItemQuality.Gold,1,1,"拥有独立密钥接口的存储设备。"),
            D("drone","专业无人机","无人机",ItemQuality.Gold,3,2,"折叠机臂后仍然占据不少空间。"),
            D("chip","原型计算芯片","芯片",ItemQuality.Red,1,1,"没有公开型号的实验室样品。"),
            D("archive","机密数据盘","数据",ItemQuality.Red,1,1,"封条完整，外壳印着编号。"),
            D("figure","限定手办","限定手办",ItemQuality.Red,2,3,"保存完好的限量收藏品。"),
            D("server","服务器模块","服务器",ItemQuality.Red,2,4,"紧凑的服务器计算单元。"),
            D("navigation","精密导航核心","导航核心",ItemQuality.Red,2,2,"装在防震盒中的高精度模块。"),
            Wearable("chest_canvas", "帆布胸挂", WearableSlot.ChestRig, ItemQuality.White, 2, 2, 3, 2, "前襟缝着两排帆布收纳袋。"),
            Wearable("chest_patrol", "巡逻胸挂", WearableSlot.ChestRig, ItemQuality.Green, 3, 2, 5, 2, "加宽的前襟配有独立巡逻袋。"),
            Wearable("chest_modular", "模块胸挂", WearableSlot.ChestRig, ItemQuality.Blue, 3, 3, 7, 2, "模块织带可固定多组收纳袋。"),
            Wearable("bag_sling", "轻便挎包", WearableSlot.Backpack, ItemQuality.White, 2, 2, 4, 3, "单肩斜挎的小包，取物方便。"),
            Wearable("bag_hiking", "徒步背包", WearableSlot.Backpack, ItemQuality.Green, 2, 3, 5, 4, "带侧袋的徒步包，可分区存放物品。"),
            Wearable("bag_expedition", "远行背包", WearableSlot.Backpack, ItemQuality.Blue, 3, 4, 5, 6, "高背包身带顶袋，适合远行。"),
            Wearable("armor_duty", "勤务背心", WearableSlot.Armor, ItemQuality.White, 2, 2, 0, 0, "轻型勤务防护背心。", 1),
            Wearable("armor_patrol", "巡防护甲", WearableSlot.Armor, ItemQuality.Green, 2, 3, 0, 0, "前后护片覆盖躯干。", 3),
            Wearable("armor_heavy", "重装护甲", WearableSlot.Armor, ItemQuality.Blue, 3, 3, 0, 0, "宽大的护片覆盖躯干与肩侧。", 5)
        });
        static readonly IReadOnlyDictionary<string, ItemData> byId =
            All.ToDictionary(item => item.Id, StringComparer.Ordinal);

        public static bool TryGet(string id, out ItemData item)
        {
            item = null;
            return id != null && byId.TryGetValue(id, out item);
        }

        public static ItemData Get(string id)
        {
            if (TryGet(id, out var item)) return item;
            throw new InvalidOperationException($"Unknown loot item '{id}'.");
        }
    }
}
