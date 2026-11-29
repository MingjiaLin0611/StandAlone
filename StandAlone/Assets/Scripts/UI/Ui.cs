using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Nightfall
{
    public static class Ui
    {
        public static readonly Color Ink = new Color32(19, 19, 19, 247);
        public static readonly Color Surface = new Color32(47, 47, 47, 255);
        public static readonly Color Line = new Color32(83, 83, 83, 255);
        public static readonly Color Muted = new Color32(185, 185, 185, 255);
        public static readonly Color Paper = new Color32(243, 243, 243, 255);
        public static readonly Color Accent = Color.white;

        static Font font;

        public static Canvas Canvas(string name, int order = 0)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .5f;
            if (!Object.FindFirstObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Image Panel(Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var image = Rect("Panel", parent, min, max).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Label(Transform parent, string text, Vector2 min, Vector2 max, int size = 24,
            Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            if (!font) font = Resources.Load<Font>("NotoSansCJKsc-Regular");
            var label = Rect(text, parent, min, max).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color ?? Paper;
            label.alignment = align;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        public static Button Button(Transform parent, string text, Vector2 min, Vector2 max,
            UnityEngine.Events.UnityAction action, bool primary = false)
        {
            var image = Panel(parent, min, max, Color.white);
            image.name = text;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = primary ? Paper : Surface;
            colors.highlightedColor = primary ? Color.white : Line;
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = primary ? Muted : new Color32(64, 64, 64, 255);
            colors.fadeDuration = 0;
            button.colors = colors;

            Label(image.transform, text, new Vector2(.075f, 0), new Vector2(.94f, 1),
                24, primary ? Color.black : Paper);
            if (action != null) button.onClick.AddListener(action);
            return button;
        }
    }
}
