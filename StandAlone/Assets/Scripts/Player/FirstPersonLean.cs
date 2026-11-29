using UnityEngine;
using UnityEngine.InputSystem;

namespace Nightfall
{
    [DefaultExecutionOrder(10)]
    public sealed class FirstPersonLean : MonoBehaviour
    {
        public FirstPersonMotor motor;
        public float Offset { get; private set; }
        Vector3 home;
        CharacterPresentation presentation;
        void Start(){home=motor.view.transform.localPosition; presentation = GetComponent<CharacterPresentation>();}
        public static int Direction(bool left,bool right)=>(right?1:0)-(left?1:0);
        public static float LimitOffset(Vector3 origin,Vector3 right,float offset)
        {
            if(Mathf.Abs(offset)<.0001f)return 0;
            const float radius=.12f,padding=.02f;
            if(Physics.CheckSphere(origin,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return 0;
            if(Physics.SphereCast(origin,radius,right*Mathf.Sign(offset),out var hit,Mathf.Abs(offset)+padding,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                return Mathf.Sign(offset)*Mathf.Min(Mathf.Abs(offset),Mathf.Max(0,hit.distance-padding));
            return offset;
        }
        void Update()
        {
            var k=Keyboard.current;
            bool active=motor.InputEnabled && Cursor.lockState==CursorLockMode.Locked && !(SceneFlow.Instance && SceneFlow.Instance.IsLoading);
            float desired=active && k!=null?Direction(k.qKey.isPressed,k.eKey.isPressed)*.28f:0;
            float blend=active?Mathf.Lerp(Offset,desired,1-Mathf.Exp(-12*Time.deltaTime)):0;
            var bob = motor.InputEnabled && presentation ? presentation.CameraBob : Vector3.zero;
            var eye=home-Vector3.up*motor.EyeDrop + bob;
            Offset=LimitOffset(transform.TransformPoint(eye),transform.right,blend);
            motor.view.transform.localPosition=eye+Vector3.right*Offset;
            motor.view.transform.localRotation=motor.ViewRotation(-Offset/.28f*11);
        }
    }
}

