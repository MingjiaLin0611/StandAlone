using UnityEngine;

namespace Nightfall
{
    [DisallowMultipleComponent]
    public class HitPoints : MonoBehaviour
    {
        HitPointState state;
        AudioSource hurtAudio;
        protected virtual void Awake() => state = new HitPointState(TryGetComponent<FirstPersonMotor>(out _) ? 10000f : 100f);
        public float Current => state.Current;
        protected virtual GridItem Armor => InventorySession.Equipment.Get(WearableSlot.Armor);

        internal void ApplyWeaponHit(RaycastHit hit, float damage, int roundLevel)
        {
            float multiplier = 1f;
            if (hit.collider.TryGetComponent<BodyHitZone>(out var zone))
                multiplier = BodyHitZone.Multiplier(zone.region);
            else if (hit.collider is CharacterController controller)
            {
                var local = controller.transform.InverseTransformPoint(hit.point) - controller.center;
                float height = local.y / controller.height + .5f;
                var region = height >= .83f ? BodyRegion.Head :
                    height < .48f || Mathf.Abs(local.x) > controller.radius * .77f ? BodyRegion.Limb : BodyRegion.Chest;
                multiplier = BodyHitZone.Multiplier(region);
            }
            ApplyHit(damage * multiplier, roundLevel);
            if (TryGetComponent<FirstPersonMotor>(out _))
            {
                if (!hurtAudio) hurtAudio = GameplayFoley.Speaker(gameObject, false);
                GameplayFoley.Play(hurtAudio, "BodyHit", .43f);
            }
        }

        public void ApplyHit(float damage, int roundLevel) => state.ApplyHit(damage, roundLevel, Armor);
    }
}
