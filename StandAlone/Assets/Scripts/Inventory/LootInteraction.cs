using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nightfall
{
    [DefaultExecutionOrder(-50)]
    public sealed class LootInteraction : MonoBehaviour
    {
        public SceneView view;
        public InventoryWindow Window {get;private set;}
        public bool IsOpen=>Window!=null && Window.IsOpen;
        public bool ConsumedThisFrame=>consumedFrame==Time.frameCount;
        AudioSource interactionAudio;
        bool fabric;
        int consumedFrame=-1;
        Canvas promptCanvas;
        Text prompt, itemName;
        readonly RaycastHit[] focusHits = new RaycastHit[16];
        void Start()
        {
            interactionAudio = GameplayFoley.Speaker(gameObject, false);
            Window=new InventoryWindow(InventorySession.Backpack,Close,
                dropWearable: view.player ? slot => GroundEquipmentDrop.TryDrop(this, slot) : null);
            Window.ItemHandled += SceneFlow.InventoryChanged;
            Window.ItemHandled += () => GameplayFoley.Play(interactionAudio, "ItemSet", .22f);
            promptCanvas=Ui.Canvas("Loot interaction prompt",5);
            prompt=Ui.Label(promptCanvas.transform,"",new Vector2(.2f,.29f),new Vector2(.8f,.37f),24,Ui.Paper,TextAnchor.MiddleCenter);
            itemName=Ui.Label(promptCanvas.transform,"",new Vector2(.18f,.505f),new Vector2(.82f,.575f),28,Ui.Paper,TextAnchor.MiddleCenter);
            itemName.name="地面装备名称";
            AddOutline(itemName);
            AddOutline(prompt);
        }
        static void AddOutline(Text label)
        {
            var outline=label.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color(0,0,0,.9f);
            outline.effectDistance=new Vector2(1,-1);
        }
        LootContainer FocusedContainer()
        {
            if (!view.player) return null;
            bool overview = view.hideout && !view.hideout.IsFirstPerson;
            if (!overview && !view.player.InputEnabled) return null;
            var camera = Camera.main;
            if (!camera) return null;
            var ray = Cursor.visible && Cursor.lockState != CursorLockMode.Locked && Mouse.current != null
                ? camera.ScreenPointToRay(Mouse.current.position.ReadValue())
                : camera.ViewportPointToRay(new Vector3(.5f,.5f,0f));
            var eye = view.player.view.transform.position;
            const float reach = 2.8f;
            float distance = Vector3.Distance(eye,ray.origin) + reach;
            var hits = focusHits;
            int count = Physics.RaycastNonAlloc(ray,hits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            if (count == hits.Length)
            {
                hits = Physics.RaycastAll(ray,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
                count = hits.Length;
            }
            int nearest = -1;
            for (int i = 0; i < count; i++)
            {
                var collider = hits[i].collider;
                if (collider.transform.IsChildOf(view.player.transform)) continue;
                if (collider.isTrigger && !collider.GetComponentInParent<LootContainer>()) continue;
                if (nearest < 0 || hits[i].distance < hits[nearest].distance) nearest = i;
            }
            if (nearest < 0 || Vector3.Distance(eye,hits[nearest].point) > reach) return null;
            return hits[nearest].collider.GetComponentInParent<LootContainer>();
        }
        public bool TryOpenFocusedContainer()
        {
            if(!CanOpen())return false;
            var box=FocusedContainer();if(!box)return false;
            Open(box);return true;
        }
        public void OpenBackpack()
        {
            if(CanOpen())Open(null);
        }
        bool CanOpen() => Window != null && !IsOpen && !view.IsPaused && !view.InventoryOpen &&
            !(SceneFlow.Instance && SceneFlow.Instance.IsLoading);

        public bool TryOpenHideoutStorage(HideoutFacilityView facility)
        {
            if (!CanOpen() || !facility || !facility.isActiveAndEnabled || !view.hideout ||
                facility.gameObject.scene != gameObject.scene) return false;
            string slot = facility.FacilityId;
            var contents = InventorySession.HideoutStorage.GetContents(slot, facility.Level);
            if (contents == null) return false;
            string hint = slot == "Freezer" ? "仅存放食品和饮品" : "可存放各类物品";
            Window.ShowStorage(contents, facility.DisplayName, hint,
                view.player ? view.player.GetComponent<PlayerWeapon>() : null);
            EnterWindow(false);
            return true;
        }

        void Open(LootContainer container)
        {
            Window.Show(container, view.player ? view.player.GetComponent<PlayerWeapon>() : null);
            EnterWindow(!container || container.Contents?.Humanoid != null);
        }
        void EnterWindow(bool useFabricSound)
        {
            fabric = useFabricSound;
            GameplayFoley.Play(interactionAudio, fabric ? "ZipOpen" : "LatchOpen", .40f);
            view.SetInventoryOpen(true);
            consumedFrame = Time.frameCount;
            prompt.text = "";
            itemName.text = "";
        }
        public void Close()
        {
            if(!IsOpen)return;
            GameplayFoley.Play(interactionAudio, fabric ? "ZipClose" : "LatchClose", .32f);
            Window.Hide();view.SetInventoryOpen(false);consumedFrame=Time.frameCount;
        }
        void Update()
        {
            if(SceneFlow.Instance && SceneFlow.Instance.IsLoading){prompt.text="";itemName.text="";return;}
            var k=Keyboard.current;
            if(IsOpen)
            {
                if(k!=null && k.escapeKey.wasPressedThisFrame)
                {if(!Window.CancelSelection())Close();consumedFrame=Time.frameCount;return;}
                if(k!=null && k.tabKey.wasPressedThisFrame){Close();return;}
                if(Application.isFocused)Window.Tick(Time.unscaledDeltaTime);
                return;
            }
            prompt.text="";
            itemName.text="";
            if(view.IsPaused || view.InventoryOpen)return;
            if(k!=null && k.tabKey.wasPressedThisFrame){OpenBackpack();return;}
            var box=FocusedContainer();
            if(box)
            {
                var item = box.TryGetComponent<GroundEquipmentDrop>(out var drop) ? drop.Item : null;
                if (item != null)
                {
                    itemName.text = item.Data.Name;
                    itemName.color = InventoryWindow.QualityColor(item.Data.Quality);
                    prompt.text = "[F] 取回装备";
                }
                else prompt.text="[F] 搜索  /  "+box.displayName;
                if(k!=null && k.fKey.wasPressedThisFrame)Open(box);
            }
        }
        void OnDestroy(){Window?.Dispose();if(promptCanvas)Destroy(promptCanvas.gameObject);}
    }
}
