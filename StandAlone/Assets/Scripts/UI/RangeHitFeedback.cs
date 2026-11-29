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
        RectTransform bodyMark, headMark;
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
            bodyMark = Ui.Rect("Body hit", root, center, center);
            headMark = Ui.Rect("Head hit", root, center, center);
            headMark.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                var rotation = Quaternion.Euler(0, 0, 45 + i * 90);
                AddStroke(bodyMark, rotation, 0);
                AddStroke(headMark, rotation, -2.5f);
                AddStroke(headMark, rotation, 2.5f);
            }
        }

        static void AddStroke(RectTransform parent, Quaternion rotation, float offset)
        {
            var center = Vector2.one * .5f;
            var stroke = Ui.Panel(parent, center, center, Color.white);
            stroke.raycastTarget = false;
            stroke.rectTransform.sizeDelta = new Vector2(9, 2);
            stroke.rectTransform.localRotation = rotation;
            stroke.rectTransform.anchoredPosition = rotation * new Vector3(10, offset);
            var outline = stroke.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, .8f);
            outline.effectDistance = new Vector2(1, -1);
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
            if (!surface.GetComponentInParent<HitPoints>()) return;
            bool headshot = surface.TryGetComponent<BodyHitZone>(out var zone) && zone.region == BodyRegion.Head;
            bodyMark.gameObject.SetActive(!headshot);
            headMark.gameObject.SetActive(headshot);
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
