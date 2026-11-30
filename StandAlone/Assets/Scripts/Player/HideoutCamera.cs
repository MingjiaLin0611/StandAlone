using UnityEngine;
using UnityEngine.InputSystem;
namespace Nightfall
{
    public sealed class HideoutCamera : MonoBehaviour
    {
        public Camera orbitCamera;
        public FirstPersonMotor player;
        public Renderer[] cutawayWalls;
        public bool IsFirstPerson { get; private set; }
        public bool Paused { get; private set; }
        int resumedFrame = -1;
        float yaw=15,pitch=52,distance=24;
        void Start(){SetFirstPerson(false);}
        public void SetFirstPerson(bool value)
        {
            IsFirstPerson=value; orbitCamera.gameObject.SetActive(!value); player.view.gameObject.SetActive(value);
            player.SetInputEnabled(value&&!Paused);
            // After entering via the overview button, Enter belongs to gameplay.
            if (value && UnityEngine.EventSystems.EventSystem.current)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            if(cutawayWalls!=null)foreach(var wall in cutawayWalls)wall.enabled=value;
        }
        public void SetPaused(bool value)
        {
            if (Paused && !value) resumedFrame = Time.frameCount;
            Paused = value;
            player.SetInputEnabled(IsFirstPerson && !value);
        }
        void LateUpdate()
        {
            if(Paused || resumedFrame == Time.frameCount || (SceneFlow.Instance&&SceneFlow.Instance.IsLoading))return;
            if(Keyboard.current!=null&&Keyboard.current.vKey.wasPressedThisFrame)SetFirstPerson(!IsFirstPerson);
            if(IsFirstPerson)return;
            var m=Mouse.current;
            if(m!=null){if(m.rightButton.isPressed){var delta=m.delta.ReadValue();yaw+=delta.x*.2f;pitch=Mathf.Clamp(pitch-delta.y*.15f,25,75);} distance=Mathf.Clamp(distance-m.scroll.ReadValue().y*.008f,12,32);}
            var rotation=Quaternion.Euler(pitch,yaw,0); var target=new Vector3(0,.4f,0);
            orbitCamera.transform.SetPositionAndRotation(target+rotation*new Vector3(0,0,-distance),rotation);
        }
    }
}
