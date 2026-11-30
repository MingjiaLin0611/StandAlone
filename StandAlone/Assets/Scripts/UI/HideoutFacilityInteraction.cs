using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nightfall
{
    // SceneView owns this controller so pause, inventory and station pages share one input decision.
    internal sealed class HideoutFacilityInteraction
    {
        const float Reach = 3.2f;
        readonly SceneView scene;
        readonly HideoutFacilityView[] facilities;
        readonly Text prompt;
        readonly HideoutStationPanel panel;
        HideoutFacilityView focused;
        int previousLevel = -1;

        public HideoutFacilityInteraction(SceneView scene, Transform hud)
        {
            this.scene = scene;
            facilities = Object.FindObjectsByType<HideoutFacilityView>(FindObjectsSortMode.None)
                .Where(f => f.Station != null).ToArray();
            prompt = Ui.Label(hud, "", new Vector2(.21f,.32f), new Vector2(.79f,.41f),
                23, Ui.Paper, TextAnchor.MiddleCenter);
            prompt.name = "Facility prompt";
            prompt.gameObject.AddComponent<Outline>();
            panel = new HideoutStationPanel(scene);
        }

        public bool PageOpen => panel.IsOpen;

        public void UpdatePage()
        {
            var keys = Keyboard.current;
            if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame))
                panel.Close();
            else panel.RefreshConstruction();
        }

        public void UpdateFocus()
        {
            var current = FindTarget();
            if (current != focused || (current && current.Level != previousLevel))
            {
                focused = current;
                previousLevel = current ? current.Level : -1;
                prompt.text = !current ? "" : current.Level == 0
                    ? $"[F]  {current.DisplayName} · 空位" : $"[F]  {current.DisplayName} · {current.Level} 级";
            }
            if (current && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            {
                bool storage = current.Station.Use == StationUse.Storage || current.Station.Use == StationUse.Refrigeration;
                if (current.Level > 0 && storage) scene.inventory.TryOpenHideoutStorage(current);
                else panel.Open(current);
            }
        }

        HideoutFacilityView FindTarget()
        {
            if (!scene.hideout.IsFirstPerson || !scene.player.InputEnabled) return null;
            var camera = Camera.main;
            if (!camera || !Physics.Raycast(camera.ViewportPointToRay(new Vector3(.5f,.5f,0)),
                out var hit, Reach + Vector3.Distance(camera.transform.position, scene.player.view.transform.position),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
            if ((hit.point - scene.player.view.transform.position).sqrMagnitude > Reach * Reach) return null;
            var facility = hit.collider.GetComponentInParent<HideoutFacilityView>();
            if (facility) return facility.Station == null ? null : facility;
            if (hit.normal.y < .8f) return null;
            foreach (var candidate in facilities)
                if (candidate.ContainsEmptyFloor(hit.point)) return candidate;
            return null;
        }

        public void Dispose() => panel.Dispose();
    }
}
