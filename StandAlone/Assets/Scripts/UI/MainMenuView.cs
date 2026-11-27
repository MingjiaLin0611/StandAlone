using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Nightfall
{
    internal sealed class MainMenuView
    {
        readonly GameObject menu;
        readonly GameObject selection;
        readonly RawImage portPhoto;

        public MainMenuView(Transform root, UnityAction enterHideout, UnityAction openBackpack,
            UnityAction startAction, UnityAction enterRange, UnityAction quit)
        {
            var rail = Ui.Panel(root, Vector2.zero, new Vector2(.315f, 1), Ui.Ink).transform;
            menu = rail.gameObject;
            Ui.Label(rail, "N I G H T F A L L", new Vector2(.12f, .805f), new Vector2(.9f, .87f), 20, Ui.Muted);
            Ui.Label(rail, "夜 航", new Vector2(.115f, .64f), new Vector2(.9f, .815f), 78);
            Ui.Panel(rail, new Vector2(.12f, .58f), new Vector2(.88f, .582f), Ui.Line);
            Ui.Button(rail, "选择行动区域", new Vector2(.12f, .445f), new Vector2(.88f, .53f),
                () => ShowMap(true), true);
            Ui.Button(rail, SceneCatalog.Hideout.DisplayName, new Vector2(.12f, .34f), new Vector2(.88f, .425f),
                enterHideout);
            Ui.Button(rail, "背包 [Tab]", new Vector2(.12f, .235f), new Vector2(.88f, .32f),
                openBackpack);
            Ui.Button(rail, "退出游戏", new Vector2(.12f, .13f), new Vector2(.88f, .215f),
                quit);

            var veil = Ui.Panel(root, Vector2.zero, Vector2.one, new Color(0, 0, 0, .72f));
            selection = veil.gameObject;
            var card = Ui.Panel(veil.transform, new Vector2(.08f, .16f), new Vector2(.92f, .84f), Ui.Ink).transform;
            portPhoto = Ui.Rect("Port aerial photograph", card, new Vector2(0, .09f), new Vector2(.57f, 1))
                .gameObject.AddComponent<RawImage>();
            portPhoto.texture = Resources.Load<Texture2D>("PortReference");
            portPhoto.raycastTarget = false;
            Ui.Label(card, "迈阿密港 · 实景参考", new Vector2(.02f, .005f), new Vector2(.55f, .085f), 16, Ui.Muted);

            Ui.Label(card, "选择行动区域", new Vector2(.61f, .81f), new Vector2(.96f, .91f), 21, Ui.Muted);
            Ui.Label(card, SceneCatalog.TestMap.DisplayName, new Vector2(.608f, .63f), new Vector2(.96f, .82f), 54);
            Ui.Panel(card, new Vector2(.61f, .597f), new Vector2(.96f, .6f), Ui.Line);
            Ui.Label(card, "在港区寻找 6 个物资箱。按 F 搜索物资，沿路标抵达返回点后可带回背包。", new Vector2(.61f, .365f), new Vector2(.95f, .56f), 22);
            Ui.Button(card, "开始行动", new Vector2(.61f, .225f), new Vector2(.96f, .34f),
                startAction, true);
            Ui.Button(card, "进入靶场", new Vector2(.61f, .075f), new Vector2(.835f, .19f), enterRange);
            Ui.Button(card, "返回", new Vector2(.85f, .075f), new Vector2(.96f, .19f), () => ShowMap(false));
            selection.SetActive(false);
        }

        public void Refresh(bool backPressed)
        {
            if (backPressed) ShowMap(false);
            if (selection.activeSelf) FitPortPhoto();
        }

        void ShowMap(bool value)
        {
            selection.SetActive(value);
            menu.SetActive(!value);
        }

        // Cover the preview without stretching the aerial photograph as the viewport resizes.
        void FitPortPhoto()
        {
            if (!portPhoto.texture) return;
            var rect = portPhoto.rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return;
            float aspectRatio = (rect.width / rect.height) / ((float)portPhoto.texture.width / portPhoto.texture.height);
            float width = Mathf.Min(1, aspectRatio);
            float height = Mathf.Min(1, 1 / aspectRatio);
            portPhoto.uvRect = new Rect((1 - width) / 2, (1 - height) / 2, width, height);
        }
    }
}
