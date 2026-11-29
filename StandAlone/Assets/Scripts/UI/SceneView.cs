using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nightfall
{
    public sealed class SceneView : MonoBehaviour
    {
        public string sceneKind;
        public FirstPersonMotor player;
        public HideoutCamera hideout;
        public Transform returnPoint;
        public LootInteraction inventory;
        public bool IsPaused => paused;
        public bool InventoryOpen { get; private set; }

        Canvas canvas;
        MainMenuView mainMenu;
        GameObject hud, pausePanel, overviewReturn, reticle;
        Text hint, modeLabel;
        Image aimDot;
        PlayerWeapon weapon;
        static readonly Color ObstructedAim = new Color32(255, 174, 55, 255);
        bool paused;

        void Start()
        {
            canvas = Ui.Canvas("Interface");
            if (sceneKind == SceneCatalog.MainMenu.Id)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                mainMenu = new MainMenuView(canvas.transform,
                    enterHideout: () => SceneFlow.Instance.Load(SceneCatalog.Hideout.Id),
                    openBackpack: () => inventory.OpenBackpack(),
                    startAction: () => SceneFlow.Instance.Load(SceneCatalog.TestMap.Id),
                    enterRange: () => SceneFlow.Instance.Load(SceneCatalog.Range.Id),
                    quit: () => Application.Quit());
            }
            else
            {
                BuildHud();
                if (!hideout) player.SetInputEnabled(true);
            }
        }

        void BuildHud()
        {
            var root = Ui.Rect("HUD", canvas.transform, Vector2.zero, Vector2.one);
            hud = root.gameObject;
            var location = Ui.Panel(root, new Vector2(.025f, .89f), new Vector2(.19f, .962f), Ui.Ink);
            Ui.Label(location.transform, SceneCatalog.Find(sceneKind)?.DisplayName ?? sceneKind, new Vector2(.095f, 0), new Vector2(.95f, 1), 25);
            var controls = Ui.Panel(root, new Vector2(.025f, .035f), new Vector2(.46f, .097f), Ui.Ink);
            hint = Ui.Label(controls.transform, "", new Vector2(.035f, 0), new Vector2(.975f, 1), 19);
            if (hideout)
            {
                var button = Ui.Button(root, "切换视角 [V]", new Vector2(.78f, .89f), new Vector2(.975f, .962f),
                    () => hideout.SetFirstPerson(!hideout.IsFirstPerson));
                modeLabel = button.GetComponentInChildren<Text>();
                overviewReturn = Ui.Button(root, "返回主菜单", new Vector2(.78f, .803f), new Vector2(.975f, .875f),
                    () => SceneFlow.Instance.Load(SceneCatalog.MainMenu.Id)).gameObject;
            }

            weapon = player.GetComponent<PlayerWeapon>();
            var aim = Ui.Panel(root, Vector2.one * .5f, Vector2.one * .5f, Color.black);
            aim.name = "Aim reticle";
            aim.rectTransform.sizeDelta = new Vector2(6, 6);
            aim.raycastTarget = false;
            aimDot = Ui.Panel(aim.transform, Vector2.one * .2f, Vector2.one * .8f, Color.white);
            aimDot.name = "Aim dot";
            aimDot.raycastTarget = false;
            reticle = aim.gameObject;

            var veil = Ui.Panel(canvas.transform, Vector2.zero, Vector2.one, new Color(0, 0, 0, .62f));
            pausePanel = veil.gameObject;
            var dialog = Ui.Panel(veil.transform, new Vector2(.32f, .19f), new Vector2(.68f, .81f), Ui.Ink).transform;
            Ui.Label(dialog, "已暂停", new Vector2(.09f, .72f), new Vector2(.91f, .91f), 44);
            Ui.Panel(dialog, new Vector2(.09f, .677f), new Vector2(.91f, .68f), Ui.Line);
            Ui.Label(dialog, "WASD 移动    Shift 奔跑    Ctrl 静步\nC 蹲起    Q / E 探头    Tab 背包\nEnter 切换人称    点按右键开关镜，第三人称长按肩射",
                new Vector2(.09f, .51f), new Vector2(.93f, .67f), 19, Ui.Muted);
            var shoes = Ui.Button(dialog, "脚步音色", new Vector2(.09f, .40f), new Vector2(.91f, .50f), null);
            var shoeLabel = shoes.GetComponentInChildren<Text>();
            void ShowShoes() => shoeLabel.text = GameplayFoley.HighHeels ? "脚步音色　高跟鞋" : "脚步音色　普通鞋";
            ShowShoes();
            shoes.onClick.AddListener(() => { GameplayFoley.ToggleShoes(); ShowShoes(); });
            Ui.Button(dialog, "继续", new Vector2(.09f, .265f), new Vector2(.91f, .395f),
                () => SetPause(false), true);
            Ui.Button(dialog, "返回主菜单", new Vector2(.09f, .095f), new Vector2(.91f, .225f),
                () => SceneFlow.Instance.Load(SceneCatalog.MainMenu.Id));
            pausePanel.SetActive(false);
        }

        public void SetPause(bool value)
        {
            paused = value;
            hud.SetActive(!value);
            pausePanel.SetActive(value);
            ApplyInputState();
        }

        public void SetInventoryOpen(bool value)
        {
            InventoryOpen = value;
            if (canvas) canvas.gameObject.SetActive(!value);
            if (UnityEngine.EventSystems.EventSystem.current)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            ApplyInputState();
        }

        void ApplyInputState()
        {
            bool blocked = paused || InventoryOpen;
            if (hideout) hideout.SetPaused(blocked);
            else if (player) player.SetInputEnabled(!blocked);
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void Update()
        {
            if (SceneFlow.Instance && SceneFlow.Instance.IsLoading) return;
            if (InventoryOpen || (inventory && inventory.ConsumedThisFrame)) return;
            var keyboard = Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            if (mainMenu != null)
            {
                mainMenu.Refresh(escape);
                return;
            }

            if (escape) SetPause(!paused);
            if (paused) return;
            if (hideout)
            {
                bool inRoom = hideout.IsFirstPerson;
                hint.text = inRoom ? "Enter 切换人称    V 总览    Tab 背包" : "右键旋转    滚轮缩放    Tab 背包    Esc 菜单";
                modeLabel.text = inRoom ? "房间总览 [V]" : "进入房间 [V]";
                overviewReturn.SetActive(!inRoom);
                return;
            }

            if (sceneKind == SceneCatalog.Range.Id)
            {
                hint.text = "右键 开镜    R 换弹    Esc 菜单";
                return;
            }
            bool near = returnPoint && Vector3.Distance(player.transform.position, returnPoint.position) < 2.4f;
            hint.text = near ? "已到达返回点    F 返回主菜单" : "Enter 切换人称    F 搜索    Tab 背包    Esc 菜单";
            if (near && keyboard != null && keyboard.fKey.wasPressedThisFrame)
                SceneFlow.Instance.Load(SceneCatalog.MainMenu.Id);
        }

        void LateUpdate()
        {
            if (!hud || !hud.activeInHierarchy) return;
            bool showReticle = (!hideout || hideout.IsFirstPerson) && (!weapon || !weapon.IsAiming);
            if (reticle.activeSelf != showReticle) reticle.SetActive(showReticle);
            if (showReticle) aimDot.color = weapon && weapon.AimBlocked ? ObstructedAim : Color.white;
        }

        void OnDestroy()
        {
            if (canvas) Destroy(canvas.gameObject);
        }
    }
}
