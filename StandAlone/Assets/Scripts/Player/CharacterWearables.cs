using System;
using UnityEngine;

namespace Nightfall
{
    [DisallowMultipleComponent]
    public sealed class CharacterWearables : MonoBehaviour
    {
        [SerializeField] Transform chestRig, armor, backpack;
        readonly GridItem[] displayed = new GridItem[3];
        readonly GameObject[] models = new GameObject[3];
        static readonly Func<string, GameObject> ResourceModel = Resources.Load<GameObject>;

        public bool HasMounts => chestRig && armor && backpack;

        // The prepared character frame faces +Z, even when the imported bone axes differ.
        public static CharacterWearables Ensure(Animator animator, Transform character)
        {
            var view = animator.GetComponent<CharacterWearables>();
            if (!view) view = animator.gameObject.AddComponent<CharacterWearables>();
            if (view.HasMounts) return view;

            bool block = animator.GetComponent<BlockCharacterRig>();
            var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            // Saki's full rectangular torso is skinned to the spine.
            var parent = block || !chest ? spine : chest;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var shoulders = (left.position + right.position) * .5f;
            var center = Vector3.Lerp(hips.position, shoulders, block ? .57f : .64f);
            if (!view.chestRig) view.chestRig = Mount("Chest rig mount", block ? .115f : .155f);
            if (!view.armor) view.armor = Mount("Armor mount", 0f);
            if (!view.backpack) view.backpack = Mount("Backpack mount", block ? -.10f : -.115f);
            return view;

            Transform Mount(string name, float depth)
            {
                var previous = parent.Find(name);
                if (previous) return previous;
                var mount = new GameObject(name).transform;
                mount.SetParent(character, false);
                mount.position = center + character.TransformVector(Vector3.forward * depth);
                mount.SetParent(parent, true);
                return mount;
            }
        }

        public Transform MountFor(WearableSlot slot) => slot switch
        {
            WearableSlot.ChestRig => chestRig,
            WearableSlot.Armor => armor,
            WearableSlot.Backpack => backpack,
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };

        public void Refresh(WearableLoadout loadout, bool firstPerson, Func<string, GameObject> loadModel = null)
        {
            for (int i = 0; i < displayed.Length; i++)
            {
                var slot = (WearableSlot)i;
                var mount = MountFor(slot);
                if (mount.gameObject.activeSelf == firstPerson) mount.gameObject.SetActive(!firstPerson);
                var item = loadout.Get(slot);
                if (item == displayed[i]) continue;
                displayed[i] = item;
                if (models[i])
                {
                    models[i].SetActive(false);
                    Destroy(models[i]);
                    models[i] = null;
                }
                if (string.IsNullOrEmpty(item?.Data.ModelPath)) continue;
                var prefab = (loadModel ?? ResourceModel)(item.Data.ModelPath);
                if (prefab) models[i] = Instantiate(prefab, mount, false);
            }
        }
    }
}
