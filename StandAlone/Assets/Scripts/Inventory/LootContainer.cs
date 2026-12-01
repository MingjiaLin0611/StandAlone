using UnityEngine;

namespace Nightfall
{
    public sealed class LootContainer : MonoBehaviour
    {
        public string displayName = "物资箱";
        [Range(0, LootContents.GroupCount - 1)] public int group;

        [Tooltip("固定补给按此顺序生成；随机物资箱从这些 ID 中抽取。留空的随机箱使用旧港通用池。")]
        [SerializeField] string[] itemIds = System.Array.Empty<string>();

        [SerializeField] bool allowsRestrictedLoot;
        [SerializeField] bool humanoid;
        public bool randomizeLoot;
        static readonly System.Random random = new System.Random();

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
                    randomizeLoot ? LootContents.Roll(itemIds, allowsRestrictedLoot, random) :
                    LootContents.Create(group, itemIds, allowsRestrictedLoot);
        }
    }
}
