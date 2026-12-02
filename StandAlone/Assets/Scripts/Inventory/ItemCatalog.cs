using System;
using System.Collections.Generic;
using System.Linq;

namespace Nightfall
{
    public enum AmmoFamily { None, Nato556, Soviet762, Hybrid68, Pistol9 }
    public enum WearableSlot { ChestRig, Armor, Backpack, Helmet }
    public enum ItemCategory { Loot, Equipment, Electronics, Food, Drink, Military, Tools, Medical, Household, Machinery, Garden, Collectible, Valuable, Contraband, Ammunition, Weapon }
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
        public readonly ItemCategory Category;
        public readonly bool Restricted;
        public readonly AmmoFamily Family;
        public readonly int AmmoTier;
        public readonly CarriedWeapon Weapon;
        public readonly AmmoFamily MagazineFamily;
        public readonly int MagazineCapacity;
        public string IconPath => Weapon == CarriedWeapon.None ? "LootIcons/" + Id :
            Weapon == CarriedWeapon.M4A1 ? "InventoryPrimaryWeapon" : $"Phase2Weapons/{Weapon}Icon";

        public ItemData(string id,string name,string shortName,ItemQuality quality,int width,int height,string description,
            WearableSlot? slot = null, int storageWidth = 0, int storageHeight = 0, int armorLevel = 0,
            ItemCategory category = ItemCategory.Loot, bool restricted = false,
            AmmoFamily family = AmmoFamily.None, int ammoTier = 0, CarriedWeapon weapon = CarriedWeapon.None,
            AmmoFamily magazineFamily = AmmoFamily.None, int magazineCapacity = 0)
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
            Category = slot.HasValue ? ItemCategory.Equipment : category;
            if (family == AmmoFamily.None ? ammoTier != 0 : ammoTier < 1 || ammoTier > 6)
                throw new ArgumentOutOfRangeException(nameof(ammoTier));
            Family = family;
            AmmoTier = ammoTier;
            Weapon = weapon;
            MagazineFamily = magazineFamily;
            MagazineCapacity = magazineCapacity;
            Restricted = restricted;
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
        static ItemData D(string id,string name,string label,ItemQuality q,int w,int h,string text,
            ItemCategory category, bool restricted = false)
            => new ItemData(id,name,label,q,w,h,text,category: category,restricted: restricted);
        static ItemData Wearable(string id, string name, WearableSlot slot, ItemQuality quality,
            int width, int height, int storageWidth, int storageHeight, string description, int armorLevel = 0)
            => new ItemData(id, name, name, quality, width, height, description, slot, storageWidth, storageHeight, armorLevel);

        public static readonly IReadOnlyList<ItemData> Ammunition = Array.AsReadOnly(CreateAmmunition().ToArray());

        static IEnumerable<ItemData> CreateAmmunition()
        {
            foreach (var (family, idCode, label, caliber, tierCount) in new[] {
                (AmmoFamily.Nato556, "556", "5.56", "5.56×45 mm", 6),
                (AmmoFamily.Soviet762, "762", "7.62", "7.62×39 mm", 6),
                (AmmoFamily.Hybrid68, "68", "6.8", "6.8×51 mm", 6),
                (AmmoFamily.Pistol9, "9", "9 mm", "9 mm", 1) })
            {
                for (int tier = 1; tier <= tierCount; tier++)
                {
                    string name = $"{label}-{tier}级";
                    yield return new ItemData($"ammo_{idCode}_{tier}", name, name,
                        (ItemQuality)(tier - 1), 1, 1, $"{caliber} 弹药盒。游戏弹级 {tier}，每盒 30 发。",
                        category: ItemCategory.Ammunition, family: family, ammoTier: tier);
                }
            }
        }

