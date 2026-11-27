using UnityEngine;

namespace Nightfall
{
    public sealed class CharacterProfile : ScriptableObject
    {
        public GameObject prefab;
        public RuntimeAnimatorController controller;
        public Vector3 rightGripEuler;
        public Vector3 leftGripEuler;
    }
}
