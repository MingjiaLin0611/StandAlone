using System;
using UnityEngine;

namespace Nightfall
{
    [DisallowMultipleComponent]
    public sealed class CharacterWearables : MonoBehaviour
    {
        [SerializeField] Transform chestRig, armor, backpack, helmet;
        readonly GridItem[] displayed = new GridItem[WearableLoadout.SlotCount];
        readonly GameObject[] models = new GameObject[WearableLoadout.SlotCount];
        bool fitted;
        Vector3 modelScale = Vector3.one;
        float armorDepthOffset;
        float modelHeightOffset;
        static readonly Func<string, GameObject> ResourceModel = Resources.Load<GameObject>;

        public bool HasMounts => chestRig && armor && backpack && helmet;

        // The prepared character frame faces +Z, even when the imported bone axes differ.
        public static CharacterWearables Ensure(Animator animator, Transform character)
        {
            var view = animator.GetComponent<CharacterWearables>();
            if (!view) view = animator.gameObject.AddComponent<CharacterWearables>();
            if (view.fitted) return view;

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
            // The authored shoulder bridges crest 30 cm above the mounts. Fit them
            // in the rest pose, before locomotion and hand IK rotate the shoulders.
            float rise = character.InverseTransformPoint(shoulders).y - character.InverseTransformPoint(center).y;
            float front = block ? .115f : .155f;
            float back = block ? -.10f : -.115f;
            // Detailed Saki's hip joint sits high in the skirt. Lower the bib
            // and waist panel while keeping the shoulder bridge on the clavicle.
            view.modelHeightOffset = block ? 0f : -.105f;
            view.modelScale = new Vector3(1, (rise - view.modelHeightOffset + (block ? .09f : .016f)) / .30f, (front - back) / .215f);
            view.armorDepthOffset = front - .115f * view.modelScale.z;
            view.fitted = true;
            if (!view.chestRig) view.chestRig = Mount("Chest rig mount", front);
            if (!view.armor) view.armor = Mount("Armor mount", 0f);
            if (!view.backpack) view.backpack = Mount("Backpack mount", back);
            if (!view.helmet)
            {
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                view.helmet = head.Find("Helmet mount");
                if (!view.helmet)
                {
                    view.helmet = new GameObject("Helmet mount").transform;
                    view.helmet.SetParent(head, false);
                }
            }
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
            WearableSlot.Helmet => helmet,
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };

        public void Refresh(WearableLoadout loadout, bool firstPerson, Func<string, GameObject> loadModel = null)
        {
            for (int i = 0; i < displayed.Length; i++)
            {
                var slot = (WearableSlot)i;
                RefreshSlot(slot, loadout.Get(slot), firstPerson, loadModel);
            }
        }

        internal void Refresh(HumanoidLoot body)
        {
            for (int i = 0; i < displayed.Length; i++)
            {
                var slot = (WearableSlot)i;
                RefreshSlot(slot, body.Worn(slot), false, ResourceModel);
            }
        }

        void RefreshSlot(WearableSlot slot, GridItem item, bool firstPerson, Func<string, GameObject> loadModel)
        {
            int i = (int)slot;
            var mount = MountFor(slot);
            if (mount.gameObject.activeSelf == firstPerson) mount.gameObject.SetActive(!firstPerson);
            if (item == displayed[i]) return;
            displayed[i] = item;
            if (models[i])
            {
                models[i].SetActive(false);
                Destroy(models[i]);
                models[i] = null;
            }
            if (string.IsNullOrEmpty(item?.Data.ModelPath)) return;
            var prefab = (loadModel ?? ResourceModel)(item.Data.ModelPath);
            if (!prefab) return;
            var model = Instantiate(prefab, mount, false);
            if (slot != WearableSlot.Helmet)
            {
                model.transform.localScale = Vector3.Scale(model.transform.localScale, modelScale);
                model.transform.localPosition += Vector3.up * modelHeightOffset;
            }
            if (slot == WearableSlot.Armor)
                model.transform.localPosition += Vector3.forward * armorDepthOffset;
            models[i] = model;
        }
    }
}
