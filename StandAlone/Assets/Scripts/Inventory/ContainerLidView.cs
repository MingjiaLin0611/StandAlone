using UnityEngine;

namespace Nightfall
{
    [DisallowMultipleComponent]
    public sealed class ContainerLidView : MonoBehaviour
    {
        [SerializeField] Vector3 openEuler;
        [SerializeField] Vector3 openOffset;
        const float TravelSeconds = .42f;
        Quaternion closedRotation;
        Vector3 closedPosition;
        float target;

        public float Openness { get; private set; }

        public void Configure(Vector3 openEuler, Vector3 openOffset = default)
        {
            this.openEuler = openEuler;
            this.openOffset = openOffset;
        }

        void Awake()
        {
            closedRotation = transform.localRotation;
            closedPosition = transform.localPosition;
        }

        public void SetOpen(bool open) => target = open ? 1f : 0f;

        void Update()
        {
            if (Openness == target) return;
            Openness = Mathf.MoveTowards(Openness, target, Time.unscaledDeltaTime / TravelSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, Openness);
            transform.localPosition = closedPosition + openOffset * eased;
            transform.localRotation = closedRotation * Quaternion.SlerpUnclamped(
                Quaternion.identity, Quaternion.Euler(openEuler), eased);
        }

        void OnDisable()
        {
            target = Openness = 0f;
            transform.SetLocalPositionAndRotation(closedPosition, closedRotation);
        }
    }
}
