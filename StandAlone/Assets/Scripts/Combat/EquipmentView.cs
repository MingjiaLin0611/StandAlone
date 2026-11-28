using UnityEngine;

namespace Nightfall
{
    // One adapter per visual equipment rig. PlayerWeapon owns the selected adapter.
    public abstract class EquipmentView : MonoBehaviour, IEquipmentFraming
    {
        [SerializeField] FirstPersonFramingSettings framing = new();

        public abstract bool Paused { get; set; }
        public abstract Vector3 SightPosition { get; }
        // Translate the shared weapon/hand mount so the sight line crosses the camera centre.
        protected static Vector3 CentreSight(Vector3 mountLocalSight, float depth)
            => new(-mountLocalSight.x, -mountLocalSight.y, depth);
        public abstract float ReloadViewWeight { get; }
        public virtual float ShotViewWeight => 0;
        public virtual bool AnimatesShotPose => false;
        public virtual Vector3 UnrecoiledPoint(Vector3 renderedPoint) => renderedPoint;
        public abstract float PlayHolster();
        public abstract float PlayDraw();
        public abstract float PlayFirstDraw();
        public virtual void FinishDraw() { }
        public abstract void PlayShot(bool lastRound);
        public abstract float ReloadDuration(bool empty);
        public abstract void PlayReload(bool empty);

        public virtual Pose SampleFirstPersonFrame(Vector3 pivot, float stride, float step, float movement, float reload)
            => framing.Sample(pivot, stride, step, movement, reload);
    }
}