        public static readonly IReadOnlyList<ItemData> All = Array.AsReadOnly(new[]{
            D("battery","碱性电池","电池",ItemQuality.White,1,1,"一对常见的备用电池。",ItemCategory.Electronics),
            D("tissue","抽纸","抽纸",ItemQuality.White,1,1,"包装略微压扁，但仍然干燥。",ItemCategory.Household),
            D("matches","火柴盒","火柴",ItemQuality.White,1,1,"便宜、轻巧的日常用品。",ItemCategory.Household),
            D("water","瓶装水","饮水",ItemQuality.White,1,2,"尚未开封的饮用水。",ItemCategory.Drink),
            D("can","肉罐头","罐头",ItemQuality.White,1,1,"保质期还很长的午餐肉。",ItemCategory.Food),
            D("bandage","医用绷带","绷带",ItemQuality.Green,1,1,"独立包装的基础医疗耗材。",ItemCategory.Medical),
            D("driver","螺丝刀","工具",ItemQuality.Green,1,2,"手柄上留着维修留下的划痕。",ItemCategory.Tools),
            D("soap","香皂","香皂",ItemQuality.Green,1,1,"藏身处里也需要一点清爽气味。",ItemCategory.Household),
            D("cable","电源线","线材",ItemQuality.Green,2,1,"盘成一圈的通用电源线。",ItemCategory.Electronics),
            D("biscuits","压缩饼干","饼干",ItemQuality.Green,2,1,"耐储存、方便携带的食品。",ItemCategory.Food),
            D("phone","智能手机","手机",ItemQuality.Blue,1,2,"屏幕完好，电量所剩不多。",ItemCategory.Electronics),
            D("powerbank","充电宝","电源",ItemQuality.Blue,1,2,"厚实的便携电源。",ItemCategory.Electronics),
            D("radio","便携收音机","电台",ItemQuality.Blue,2,2,"转动旋钮，或许还能听到消息。",ItemCategory.Electronics),
            D("meter","数字万用表","仪表",ItemQuality.Blue,2,2,"一套保养良好的检测工具。",ItemCategory.Tools),
            D("ssd","固态硬盘","硬盘",ItemQuality.Blue,1,1,"标签上的容量依然清晰。",ItemCategory.Electronics),
            D("gpu","独立显卡","显卡",ItemQuality.Purple,2,3,"双风扇显卡，金手指没有损伤。",ItemCategory.Electronics),
            D("camera","数码相机","相机",ItemQuality.Purple,2,2,"镜头盖和机身都还在。",ItemCategory.Electronics),
            D("explosive","军用炸药","军用物资",ItemQuality.Purple,2,2,"封装的军用物资；本原型仅作为搜刮物品。",ItemCategory.Military),
            D("drill","充电电钻","电钻",ItemQuality.Purple,2,3,"结实的电动工具，附有电池。",ItemCategory.Tools),
            D("nightvision","夜视仪","夜视",ItemQuality.Purple,2,2,"精密光学设备，镜片保护完好。",ItemCategory.Military),
            D("cpu","高性能处理器","CPU",ItemQuality.Gold,1,1,"放在保护盒里的旗舰处理器。",ItemCategory.Electronics),
            D("watch","金色机械表","腕表",ItemQuality.Gold,1,1,"表盘仍在准确走时。",ItemCategory.Valuable),
            D("lens","专业相机镜头","镜头",ItemQuality.Gold,1,2,"镀膜泛着柔和的光泽。",ItemCategory.Electronics),
            D("secure_drive","加密存储器","密盘",ItemQuality.Gold,1,1,"拥有独立密钥接口的存储设备。",ItemCategory.Electronics),
            D("drone","专业无人机","无人机",ItemQuality.Gold,3,2,"折叠机臂后仍然占据不少空间。",ItemCategory.Electronics),
            D("chip","原型计算芯片","芯片",ItemQuality.Red,1,1,"没有公开型号的实验室样品。",ItemCategory.Electronics),
            D("archive","机密数据盘","数据",ItemQuality.Red,1,1,"封条完整，外壳印着编号。",ItemCategory.Electronics),
            D("figure","限定手办","限定手办",ItemQuality.Red,2,3,"保存完好的限量收藏品。",ItemCategory.Collectible),
            D("server","服务器模块","服务器",ItemQuality.Red,2,4,"紧凑的服务器计算单元。",ItemCategory.Electronics),
            D("navigation","精密导航核心","导航核心",ItemQuality.Red,2,2,"装在防震盒中的高精度模块。",ItemCategory.Electronics),
            D("usb", "U 盘", "U 盘", ItemQuality.Green, 1, 1, "外壳上的容量标签已经褪色。", ItemCategory.Electronics),
            D("mouse", "有线鼠标", "有线鼠标", ItemQuality.White, 1, 2, "滚轮还转得动。", ItemCategory.Electronics),
            D("beans", "豆罐头", "豆罐头", ItemQuality.White, 1, 1, "拉环完好，罐身上画着白芸豆。", ItemCategory.Food),
            D("bread", "黑麦面包", "黑麦面包", ItemQuality.White, 2, 1, "纸袋里装着一段结实的面包。", ItemCategory.Food),
            D("juice", "苹果汁", "苹果汁", ItemQuality.Green, 1, 2, "盒角粘着独立包装的吸管。", ItemCategory.Drink),
            D("soda", "汽水", "汽水", ItemQuality.White, 1, 1, "蓝色罐身上结着水珠。", ItemCategory.Drink),
            D("mess_tin", "野战饭盒", "野战饭盒", ItemQuality.Green, 2, 1, "铝制饭盒，折叠把手紧贴盒身。", ItemCategory.Military),
            D("dog_tag", "识别牌", "识别牌", ItemQuality.Green, 1, 1, "两片金属牌挂在同一条珠链上。", ItemCategory.Military),
            D("wrench", "扳手", "扳手", ItemQuality.Green, 1, 2, "开口处磨得发亮。", ItemCategory.Tools),
            D("hex_nut", "六角螺母", "六角螺母", ItemQuality.White, 1, 1, "螺纹干净，棱边发黑。", ItemCategory.Tools),
            D("tape", "医用胶带", "医用胶带", ItemQuality.White, 1, 1, "透气胶带还剩半卷。", ItemCategory.Medical),
            D("gauze", "无菌纱布", "无菌纱布", ItemQuality.Green, 1, 1, "纱布密封在独立包装里。", ItemCategory.Medical),
            D("toothbrush", "牙刷", "牙刷", ItemQuality.White, 1, 2, "新牙刷还套着透明刷头盖。", ItemCategory.Household),
            D("pencil", "木杆铅笔", "木杆铅笔", ItemQuality.White, 1, 2, "笔尾压着一小块橡皮。", ItemCategory.Household),
            D("bearing", "轴承", "轴承", ItemQuality.Blue, 1, 1, "滚珠表面有一层防锈油。", ItemCategory.Machinery),
            D("gear", "齿轮", "齿轮", ItemQuality.Green, 1, 1, "传动齿轮边缘留着油印。", ItemCategory.Machinery),
            D("seeds", "菜种", "菜种", ItemQuality.Green, 1, 1, "纸包上印着播种月份。", ItemCategory.Garden),
            D("trowel", "园艺铲", "园艺铲", ItemQuality.White, 1, 2, "小铲的木柄被磨得光滑。", ItemCategory.Garden),
            D("cards", "扑克牌", "扑克牌", ItemQuality.White, 1, 1, "一副旧港纪念牌。", ItemCategory.Collectible),
            D("medal", "纪念章", "纪念章", ItemQuality.Blue, 1, 1, "丝带上别着一枚旧铜章。", ItemCategory.Collectible, true),
            D("ring", "银戒指", "银戒指", ItemQuality.Purple, 1, 1, "内圈刻着一行微小的字。", ItemCategory.Valuable),
            D("pearl", "珍珠", "珍珠", ItemQuality.Gold, 1, 1, "柔和的珠光下可以看见天然纹路。", ItemCategory.Valuable),
            D("sealed_chip", "封存原型芯片", "封存原型芯片", ItemQuality.Red, 1, 1, "防拆封条完整，标签上只有档案编号。", ItemCategory.Contraband, true),
            D("archive_seal", "绝版密印", "绝版密印", ItemQuality.Gold, 1, 1, "封存档案使用过的编号印章。", ItemCategory.Contraband, true),
            Wearable("chest_canvas", "帆布胸挂", WearableSlot.ChestRig, ItemQuality.White, 2, 2, 3, 2, "前襟缝着两排帆布收纳袋。"),
            Wearable("chest_patrol", "巡逻胸挂", WearableSlot.ChestRig, ItemQuality.Green, 3, 2, 5, 2, "加宽的前襟配有独立巡逻袋。"),
            Wearable("chest_modular", "模块胸挂", WearableSlot.ChestRig, ItemQuality.Blue, 3, 3, 7, 2, "模块织带可固定多组收纳袋。"),
            Wearable("bag_sling", "轻便挎包", WearableSlot.Backpack, ItemQuality.White, 2, 2, 4, 3, "单肩斜挎的小包，取物方便。"),
            Wearable("bag_hiking", "徒步背包", WearableSlot.Backpack, ItemQuality.Green, 2, 3, 5, 4, "带侧袋的徒步包，可分区存放物品。"),
            Wearable("bag_expedition", "远行背包", WearableSlot.Backpack, ItemQuality.Blue, 3, 4, 5, 6, "高背包身带顶袋，适合远行。"),
            Wearable("armor_duty", "勤务背心", WearableSlot.Armor, ItemQuality.White, 2, 2, 0, 0, "轻型勤务防护背心。", 1),
            Wearable("armor_patrol", "巡防护甲", WearableSlot.Armor, ItemQuality.Green, 2, 3, 0, 0, "前后护片覆盖躯干。", 3),
            Wearable("armor_heavy", "重装护甲", WearableSlot.Armor, ItemQuality.Blue, 3, 3, 0, 0, "宽大的护片覆盖躯干与肩侧。", 5)
        }.Concat(Ammunition).Concat(new[]
        {
            WeaponItem("weapon_m4a1", "M4A1", CarriedWeapon.M4A1, AmmoFamily.Nato556, 30),
            WeaponItem("weapon_akmn", "AKMN", CarriedWeapon.Akmn, AmmoFamily.Soviet762, 30),
            WeaponItem("weapon_mcx_spear", "MCX SPEAR", CarriedWeapon.McxSpear, AmmoFamily.Hybrid68, 20),
            WeaponItem("weapon_sidearm", "手枪", CarriedWeapon.Sidearm, AmmoFamily.Pistol9, 12),
            WeaponItem("weapon_knife", "短刀", CarriedWeapon.Knife, AmmoFamily.None, 0),
            D("electronic_parts", "电子零件", "零件", ItemQuality.Green, 1, 1, "分拣过的电子元件，可供合成台使用。", ItemCategory.Electronics),
            D("circuit_board", "电路板", "电路板", ItemQuality.Blue, 1, 1, "调试过的通用电路板，可继续制造电子物品。", ItemCategory.Electronics),
            D("weapon_grip", "勤务握把", "握把", ItemQuality.Green, 1, 1, "藏身处制作的长枪配件。", ItemCategory.Military),
            D("weapon_charm", "港徽挂牌", "挂牌", ItemQuality.Green, 1, 1, "印有旧港徽记的小挂牌，可作为武器装饰。", ItemCategory.Collectible)
        }).ToArray());

        static ItemData WeaponItem(string id, string name, CarriedWeapon weapon, AmmoFamily family, int capacity) =>
            new ItemData(id, name, name, ItemQuality.Green, WeaponLoadout.Columns, WeaponLoadout.Rows,
                "可移入对应武器槽，也可存放于有足够空间的收纳格。", category: ItemCategory.Weapon,
                weapon: weapon, magazineFamily: family, magazineCapacity: capacity);
        static readonly IReadOnlyDictionary<string, ItemData> byId =
            All.ToDictionary(item => item.Id, StringComparer.Ordinal);
        static readonly ItemData[] firearms = All.Where(item => item.MagazineCapacity > 0).ToArray();

        public static ItemData RollFirearm(Random random) => firearms[random.Next(firearms.Length)];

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
