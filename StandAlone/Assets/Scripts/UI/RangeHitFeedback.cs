using UnityEngine;
using UnityEngine.UI;

namespace Nightfall
{
    [RequireComponent(typeof(PlayerWeapon), typeof(AudioSource))]
    public sealed class RangeHitFeedback : MonoBehaviour
    {
        public AudioClip hitClick;
        PlayerWeapon weapon;
        AudioSource speaker;
        Canvas canvas;
        CanvasGroup marker;
        float remaining;
        const float Lifetime = .15f;

        void Awake()
        {
            weapon = GetComponent<PlayerWeapon>();
            speaker = GetComponent<AudioSource>();
            canvas = Ui.Canvas("Target hit feedback", 2);
            var center = Vector2.one * .5f;
            var root = Ui.Rect("Hit marker", canvas.transform, center, center);
            marker = root.gameObject.AddComponent<CanvasGroup>();
            marker.blocksRaycasts = false;
            marker.alpha = 0;
            for (int i = 0; i < 4; i++)
            {
                var rotation = Quaternion.Euler(0, 0, 45 + i * 90);
                var stroke = Ui.Panel(root, center, center, Color.white);
                stroke.raycastTarget = false;
                stroke.rectTransform.sizeDelta = new Vector2(9, 2);
                stroke.rectTransform.localRotation = rotation;
                stroke.rectTransform.anchoredPosition = rotation * (Vector3.right * 10);
                var outline = stroke.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0, 0, 0, .8f);
                outline.effectDistance = new Vector2(1, -1);
            }
        }

        void OnEnable() => weapon.SurfaceHit += OnHit;
        void OnDisable()
        {
            weapon.SurfaceHit -= OnHit;
            remaining = 0;
            if (marker) marker.alpha = 0;
        }

        void OnHit(Collider surface)
        {
            if (!surface.TryGetComponent<RangeTarget>(out _)) return;
            remaining = Lifetime;
            marker.alpha = 1;
            speaker.PlayOneShot(hitClick, .7f);
        }

        void LateUpdate()
        {
            if (!weapon.motor.InputEnabled) remaining = 0;
            marker.alpha = Mathf.Clamp01(remaining / .10f);
            remaining = Mathf.Max(0, remaining - Time.deltaTime);
        }

        void OnDestroy() { if (canvas) Destroy(canvas.gameObject); }
    }
}
