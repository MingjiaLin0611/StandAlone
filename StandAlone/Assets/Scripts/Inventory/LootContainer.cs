using UnityEngine;

namespace Nightfall
{
    public sealed class LootContainer : MonoBehaviour
    {
        public string displayName = "物资箱";
        [Range(0, LootContents.GroupCount - 1)] public int group;

        [Tooltip("按搜索顺序填写物品目录中的 ID。留空时使用原有分组。")]
        [SerializeField] string[] itemIds = System.Array.Empty<string>();

        [SerializeField] bool allowsRestrictedLoot;
        [SerializeField] bool humanoid;

        public LootContents Contents { get; private set; }
        public GridInventory Grid => Contents?.Grid;
        public SearchQueue Search => Contents?.Search;

        void Awake() => Initialize();

        internal void SetContents(string title, LootContents contents)
        {
            displayName = title;
            Contents = contents;
        }

        public void Initialize()
        {
            if (Contents == null)
                Contents = humanoid ? LootContents.CreateHumanoid(itemIds, allowsRestrictedLoot) :
                    LootContents.Create(group, itemIds, allowsRestrictedLoot);
        }
    }
}
